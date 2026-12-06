using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ColetaSeletiva.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class F8APontosECodigo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CodigoCidadao",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CidadaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    GeradoEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CodigoCidadao", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CodigoCidadao_AspNetUsers_CidadaoId",
                        column: x => x.CidadaoId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FaixaNivel",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nome = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    PontosMinimos = table.Column<int>(type: "int", nullable: false),
                    Ordem = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FaixaNivel", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FatorPontos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizacaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TipoResiduoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Fator = table.Column<decimal>(type: "decimal(12,3)", precision: 12, scale: 3, nullable: false),
                    VigenteDe = table.Column<DateOnly>(type: "date", nullable: false),
                    VigenteAte = table.Column<DateOnly>(type: "date", nullable: true),
                    CriadoEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FatorPontos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FatorPontos_Organizacao_OrganizacaoId",
                        column: x => x.OrganizacaoId,
                        principalTable: "Organizacao",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FatorPontos_TipoResiduo_TipoResiduoId",
                        column: x => x.TipoResiduoId,
                        principalTable: "TipoResiduo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LancamentoPontos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CidadaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizacaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RegistroVolumeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Fator = table.Column<decimal>(type: "decimal(12,3)", precision: 12, scale: 3, nullable: false),
                    Pontos = table.Column<int>(type: "int", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    OcorridoEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LancamentoPontos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LancamentoPontos_AspNetUsers_CidadaoId",
                        column: x => x.CidadaoId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LancamentoPontos_Organizacao_OrganizacaoId",
                        column: x => x.OrganizacaoId,
                        principalTable: "Organizacao",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LancamentoPontos_RegistroVolume_RegistroVolumeId",
                        column: x => x.RegistroVolumeId,
                        principalTable: "RegistroVolume",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CodigoCidadao_Cidadao_Ativo",
                table: "CodigoCidadao",
                column: "CidadaoId",
                unique: true,
                filter: "[Ativo] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_CodigoCidadao_Codigo",
                table: "CodigoCidadao",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FaixaNivel_Ordem",
                table: "FaixaNivel",
                column: "Ordem",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FaixaNivel_PontosMinimos",
                table: "FaixaNivel",
                column: "PontosMinimos",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FatorPontos_Organizacao_Tipo_Vigencia",
                table: "FatorPontos",
                columns: new[] { "OrganizacaoId", "TipoResiduoId", "VigenteDe" });

            migrationBuilder.CreateIndex(
                name: "IX_FatorPontos_TipoResiduoId",
                table: "FatorPontos",
                column: "TipoResiduoId");

            migrationBuilder.CreateIndex(
                name: "IX_LancamentoPontos_Cidadao_Ocorrido",
                table: "LancamentoPontos",
                columns: new[] { "CidadaoId", "OcorridoEmUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_LancamentoPontos_OrganizacaoId",
                table: "LancamentoPontos",
                column: "OrganizacaoId");

            migrationBuilder.CreateIndex(
                name: "IX_LancamentoPontos_RegistroVolume",
                table: "LancamentoPontos",
                column: "RegistroVolumeId",
                unique: true,
                filter: "[Tipo] = 'Credito'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CodigoCidadao");

            migrationBuilder.DropTable(
                name: "FaixaNivel");

            migrationBuilder.DropTable(
                name: "FatorPontos");

            migrationBuilder.DropTable(
                name: "LancamentoPontos");
        }
    }
}
