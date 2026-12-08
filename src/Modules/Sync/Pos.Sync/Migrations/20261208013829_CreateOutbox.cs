using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Pos.Sync.Migrations
{
    /// <inheritdoc />
    public partial class CreateOutbox : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "sync");

            migrationBuilder.CreateTable(
                name: "outbox",
                schema: "sync",
                columns: table => new
                {
                    local_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    event_id = table.Column<Guid>(type: "uuid", nullable: false),
                    node_seq = table.Column<long>(type: "bigint", nullable: true),
                    target_node_id = table.Column<Guid>(type: "uuid", nullable: true),
                    aggregate_type = table.Column<string>(type: "text", nullable: false),
                    aggregate_id = table.Column<Guid>(type: "uuid", nullable: false),
                    event_type = table.Column<string>(type: "text", nullable: false),
                    schema_version = table.Column<int>(type: "integer", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    payload = table.Column<string>(type: "jsonb", nullable: false),
                    sent_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_outbox", x => x.local_id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_outbox_event_id",
                schema: "sync",
                table: "outbox",
                column: "event_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_outbox_node_seq",
                schema: "sync",
                table: "outbox",
                column: "node_seq",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_outbox_pending_number",
                schema: "sync",
                table: "outbox",
                column: "local_id",
                filter: "node_seq IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_outbox_pending_send",
                schema: "sync",
                table: "outbox",
                column: "local_id",
                filter: "sent_at IS NULL");

            // Lo que EF no modela: la transacción que escribió cada fila (D170) y la inmutabilidad.
            migrationBuilder.Sql(
                """
                ALTER TABLE sync.outbox ADD COLUMN xact_id xid8 NOT NULL DEFAULT pg_current_xact_id();

                CREATE FUNCTION sync.outbox_guard() RETURNS trigger
                LANGUAGE plpgsql SET search_path = sync, pg_temp AS $$
                BEGIN
                    IF TG_OP = 'INSERT' THEN
                        IF current_user = 'pos_app' AND (NEW.node_seq IS NOT NULL OR NEW.sent_at IS NOT NULL
                            OR NEW.xact_id <> pg_current_xact_id()) THEN
                            RAISE EXCEPTION 'sync.outbox: node_seq, sent_at and xact_id are not set on insert';
                        END IF;
                    ELSIF to_jsonb(NEW) - 'node_seq' - 'sent_at' IS DISTINCT FROM to_jsonb(OLD) - 'node_seq' - 'sent_at'
                        OR (OLD.node_seq IS NOT NULL AND NEW.node_seq IS DISTINCT FROM OLD.node_seq) THEN
                        RAISE EXCEPTION 'sync.outbox: only an unset node_seq and sent_at can change';
                    END IF;
                    RETURN NEW;
                END
                $$;

                REVOKE ALL ON FUNCTION sync.outbox_guard() FROM PUBLIC;

                CREATE TRIGGER outbox_guard BEFORE INSERT OR UPDATE ON sync.outbox
                FOR EACH ROW EXECUTE FUNCTION sync.outbox_guard();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "outbox",
                schema: "sync");

            migrationBuilder.Sql("DROP FUNCTION sync.outbox_guard()");
        }
    }
}
