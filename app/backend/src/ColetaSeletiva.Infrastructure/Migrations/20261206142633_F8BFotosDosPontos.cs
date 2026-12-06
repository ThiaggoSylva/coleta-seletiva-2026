using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ColetaSeletiva.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class F8BFotosDosPontos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FotoPonto",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizacaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PontoColetaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NomeDoArquivo = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    TipoConteudo = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    TamanhoBytes = table.Column<long>(type: "bigint", nullable: false),
                    Largura = table.Column<int>(type: "int", nullable: false),
                    Altura = table.Column<int>(type: "int", nullable: false),
                    Hash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AutorUsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CriadoEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    DecididoEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DecididoPorUsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FotoPonto", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FotoPonto_AspNetUsers_AutorUsuarioId",
                        column: x => x.AutorUsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FotoPonto_AspNetUsers_DecididoPorUsuarioId",
                        column: x => x.DecididoPorUsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FotoPonto_Organizacao_OrganizacaoId",
                        column: x => x.OrganizacaoId,
                        principalTable: "Organizacao",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FotoPonto_PontoColeta_PontoColetaId",
                        column: x => x.PontoColetaId,
                        principalTable: "PontoColeta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FotoPonto_AutorUsuarioId",
                table: "FotoPonto",
                column: "AutorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_FotoPonto_DecididoPorUsuarioId",
                table: "FotoPonto",
                column: "DecididoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_FotoPonto_Organizacao_Ponto_Criado",
                table: "FotoPonto",
                columns: new[] { "OrganizacaoId", "PontoColetaId", "CriadoEmUtc" });

            migrationBuilder.CreateIndex(
                name: "UX_FotoPonto_Ponto_Hash",
                table: "FotoPonto",
                columns: new[] { "PontoColetaId", "Hash" },
                unique: true,
                filter: "[Estado] <> 'Removida'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FotoPonto");
        }
    }
}
