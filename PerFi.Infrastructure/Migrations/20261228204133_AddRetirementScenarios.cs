using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PerFi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRetirementScenarios : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RetirementScenarios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    RetireAge = table.Column<int>(type: "int", nullable: true),
                    StopAge = table.Column<int>(type: "int", nullable: true),
                    MonthlyAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Spending = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    StockReturnPercentage = table.Column<decimal>(type: "decimal(18,4)", nullable: true),
                    BondReturnPercentage = table.Column<decimal>(type: "decimal(18,4)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RetirementScenarios", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RetirementScenarios_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RetirementScenarios_UserId_Name",
                table: "RetirementScenarios",
                columns: new[] { "UserId", "Name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RetirementScenarios");
        }
    }
}
