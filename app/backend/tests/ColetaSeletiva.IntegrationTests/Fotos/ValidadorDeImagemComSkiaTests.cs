using System.Text;
using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.Fotos;
using ColetaSeletiva.Infrastructure.Fotos;
using SkiaSharp;

namespace ColetaSeletiva.IntegrationTests.Fotos;

[TestClass]
public sealed class ValidadorDeImagemComSkiaTests
{
    private readonly ValidadorDeImagemComSkia _validador = new();
    private readonly OpcoesDeFotos _opcoes = new()
    {
        TamanhoMaximoEmBytes = 2 * 1024 * 1024,
        LarguraMaxima = 2000,
        AlturaMaxima = 2000,
        LadoMinimo = 100,
    };

    [TestMethod]
    public void Imagem_valida_e_normalizada_sem_perder_o_formato()
    {
        var original = CriarImagem(SKEncodedImageFormat.Jpeg, 400, 300);

        var resultado = _validador.Validar(original, _opcoes);

        Assert.IsTrue(resultado.IsSuccess);
        var imagem = resultado.Value;
        Assert.AreEqual("image/jpeg", imagem.TipoConteudo);
        Assert.AreEqual(".jpg", imagem.Extensao);
        Assert.AreEqual(400, imagem.Largura);
        Assert.AreEqual(300, imagem.Altura);
        Assert.AreEqual(64, imagem.Hash.Length);
        Assert.IsTrue(imagem.Conteudo.Length > 0);
        CollectionAssert.AreNotEqual(original, imagem.Conteudo);
    }

    [TestMethod]
    public void Arquivo_com_assinatura_falsa_e_recusado()
    {
        var resultado = _validador.Validar(
            Encoding.UTF8.GetBytes("isto não é uma imagem"),
            _opcoes);

        Assert.IsTrue(resultado.IsFailed);
        Assert.IsInstanceOfType<ErroDeFormatoNaoSuportado>(resultado.Errors.Single());
    }

    [TestMethod]
    public void Arquivo_truncado_e_recusado()
    {
        var original = CriarImagem(SKEncodedImageFormat.Png, 300, 300);
        var truncado = original[..(original.Length / 4)];

        var resultado = _validador.Validar(truncado, _opcoes);

        Assert.IsTrue(resultado.IsFailed);
        Assert.IsInstanceOfType<ErroDeFormatoNaoSuportado>(resultado.Errors.Single());
    }

    [TestMethod]
    public void Arquivo_acima_do_limite_e_recusado_sem_gravar()
    {
        var original = CriarImagem(SKEncodedImageFormat.Png, 400, 400);
        var opcoes = _opcoes with { TamanhoMaximoEmBytes = original.Length - 1 };

        var resultado = _validador.Validar(original, opcoes);

        Assert.IsTrue(resultado.IsFailed);
        Assert.IsInstanceOfType<ErroDeArquivoRecusado>(resultado.Errors.Single());
    }

    [TestMethod]
    public void Dimensoes_acima_do_limite_sao_recusadas()
    {
        var original = CriarImagem(SKEncodedImageFormat.Jpeg, 400, 400);
        var opcoes = _opcoes with { LarguraMaxima = 200 };

        var resultado = _validador.Validar(original, opcoes);

        Assert.IsTrue(resultado.IsFailed);
        Assert.IsInstanceOfType<ErroDeArquivoRecusado>(resultado.Errors.Single());
    }

    [TestMethod]
    public void Metadados_de_localizacao_sao_removidos_no_reencode()
    {
        var comExif = InserirExif(CriarImagem(SKEncodedImageFormat.Jpeg, 400, 300));
        StringAssert.Contains(
            Encoding.ASCII.GetString(comExif),
            "GPSLatitude",
            "O arquivo de teste precisa conter EXIF de GPS antes da validação.");

        var resultado = _validador.Validar(comExif, _opcoes);

        Assert.IsTrue(resultado.IsSuccess);
        var binarioServido = Encoding.ASCII.GetString(resultado.Value.Conteudo);
        Assert.IsFalse(binarioServido.Contains("Exif", StringComparison.Ordinal));
        Assert.IsFalse(binarioServido.Contains("GPSLatitude", StringComparison.Ordinal));
        Assert.IsFalse(binarioServido.Contains("GPSLongitude", StringComparison.Ordinal));
    }

    private static byte[] CriarImagem(
        SKEncodedImageFormat formato,
        int largura,
        int altura)
    {
        using var bitmap = new SKBitmap(largura, altura);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.ForestGreen);

        using var pincel = new SKPaint
        {
            Color = SKColors.White,
            IsAntialias = true,
        };

        canvas.DrawCircle(largura / 2f, altura / 2f, largura / 4f, pincel);

        using var imagem = SKImage.FromBitmap(bitmap);
        using var codificada = imagem.Encode(formato, 90);

        return codificada.ToArray();
    }

    /// <summary>
    /// Insere um segmento APP1/EXIF com marcadores de GPS logo após o SOI do JPEG,
    /// simulando a foto de celular usada no cenário de CA-04.
    /// </summary>
    private static byte[] InserirExif(byte[] jpeg)
    {
        var carga = Encoding.ASCII.GetBytes(
            "Exif\0\0GPSLatitude=-16.6869;GPSLongitude=-49.2648;");
        var tamanho = carga.Length + 2;

        var segmento = new byte[carga.Length + 4];
        segmento[0] = 0xFF;
        segmento[1] = 0xE1;
        segmento[2] = (byte)(tamanho >> 8);
        segmento[3] = (byte)(tamanho & 0xFF);
        carga.CopyTo(segmento, 4);

        var resultado = new byte[jpeg.Length + segmento.Length];
        jpeg.AsSpan(0, 2).CopyTo(resultado);
        segmento.CopyTo(resultado, 2);
        jpeg.AsSpan(2).CopyTo(resultado.AsSpan(2 + segmento.Length));

        return resultado;
    }
}
