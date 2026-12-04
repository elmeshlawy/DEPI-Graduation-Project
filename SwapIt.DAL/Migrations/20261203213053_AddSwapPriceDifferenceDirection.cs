using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SwapIt.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddSwapPriceDifferenceDirection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PriceDifferenceDirection",
                table: "SwapProposals",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PriceDifferenceDirection",
                table: "Orders",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PriceDifferenceDirection",
                table: "Listings",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.Sql(@"
UPDATE [Listings]
SET [PriceDifferenceDirection] = CASE WHEN [CashTopUp] > 0 THEN N'OwnerReceives' ELSE N'None' END
WHERE [PriceDifferenceDirection] IS NULL;

UPDATE [SwapProposals]
SET [PriceDifferenceDirection] = CASE WHEN [CashTopUpAtProposal] > 0 THEN N'OwnerReceives' ELSE N'None' END
WHERE [PriceDifferenceDirection] IS NULL;

UPDATE [Orders]
SET [PriceDifferenceDirection] = CASE WHEN [CashTopUp] > 0 THEN N'OwnerReceives' ELSE N'None' END
WHERE [Type] = N'Swap' AND [PriceDifferenceDirection] IS NULL;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PriceDifferenceDirection",
                table: "SwapProposals");

            migrationBuilder.DropColumn(
                name: "PriceDifferenceDirection",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "PriceDifferenceDirection",
                table: "Listings");
        }
    }
}
