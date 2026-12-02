using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace soFlottOS.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddExpressRateReview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ApprovalReason",
                table: "ExpressContractRates",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ApprovedAt",
                table: "ExpressContractRates",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ApprovedByUserId",
                table: "ExpressContractRates",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PricingSource",
                table: "ExpressContractRates",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReviewInputJson",
                table: "ExpressContractRates",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReviewResultJson",
                table: "ExpressContractRates",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ApprovalReason",
                table: "ExpressContractRates");

            migrationBuilder.DropColumn(
                name: "ApprovedAt",
                table: "ExpressContractRates");

            migrationBuilder.DropColumn(
                name: "ApprovedByUserId",
                table: "ExpressContractRates");

            migrationBuilder.DropColumn(
                name: "PricingSource",
                table: "ExpressContractRates");

            migrationBuilder.DropColumn(
                name: "ReviewInputJson",
                table: "ExpressContractRates");

            migrationBuilder.DropColumn(
                name: "ReviewResultJson",
                table: "ExpressContractRates");
        }
    }
}
