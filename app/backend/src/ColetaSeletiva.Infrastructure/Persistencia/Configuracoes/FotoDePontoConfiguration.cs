using ColetaSeletiva.Domain.Entidades;
using ColetaSeletiva.Domain.Fotos;
using ColetaSeletiva.Infrastructure.Identidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ColetaSeletiva.Infrastructure.Persistencia.Configuracoes;

internal sealed class FotoDePontoConfiguration : IEntityTypeConfiguration<FotoDePonto>
{
    public void Configure(EntityTypeBuilder<FotoDePonto> builder)
    {
        builder.ToTable("FotoPonto");
        builder.HasKey(foto => foto.Id);
        builder.Property(foto => foto.Id).ValueGeneratedNever();
        builder.Property(foto => foto.OrganizacaoId).IsRequired();
        builder.Property(foto => foto.PontoColetaId).IsRequired();
        builder
            .Property(foto => foto.NomeDoArquivo)
            .HasMaxLength(FotoDePonto.NomeDoArquivoMaxLength)
            .IsRequired();
        builder
            .Property(foto => foto.TipoConteudo)
            .HasMaxLength(FotoDePonto.TipoConteudoMaxLength)
            .IsRequired();
        builder.Property(foto => foto.TamanhoBytes).IsRequired();
        builder.Property(foto => foto.Largura).IsRequired();
        builder.Property(foto => foto.Altura).IsRequired();
        builder
            .Property(foto => foto.Hash)
            .HasMaxLength(FotoDePonto.HashLength)
            .IsRequired();
        builder
            .Property(foto => foto.Estado)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(foto => foto.Motivo).HasMaxLength(FotoDePonto.MotivoMaxLength);
        builder.Property(foto => foto.AutorUsuarioId).IsRequired();
        builder.Property(foto => foto.CriadoEmUtc).IsRequired();
        builder.Property(foto => foto.DecididoEmUtc);
        builder.Property(foto => foto.DecididoPorUsuarioId);
        builder.Property(foto => foto.RowVersion).IsRowVersion();

        // Duplicata idêntica só é impedida enquanto a foto não foi removida (DT-48).
        builder
            .HasIndex(foto => new { foto.PontoColetaId, foto.Hash })
            .HasDatabaseName("UX_FotoPonto_Ponto_Hash")
            .IsUnique()
            .HasFilter("[Estado] <> 'Removida'");

        builder
            .HasIndex(foto => new { foto.OrganizacaoId, foto.PontoColetaId, foto.CriadoEmUtc })
            .HasDatabaseName("IX_FotoPonto_Organizacao_Ponto_Criado");

        builder
            .HasOne<Organizacao>()
            .WithMany()
            .HasForeignKey(foto => foto.OrganizacaoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne<PontoDeColeta>()
            .WithMany()
            .HasForeignKey(foto => foto.PontoColetaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(foto => foto.AutorUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(foto => foto.DecididoPorUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
