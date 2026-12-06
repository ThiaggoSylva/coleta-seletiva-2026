using ColetaSeletiva.Domain.Entidades;
using ColetaSeletiva.Infrastructure.Identidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ColetaSeletiva.Infrastructure.Persistencia.Configuracoes;

internal sealed class LoteImportacaoConfiguration : IEntityTypeConfiguration<LoteImportacao>
{
    public void Configure(EntityTypeBuilder<LoteImportacao> builder)
    {
        builder.ToTable("LoteImportacao");
        builder.HasKey(lote => lote.Id);
        builder.Property(lote => lote.Id).ValueGeneratedNever();
        builder.Property(lote => lote.OrganizacaoId).IsRequired();
        builder
            .Property(lote => lote.Fonte)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder
            .Property(lote => lote.Nome)
            .HasMaxLength(LoteImportacao.NomeMaxLength)
            .IsRequired();
        builder.Property(lote => lote.TamanhoBytes).IsRequired();
        builder
            .Property(lote => lote.Hash)
            .HasMaxLength(LoteImportacao.HashMaxLength)
            .IsRequired();
        builder.Property(lote => lote.AtorUsuarioId);
        builder.Property(lote => lote.CriadoEmUtc).IsRequired();
        builder.Property(lote => lote.TotalLinhas).IsRequired();
        builder.Property(lote => lote.CandidatosCriados).IsRequired();
        builder.Property(lote => lote.Duplicados).IsRequired();
        builder.Property(lote => lote.ComPendenciaDeTipo).IsRequired();
        builder
            .Property(lote => lote.Avisos)
            .HasMaxLength(LoteImportacao.AvisosMaxLength);
        builder.Property(lote => lote.RowVersion).IsRowVersion();

        builder
            .HasIndex(lote => new { lote.OrganizacaoId, lote.Hash })
            .IsUnique()
            .HasDatabaseName("UX_LoteImportacao_OrganizacaoId_Hash");

        builder
            .HasOne<Organizacao>()
            .WithMany()
            .HasForeignKey(lote => lote.OrganizacaoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(lote => lote.AtorUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}