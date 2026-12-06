using ColetaSeletiva.Domain.Pontos;
using ColetaSeletiva.Infrastructure.Identidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ColetaSeletiva.Infrastructure.Persistencia.Configuracoes;

internal sealed class CodigoDoCidadaoConfiguration : IEntityTypeConfiguration<CodigoDoCidadao>
{
    public void Configure(EntityTypeBuilder<CodigoDoCidadao> builder)
    {
        builder.ToTable("CodigoCidadao");
        builder.HasKey(codigo => codigo.Id);
        builder.Property(codigo => codigo.Id).ValueGeneratedNever();
        builder.Property(codigo => codigo.CidadaoId).IsRequired();
        builder
            .Property(codigo => codigo.Codigo)
            .HasMaxLength(CodigoDoCidadao.CodigoMaxLength)
            .IsRequired();
        builder.Property(codigo => codigo.Ativo).IsRequired();
        builder.Property(codigo => codigo.GeradoEmUtc).IsRequired();

        builder
            .HasIndex(codigo => codigo.Codigo)
            .HasDatabaseName("IX_CodigoCidadao_Codigo")
            .IsUnique();

        builder
            .HasIndex(codigo => codigo.CidadaoId)
            .HasDatabaseName("IX_CodigoCidadao_Cidadao_Ativo")
            .IsUnique()
            .HasFilter("[Ativo] = 1");

        builder
            .HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(codigo => codigo.CidadaoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
