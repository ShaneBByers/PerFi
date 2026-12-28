using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PerFi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRetirementAssumptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AllocationSteps",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Age = table.Column<int>(type: "int", nullable: false),
                    StockPercentage = table.Column<decimal>(type: "decimal(18,4)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AllocationSteps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AllocationSteps_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RetirementAssumptions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    SocialSecurityAnnualAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    SocialSecurityStartAge = table.Column<int>(type: "int", nullable: false),
                    PlanToAge = table.Column<int>(type: "int", nullable: false),
                    WithdrawalRatePercentage = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    StockReturnPercentage = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    BondReturnPercentage = table.Column<decimal>(type: "decimal(18,4)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RetirementAssumptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RetirementAssumptions_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AllocationSteps_UserId_Age",
                table: "AllocationSteps",
                columns: new[] { "UserId", "Age" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RetirementAssumptions_UserId",
                table: "RetirementAssumptions",
                column: "UserId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AllocationSteps");

            migrationBuilder.DropTable(
                name: "RetirementAssumptions");
        }
    }
}
