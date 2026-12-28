using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace PerFi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRetirementTaxSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "AssumedBasisPercentage",
                table: "RetirementAssumptions",
                type: "decimal(18,4)",
                nullable: false,
                defaultValue: 60m);

            migrationBuilder.AddColumn<decimal>(
                name: "BondVolatilityPercentage",
                table: "RetirementAssumptions",
                type: "decimal(18,4)",
                nullable: false,
                defaultValue: 6m);

            migrationBuilder.AddColumn<decimal>(
                name: "BracketToFillPercentage",
                table: "RetirementAssumptions",
                type: "decimal(18,4)",
                nullable: false,
                defaultValue: 12m);

            migrationBuilder.AddColumn<int>(
                name: "FilingStatusId",
                table: "RetirementAssumptions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "FullMatchPercentage",
                table: "RetirementAssumptions",
                type: "decimal(18,4)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "RothConversionAmount",
                table: "RetirementAssumptions",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RothConversionModeId",
                table: "RetirementAssumptions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "StateTaxPercentage",
                table: "RetirementAssumptions",
                type: "decimal(18,4)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "StockVolatilityPercentage",
                table: "RetirementAssumptions",
                type: "decimal(18,4)",
                nullable: false,
                defaultValue: 17m);

            migrationBuilder.AddColumn<int>(
                name: "WithdrawalOrderId",
                table: "RetirementAssumptions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "YearlyMedicalAmount",
                table: "RetirementAssumptions",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "FilingStatuses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FilingStatuses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RothConversionModes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RothConversionModes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WithdrawalOrders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WithdrawalOrders", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "FilingStatuses",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 0, "Single" },
                    { 1, "MarriedFilingJointly" }
                });

            migrationBuilder.InsertData(
                table: "RothConversionModes",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 0, "None" },
                    { 1, "FillBracket" },
                    { 2, "FixedAmount" }
                });

            migrationBuilder.InsertData(
                table: "WithdrawalOrders",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 0, "FillBracket" },
                    { 1, "PreTaxFirst" },
                    { 2, "TaxableFirst" },
                    { 3, "Proportional" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_RetirementAssumptions_FilingStatusId",
                table: "RetirementAssumptions",
                column: "FilingStatusId");

            migrationBuilder.CreateIndex(
                name: "IX_RetirementAssumptions_RothConversionModeId",
                table: "RetirementAssumptions",
                column: "RothConversionModeId");

            migrationBuilder.CreateIndex(
                name: "IX_RetirementAssumptions_WithdrawalOrderId",
                table: "RetirementAssumptions",
                column: "WithdrawalOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_FilingStatuses_Name",
                table: "FilingStatuses",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RothConversionModes_Name",
                table: "RothConversionModes",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WithdrawalOrders_Name",
                table: "WithdrawalOrders",
                column: "Name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_RetirementAssumptions_FilingStatuses_FilingStatusId",
                table: "RetirementAssumptions",
                column: "FilingStatusId",
                principalTable: "FilingStatuses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RetirementAssumptions_RothConversionModes_RothConversionModeId",
                table: "RetirementAssumptions",
                column: "RothConversionModeId",
                principalTable: "RothConversionModes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RetirementAssumptions_WithdrawalOrders_WithdrawalOrderId",
                table: "RetirementAssumptions",
                column: "WithdrawalOrderId",
                principalTable: "WithdrawalOrders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RetirementAssumptions_FilingStatuses_FilingStatusId",
                table: "RetirementAssumptions");

            migrationBuilder.DropForeignKey(
                name: "FK_RetirementAssumptions_RothConversionModes_RothConversionModeId",
                table: "RetirementAssumptions");

            migrationBuilder.DropForeignKey(
                name: "FK_RetirementAssumptions_WithdrawalOrders_WithdrawalOrderId",
                table: "RetirementAssumptions");

            migrationBuilder.DropTable(
                name: "FilingStatuses");

            migrationBuilder.DropTable(
                name: "RothConversionModes");

            migrationBuilder.DropTable(
                name: "WithdrawalOrders");

            migrationBuilder.DropIndex(
                name: "IX_RetirementAssumptions_FilingStatusId",
                table: "RetirementAssumptions");

            migrationBuilder.DropIndex(
                name: "IX_RetirementAssumptions_RothConversionModeId",
                table: "RetirementAssumptions");

            migrationBuilder.DropIndex(
                name: "IX_RetirementAssumptions_WithdrawalOrderId",
                table: "RetirementAssumptions");

            migrationBuilder.DropColumn(
                name: "AssumedBasisPercentage",
                table: "RetirementAssumptions");

            migrationBuilder.DropColumn(
                name: "BondVolatilityPercentage",
                table: "RetirementAssumptions");

            migrationBuilder.DropColumn(
                name: "BracketToFillPercentage",
                table: "RetirementAssumptions");

            migrationBuilder.DropColumn(
                name: "FilingStatusId",
                table: "RetirementAssumptions");

            migrationBuilder.DropColumn(
                name: "FullMatchPercentage",
                table: "RetirementAssumptions");

            migrationBuilder.DropColumn(
                name: "RothConversionAmount",
                table: "RetirementAssumptions");

            migrationBuilder.DropColumn(
                name: "RothConversionModeId",
                table: "RetirementAssumptions");

            migrationBuilder.DropColumn(
                name: "StateTaxPercentage",
                table: "RetirementAssumptions");

            migrationBuilder.DropColumn(
                name: "StockVolatilityPercentage",
                table: "RetirementAssumptions");

            migrationBuilder.DropColumn(
                name: "WithdrawalOrderId",
                table: "RetirementAssumptions");

            migrationBuilder.DropColumn(
                name: "YearlyMedicalAmount",
                table: "RetirementAssumptions");
        }
    }
}
