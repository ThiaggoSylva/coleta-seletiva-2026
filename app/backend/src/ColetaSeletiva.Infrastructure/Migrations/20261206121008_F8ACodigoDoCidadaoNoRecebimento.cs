using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ColetaSeletiva.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class F8ACodigoDoCidadaoNoRecebimento : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CidadaoId",
                table: "RegistroVolume",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_RegistroVolume_CidadaoId",
                table: "RegistroVolume",
                column: "CidadaoId");

            migrationBuilder.AddForeignKey(
                name: "FK_RegistroVolume_AspNetUsers_CidadaoId",
                table: "RegistroVolume",
                column: "CidadaoId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RegistroVolume_AspNetUsers_CidadaoId",
                table: "RegistroVolume");

            migrationBuilder.DropIndex(
                name: "IX_RegistroVolume_CidadaoId",
                table: "RegistroVolume");

            migrationBuilder.DropColumn(
                name: "CidadaoId",
                table: "RegistroVolume");
        }
    }
}
