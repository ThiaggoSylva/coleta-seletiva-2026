using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ColetaSeletiva.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class F9ChaveDeSincronizacao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ChaveDeSincronizacao",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizacaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Chave = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitacaoDeRetiradaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RotaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ColetorUsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AplicadaEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChaveDeSincronizacao", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChaveDeSincronizacao_Rota_RotaId",
                        column: x => x.RotaId,
                        principalTable: "Rota",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ChaveDeSincronizacao_SolicitacaoRetirada_SolicitacaoDeRetiradaId",
                        column: x => x.SolicitacaoDeRetiradaId,
                        principalTable: "SolicitacaoRetirada",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChaveDeSincronizacao_RotaId",
                table: "ChaveDeSincronizacao",
                column: "RotaId");

            migrationBuilder.CreateIndex(
                name: "IX_ChaveDeSincronizacao_SolicitacaoDeRetiradaId",
                table: "ChaveDeSincronizacao",
                column: "SolicitacaoDeRetiradaId");

            migrationBuilder.CreateIndex(
                name: "UX_ChaveDeSincronizacao_Organizacao_Chave",
                table: "ChaveDeSincronizacao",
                columns: new[] { "OrganizacaoId", "Chave" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ChaveDeSincronizacao");
        }
    }
}
