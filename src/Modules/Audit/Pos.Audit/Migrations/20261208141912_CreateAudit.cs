using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pos.Audit.Migrations
{
    /// <inheritdoc />
    public partial class CreateAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "audit");

            migrationBuilder.CreateTable(
                name: "anchor",
                schema: "audit",
                columns: table => new
                {
                    node_id = table.Column<Guid>(type: "uuid", nullable: false),
                    last_hash = table.Column<byte[]>(type: "bytea", nullable: false),
                    last_date = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_anchor", x => x.node_id);
                });

            // By hand: the model cannot express partitioning. The default partition takes any
            // month still missing, so that a late partition never stops the audited operation.
            migrationBuilder.Sql(
                """
                CREATE TABLE audit.entry (
                    id uuid NOT NULL,
                    business_date date NOT NULL,
                    occurred_at timestamp with time zone NOT NULL,
                    node_id uuid NOT NULL,
                    seq bigint NOT NULL,
                    user_id uuid,
                    authorized_by uuid,
                    action text NOT NULL,
                    entity_type text NOT NULL,
                    entity_id uuid,
                    before jsonb,
                    after jsonb,
                    reason text,
                    device uuid,
                    prev_hash bytea NOT NULL,
                    hash bytea NOT NULL,
                    CONSTRAINT pk_entry PRIMARY KEY (business_date, id)
                ) PARTITION BY RANGE (business_date);

                CREATE TABLE audit.entry_default PARTITION OF audit.entry DEFAULT;

                CREATE INDEX ix_entry_node_id_seq ON audit.entry (node_id, seq);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "anchor",
                schema: "audit");

            migrationBuilder.DropTable(
                name: "entry",
                schema: "audit");
        }
    }
}
