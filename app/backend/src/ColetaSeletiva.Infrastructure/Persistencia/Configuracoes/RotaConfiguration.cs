using ColetaSeletiva.Domain.Entidades;
using ColetaSeletiva.Domain.Retiradas;
using ColetaSeletiva.Infrastructure.Identidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ColetaSeletiva.Infrastructure.Persistencia.Configuracoes;

internal sealed class RotaConfiguration : IEntityTypeConfiguration<Rota>
{
    public void Configure(EntityTypeBuilder<Rota> builder)
    {
        builder.ToTable("Rota");
        builder.HasKey(rota => rota.Id);
        builder.Property(rota => rota.Id).ValueGeneratedNever();
        builder.Property(rota => rota.OrganizacaoId).IsRequired();
        builder.Property(rota => rota.DataLocal).HasColumnType("date").IsRequired();
        builder
            .Property(rota => rota.Periodo)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(rota => rota.ColetorUsuarioId);
        builder
            .Property(rota => rota.Estado)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(rota => rota.CriadoEmUtc).IsRequired();
        builder.Property(rota => rota.AtualizadoEmUtc).IsRequired();
        builder.Property(rota => rota.IniciadaEmUtc);
        builder.Property(rota => rota.ConcluidaEmUtc);
        builder.Property(rota => rota.CanceladaEmUtc);
        builder.Property(rota => rota.Versao).IsRowVersion();

        builder
            .HasIndex(rota => new { rota.OrganizacaoId, rota.DataLocal, rota.Periodo })
            .HasDatabaseName("IX_Rota_Organizacao_Data_Periodo");

        builder
            .HasIndex(rota => new { rota.ColetorUsuarioId, rota.Estado })
            .HasDatabaseName("IX_Rota_Coletor_Estado");

        builder
            .HasOne<Organizacao>()
            .WithMany()
            .HasForeignKey(rota => rota.OrganizacaoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(rota => rota.ColetorUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasMany(rota => rota.Itens)
            .WithOne()
            .HasForeignKey(item => item.RotaId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class RotaItemConfiguration : IEntityTypeConfiguration<RotaItem>
{
    public void Configure(EntityTypeBuilder<RotaItem> builder)
    {
        builder.ToTable("RotaItem");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.RotaId).IsRequired();
        builder.Property(item => item.SolicitacaoDeRetiradaId).IsRequired();
        builder.Property(item => item.Ordem).IsRequired();
        builder
            .Property(item => item.OrigemDaOrdem)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(item => item.Ativa).IsRequired();

        // Uma retirada pertence a no máximo uma rota ativa (RN-06; DT-28).
        builder
            .HasIndex(item => item.SolicitacaoDeRetiradaId)
            .HasDatabaseName("UX_RotaItem_SolicitacaoDeRetiradaId")
            .IsUnique()
            .HasFilter("[Ativa] = 1");

        builder
            .HasIndex(item => new { item.RotaId, item.Ordem })
            .HasDatabaseName("UX_RotaItem_RotaId_Ordem")
            .IsUnique();

        builder
            .HasOne<SolicitacaoDeRetirada>()
            .WithMany()
            .HasForeignKey(item => item.SolicitacaoDeRetiradaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
