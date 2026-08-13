using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RestaurantBotPOC.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantMembership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Create new table and add GlobalRole column
            migrationBuilder.AddColumn<string>(
                name: "GlobalRole",
                table: "Users",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "None");

            migrationBuilder.CreateTable(
                name: "TenantMemberships",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Role = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Active"),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    InvitedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    JoinedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeactivatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "text", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TenantMemberships", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TenantMemberships_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TenantMemberships_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TenantMemberships_TenantId",
                table: "TenantMemberships",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_TenantMemberships_UserId_TenantId",
                table: "TenantMemberships",
                columns: new[] { "UserId", "TenantId" },
                unique: true);

            // 2. Data Migration: Copy legacy roles to GlobalRole (for global Admins)
            migrationBuilder.Sql(@"
                UPDATE ""Users"" u
                SET ""GlobalRole"" = 'PlatformAdmin'
                FROM ""Roles"" r
                WHERE u.""RoleId"" = r.""Id"" AND r.""Name"" = 'Admin';
            ");

            // 3. Data Migration: Copy User -> Tenant assignments to TenantMemberships
            migrationBuilder.Sql(@"
                INSERT INTO ""TenantMemberships"" (""Id"", ""UserId"", ""TenantId"", ""Role"", ""Status"", ""CreatedAt"", ""CreatedDate"", ""CreatedBy"", ""IsDeleted"")
                SELECT 
                    gen_random_uuid(), 
                    u.""Id"", 
                    u.""TenantId"", 
                    CASE 
                        WHEN r.""Name"" = 'Admin' THEN 'RestaurantOwner'
                        WHEN r.""Name"" = 'RestaurantOwner' THEN 'RestaurantOwner'
                        ELSE 'Staff'
                    END, 
                    'Active', 
                    NOW(), 
                    NOW(), 
                    'System Migration', 
                    false
                FROM ""Users"" u
                LEFT JOIN ""Roles"" r ON u.""RoleId"" = r.""Id""
                WHERE u.""TenantId"" IS NOT NULL;
            ");

            // 4. Drop legacy relationships and columns
            migrationBuilder.DropForeignKey(
                name: "FK_Users_Roles_RoleId",
                table: "Users");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_Tenants_TenantId",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_RoleId",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_TenantId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "RoleId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "Users");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // 1. Re-add legacy columns
            migrationBuilder.AddColumn<Guid>(
                name: "RoleId",
                table: "Users",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "Users",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_RoleId",
                table: "Users",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_TenantId",
                table: "Users",
                column: "TenantId");

            // 2. Data Migration: Rollback memberships to legacy columns
            migrationBuilder.Sql(@"
                UPDATE ""Users"" u
                SET ""TenantId"" = m.""TenantId"",
                    ""RoleId"" = (SELECT ""Id"" FROM ""Roles"" WHERE ""Name"" = 'RestaurantOwner' LIMIT 1)
                FROM ""TenantMemberships"" m
                WHERE u.""Id"" = m.""UserId"" AND m.""Role"" = 'RestaurantOwner';
            ");

            migrationBuilder.Sql(@"
                UPDATE ""Users""
                SET ""RoleId"" = (SELECT ""Id"" FROM ""Roles"" WHERE ""Name"" = 'Admin' LIMIT 1)
                WHERE ""GlobalRole"" = 'PlatformAdmin';
            ");

            // 3. Drop new columns and table
            migrationBuilder.DropTable(
                name: "TenantMemberships");

            migrationBuilder.DropColumn(
                name: "GlobalRole",
                table: "Users");
        }
    }
}
