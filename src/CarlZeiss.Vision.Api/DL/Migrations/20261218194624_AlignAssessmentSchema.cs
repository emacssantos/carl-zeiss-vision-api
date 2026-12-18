using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CarlZeiss.Vision.Api.DL.Migrations
{
    /// <inheritdoc />
    public partial class AlignAssessmentSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Products_Name",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "QuantityReserved",
                table: "ProductInventory");

            migrationBuilder.CreateIndex(
                name: "UX_Products_Active_Name",
                table: "Products",
                column: "Name",
                unique: true,
                filter: "[IsActive] = 1");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProductInventory_QuantityAvailable_NonNegative",
                table: "ProductInventory",
                sql: "[QuantityAvailable] >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Products_Active_Name",
                table: "Products");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ProductInventory_QuantityAvailable_NonNegative",
                table: "ProductInventory");

            migrationBuilder.AddColumn<int>(
                name: "QuantityReserved",
                table: "ProductInventory",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Products_Name",
                table: "Products",
                column: "Name",
                unique: true);
        }
    }
}
