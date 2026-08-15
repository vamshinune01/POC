using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RestaurantBotPOC.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantIndustryId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IndustryId",
                table: "Tenants",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "restaurant");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IndustryId",
                table: "Tenants");
        }
    }
}
