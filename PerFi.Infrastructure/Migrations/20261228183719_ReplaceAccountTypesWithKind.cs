using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace PerFi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceAccountTypesWithKind : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Accounts_AccountTypes_AccountTypeId",
                table: "Accounts");

            migrationBuilder.DropIndex(
                name: "IX_Accounts_AccountTypeId",
                table: "Accounts");

            // Dropped, not renamed: old type ids mean nothing as kinds. Accounts start as Other (0).
            migrationBuilder.DropColumn(
                name: "AccountTypeId",
                table: "Accounts");

            migrationBuilder.DropTable(
                name: "AccountTypes");

            migrationBuilder.DropTable(
                name: "AccountTypeGroups");

            migrationBuilder.CreateTable(
                name: "AccountKinds",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountKinds", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "AccountKinds",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 0, "Other" },
                    { 1, "401k" },
                    { 2, "IRA" },
                    { 3, "HSA" },
                    { 4, "Brokerage" },
                    { 5, "Savings" },
                    { 6, "Checking" },
                    { 7, "Asset" },
                    { 8, "Mortgage" },
                    { 9, "Loan" },
                    { 10, "CreditCard" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccountKinds_Name",
                table: "AccountKinds",
                column: "Name",
                unique: true);

            migrationBuilder.AddColumn<int>(
                name: "AccountKindId",
                table: "Accounts",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_AccountKindId",
                table: "Accounts",
                column: "AccountKindId");

            migrationBuilder.AddForeignKey(
                name: "FK_Accounts_AccountKinds_AccountKindId",
                table: "Accounts",
                column: "AccountKindId",
                principalTable: "AccountKinds",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Accounts_AccountKinds_AccountKindId",
                table: "Accounts");

            migrationBuilder.DropTable(
                name: "AccountKinds");

            migrationBuilder.DropIndex(
                name: "IX_Accounts_AccountKindId",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "AccountKindId",
                table: "Accounts");

            // Account types cannot be restored, so this only succeeds on a database without accounts.
            migrationBuilder.AddColumn<int>(
                name: "AccountTypeId",
                table: "Accounts",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_AccountTypeId",
                table: "Accounts",
                column: "AccountTypeId");

            migrationBuilder.CreateTable(
                name: "AccountTypeGroups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountTypeGroups", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AccountTypeGroups_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AccountTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccountTypeGroupId = table.Column<int>(type: "int", nullable: false),
                    DisplayOrderInGroup = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountTypes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AccountTypes_AccountTypeGroups_AccountTypeGroupId",
                        column: x => x.AccountTypeGroupId,
                        principalTable: "AccountTypeGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AccountTypes_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccountTypeGroups_UserId",
                table: "AccountTypeGroups",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountTypes_AccountTypeGroupId",
                table: "AccountTypes",
                column: "AccountTypeGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountTypes_UserId",
                table: "AccountTypes",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Accounts_AccountTypes_AccountTypeId",
                table: "Accounts",
                column: "AccountTypeId",
                principalTable: "AccountTypes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
