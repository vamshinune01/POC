using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RestaurantBotPOC.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IntroduceSchemaBoundaries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "restaurant");

            migrationBuilder.EnsureSchema(
                name: "platform");

            migrationBuilder.RenameTable(
                name: "Users",
                newName: "Users",
                newSchema: "platform");

            migrationBuilder.RenameTable(
                name: "Tenants",
                newName: "Tenants",
                newSchema: "platform");

            migrationBuilder.RenameTable(
                name: "TenantPhoneMappings",
                newName: "TenantPhoneMappings",
                newSchema: "restaurant");

            migrationBuilder.RenameTable(
                name: "TenantMemberships",
                newName: "TenantMemberships",
                newSchema: "platform");

            migrationBuilder.RenameTable(
                name: "TenantBotCredentials",
                newName: "TenantBotCredentials",
                newSchema: "platform");

            migrationBuilder.RenameTable(
                name: "SpiceLevels",
                newName: "SpiceLevels",
                newSchema: "restaurant");

            migrationBuilder.RenameTable(
                name: "Roles",
                newName: "Roles",
                newSchema: "platform");

            migrationBuilder.RenameTable(
                name: "RestaurantTenantSettings",
                newName: "RestaurantTenantSettings",
                newSchema: "restaurant");

            migrationBuilder.RenameTable(
                name: "RestaurantCustomers",
                newName: "RestaurantCustomers",
                newSchema: "restaurant");

            migrationBuilder.RenameTable(
                name: "Payments",
                newName: "Payments",
                newSchema: "restaurant");

            migrationBuilder.RenameTable(
                name: "Orders",
                newName: "Orders",
                newSchema: "restaurant");

            migrationBuilder.RenameTable(
                name: "OrderItems",
                newName: "OrderItems",
                newSchema: "restaurant");

            migrationBuilder.RenameTable(
                name: "OrderItemAddOns",
                newName: "OrderItemAddOns",
                newSchema: "restaurant");

            migrationBuilder.RenameTable(
                name: "MenuItemSpiceLevels",
                newName: "MenuItemSpiceLevels",
                newSchema: "restaurant");

            migrationBuilder.RenameTable(
                name: "MenuItems",
                newName: "MenuItems",
                newSchema: "restaurant");

            migrationBuilder.RenameTable(
                name: "MenuItemAddOns",
                newName: "MenuItemAddOns",
                newSchema: "restaurant");

            migrationBuilder.RenameTable(
                name: "MenuCategories",
                newName: "MenuCategories",
                newSchema: "restaurant");

            migrationBuilder.RenameTable(
                name: "CustomerOtps",
                newName: "CustomerOtps",
                newSchema: "restaurant");

            migrationBuilder.RenameTable(
                name: "CustomerIssues",
                newName: "CustomerIssues",
                newSchema: "restaurant");

            migrationBuilder.RenameTable(
                name: "Carts",
                newName: "Carts",
                newSchema: "restaurant");

            migrationBuilder.RenameTable(
                name: "CartItems",
                newName: "CartItems",
                newSchema: "restaurant");

            migrationBuilder.RenameTable(
                name: "CartItemAddOns",
                newName: "CartItemAddOns",
                newSchema: "restaurant");

            migrationBuilder.RenameTable(
                name: "BotSessions",
                newName: "BotSessions",
                newSchema: "restaurant");

            migrationBuilder.RenameTable(
                name: "AddOns",
                newName: "AddOns",
                newSchema: "restaurant");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(
                name: "Users",
                schema: "platform",
                newName: "Users");

            migrationBuilder.RenameTable(
                name: "Tenants",
                schema: "platform",
                newName: "Tenants");

            migrationBuilder.RenameTable(
                name: "TenantPhoneMappings",
                schema: "restaurant",
                newName: "TenantPhoneMappings");

            migrationBuilder.RenameTable(
                name: "TenantMemberships",
                schema: "platform",
                newName: "TenantMemberships");

            migrationBuilder.RenameTable(
                name: "TenantBotCredentials",
                schema: "platform",
                newName: "TenantBotCredentials");

            migrationBuilder.RenameTable(
                name: "SpiceLevels",
                schema: "restaurant",
                newName: "SpiceLevels");

            migrationBuilder.RenameTable(
                name: "Roles",
                schema: "platform",
                newName: "Roles");

            migrationBuilder.RenameTable(
                name: "RestaurantTenantSettings",
                schema: "restaurant",
                newName: "RestaurantTenantSettings");

            migrationBuilder.RenameTable(
                name: "RestaurantCustomers",
                schema: "restaurant",
                newName: "RestaurantCustomers");

            migrationBuilder.RenameTable(
                name: "Payments",
                schema: "restaurant",
                newName: "Payments");

            migrationBuilder.RenameTable(
                name: "Orders",
                schema: "restaurant",
                newName: "Orders");

            migrationBuilder.RenameTable(
                name: "OrderItems",
                schema: "restaurant",
                newName: "OrderItems");

            migrationBuilder.RenameTable(
                name: "OrderItemAddOns",
                schema: "restaurant",
                newName: "OrderItemAddOns");

            migrationBuilder.RenameTable(
                name: "MenuItemSpiceLevels",
                schema: "restaurant",
                newName: "MenuItemSpiceLevels");

            migrationBuilder.RenameTable(
                name: "MenuItems",
                schema: "restaurant",
                newName: "MenuItems");

            migrationBuilder.RenameTable(
                name: "MenuItemAddOns",
                schema: "restaurant",
                newName: "MenuItemAddOns");

            migrationBuilder.RenameTable(
                name: "MenuCategories",
                schema: "restaurant",
                newName: "MenuCategories");

            migrationBuilder.RenameTable(
                name: "CustomerOtps",
                schema: "restaurant",
                newName: "CustomerOtps");

            migrationBuilder.RenameTable(
                name: "CustomerIssues",
                schema: "restaurant",
                newName: "CustomerIssues");

            migrationBuilder.RenameTable(
                name: "Carts",
                schema: "restaurant",
                newName: "Carts");

            migrationBuilder.RenameTable(
                name: "CartItems",
                schema: "restaurant",
                newName: "CartItems");

            migrationBuilder.RenameTable(
                name: "CartItemAddOns",
                schema: "restaurant",
                newName: "CartItemAddOns");

            migrationBuilder.RenameTable(
                name: "BotSessions",
                schema: "restaurant",
                newName: "BotSessions");

            migrationBuilder.RenameTable(
                name: "AddOns",
                schema: "restaurant",
                newName: "AddOns");
        }
    }
}
