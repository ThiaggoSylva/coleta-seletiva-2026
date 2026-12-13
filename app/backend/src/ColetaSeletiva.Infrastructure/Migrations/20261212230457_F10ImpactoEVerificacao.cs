using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ColetaSeletiva.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class F10ImpactoEVerificacao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ImpactoPublico",
                table: "Organizacao",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "FatorImpacto",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TipoResiduoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Valor = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Unidade = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Fonte = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Versao = table.Column<int>(type: "int", nullable: false),
                    VigenteDe = table.Column<DateOnly>(type: "date", nullable: false),
                    VigenteAte = table.Column<DateOnly>(type: "date", nullable: true),
                    CriadoEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FatorImpacto", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FatorImpacto_TipoResiduo_TipoResiduoId",
                        column: x => x.TipoResiduoId,
                        principalTable: "TipoResiduo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VerificacaoOrganizacao",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizacaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AtorUsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OcorridoEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VerificacaoOrganizacao", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VerificacaoOrganizacao_Organizacao_OrganizacaoId",
                        column: x => x.OrganizacaoId,
                        principalTable: "Organizacao",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FatorImpacto_Tipo_Vigencia",
                table: "FatorImpacto",
                columns: new[] { "TipoResiduoId", "VigenteDe" });

            migrationBuilder.CreateIndex(
                name: "UX_FatorImpacto_Tipo_Versao",
                table: "FatorImpacto",
                columns: new[] { "TipoResiduoId", "Versao" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VerificacaoOrganizacao_Organizacao_Data",
                table: "VerificacaoOrganizacao",
                columns: new[] { "OrganizacaoId", "OcorridoEmUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FatorImpacto");

            migrationBuilder.DropTable(
                name: "VerificacaoOrganizacao");

            migrationBuilder.DropColumn(
                name: "ImpactoPublico",
                table: "Organizacao");
        }
    }
}
