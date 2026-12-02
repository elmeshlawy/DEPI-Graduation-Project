using Microsoft.EntityFrameworkCore.Migrations;

namespace SwapIt.DAL.Migrations
{
    public partial class AllowSystemOrderActors : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            SetActorOptional(migrationBuilder, "AuditLogs", "AdminUserId", true);
            SetActorOptional(migrationBuilder, "OrderStatusHistories", "ChangedByUserId", true);
            migrationBuilder.Sql("UPDATE AuditLogs SET AdminUserId = NULL WHERE Action = 'System_Order_Cancelled' AND EntityType = 'Order'");
            migrationBuilder.Sql("UPDATE OrderStatusHistories SET ChangedByUserId = NULL WHERE ToStatus = 'Cancelled' AND LEFT(Note, 23) = '[System Auto-Cancelled]' AND EXISTS (SELECT 1 FROM AuditLogs a WHERE a.Action = 'System_Order_Cancelled' AND a.EntityType = 'Order' AND TRY_CONVERT(uniqueidentifier, a.EntityId) = OrderStatusHistories.OrderId)");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM AuditLogs WHERE AdminUserId IS NULL) OR EXISTS (SELECT 1 FROM OrderStatusHistories WHERE ChangedByUserId IS NULL) THROW 51000, 'System events exist. Restore a pre-migration backup to retain accurate attribution.', 1;");
            SetActorOptional(migrationBuilder, "AuditLogs", "AdminUserId", false);
            SetActorOptional(migrationBuilder, "OrderStatusHistories", "ChangedByUserId", false);
        }

        private static void SetActorOptional(MigrationBuilder migrationBuilder, string table, string column, bool optional)
        {
            var constraint = $"FK_{table}_AspNetUsers_{column}";
            migrationBuilder.DropForeignKey(constraint, table);
            migrationBuilder.DropIndex($"IX_{table}_{column}", table);
            migrationBuilder.AlterColumn<System.Guid>(name: column, table: table, type: "uniqueidentifier",
                nullable: optional, oldClrType: typeof(System.Guid), oldType: "uniqueidentifier", oldNullable: !optional);
            migrationBuilder.CreateIndex($"IX_{table}_{column}", table, column);
            migrationBuilder.AddForeignKey(name: constraint, table: table, column: column,
                principalTable: "AspNetUsers", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        }
    }
}
