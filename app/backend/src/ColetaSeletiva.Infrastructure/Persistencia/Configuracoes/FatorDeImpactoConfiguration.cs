using ColetaSeletiva.Domain.Entidades;
using ColetaSeletiva.Domain.Impacto;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ColetaSeletiva.Infrastructure.Persistencia.Configuracoes;

internal sealed class FatorDeImpactoConfiguration : IEntityTypeConfiguration<FatorDeImpacto>
{
    public void Configure(EntityTypeBuilder<FatorDeImpacto> builder)
    {
        builder.ToTable("FatorImpacto");
        builder.HasKey(fator => fator.Id);
        builder.Property(fator => fator.Id).ValueGeneratedNever();
        builder.Property(fator => fator.TipoResiduoId).IsRequired();
        builder.Property(fator => fator.Valor).HasPrecision(18, 6).IsRequired();
        builder
            .Property(fator => fator.Unidade)
            .HasMaxLength(FatorDeImpacto.UnidadeMaxLength)
            .IsRequired();
        builder
            .Property(fator => fator.Fonte)
            .HasMaxLength(FatorDeImpacto.FonteMaxLength)
            .IsRequired();
        builder.Property(fator => fator.Versao).IsRequired();
        builder.Property(fator => fator.VigenteDe).HasColumnType("date").IsRequired();
        builder.Property(fator => fator.VigenteAte).HasColumnType("date");
        builder.Property(fator => fator.CriadoEmUtc).IsRequired();

        builder
            .HasIndex(fator => new { fator.TipoResiduoId, fator.Versao })
            .IsUnique()
            .HasDatabaseName("UX_FatorImpacto_Tipo_Versao");

        builder
            .HasIndex(fator => new { fator.TipoResiduoId, fator.VigenteDe })
            .HasDatabaseName("IX_FatorImpacto_Tipo_Vigencia");

        builder
            .HasOne<TipoResiduo>()
            .WithMany()
            .HasForeignKey(fator => fator.TipoResiduoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
