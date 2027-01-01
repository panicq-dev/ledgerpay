using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LedgerPay.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTransferIdToLedgerEntry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TransferId",
                table: "LedgerEntries",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_LedgerEntries_TransferId",
                table: "LedgerEntries",
                column: "TransferId");

            migrationBuilder.AddForeignKey(
                name: "FK_LedgerEntries_Transfers_TransferId",
                table: "LedgerEntries",
                column: "TransferId",
                principalTable: "Transfers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LedgerEntries_Transfers_TransferId",
                table: "LedgerEntries");

            migrationBuilder.DropIndex(
                name: "IX_LedgerEntries_TransferId",
                table: "LedgerEntries");

            migrationBuilder.DropColumn(
                name: "TransferId",
                table: "LedgerEntries");
        }
    }
}
