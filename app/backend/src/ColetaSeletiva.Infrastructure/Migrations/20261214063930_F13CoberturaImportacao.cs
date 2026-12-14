using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ColetaSeletiva.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class F13CoberturaImportacao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PontoImportado_OrganizacaoId_PontoDeColetaId",
                table: "PontoImportado");

            migrationBuilder.AddColumn<string>(
                name: "Atribuicao",
                table: "PontoImportado",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MunicipioId",
                table: "PontoImportado",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PontoImportado_OrganizacaoId_MunicipioId",
                table: "PontoImportado",
                columns: new[] { "OrganizacaoId", "MunicipioId" });

            migrationBuilder.CreateIndex(
                name: "UX_PontoImportado_OrganizacaoId_PontoDeColetaId",
                table: "PontoImportado",
                columns: new[] { "OrganizacaoId", "PontoDeColetaId" },
                unique: true,
                filter: "[PontoDeColetaId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PontoImportado_OrganizacaoId_MunicipioId",
                table: "PontoImportado");

            migrationBuilder.DropIndex(
                name: "UX_PontoImportado_OrganizacaoId_PontoDeColetaId",
                table: "PontoImportado");

            migrationBuilder.DropColumn(
                name: "Atribuicao",
                table: "PontoImportado");

            migrationBuilder.DropColumn(
                name: "MunicipioId",
                table: "PontoImportado");

            migrationBuilder.CreateIndex(
                name: "IX_PontoImportado_OrganizacaoId_PontoDeColetaId",
                table: "PontoImportado",
                columns: new[] { "OrganizacaoId", "PontoDeColetaId" });
        }
    }
}
