using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ColetaSeletiva.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class F13ImportacaoCuradoria : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "LoteImportacaoId",
                table: "PontoColeta",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OrigemTipo",
                table: "PontoColeta",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "LoteImportacao",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizacaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Fonte = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Nome = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    TamanhoBytes = table.Column<long>(type: "bigint", nullable: false),
                    Hash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    AtorUsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CriadoEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    TotalLinhas = table.Column<int>(type: "int", nullable: false),
                    CandidatosCriados = table.Column<int>(type: "int", nullable: false),
                    Duplicados = table.Column<int>(type: "int", nullable: false),
                    ComPendenciaDeTipo = table.Column<int>(type: "int", nullable: false),
                    Avisos = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoteImportacao", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LoteImportacao_AspNetUsers_AtorUsuarioId",
                        column: x => x.AtorUsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LoteImportacao_Organizacao_OrganizacaoId",
                        column: x => x.OrganizacaoId,
                        principalTable: "Organizacao",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PontoImportado",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizacaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LoteImportacaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Fonte = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IdentificadorNaFonte = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Nome = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    NomeNormalizado = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Endereco = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    EnderecoNormalizado = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Latitude = table.Column<double>(type: "float", nullable: false),
                    Longitude = table.Column<double>(type: "float", nullable: false),
                    TiposLidos = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    HorariosLidos = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Situacao = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PendenciaDeTipo = table.Column<bool>(type: "bit", nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PontoDeColetaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DuplicadoDeId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CriadoEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    AtualizadoEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PontoImportado", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PontoImportado_LoteImportacao_LoteImportacaoId",
                        column: x => x.LoteImportacaoId,
                        principalTable: "LoteImportacao",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PontoImportado_Organizacao_OrganizacaoId",
                        column: x => x.OrganizacaoId,
                        principalTable: "Organizacao",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PontoImportado_PontoColeta_OrganizacaoId_PontoDeColetaId",
                        columns: x => new { x.OrganizacaoId, x.PontoDeColetaId },
                        principalTable: "PontoColeta",
                        principalColumns: new[] { "OrganizacaoId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LoteImportacao_AtorUsuarioId",
                table: "LoteImportacao",
                column: "AtorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "UX_LoteImportacao_OrganizacaoId_Hash",
                table: "LoteImportacao",
                columns: new[] { "OrganizacaoId", "Hash" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PontoImportado_LoteImportacaoId",
                table: "PontoImportado",
                column: "LoteImportacaoId");

            migrationBuilder.CreateIndex(
                name: "IX_PontoImportado_OrganizacaoId_LoteImportacaoId",
                table: "PontoImportado",
                columns: new[] { "OrganizacaoId", "LoteImportacaoId" });

            migrationBuilder.CreateIndex(
                name: "IX_PontoImportado_OrganizacaoId_PontoDeColetaId",
                table: "PontoImportado",
                columns: new[] { "OrganizacaoId", "PontoDeColetaId" });

            migrationBuilder.CreateIndex(
                name: "UX_PontoImportado_Id",
                table: "PontoImportado",
                column: "Id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PontoImportado");

            migrationBuilder.DropTable(
                name: "LoteImportacao");

            migrationBuilder.DropColumn(
                name: "LoteImportacaoId",
                table: "PontoColeta");

            migrationBuilder.DropColumn(
                name: "OrigemTipo",
                table: "PontoColeta");
        }
    }
}
