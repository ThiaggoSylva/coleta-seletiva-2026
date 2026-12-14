using ColetaSeletiva.Domain.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ColetaSeletiva.Infrastructure.Persistencia.Configuracoes;

internal sealed class PontoImportadoConfiguration : IEntityTypeConfiguration<PontoImportado>
{
    public void Configure(EntityTypeBuilder<PontoImportado> builder)
    {
        builder.ToTable("PontoImportado");
        builder.HasKey(candidato => candidato.Id);
        builder.Property(candidato => candidato.Id).ValueGeneratedNever();
        builder.Property(candidato => candidato.OrganizacaoId).IsRequired();
        builder.Property(candidato => candidato.LoteImportacaoId).IsRequired();
        builder
            .Property(candidato => candidato.Fonte)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder
            .Property(candidato => candidato.IdentificadorNaFonte)
            .HasMaxLength(PontoImportado.IdentificadorNaFonteMaxLength);
        builder
            .Property(candidato => candidato.Nome)
            .HasMaxLength(PontoImportado.NomeMaxLength)
            .IsRequired();
        builder
            .Property(candidato => candidato.NomeNormalizado)
            .HasMaxLength(PontoImportado.NomeNormalizadoMaxLength)
            .IsRequired();
        builder
            .Property(candidato => candidato.Endereco)
            .HasMaxLength(PontoImportado.EnderecoMaxLength);
        builder
            .Property(candidato => candidato.EnderecoNormalizado)
            .HasMaxLength(PontoImportado.EnderecoNormalizadoMaxLength);
        builder.Property(candidato => candidato.Latitude).IsRequired();
        builder.Property(candidato => candidato.Longitude).IsRequired();
        builder
            .Property(candidato => candidato.TiposLidos)
            .HasMaxLength(PontoImportado.TiposLidosMaxLength);
        builder
            .Property(candidato => candidato.HorariosLidos)
            .HasMaxLength(PontoImportado.HorariosLidosMaxLength);
        builder.Property(candidato => candidato.MunicipioId);
        builder
            .Property(candidato => candidato.Atribuicao)
            .HasMaxLength(PontoImportado.AtribuicaoMaxLength);
        builder
            .Property(candidato => candidato.Situacao)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(candidato => candidato.PendenciaDeTipo).IsRequired();
        builder
            .Property(candidato => candidato.Motivo)
            .HasMaxLength(PontoImportado.MotivoMaxLength);
        builder.Property(candidato => candidato.PontoDeColetaId);
        builder.Property(candidato => candidato.DuplicadoDeId);
        builder.Property(candidato => candidato.CriadoEmUtc).IsRequired();
        builder.Property(candidato => candidato.AtualizadoEmUtc).IsRequired();
        builder.Property(candidato => candidato.RowVersion).IsRowVersion();

        builder
            .HasIndex(candidato => new { candidato.OrganizacaoId, candidato.LoteImportacaoId })
            .HasDatabaseName("IX_PontoImportado_OrganizacaoId_LoteImportacaoId");

        builder
            .HasIndex(candidato => new { candidato.OrganizacaoId, candidato.MunicipioId })
            .HasDatabaseName("IX_PontoImportado_OrganizacaoId_MunicipioId");

        // Um ponto aprovado pertence a um único candidato (RN-14; DT-43).
        builder
            .HasIndex(candidato => new { candidato.OrganizacaoId, candidato.PontoDeColetaId })
            .IsUnique()
            .HasFilter("[PontoDeColetaId] IS NOT NULL")
            .HasDatabaseName("UX_PontoImportado_OrganizacaoId_PontoDeColetaId");

        builder
            .HasIndex(candidato => candidato.Id)
            .IsUnique()
            .HasDatabaseName("UX_PontoImportado_Id");

        builder
            .HasOne<LoteImportacao>()
            .WithMany()
            .HasForeignKey(candidato => candidato.LoteImportacaoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne<PontoDeColeta>()
            .WithMany()
            .HasForeignKey(candidato => new { candidato.OrganizacaoId, candidato.PontoDeColetaId })
            .HasPrincipalKey(ponto => new { ponto.OrganizacaoId, ponto.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne<Organizacao>()
            .WithMany()
            .HasForeignKey(candidato => candidato.OrganizacaoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}