using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace PerFi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class NormalizeExistingSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AccountBalances_AspNetUsers_UserId",
                table: "AccountBalances");

            migrationBuilder.DropForeignKey(
                name: "FK_Accounts_AspNetUsers_UserId",
                table: "Accounts");

            migrationBuilder.DropForeignKey(
                name: "FK_Contributions_AspNetUsers_UserId",
                table: "Contributions");

            migrationBuilder.DropForeignKey(
                name: "FK_TransactionCategories_AspNetUsers_UserId",
                table: "TransactionCategories");

            migrationBuilder.DropForeignKey(
                name: "FK_Transactions_Accounts_AccountEntityId",
                table: "Transactions");

            migrationBuilder.DropForeignKey(
                name: "FK_Transactions_AspNetUsers_UserId",
                table: "Transactions");

            migrationBuilder.DropIndex(
                name: "IX_Transactions_AccountEntityId",
                table: "Transactions");

            migrationBuilder.DropIndex(
                name: "IX_Transactions_UserId",
                table: "Transactions");

            migrationBuilder.DropIndex(
                name: "IX_TransactionCategories_UserId",
                table: "TransactionCategories");

            migrationBuilder.DropIndex(
                name: "IX_Contributions_UserId",
                table: "Contributions");

            migrationBuilder.DropIndex(
                name: "IX_Accounts_UserId",
                table: "Accounts");

            migrationBuilder.DropIndex(
                name: "IX_AccountBalances_FinanceSnapshotId",
                table: "AccountBalances");

            migrationBuilder.DropIndex(
                name: "IX_AccountBalances_UserId",
                table: "AccountBalances");

            migrationBuilder.DropColumn(
                name: "AccountEntityId",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "TransactionCategories");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "Contributions");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "AccountBalances");

            migrationBuilder.RenameColumn(
                name: "DisplayOrderInGroup",
                table: "Accounts",
                newName: "DisplayOrder");

            migrationBuilder.AlterColumn<string>(
                name: "CounterpartyName",
                table: "Transactions",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateTable(
                name: "ContributorTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContributorTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PayCycleTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayCycleTypes", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "ContributorTypes",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 0, "Self" },
                    { 1, "Employer" },
                    { 2, "Other" }
                });

            migrationBuilder.InsertData(
                table: "PayCycleTypes",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 0, "Weekly" },
                    { 1, "BiWeekly" },
                    { 2, "SemiMonthly" },
                    { 3, "Monthly" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserConfigurations_PayCycleType",
                table: "UserConfigurations",
                column: "PayCycleType");

            migrationBuilder.CreateIndex(
                name: "IX_Contributions_Contributor",
                table: "Contributions",
                column: "Contributor");

            migrationBuilder.CreateIndex(
                name: "IX_AccountContributionPlans_ContributorType",
                table: "AccountContributionPlans",
                column: "ContributorType");

            migrationBuilder.CreateIndex(
                name: "IX_AccountBalances_FinanceSnapshotId_AccountId",
                table: "AccountBalances",
                columns: new[] { "FinanceSnapshotId", "AccountId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ContributorTypes_Name",
                table: "ContributorTypes",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PayCycleTypes_Name",
                table: "PayCycleTypes",
                column: "Name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountContributionPlans_ContributorTypes_ContributorType",
                table: "AccountContributionPlans",
                column: "ContributorType",
                principalTable: "ContributorTypes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Contributions_ContributorTypes_Contributor",
                table: "Contributions",
                column: "Contributor",
                principalTable: "ContributorTypes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_UserConfigurations_PayCycleTypes_PayCycleType",
                table: "UserConfigurations",
                column: "PayCycleType",
                principalTable: "PayCycleTypes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AccountContributionPlans_ContributorTypes_ContributorType",
                table: "AccountContributionPlans");

            migrationBuilder.DropForeignKey(
                name: "FK_Contributions_ContributorTypes_Contributor",
                table: "Contributions");

            migrationBuilder.DropForeignKey(
                name: "FK_UserConfigurations_PayCycleTypes_PayCycleType",
                table: "UserConfigurations");

            migrationBuilder.DropTable(
                name: "ContributorTypes");

            migrationBuilder.DropTable(
                name: "PayCycleTypes");

            migrationBuilder.DropIndex(
                name: "IX_UserConfigurations_PayCycleType",
                table: "UserConfigurations");

            migrationBuilder.DropIndex(
                name: "IX_Contributions_Contributor",
                table: "Contributions");

            migrationBuilder.DropIndex(
                name: "IX_AccountContributionPlans_ContributorType",
                table: "AccountContributionPlans");

            migrationBuilder.DropIndex(
                name: "IX_AccountBalances_FinanceSnapshotId_AccountId",
                table: "AccountBalances");

            migrationBuilder.RenameColumn(
                name: "DisplayOrder",
                table: "Accounts",
                newName: "DisplayOrderInGroup");

            migrationBuilder.AlterColumn<string>(
                name: "CounterpartyName",
                table: "Transactions",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.AddColumn<int>(
                name: "AccountEntityId",
                table: "Transactions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UserId",
                table: "Transactions",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "UserId",
                table: "TransactionCategories",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "UserId",
                table: "Contributions",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "UserId",
                table: "Accounts",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "UserId",
                table: "AccountBalances",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_AccountEntityId",
                table: "Transactions",
                column: "AccountEntityId");

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_UserId",
                table: "Transactions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_TransactionCategories_UserId",
                table: "TransactionCategories",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Contributions_UserId",
                table: "Contributions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_UserId",
                table: "Accounts",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountBalances_FinanceSnapshotId",
                table: "AccountBalances",
                column: "FinanceSnapshotId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountBalances_UserId",
                table: "AccountBalances",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_AccountBalances_AspNetUsers_UserId",
                table: "AccountBalances",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Accounts_AspNetUsers_UserId",
                table: "Accounts",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Contributions_AspNetUsers_UserId",
                table: "Contributions",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TransactionCategories_AspNetUsers_UserId",
                table: "TransactionCategories",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Transactions_Accounts_AccountEntityId",
                table: "Transactions",
                column: "AccountEntityId",
                principalTable: "Accounts",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Transactions_AspNetUsers_UserId",
                table: "Transactions",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
