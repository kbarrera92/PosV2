using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pos.Audit.Migrations
{
    /// <inheritdoc />
    public partial class GuardAuditChain : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // An entry must continue the chain of its node (D174). The lock is the writer's, so
            // that two inserts cannot both read the same head; at a stricter isolation the head
            // read would be stale, so those are refused.
            migrationBuilder.Sql(
                """
                CREATE FUNCTION audit.check_chain() RETURNS trigger
                LANGUAGE plpgsql SET search_path = audit, pg_temp AS $$
                DECLARE
                    head record;
                BEGIN
                    IF current_setting('transaction_isolation') <> 'read committed' THEN
                        RAISE EXCEPTION 'audit entries are written at read committed' USING ERRCODE = 'check_violation';
                    END IF;

                    PERFORM pg_advisory_xact_lock(1096107092, hashtext(NEW.node_id::text));

                    SELECT seq, hash INTO head FROM audit.entry
                    WHERE node_id = NEW.node_id ORDER BY seq DESC LIMIT 1;

                    IF NEW.seq IS DISTINCT FROM coalesce(head.seq, 0) + 1
                       OR NEW.prev_hash IS DISTINCT FROM coalesce(head.hash, decode(repeat('00', 32), 'hex'))
                    THEN
                        RAISE EXCEPTION 'the entry does not continue the audit chain' USING ERRCODE = 'check_violation';
                    END IF;

                    RETURN NEW;
                END
                $$;

                CREATE TRIGGER check_chain BEFORE INSERT ON audit.entry
                FOR EACH ROW EXECUTE FUNCTION audit.check_chain();
                """);

            // Creates the current month and the next two, plus any earlier month already waiting in
            // the default partition; a date further ahead is not real and stays there, so it cannot
            // make the owner create tables. The application may run it, with the owner's rights.
            migrationBuilder.Sql(
                """
                CREATE FUNCTION audit.ensure_partitions() RETURNS void
                LANGUAGE plpgsql SECURITY DEFINER
                SET search_path = audit, pg_temp
                SET lock_timeout = '3s' AS $$
                DECLARE
                    month_start date;
                    month_end date;
                    partition_name text;
                BEGIN
                    -- One caller at a time: migrate and the server may run it together.
                    PERFORM pg_advisory_xact_lock(1096107092);

                    FOR month_start IN
                        SELECT (date_trunc('month', current_date) + make_interval(months => ahead))::date
                        FROM generate_series(0, 2) AS ahead
                        UNION
                        SELECT date_trunc('month', business_date)::date FROM audit.entry_default
                        WHERE business_date < date_trunc('month', current_date)
                        ORDER BY 1
                    LOOP
                        partition_name := 'entry_' || to_char(month_start, 'YYYY_MM');
                        CONTINUE WHEN to_regclass('audit.' || partition_name) IS NOT NULL;

                        month_end := (month_start + interval '1 month')::date;

                        -- No entry may reach the default partition between the move and the attach.
                        LOCK TABLE audit.entry IN ACCESS EXCLUSIVE MODE;

                        -- Filled before it is attached: the chain trigger is not on it yet.
                        EXECUTE format(
                            'CREATE TABLE audit.%I (LIKE audit.entry INCLUDING DEFAULTS INCLUDING CONSTRAINTS)',
                            partition_name);
                        EXECUTE format(
                            'INSERT INTO audit.%I SELECT * FROM audit.entry_default WHERE business_date >= %L AND business_date < %L',
                            partition_name, month_start, month_end);
                        DELETE FROM audit.entry_default WHERE business_date >= month_start AND business_date < month_end;
                        EXECUTE format(
                            'ALTER TABLE audit.entry ATTACH PARTITION audit.%I FOR VALUES FROM (%L) TO (%L)',
                            partition_name, month_start, month_end);
                    END LOOP;
                END
                $$;

                REVOKE EXECUTE ON FUNCTION audit.check_chain() FROM PUBLIC;
                REVOKE EXECUTE ON FUNCTION audit.ensure_partitions() FROM PUBLIC;
                GRANT EXECUTE ON FUNCTION audit.ensure_partitions() TO pos_app;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DROP FUNCTION audit.ensure_partitions();
                DROP TRIGGER check_chain ON audit.entry;
                DROP FUNCTION audit.check_chain();
                """);
        }
    }
}
