using ColetaSeletiva.Domain.Entidades;
using ColetaSeletiva.Domain.Verificacao;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ColetaSeletiva.Infrastructure.Persistencia.Configuracoes;

internal sealed class VerificacaoDaOrganizacaoConfiguration
    : IEntityTypeConfiguration<VerificacaoDaOrganizacao>
{
    public void Configure(EntityTypeBuilder<VerificacaoDaOrganizacao> builder)
    {
        builder.ToTable("VerificacaoOrganizacao");
        builder.HasKey(verificacao => verificacao.Id);
        builder.Property(verificacao => verificacao.Id).ValueGeneratedNever();
        builder.Property(verificacao => verificacao.OrganizacaoId).IsRequired();
        builder
            .Property(verificacao => verificacao.Estado)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder
            .Property(verificacao => verificacao.Motivo)
            .HasMaxLength(VerificacaoDaOrganizacao.MotivoMaxLength);
        builder.Property(verificacao => verificacao.AtorUsuarioId).IsRequired();
        builder.Property(verificacao => verificacao.OcorridoEmUtc).IsRequired();

        builder
            .HasIndex(verificacao => new { verificacao.OrganizacaoId, verificacao.OcorridoEmUtc })
            .HasDatabaseName("IX_VerificacaoOrganizacao_Organizacao_Data");

        builder
            .HasOne<Organizacao>()
            .WithMany()
            .HasForeignKey(verificacao => verificacao.OrganizacaoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
