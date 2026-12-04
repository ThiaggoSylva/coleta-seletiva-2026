using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ColetaSeletiva.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class F7EmailConfirmacao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "EmailConfirmado",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "ConfirmacaoDeEmail",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ExpiraEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ConfirmadaEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    InvalidadaEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CriadaEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfirmacaoDeEmail", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ConfirmacaoDeEmail_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MensagemEmail",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Destinatario = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ReferenciaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChaveDeIdempotencia = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Assunto = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CorpoTexto = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: false),
                    CorpoHtml = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Tentativas = table.Column<int>(type: "int", nullable: false),
                    ProximaTentativaEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EnviadaEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UltimoErro = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CriadaEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MensagemEmail", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MensagemEmail_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PreferenciaDeEmail",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    AtualizadaEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PreferenciaDeEmail", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PreferenciaDeEmail_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConfirmacaoDeEmail_TokenHash",
                table: "ConfirmacaoDeEmail",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ConfirmacaoDeEmail_UsuarioId_ConfirmadaEmUtc",
                table: "ConfirmacaoDeEmail",
                columns: new[] { "UsuarioId", "ConfirmadaEmUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_MensagemEmail_ChaveDeIdempotencia",
                table: "MensagemEmail",
                column: "ChaveDeIdempotencia",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MensagemEmail_Estado_ProximaTentativaEmUtc",
                table: "MensagemEmail",
                columns: new[] { "Estado", "ProximaTentativaEmUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_MensagemEmail_UsuarioId",
                table: "MensagemEmail",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_PreferenciaDeEmail_UsuarioId_Tipo",
                table: "PreferenciaDeEmail",
                columns: new[] { "UsuarioId", "Tipo" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConfirmacaoDeEmail");

            migrationBuilder.DropTable(
                name: "MensagemEmail");

            migrationBuilder.DropTable(
                name: "PreferenciaDeEmail");

            migrationBuilder.DropColumn(
                name: "EmailConfirmado",
                table: "AspNetUsers");
        }
    }
}
