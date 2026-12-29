using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace GymManagement.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AdminRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AdminRoleId",
                table: "Users",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "MustChangePassword",
                table: "Users",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "AdminRoles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Name = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdminRoles", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "AdminRoleAccess",
                columns: table => new
                {
                    AdminRoleId = table.Column<int>(type: "int", nullable: false),
                    Area = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    Level = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdminRoleAccess", x => new { x.AdminRoleId, x.Area });
                    table.ForeignKey(
                        name: "FK_AdminRoleAccess_AdminRoles_AdminRoleId",
                        column: x => x.AdminRoleId,
                        principalTable: "AdminRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.InsertData(
                table: "AdminRoles",
                columns: new[] { "Id", "Description", "Name" },
                values: new object[] { 1, "Everything in the gym.", "Full Access" });

            migrationBuilder.InsertData(
                table: "AdminRoleAccess",
                columns: new[] { "AdminRoleId", "Area", "Level" },
                values: new object[,]
                {
                    { 1, "Attendance", "Manage" },
                    { 1, "Branches", "Manage" },
                    { 1, "Classes", "Manage" },
                    { 1, "Equipment", "Manage" },
                    { 1, "Expenses", "Manage" },
                    { 1, "Members", "Manage" },
                    { 1, "MembershipPlans", "Manage" },
                    { 1, "Payments", "Manage" },
                    { 1, "Reports", "Manage" },
                    { 1, "Trainers", "Manage" },
                    { 1, "Training", "Manage" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Users_AdminRoleId",
                table: "Users",
                column: "AdminRoleId");

            migrationBuilder.CreateIndex(
                name: "IX_AdminRoles_Name",
                table: "AdminRoles",
                column: "Name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Users_AdminRoles_AdminRoleId",
                table: "Users",
                column: "AdminRoleId",
                principalTable: "AdminRoles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Users_AdminRoles_AdminRoleId",
                table: "Users");

            migrationBuilder.DropTable(
                name: "AdminRoleAccess");

            migrationBuilder.DropTable(
                name: "AdminRoles");

            migrationBuilder.DropIndex(
                name: "IX_Users_AdminRoleId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "AdminRoleId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "MustChangePassword",
                table: "Users");
        }
    }
}
