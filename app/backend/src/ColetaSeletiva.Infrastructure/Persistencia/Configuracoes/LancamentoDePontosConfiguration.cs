using ColetaSeletiva.Domain.Entidades;
using ColetaSeletiva.Domain.Pontos;
using ColetaSeletiva.Domain.Retiradas;
using ColetaSeletiva.Infrastructure.Identidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ColetaSeletiva.Infrastructure.Persistencia.Configuracoes;

internal sealed class LancamentoDePontosConfiguration : IEntityTypeConfiguration<LancamentoDePontos>
{
    public void Configure(EntityTypeBuilder<LancamentoDePontos> builder)
    {
        builder.ToTable("LancamentoPontos");
        builder.HasKey(lancamento => lancamento.Id);
        builder.Property(lancamento => lancamento.Id).ValueGeneratedNever();
        builder.Property(lancamento => lancamento.CidadaoId).IsRequired();
        builder.Property(lancamento => lancamento.OrganizacaoId).IsRequired();
        builder.Property(lancamento => lancamento.RegistroVolumeId).IsRequired();
        builder.Property(lancamento => lancamento.Fator).HasPrecision(12, 3).IsRequired();
        builder.Property(lancamento => lancamento.Pontos).IsRequired();
        builder
            .Property(lancamento => lancamento.Tipo)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(lancamento => lancamento.OcorridoEmUtc).IsRequired();
        builder
            .Property(lancamento => lancamento.Motivo)
            .HasMaxLength(LancamentoDePontos.MotivoMaxLength);

        builder
            .HasIndex(lancamento => new { lancamento.CidadaoId, lancamento.OcorridoEmUtc })
            .HasDatabaseName("IX_LancamentoPontos_Cidadao_Ocorrido");

        builder
            .HasIndex(lancamento => lancamento.RegistroVolumeId)
            .HasDatabaseName("IX_LancamentoPontos_RegistroVolume")
            .IsUnique()
            .HasFilter("[Tipo] = 'Credito'");

        builder
            .HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(lancamento => lancamento.CidadaoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne<Organizacao>()
            .WithMany()
            .HasForeignKey(lancamento => lancamento.OrganizacaoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne<RegistroDeVolume>()
            .WithMany()
            .HasForeignKey(lancamento => lancamento.RegistroVolumeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
