using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RestaurantBotPOC.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UpdateMultiTenantPersistence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Drop foreign keys pointing to old tables
            migrationBuilder.DropForeignKey(
                name: "FK_AddOns_Restaurants_RestaurantId",
                table: "AddOns");

            migrationBuilder.DropForeignKey(
                name: "FK_BotSessions_Customers_CustomerId",
                table: "BotSessions");

            migrationBuilder.DropForeignKey(
                name: "FK_BotSessions_Restaurants_RestaurantId",
                table: "BotSessions");

            migrationBuilder.DropForeignKey(
                name: "FK_Carts_Customers_CustomerId",
                table: "Carts");

            migrationBuilder.DropForeignKey(
                name: "FK_Carts_Restaurants_RestaurantId",
                table: "Carts");

            migrationBuilder.DropForeignKey(
                name: "FK_MenuCategories_Restaurants_RestaurantId",
                table: "MenuCategories");

            migrationBuilder.DropForeignKey(
                name: "FK_MenuItems_Restaurants_RestaurantId",
                table: "MenuItems");

            migrationBuilder.DropForeignKey(
                name: "FK_Orders_Customers_CustomerId",
                table: "Orders");

            migrationBuilder.DropForeignKey(
                name: "FK_Orders_Restaurants_RestaurantId",
                table: "Orders");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_Restaurants_RestaurantId",
                table: "Users");

            // 2. Rename tables (preserves existing Guid data)
            migrationBuilder.RenameTable(
                name: "Restaurants",
                newName: "Tenants");

            migrationBuilder.RenameTable(
                name: "Customers",
                newName: "RestaurantCustomers");

            migrationBuilder.RenameTable(
                name: "RestaurantPhoneMappings",
                newName: "TenantPhoneMappings");

            // 3. Rename columns in dependent tables
            migrationBuilder.RenameColumn(
                name: "RestaurantId",
                table: "Users",
                newName: "TenantId");

            migrationBuilder.RenameColumn(
                name: "RestaurantId",
                table: "Orders",
                newName: "TenantId");

            migrationBuilder.RenameColumn(
                name: "CustomerId",
                table: "Orders",
                newName: "RestaurantCustomerId");

            migrationBuilder.RenameColumn(
                name: "RestaurantId",
                table: "MenuItems",
                newName: "TenantId");

            migrationBuilder.RenameColumn(
                name: "RestaurantId",
                table: "MenuCategories",
                newName: "TenantId");

            migrationBuilder.RenameColumn(
                name: "RestaurantId",
                table: "Carts",
                newName: "TenantId");

            migrationBuilder.RenameColumn(
                name: "CustomerId",
                table: "Carts",
                newName: "RestaurantCustomerId");

            migrationBuilder.RenameColumn(
                name: "RestaurantId",
                table: "BotSessions",
                newName: "TenantId");

            migrationBuilder.RenameColumn(
                name: "CustomerId",
                table: "BotSessions",
                newName: "RestaurantCustomerId");

            migrationBuilder.RenameColumn(
                name: "RestaurantId",
                table: "AddOns",
                newName: "TenantId");

            migrationBuilder.RenameColumn(
                name: "RestaurantId",
                table: "TenantPhoneMappings",
                newName: "TenantId");

            migrationBuilder.RenameColumn(
                name: "RestaurantId",
                table: "RestaurantCustomers",
                newName: "TenantId");

            // 4. Rename indices
            migrationBuilder.RenameIndex(
                name: "IX_Users_RestaurantId",
                table: "Users",
                newName: "IX_Users_TenantId");

            migrationBuilder.RenameIndex(
                name: "IX_Orders_RestaurantId",
                table: "Orders",
                newName: "IX_Orders_TenantId");

            migrationBuilder.RenameIndex(
                name: "IX_Orders_CustomerId",
                table: "Orders",
                newName: "IX_Orders_RestaurantCustomerId");

            migrationBuilder.RenameIndex(
                name: "IX_MenuItems_RestaurantId",
                table: "MenuItems",
                newName: "IX_MenuItems_TenantId");

            migrationBuilder.RenameIndex(
                name: "IX_MenuCategories_RestaurantId",
                table: "MenuCategories",
                newName: "IX_MenuCategories_TenantId");

            migrationBuilder.RenameIndex(
                name: "IX_Carts_RestaurantId",
                table: "Carts",
                newName: "IX_Carts_TenantId");

            migrationBuilder.RenameIndex(
                name: "IX_Carts_CustomerId",
                table: "Carts",
                newName: "IX_Carts_RestaurantCustomerId");

            migrationBuilder.RenameIndex(
                name: "IX_BotSessions_RestaurantId",
                table: "BotSessions",
                newName: "IX_BotSessions_TenantId");

            migrationBuilder.RenameIndex(
                name: "IX_BotSessions_CustomerId",
                table: "BotSessions",
                newName: "IX_BotSessions_RestaurantCustomerId");

            migrationBuilder.RenameIndex(
                name: "IX_AddOns_RestaurantId",
                table: "AddOns",
                newName: "IX_AddOns_TenantId");

            migrationBuilder.RenameIndex(
                name: "IX_Customers_RestaurantId_Email",
                table: "RestaurantCustomers",
                newName: "IX_RestaurantCustomers_TenantId_Email");

            // 5. Add new columns to Tenants table
            migrationBuilder.AddColumn<string>(
                name: "Slug",
                table: "Tenants",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "Tenants",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Active");

            // Populate unique slug for existing rows
            migrationBuilder.Sql("UPDATE \"Tenants\" SET \"Slug\" = LOWER(REGEXP_REPLACE(\"Name\", '[^a-zA-Z0-9]+', '-', 'g')) || '-' || SUBSTR(\"Id\"::text, 1, 8);");

            // 6. Create indexes for slug and mapping FK
            migrationBuilder.CreateIndex(
                name: "IX_Tenants_Slug",
                table: "Tenants",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TenantPhoneMappings_TenantId",
                table: "TenantPhoneMappings",
                column: "TenantId");

            // 7. Add foreign keys pointing to new/renamed tables
            migrationBuilder.AddForeignKey(
                name: "FK_AddOns_Tenants_TenantId",
                table: "AddOns",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_BotSessions_RestaurantCustomers_RestaurantCustomerId",
                table: "BotSessions",
                column: "RestaurantCustomerId",
                principalTable: "RestaurantCustomers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_BotSessions_Tenants_TenantId",
                table: "BotSessions",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Carts_RestaurantCustomers_RestaurantCustomerId",
                table: "Carts",
                column: "RestaurantCustomerId",
                principalTable: "RestaurantCustomers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Carts_Tenants_TenantId",
                table: "Carts",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_MenuCategories_Tenants_TenantId",
                table: "MenuCategories",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_MenuItems_Tenants_TenantId",
                table: "MenuItems",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_RestaurantCustomers_RestaurantCustomerId",
                table: "Orders",
                column: "RestaurantCustomerId",
                principalTable: "RestaurantCustomers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_Tenants_TenantId",
                table: "Orders",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RestaurantCustomers_Tenants_TenantId",
                table: "RestaurantCustomers",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TenantPhoneMappings_Tenants_TenantId",
                table: "TenantPhoneMappings",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Tenants_TenantId",
                table: "Users",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AddOns_Tenants_TenantId",
                table: "AddOns");

            migrationBuilder.DropForeignKey(
                name: "FK_BotSessions_RestaurantCustomers_RestaurantCustomerId",
                table: "BotSessions");

            migrationBuilder.DropForeignKey(
                name: "FK_BotSessions_Tenants_TenantId",
                table: "BotSessions");

            migrationBuilder.DropForeignKey(
                name: "FK_Carts_RestaurantCustomers_RestaurantCustomerId",
                table: "Carts");

            migrationBuilder.DropForeignKey(
                name: "FK_Carts_Tenants_TenantId",
                table: "Carts");

            migrationBuilder.DropForeignKey(
                name: "FK_MenuCategories_Tenants_TenantId",
                table: "MenuCategories");

            migrationBuilder.DropForeignKey(
                name: "FK_MenuItems_Tenants_TenantId",
                table: "MenuItems");

            migrationBuilder.DropForeignKey(
                name: "FK_Orders_RestaurantCustomers_RestaurantCustomerId",
                table: "Orders");

            migrationBuilder.DropForeignKey(
                name: "FK_Orders_Tenants_TenantId",
                table: "Orders");

            migrationBuilder.DropForeignKey(
                name: "FK_RestaurantCustomers_Tenants_TenantId",
                table: "RestaurantCustomers");

            migrationBuilder.DropForeignKey(
                name: "FK_TenantPhoneMappings_Tenants_TenantId",
                table: "TenantPhoneMappings");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_Tenants_TenantId",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Tenants_Slug",
                table: "Tenants");

            migrationBuilder.DropIndex(
                name: "IX_TenantPhoneMappings_TenantId",
                table: "TenantPhoneMappings");

            migrationBuilder.DropColumn(
                name: "Slug",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Tenants");

            // Rename tables back
            migrationBuilder.RenameTable(
                name: "Tenants",
                newName: "Restaurants");

            migrationBuilder.RenameTable(
                name: "RestaurantCustomers",
                newName: "Customers");

            migrationBuilder.RenameTable(
                name: "TenantPhoneMappings",
                newName: "RestaurantPhoneMappings");

            // Rename columns back
            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "Users",
                newName: "RestaurantId");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "Orders",
                newName: "RestaurantId");

            migrationBuilder.RenameColumn(
                name: "RestaurantCustomerId",
                table: "Orders",
                newName: "CustomerId");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "MenuItems",
                newName: "RestaurantId");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "MenuCategories",
                newName: "RestaurantId");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "Carts",
                newName: "RestaurantId");

            migrationBuilder.RenameColumn(
                name: "RestaurantCustomerId",
                table: "Carts",
                newName: "CustomerId");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "BotSessions",
                newName: "RestaurantId");

            migrationBuilder.RenameColumn(
                name: "RestaurantCustomerId",
                table: "BotSessions",
                newName: "CustomerId");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "AddOns",
                newName: "RestaurantId");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "RestaurantPhoneMappings",
                newName: "RestaurantId");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "Customers",
                newName: "RestaurantId");

            // Rename indices back
            migrationBuilder.RenameIndex(
                name: "IX_Users_TenantId",
                table: "Users",
                newName: "IX_Users_RestaurantId");

            migrationBuilder.RenameIndex(
                name: "IX_Orders_TenantId",
                table: "Orders",
                newName: "IX_Orders_RestaurantId");

            migrationBuilder.RenameIndex(
                name: "IX_Orders_RestaurantCustomerId",
                table: "Orders",
                newName: "IX_Orders_CustomerId");

            migrationBuilder.RenameIndex(
                name: "IX_MenuItems_TenantId",
                table: "MenuItems",
                newName: "IX_MenuItems_RestaurantId");

            migrationBuilder.RenameIndex(
                name: "IX_MenuCategories_TenantId",
                table: "MenuCategories",
                newName: "IX_MenuCategories_RestaurantId");

            migrationBuilder.RenameIndex(
                name: "IX_Carts_TenantId",
                table: "Carts",
                newName: "IX_Carts_RestaurantId");

            migrationBuilder.RenameIndex(
                name: "IX_Carts_RestaurantCustomerId",
                table: "Carts",
                newName: "IX_Carts_CustomerId");

            migrationBuilder.RenameIndex(
                name: "IX_BotSessions_TenantId",
                table: "BotSessions",
                newName: "IX_BotSessions_RestaurantId");

            migrationBuilder.RenameIndex(
                name: "IX_BotSessions_RestaurantCustomerId",
                table: "BotSessions",
                newName: "IX_BotSessions_CustomerId");

            migrationBuilder.RenameIndex(
                name: "IX_AddOns_TenantId",
                table: "AddOns",
                newName: "IX_AddOns_RestaurantId");

            migrationBuilder.RenameIndex(
                name: "IX_RestaurantCustomers_TenantId_Email",
                table: "Customers",
                newName: "IX_Customers_RestaurantId_Email");

            // Re-add original foreign keys
            migrationBuilder.AddForeignKey(
                name: "FK_AddOns_Restaurants_RestaurantId",
                table: "AddOns",
                column: "RestaurantId",
                principalTable: "Restaurants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_BotSessions_Customers_CustomerId",
                table: "BotSessions",
                column: "CustomerId",
                principalTable: "Customers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_BotSessions_Restaurants_RestaurantId",
                table: "BotSessions",
                column: "RestaurantId",
                principalTable: "Restaurants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Carts_Customers_CustomerId",
                table: "Carts",
                column: "CustomerId",
                principalTable: "Customers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Carts_Restaurants_RestaurantId",
                table: "Carts",
                column: "RestaurantId",
                principalTable: "Restaurants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_MenuCategories_Restaurants_RestaurantId",
                table: "MenuCategories",
                column: "RestaurantId",
                principalTable: "Restaurants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_MenuItems_Restaurants_RestaurantId",
                table: "MenuItems",
                column: "RestaurantId",
                principalTable: "Restaurants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_Customers_CustomerId",
                table: "Orders",
                column: "CustomerId",
                principalTable: "Customers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_Restaurants_RestaurantId",
                table: "Orders",
                column: "RestaurantId",
                principalTable: "Restaurants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Restaurants_RestaurantId",
                table: "Users",
                column: "RestaurantId",
                principalTable: "Restaurants",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
