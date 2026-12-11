using ColetaSeletiva.Domain.Entidades;
using ColetaSeletiva.Domain.Retiradas;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ColetaSeletiva.Infrastructure.Persistencia.Configuracoes;

internal sealed class ChaveDeSincronizacaoConfiguration
    : IEntityTypeConfiguration<ChaveDeSincronizacao>
{
    public void Configure(EntityTypeBuilder<ChaveDeSincronizacao> builder)
    {
        builder.ToTable("ChaveDeSincronizacao");
        builder.HasKey(chave => chave.Id);
        builder.Property(chave => chave.Id).ValueGeneratedNever();
        builder.Property(chave => chave.OrganizacaoId).IsRequired();
        builder.Property(chave => chave.Chave).IsRequired();
        builder.Property(chave => chave.SolicitacaoDeRetiradaId).IsRequired();
        builder.Property(chave => chave.RotaId).IsRequired();
        builder.Property(chave => chave.ColetorUsuarioId).IsRequired();
        builder.Property(chave => chave.AplicadaEmUtc).IsRequired();

        // A mesma chave nunca é aplicada duas vezes na organização (RN-07; DT-29).
        builder
            .HasIndex(chave => new { chave.OrganizacaoId, chave.Chave })
            .HasDatabaseName("UX_ChaveDeSincronizacao_Organizacao_Chave")
            .IsUnique();

        builder
            .HasOne<SolicitacaoDeRetirada>()
            .WithMany()
            .HasForeignKey(chave => chave.SolicitacaoDeRetiradaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne<Rota>()
            .WithMany()
            .HasForeignKey(chave => chave.RotaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
