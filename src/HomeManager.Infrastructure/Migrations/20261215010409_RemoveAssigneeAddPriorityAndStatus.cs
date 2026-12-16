using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HomeManager.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RemoveAssigneeAddPriorityAndStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Chores_AspNetUsers_AssignedToUserId",
                table: "Chores");

            migrationBuilder.DropIndex(
                name: "IX_Chores_AssignedToUserId",
                table: "Chores");

            migrationBuilder.DropColumn(
                name: "AssignedToUserId",
                table: "Chores");

            migrationBuilder.AddColumn<string>(
                name: "Priority",
                table: "Chores",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Normal");

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "Chores",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Todo");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Priority",
                table: "Chores");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Chores");

            migrationBuilder.AddColumn<Guid>(
                name: "AssignedToUserId",
                table: "Chores",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Chores_AssignedToUserId",
                table: "Chores",
                column: "AssignedToUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Chores_AspNetUsers_AssignedToUserId",
                table: "Chores",
                column: "AssignedToUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
