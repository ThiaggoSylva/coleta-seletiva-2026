using ColetaSeletiva.Domain.Pontos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ColetaSeletiva.Infrastructure.Persistencia.Configuracoes;

internal sealed class FaixaDeNivelConfiguration : IEntityTypeConfiguration<FaixaDeNivel>
{
    public void Configure(EntityTypeBuilder<FaixaDeNivel> builder)
    {
        builder.ToTable("FaixaNivel");
        builder.HasKey(faixa => faixa.Id);
        builder.Property(faixa => faixa.Id).ValueGeneratedNever();
        builder
            .Property(faixa => faixa.Nome)
            .HasMaxLength(FaixaDeNivel.NomeMaxLength)
            .IsRequired();
        builder.Property(faixa => faixa.PontosMinimos).IsRequired();
        builder.Property(faixa => faixa.Ordem).IsRequired();

        builder
            .HasIndex(faixa => faixa.PontosMinimos)
            .HasDatabaseName("IX_FaixaNivel_PontosMinimos")
            .IsUnique();

        builder
            .HasIndex(faixa => faixa.Ordem)
            .HasDatabaseName("IX_FaixaNivel_Ordem")
            .IsUnique();
    }
}
