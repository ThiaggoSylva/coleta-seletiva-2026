using ColetaSeletiva.Domain.Emails;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ColetaSeletiva.Infrastructure.Persistencia.Configuracoes;

internal sealed class MensagemEmailConfiguration : IEntityTypeConfiguration<MensagemEmail>
{
    public void Configure(EntityTypeBuilder<MensagemEmail> builder)
    {
        builder.ToTable("MensagemEmail");
        builder.HasKey(mensagem => mensagem.Id);
        builder.Property(mensagem => mensagem.Id).ValueGeneratedNever();
        builder.Property(mensagem => mensagem.UsuarioId).IsRequired();
        builder
            .Property(mensagem => mensagem.Destinatario)
            .HasMaxLength(MensagemEmail.DestinatarioMaxLength)
            .IsRequired();
        builder
            .Property(mensagem => mensagem.Tipo)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();
        builder.Property(mensagem => mensagem.ReferenciaId).IsRequired();
        builder
            .Property(mensagem => mensagem.ChaveDeIdempotencia)
            .HasMaxLength(MensagemEmail.ChaveDeIdempotenciaMaxLength)
            .IsRequired();
        builder
            .Property(mensagem => mensagem.Assunto)
            .HasMaxLength(MensagemEmail.AssuntoMaxLength)
            .IsRequired();
        builder
            .Property(mensagem => mensagem.CorpoTexto)
            .HasMaxLength(MensagemEmail.CorpoMaxLength)
            .IsRequired();
        builder
            .Property(mensagem => mensagem.CorpoHtml)
            .HasMaxLength(MensagemEmail.CorpoMaxLength)
            .IsRequired();
        builder
            .Property(mensagem => mensagem.Estado)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(mensagem => mensagem.Tentativas).IsRequired();
        builder.Property(mensagem => mensagem.ProximaTentativaEmUtc).IsRequired();
        builder.Property(mensagem => mensagem.EnviadaEmUtc);
        builder.Property(mensagem => mensagem.UltimoErro).HasMaxLength(MensagemEmail.ErroMaxLength);
        builder.Property(mensagem => mensagem.CriadaEmUtc).IsRequired();

        builder
            .HasIndex(mensagem => mensagem.ChaveDeIdempotencia)
            .IsUnique()
            .HasDatabaseName("IX_MensagemEmail_ChaveDeIdempotencia");

        builder
            .HasIndex(mensagem => new { mensagem.Estado, mensagem.ProximaTentativaEmUtc })
            .HasDatabaseName("IX_MensagemEmail_Estado_ProximaTentativaEmUtc");

        builder
            .HasOne<Identidade.Usuario>()
            .WithMany()
            .HasForeignKey(mensagem => mensagem.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class PreferenciaDeEmailConfiguration : IEntityTypeConfiguration<PreferenciaDeEmail>
{
    public void Configure(EntityTypeBuilder<PreferenciaDeEmail> builder)
    {
        builder.ToTable("PreferenciaDeEmail");
        builder.HasKey(preferencia => preferencia.Id);
        builder.Property(preferencia => preferencia.Id).ValueGeneratedNever();
        builder.Property(preferencia => preferencia.UsuarioId).IsRequired();
        builder
            .Property(preferencia => preferencia.Tipo)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();
        builder.Property(preferencia => preferencia.Ativo).IsRequired();
        builder.Property(preferencia => preferencia.AtualizadaEmUtc).IsRequired();

        builder
            .HasIndex(preferencia => new { preferencia.UsuarioId, preferencia.Tipo })
            .IsUnique()
            .HasDatabaseName("IX_PreferenciaDeEmail_UsuarioId_Tipo");

        builder
            .HasOne<Identidade.Usuario>()
            .WithMany()
            .HasForeignKey(preferencia => preferencia.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ConfirmacaoDeEmailConfiguration : IEntityTypeConfiguration<ConfirmacaoDeEmail>
{
    public void Configure(EntityTypeBuilder<ConfirmacaoDeEmail> builder)
    {
        builder.ToTable("ConfirmacaoDeEmail");
        builder.HasKey(confirmacao => confirmacao.Id);
        builder.Property(confirmacao => confirmacao.Id).ValueGeneratedNever();
        builder.Property(confirmacao => confirmacao.UsuarioId).IsRequired();
        builder
            .Property(confirmacao => confirmacao.TokenHash)
            .HasMaxLength(ConfirmacaoDeEmail.HashMaxLength)
            .IsRequired();
        builder.Property(confirmacao => confirmacao.ExpiraEmUtc).IsRequired();
        builder.Property(confirmacao => confirmacao.ConfirmadaEmUtc);
        builder.Property(confirmacao => confirmacao.InvalidadaEmUtc);
        builder.Property(confirmacao => confirmacao.CriadaEmUtc).IsRequired();

        builder
            .HasIndex(confirmacao => confirmacao.TokenHash)
            .IsUnique()
            .HasDatabaseName("IX_ConfirmacaoDeEmail_TokenHash");

        builder
            .HasIndex(confirmacao => new { confirmacao.UsuarioId, confirmacao.ConfirmadaEmUtc })
            .HasDatabaseName("IX_ConfirmacaoDeEmail_UsuarioId_ConfirmadaEmUtc");

        builder
            .HasOne<Identidade.Usuario>()
            .WithMany()
            .HasForeignKey(confirmacao => confirmacao.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
