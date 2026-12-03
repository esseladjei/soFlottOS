using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace soFlottOS.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDigitalCommercialRegister : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DigitalOpportunities",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Title = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    ServiceCategory = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Source = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ClientId = table.Column<int>(type: "integer", nullable: true),
                    IntermediaryId = table.Column<int>(type: "integer", nullable: true),
                    EndClientId = table.Column<int>(type: "integer", nullable: true),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    Requirements = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    RequiredSkills = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    EstimatedValue = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    ProposedRate = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    ExpectedDuration = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    ExpectedStartDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Probability = table.Column<int>(type: "integer", nullable: true),
                    Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    OwnerId = table.Column<int>(type: "integer", nullable: true),
                    Notes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DigitalOpportunities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DigitalOpportunities_Clients_ClientId",
                        column: x => x.ClientId,
                        principalTable: "Clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DigitalOpportunities_Clients_EndClientId",
                        column: x => x.EndClientId,
                        principalTable: "Clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DigitalOpportunities_Clients_IntermediaryId",
                        column: x => x.IntermediaryId,
                        principalTable: "Clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DigitalOpportunities_Users_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DigitalContracts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Title = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    ContractType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ServiceType = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ClientId = table.Column<int>(type: "integer", nullable: false),
                    IntermediaryId = table.Column<int>(type: "integer", nullable: true),
                    EndClientId = table.Column<int>(type: "integer", nullable: true),
                    OpportunityId = table.Column<int>(type: "integer", nullable: true),
                    FrameworkId = table.Column<int>(type: "integer", nullable: true),
                    ContractDate = table.Column<DateOnly>(type: "date", nullable: true),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    RenewalTerms = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    NoticePeriod = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    PaymentTerms = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    BillingMethod = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    ContractValue = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    ScopeSummary = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    DocumentReference = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DigitalContracts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DigitalContracts_Clients_ClientId",
                        column: x => x.ClientId,
                        principalTable: "Clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DigitalContracts_Clients_EndClientId",
                        column: x => x.EndClientId,
                        principalTable: "Clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DigitalContracts_Clients_IntermediaryId",
                        column: x => x.IntermediaryId,
                        principalTable: "Clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DigitalContracts_DigitalContracts_FrameworkId",
                        column: x => x.FrameworkId,
                        principalTable: "DigitalContracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DigitalContracts_DigitalOpportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "DigitalOpportunities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DigitalContractRates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DigitalContractId = table.Column<int>(type: "integer", nullable: false),
                    PricingProfileId = table.Column<int>(type: "integer", nullable: false),
                    PricingProfileVersion = table.Column<int>(type: "integer", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    SnapshotJson = table.Column<string>(type: "text", nullable: false),
                    ApprovedByUserId = table.Column<int>(type: "integer", nullable: false),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DigitalContractRates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DigitalContractRates_DigitalContracts_DigitalContractId",
                        column: x => x.DigitalContractId,
                        principalTable: "DigitalContracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DigitalContractRates_PricingProfiles_PricingProfileId",
                        column: x => x.PricingProfileId,
                        principalTable: "PricingProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DigitalContractRates_Users_ApprovedByUserId",
                        column: x => x.ApprovedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DigitalContractRates_ApprovedByUserId",
                table: "DigitalContractRates",
                column: "ApprovedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_DigitalContractRates_DigitalContractId",
                table: "DigitalContractRates",
                column: "DigitalContractId");

            migrationBuilder.CreateIndex(
                name: "IX_DigitalContractRates_PricingProfileId",
                table: "DigitalContractRates",
                column: "PricingProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_DigitalContracts_ClientId",
                table: "DigitalContracts",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_DigitalContracts_EndClientId",
                table: "DigitalContracts",
                column: "EndClientId");

            migrationBuilder.CreateIndex(
                name: "IX_DigitalContracts_FrameworkId",
                table: "DigitalContracts",
                column: "FrameworkId");

            migrationBuilder.CreateIndex(
                name: "IX_DigitalContracts_IntermediaryId",
                table: "DigitalContracts",
                column: "IntermediaryId");

            migrationBuilder.CreateIndex(
                name: "IX_DigitalContracts_OpportunityId",
                table: "DigitalContracts",
                column: "OpportunityId");

            migrationBuilder.CreateIndex(
                name: "IX_DigitalContracts_Reference",
                table: "DigitalContracts",
                column: "Reference",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DigitalOpportunities_ClientId",
                table: "DigitalOpportunities",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_DigitalOpportunities_EndClientId",
                table: "DigitalOpportunities",
                column: "EndClientId");

            migrationBuilder.CreateIndex(
                name: "IX_DigitalOpportunities_IntermediaryId",
                table: "DigitalOpportunities",
                column: "IntermediaryId");

            migrationBuilder.CreateIndex(
                name: "IX_DigitalOpportunities_OwnerId",
                table: "DigitalOpportunities",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_DigitalOpportunities_Reference",
                table: "DigitalOpportunities",
                column: "Reference",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DigitalOpportunities_Status",
                table: "DigitalOpportunities",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DigitalContractRates");

            migrationBuilder.DropTable(
                name: "DigitalContracts");

            migrationBuilder.DropTable(
                name: "DigitalOpportunities");
        }
    }
}
