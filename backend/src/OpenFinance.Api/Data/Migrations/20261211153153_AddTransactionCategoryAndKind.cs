using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OpenFinance.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTransactionCategoryAndKind : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AppCategory",
                table: "Transactions",
                type: "TEXT",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "BookingDate",
                table: "Transactions",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ExcludedFromTotals",
                table: "Transactions",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Kind",
                table: "Transactions",
                type: "TEXT",
                maxLength: 16,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_BookingDate",
                table: "Transactions",
                column: "BookingDate");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Transactions_BookingDate",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "AppCategory",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "BookingDate",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "ExcludedFromTotals",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "Kind",
                table: "Transactions");
        }
    }
}
