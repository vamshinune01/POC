using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RestaurantBotPOC.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCartIndexFilter : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Carts_RestaurantCustomerId",
                table: "Carts");

            migrationBuilder.CreateIndex(
                name: "IX_Carts_RestaurantCustomerId",
                table: "Carts",
                column: "RestaurantCustomerId",
                unique: true,
                filter: "\"IsDeleted\" = false");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Carts_RestaurantCustomerId",
                table: "Carts");

            migrationBuilder.CreateIndex(
                name: "IX_Carts_RestaurantCustomerId",
                table: "Carts",
                column: "RestaurantCustomerId",
                unique: true);
        }
    }
}
