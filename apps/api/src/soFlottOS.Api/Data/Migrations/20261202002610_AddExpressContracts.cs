using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace soFlottOS.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddExpressContracts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ExpressContracts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ClientId = table.Column<int>(type: "integer", nullable: false),
                    ServiceType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    AgreementType = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Title = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    ContractDate = table.Column<DateOnly>(type: "date", nullable: true),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    RenewalConditions = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    NoticePeriod = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    PaymentTerms = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    BillingFrequency = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    PhysicalReference = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    StorageLocation = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpressContracts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExpressContracts_Clients_ClientId",
                        column: x => x.ClientId,
                        principalTable: "Clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ExpressContractAmendments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ExpressContractId = table.Column<int>(type: "integer", nullable: false),
                    Reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: false),
                    SignedDate = table.Column<DateOnly>(type: "date", nullable: true),
                    PhysicalReference = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpressContractAmendments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExpressContractAmendments_ExpressContracts_ExpressContractId",
                        column: x => x.ExpressContractId,
                        principalTable: "ExpressContracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ExpressContractRates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ExpressContractId = table.Column<int>(type: "integer", nullable: false),
                    PricingProfileId = table.Column<int>(type: "integer", nullable: false),
                    PricingProfileVersion = table.Column<int>(type: "integer", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    ProfileSnapshotJson = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpressContractRates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExpressContractRates_ExpressContracts_ExpressContractId",
                        column: x => x.ExpressContractId,
                        principalTable: "ExpressContracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExpressContractRates_PricingProfiles_PricingProfileId",
                        column: x => x.PricingProfileId,
                        principalTable: "PricingProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ExpressContractAmendments_ExpressContractId_Reference",
                table: "ExpressContractAmendments",
                columns: new[] { "ExpressContractId", "Reference" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExpressContractRates_ExpressContractId",
                table: "ExpressContractRates",
                column: "ExpressContractId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpressContractRates_PricingProfileId",
                table: "ExpressContractRates",
                column: "PricingProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpressContracts_ClientId",
                table: "ExpressContracts",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpressContracts_Reference",
                table: "ExpressContracts",
                column: "Reference",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ExpressContractAmendments");

            migrationBuilder.DropTable(
                name: "ExpressContractRates");

            migrationBuilder.DropTable(
                name: "ExpressContracts");
        }
    }
}
