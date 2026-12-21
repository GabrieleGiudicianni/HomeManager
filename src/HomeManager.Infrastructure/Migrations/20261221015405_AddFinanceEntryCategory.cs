using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HomeManager.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddFinanceEntryCategory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "FinanceEntries",
                type: "TEXT",
                maxLength: 50,
                nullable: false,
                defaultValue: "other");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Category",
                table: "FinanceEntries");
        }
    }
}
