using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PerFi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRetirementBudget : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RetirementCategoryBudgets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TransactionCategoryId = table.Column<int>(type: "int", nullable: false),
                    YearlyAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    StartAge = table.Column<int>(type: "int", nullable: true),
                    EndAge = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RetirementCategoryBudgets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RetirementCategoryBudgets_TransactionCategories_TransactionCategoryId",
                        column: x => x.TransactionCategoryId,
                        principalTable: "TransactionCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RetirementExtraExpenses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    YearlyAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    StartAge = table.Column<int>(type: "int", nullable: true),
                    EndAge = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RetirementExtraExpenses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RetirementExtraExpenses_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RetirementCategoryBudgets_TransactionCategoryId",
                table: "RetirementCategoryBudgets",
                column: "TransactionCategoryId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RetirementExtraExpenses_UserId",
                table: "RetirementExtraExpenses",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RetirementCategoryBudgets");

            migrationBuilder.DropTable(
                name: "RetirementExtraExpenses");
        }
    }
}
