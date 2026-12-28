using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace PerFi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTaxTreatment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TaxTreatmentId",
                table: "Accounts",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "TaxTreatments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaxTreatments", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "TaxTreatments",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "PreTax" },
                    { 2, "Roth" },
                    { 3, "HSA" },
                    { 4, "Taxable" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_TaxTreatmentId",
                table: "Accounts",
                column: "TaxTreatmentId");

            migrationBuilder.CreateIndex(
                name: "IX_TaxTreatments_Name",
                table: "TaxTreatments",
                column: "Name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Accounts_TaxTreatments_TaxTreatmentId",
                table: "Accounts",
                column: "TaxTreatmentId",
                principalTable: "TaxTreatments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Accounts_TaxTreatments_TaxTreatmentId",
                table: "Accounts");

            migrationBuilder.DropTable(
                name: "TaxTreatments");

            migrationBuilder.DropIndex(
                name: "IX_Accounts_TaxTreatmentId",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "TaxTreatmentId",
                table: "Accounts");
        }
    }
}
