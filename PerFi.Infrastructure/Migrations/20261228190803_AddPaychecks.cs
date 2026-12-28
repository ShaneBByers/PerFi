using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace PerFi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPaychecks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "TotalSavingsRateGoalPercentage",
                table: "UserConfigurations",
                type: "decimal(18,4)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "YourSavingsRateGoalPercentage",
                table: "UserConfigurations",
                type: "decimal(18,4)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PaycheckId",
                table: "Contributions",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "DeductionTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeductionTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PaycheckTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaycheckTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Paychecks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    PayDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PaycheckTypeId = table.Column<int>(type: "int", nullable: false),
                    GrossAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Paychecks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Paychecks_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Paychecks_PaycheckTypes_PaycheckTypeId",
                        column: x => x.PaycheckTypeId,
                        principalTable: "PaycheckTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PaycheckDeductions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PaycheckId = table.Column<int>(type: "int", nullable: false),
                    DeductionTypeId = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaycheckDeductions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PaycheckDeductions_DeductionTypes_DeductionTypeId",
                        column: x => x.DeductionTypeId,
                        principalTable: "DeductionTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaycheckDeductions_Paychecks_PaycheckId",
                        column: x => x.PaycheckId,
                        principalTable: "Paychecks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "DeductionTypes",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 0, "FederalTax" },
                    { 1, "StateTax" },
                    { 2, "SocialSecurity" },
                    { 3, "Medicare" },
                    { 4, "Other" }
                });

            migrationBuilder.InsertData(
                table: "PaycheckTypes",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 0, "Regular" },
                    { 1, "Bonus" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Contributions_PaycheckId",
                table: "Contributions",
                column: "PaycheckId");

            migrationBuilder.CreateIndex(
                name: "IX_DeductionTypes_Name",
                table: "DeductionTypes",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaycheckDeductions_DeductionTypeId",
                table: "PaycheckDeductions",
                column: "DeductionTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_PaycheckDeductions_PaycheckId_DeductionTypeId",
                table: "PaycheckDeductions",
                columns: new[] { "PaycheckId", "DeductionTypeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Paychecks_PaycheckTypeId",
                table: "Paychecks",
                column: "PaycheckTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Paychecks_UserId_PayDate_PaycheckTypeId",
                table: "Paychecks",
                columns: new[] { "UserId", "PayDate", "PaycheckTypeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaycheckTypes_Name",
                table: "PaycheckTypes",
                column: "Name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Contributions_Paychecks_PaycheckId",
                table: "Contributions",
                column: "PaycheckId",
                principalTable: "Paychecks",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Contributions_Paychecks_PaycheckId",
                table: "Contributions");

            migrationBuilder.DropTable(
                name: "PaycheckDeductions");

            migrationBuilder.DropTable(
                name: "DeductionTypes");

            migrationBuilder.DropTable(
                name: "Paychecks");

            migrationBuilder.DropTable(
                name: "PaycheckTypes");

            migrationBuilder.DropIndex(
                name: "IX_Contributions_PaycheckId",
                table: "Contributions");

            migrationBuilder.DropColumn(
                name: "TotalSavingsRateGoalPercentage",
                table: "UserConfigurations");

            migrationBuilder.DropColumn(
                name: "YourSavingsRateGoalPercentage",
                table: "UserConfigurations");

            migrationBuilder.DropColumn(
                name: "PaycheckId",
                table: "Contributions");
        }
    }
}
