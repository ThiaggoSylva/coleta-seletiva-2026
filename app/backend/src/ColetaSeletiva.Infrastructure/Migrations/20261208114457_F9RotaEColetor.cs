using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ColetaSeletiva.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class F9RotaEColetor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Rota",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizacaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DataLocal = table.Column<DateOnly>(type: "date", nullable: false),
                    Periodo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ColetorUsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CriadoEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    AtualizadoEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    IniciadaEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ConcluidaEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CanceladaEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Versao = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Rota", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Rota_AspNetUsers_ColetorUsuarioId",
                        column: x => x.ColetorUsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Rota_Organizacao_OrganizacaoId",
                        column: x => x.OrganizacaoId,
                        principalTable: "Organizacao",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RotaItem",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RotaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitacaoDeRetiradaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Ordem = table.Column<int>(type: "int", nullable: false),
                    OrigemDaOrdem = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Ativa = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RotaItem", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RotaItem_Rota_RotaId",
                        column: x => x.RotaId,
                        principalTable: "Rota",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RotaItem_SolicitacaoRetirada_SolicitacaoDeRetiradaId",
                        column: x => x.SolicitacaoDeRetiradaId,
                        principalTable: "SolicitacaoRetirada",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Rota_Coletor_Estado",
                table: "Rota",
                columns: new[] { "ColetorUsuarioId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_Rota_Organizacao_Data_Periodo",
                table: "Rota",
                columns: new[] { "OrganizacaoId", "DataLocal", "Periodo" });

            migrationBuilder.CreateIndex(
                name: "UX_RotaItem_RotaId_Ordem",
                table: "RotaItem",
                columns: new[] { "RotaId", "Ordem" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_RotaItem_SolicitacaoDeRetiradaId",
                table: "RotaItem",
                column: "SolicitacaoDeRetiradaId",
                unique: true,
                filter: "[Ativa] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RotaItem");

            migrationBuilder.DropTable(
                name: "Rota");
        }
    }
}
