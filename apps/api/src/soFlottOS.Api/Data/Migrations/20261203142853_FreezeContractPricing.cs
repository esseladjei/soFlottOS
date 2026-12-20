using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace soFlottOS.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class FreezeContractPricing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "PricingProfileVersion",
                table: "ExpressContractRates",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<int>(
                name: "PricingProfileId",
                table: "ExpressContractRates",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<string>(
                name: "CalculationSnapshotJson",
                table: "ExpressContractRates",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM "ExpressContractRates" WHERE "PricingProfileId" IS NULL OR "PricingProfileVersion" IS NULL) THEN
                        RAISE EXCEPTION 'Cannot downgrade while custom contract pricing periods exist. The older schema requires a reusable pricing profile.';
                    END IF;
                END $$;
                """);

            migrationBuilder.DropColumn(
                name: "CalculationSnapshotJson",
                table: "ExpressContractRates");

            migrationBuilder.AlterColumn<int>(
                name: "PricingProfileVersion",
                table: "ExpressContractRates",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "PricingProfileId",
                table: "ExpressContractRates",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);
        }
    }
}
