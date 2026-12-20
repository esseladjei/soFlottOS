using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace soFlottOS.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class BillingFinancialConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BillingPayments_InvoiceId",
                table: "BillingPayments");

            migrationBuilder.AddColumn<string>(
                name: "ApprovalEvidence",
                table: "BillableWorks",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_CorrectionOfId",
                table: "Invoices",
                column: "CorrectionOfId",
                unique: true,
                filter: "\"CorrectionOfId\" IS NOT NULL AND \"Status\" <> 'Cancelled'");

            migrationBuilder.CreateIndex(
                name: "IX_BillingPayments_InvoiceId_Reference",
                table: "BillingPayments",
                columns: new[] { "InvoiceId", "Reference" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Invoices_Invoices_CorrectionOfId",
                table: "Invoices",
                column: "CorrectionOfId",
                principalTable: "Invoices",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Invoices_Invoices_CorrectionOfId",
                table: "Invoices");

            migrationBuilder.DropIndex(
                name: "IX_Invoices_CorrectionOfId",
                table: "Invoices");

            migrationBuilder.DropIndex(
                name: "IX_BillingPayments_InvoiceId_Reference",
                table: "BillingPayments");

            migrationBuilder.DropColumn(
                name: "ApprovalEvidence",
                table: "BillableWorks");

            migrationBuilder.CreateIndex(
                name: "IX_BillingPayments_InvoiceId",
                table: "BillingPayments",
                column: "InvoiceId");
        }
    }
}
