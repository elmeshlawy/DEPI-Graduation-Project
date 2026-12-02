using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SwapIt.DAL.Data;

namespace SwapIt.DAL.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261130194000_ReleaseCancelledReservations")]
    public class ReleaseCancelledReservations : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE OrderItems
                SET IsActive = 0
                WHERE IsActive = 1 AND EXISTS (
                    SELECT 1 FROM Orders
                    WHERE Orders.Id = OrderItems.OrderId AND Orders.Status = 'Cancelled'
                )
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // A released listing may already belong to another order.
        }
    }
}
