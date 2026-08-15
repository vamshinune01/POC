using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RestaurantBotPOC.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ExtractRestaurantTenantSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Create the new table first - the 7 old Tenants columns must still exist so the
            // backfill below can read them.
            migrationBuilder.CreateTable(
                name: "RestaurantTenantSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    PickupEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    PickupPreparationTimeMinutes = table.Column<int>(type: "integer", nullable: false),
                    BusinessHoursJson = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CancellationWindowMinutes = table.Column<int>(type: "integer", nullable: false, defaultValue: 2),
                    TaxPercentage = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    IsOpen = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    ClosedMessage = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "text", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RestaurantTenantSettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RestaurantTenantSettings_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RestaurantTenantSettings_TenantId",
                table: "RestaurantTenantSettings",
                column: "TenantId",
                unique: true);

            // 2. Backfill one settings row per existing tenant, carrying over each tenant's own
            // audit trail (CreatedDate/CreatedBy/ModifiedDate/ModifiedBy/IsDeleted) rather than
            // stamping "now" - this data has effectively existed since the tenant was created.
            migrationBuilder.Sql(@"
                INSERT INTO ""RestaurantTenantSettings""
                    (""Id"", ""TenantId"", ""PickupEnabled"", ""PickupPreparationTimeMinutes"", ""BusinessHoursJson"",
                     ""CancellationWindowMinutes"", ""TaxPercentage"", ""IsOpen"", ""ClosedMessage"",
                     ""CreatedDate"", ""CreatedBy"", ""ModifiedDate"", ""ModifiedBy"", ""IsDeleted"")
                SELECT
                    gen_random_uuid(), t.""Id"", t.""PickupEnabled"", t.""PickupPreparationTimeMinutes"", t.""BusinessHoursJson"",
                    t.""CancellationWindowMinutes"", t.""TaxPercentage"", t.""IsOpen"", t.""ClosedMessage"",
                    t.""CreatedDate"", t.""CreatedBy"", t.""ModifiedDate"", t.""ModifiedBy"", t.""IsDeleted""
                FROM ""Tenants"" t;
            ");

            // 3. Now safe to drop the old columns off Tenants.
            migrationBuilder.DropColumn(
                name: "BusinessHoursJson",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "CancellationWindowMinutes",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "ClosedMessage",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "IsOpen",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "PickupEnabled",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "PickupPreparationTimeMinutes",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "TaxPercentage",
                table: "Tenants");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // 1. Re-add the columns on Tenants first so the backfill below has somewhere to write.
            migrationBuilder.AddColumn<string>(
                name: "BusinessHoursJson",
                table: "Tenants",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CancellationWindowMinutes",
                table: "Tenants",
                type: "integer",
                nullable: false,
                defaultValue: 2);

            migrationBuilder.AddColumn<string>(
                name: "ClosedMessage",
                table: "Tenants",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsOpen",
                table: "Tenants",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "PickupEnabled",
                table: "Tenants",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "PickupPreparationTimeMinutes",
                table: "Tenants",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxPercentage",
                table: "Tenants",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            // 2. Copy the values back from RestaurantTenantSettings while the table still exists.
            migrationBuilder.Sql(@"
                UPDATE ""Tenants"" t
                SET
                    ""BusinessHoursJson"" = s.""BusinessHoursJson"",
                    ""CancellationWindowMinutes"" = s.""CancellationWindowMinutes"",
                    ""ClosedMessage"" = s.""ClosedMessage"",
                    ""IsOpen"" = s.""IsOpen"",
                    ""PickupEnabled"" = s.""PickupEnabled"",
                    ""PickupPreparationTimeMinutes"" = s.""PickupPreparationTimeMinutes"",
                    ""TaxPercentage"" = s.""TaxPercentage""
                FROM ""RestaurantTenantSettings"" s
                WHERE s.""TenantId"" = t.""Id"";
            ");

            // 3. Now safe to drop the table.
            migrationBuilder.DropTable(
                name: "RestaurantTenantSettings");
        }
    }
}
