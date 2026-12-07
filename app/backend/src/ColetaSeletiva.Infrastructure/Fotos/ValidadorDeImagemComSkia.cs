using System.Security.Cryptography;
using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.Fotos;
using FluentResults;
using SkiaSharp;

namespace ColetaSeletiva.Infrastructure.Fotos;

/// <summary>
/// Valida o upload por assinatura e decodificação real e reencoda a imagem sem EXIF/GPS
/// (RF-09; RNF-03; CA-04; DT-48). Somente JPEG e PNG são aceitos, e o arquivo gravado é
/// sempre o resultado do reencode, nunca o original.
/// </summary>
public sealed class ValidadorDeImagemComSkia : IValidadorDeImagem
{
    private const int QualidadeJpeg = 85;

    public Result<ImagemNormalizada> Validar(byte[] conteudo, OpcoesDeFotos opcoes)
    {
        ArgumentNullException.ThrowIfNull(conteudo);
        ArgumentNullException.ThrowIfNull(opcoes);

        if (conteudo.Length == 0)
        {
            return Result.Fail<ImagemNormalizada>(
                new ErroDeFormatoNaoSuportado("O arquivo está vazio."));
        }

        if (conteudo.Length > opcoes.TamanhoMaximoEmBytes)
        {
            return Result.Fail<ImagemNormalizada>(
                new ErroDeArquivoRecusado(
                    $"A foto deve ter no máximo {opcoes.TamanhoMaximoEmBytes} bytes."));
        }

        using var dados = SKData.CreateCopy(conteudo);
        using var codec = SKCodec.Create(dados);
        if (codec is null)
        {
            return Result.Fail<ImagemNormalizada>(
                new ErroDeFormatoNaoSuportado(
                    "O arquivo não é uma imagem válida ou está corrompido."));
        }

        var formato = codec.EncodedFormat;
        if (formato is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png))
        {
            return Result.Fail<ImagemNormalizada>(
                new ErroDeFormatoNaoSuportado("Envie uma imagem JPEG ou PNG."));
        }

        var informacoes = codec.Info;
        if (informacoes.Width > opcoes.LarguraMaxima || informacoes.Height > opcoes.AlturaMaxima)
        {
            return Result.Fail<ImagemNormalizada>(
                new ErroDeArquivoRecusado(
                    $"A foto deve ter no máximo {opcoes.LarguraMaxima}x{opcoes.AlturaMaxima} pixels."));
        }

        if (informacoes.Width < opcoes.LadoMinimo || informacoes.Height < opcoes.LadoMinimo)
        {
            return Result.Fail<ImagemNormalizada>(
                new ErroDeArquivoRecusado(
                    $"A foto deve ter ao menos {opcoes.LadoMinimo} pixels em cada lado."));
        }

        var informacoesDecodificadas = new SKImageInfo(
            informacoes.Width,
            informacoes.Height,
            SKColorType.Rgba8888,
            SKAlphaType.Premul);
        using var bitmap = new SKBitmap(informacoesDecodificadas);

        // A decodificação completa detecta arquivo truncado/corrompido, que o decoder
        // poderia aceitar devolvendo apenas as linhas disponíveis (DT-48).
        if (codec.GetPixels(informacoesDecodificadas, bitmap.GetPixels()) != SKCodecResult.Success)
        {
            return Result.Fail<ImagemNormalizada>(
                new ErroDeFormatoNaoSuportado(
                    "O arquivo não é uma imagem válida ou está corrompido."));
        }

        using var imagem = SKImage.FromBitmap(bitmap);
        using var codificada = imagem.Encode(
            formato == SKEncodedImageFormat.Jpeg
                ? SKEncodedImageFormat.Jpeg
                : SKEncodedImageFormat.Png,
            QualidadeJpeg);

        if (codificada is null)
        {
            return Result.Fail<ImagemNormalizada>(
                new ErroDeFormatoNaoSuportado("Não foi possível processar a imagem enviada."));
        }

        var normalizada = codificada.ToArray();
        if (normalizada.Length > opcoes.TamanhoMaximoEmBytes)
        {
            return Result.Fail<ImagemNormalizada>(
                new ErroDeArquivoRecusado(
                    $"A foto deve ter no máximo {opcoes.TamanhoMaximoEmBytes} bytes."));
        }

        var hash = Convert.ToHexString(SHA256.HashData(normalizada)).ToLowerInvariant();
        var ehJpeg = formato == SKEncodedImageFormat.Jpeg;

        return Result.Ok(new ImagemNormalizada(
            normalizada,
            ehJpeg ? "image/jpeg" : "image/png",
            ehJpeg ? ".jpg" : ".png",
            bitmap.Width,
            bitmap.Height,
            hash));
    }
}
