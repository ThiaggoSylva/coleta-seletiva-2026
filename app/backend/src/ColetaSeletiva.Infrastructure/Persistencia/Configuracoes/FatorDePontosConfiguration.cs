using ColetaSeletiva.Domain.Entidades;
using ColetaSeletiva.Domain.Pontos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ColetaSeletiva.Infrastructure.Persistencia.Configuracoes;

internal sealed class FatorDePontosConfiguration : IEntityTypeConfiguration<FatorDePontos>
{
    public void Configure(EntityTypeBuilder<FatorDePontos> builder)
    {
        builder.ToTable("FatorPontos");
        builder.HasKey(fator => fator.Id);
        builder.Property(fator => fator.Id).ValueGeneratedNever();
        builder.Property(fator => fator.OrganizacaoId).IsRequired();
        builder.Property(fator => fator.TipoResiduoId).IsRequired();
        builder.Property(fator => fator.Fator).HasPrecision(12, 3).IsRequired();
        builder.Property(fator => fator.VigenteDe).HasColumnType("date").IsRequired();
        builder.Property(fator => fator.VigenteAte).HasColumnType("date");
        builder.Property(fator => fator.CriadoEmUtc).IsRequired();

        builder
            .HasIndex(fator => new
            {
                fator.OrganizacaoId,
                fator.TipoResiduoId,
                fator.VigenteDe,
            })
            .HasDatabaseName("IX_FatorPontos_Organizacao_Tipo_Vigencia");

        builder
            .HasOne<Organizacao>()
            .WithMany()
            .HasForeignKey(fator => fator.OrganizacaoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne<TipoResiduo>()
            .WithMany()
            .HasForeignKey(fator => fator.TipoResiduoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
