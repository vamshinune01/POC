using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RestaurantBotPOC.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FixOrderNumberUniquenessScope : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Orders_OrderNumber",
                schema: "restaurant",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_Orders_TenantId",
                schema: "restaurant",
                table: "Orders");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_TenantId_OrderNumber",
                schema: "restaurant",
                table: "Orders",
                columns: new[] { "TenantId", "OrderNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Orders_TenantId_OrderNumber",
                schema: "restaurant",
                table: "Orders");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_OrderNumber",
                schema: "restaurant",
                table: "Orders",
                column: "OrderNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Orders_TenantId",
                schema: "restaurant",
                table: "Orders",
                column: "TenantId");
        }
    }
}
