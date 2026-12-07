using ColetaSeletiva.Application.Fotos;

namespace ColetaSeletiva.Infrastructure.Fotos;

/// <summary>
/// Armazena as fotos em pasta configurada fora de <c>wwwroot</c>. O nome é sempre gerado
/// pelo servidor (GUID sem hífens + extensão permitida) e nunca reaproveita o nome enviado;
/// leitura e escrita rejeitam caminho manipulado e separadores (RF-09; RNF-03; DT-48).
/// </summary>
public sealed class ArmazenamentoDeFotosEmPasta : IArmazenamentoDeFotos
{
    private static readonly string[] ExtensoesPermitidas = [".jpg", ".png"];

    private readonly string _raiz;

    public ArmazenamentoDeFotosEmPasta(OpcoesDeFotos opcoes)
    {
        ArgumentNullException.ThrowIfNull(opcoes);
        ArgumentException.ThrowIfNullOrWhiteSpace(opcoes.Pasta);

        _raiz = Path.GetFullPath(opcoes.Pasta);
    }

    public async Task<string> SalvarAsync(
        byte[] conteudo,
        string extensao,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(conteudo);

        if (!ExtensoesPermitidas.Contains(extensao, StringComparer.Ordinal))
        {
            throw new ArgumentException("Extensão de foto não permitida.", nameof(extensao));
        }

        Directory.CreateDirectory(_raiz);

        var nome = $"{Guid.NewGuid():N}{extensao}";
        var destino = ResolverCaminho(nome);
        var temporario = destino + ".tmp";

        try
        {
            // Escreve em temporário e só publica o arquivo definitivo após concluir,
            // descartando o temporário em qualquer falha.
            await File.WriteAllBytesAsync(temporario, conteudo, cancellationToken);
            File.Move(temporario, destino, overwrite: false);
        }
        catch
        {
            TentarDescartar(temporario);
            throw;
        }

        return nome;
    }

    public Task<Stream?> AbrirAsync(
        string nomeDoArquivo,
        CancellationToken cancellationToken = default)
    {
        var caminho = ResolverCaminho(nomeDoArquivo);

        if (!File.Exists(caminho))
        {
            return Task.FromResult<Stream?>(null);
        }

        Stream fluxo = new FileStream(
            caminho,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 81920,
            useAsync: true);

        return Task.FromResult<Stream?>(fluxo);
    }

    public Task RemoverAsync(
        string nomeDoArquivo,
        CancellationToken cancellationToken = default)
    {
        var caminho = ResolverCaminho(nomeDoArquivo);

        if (File.Exists(caminho))
        {
            File.Delete(caminho);
        }

        return Task.CompletedTask;
    }

    private static bool NomeGeradoValido(string nome)
    {
        if (string.IsNullOrWhiteSpace(nome))
        {
            return false;
        }

        if (nome.Contains('/') || nome.Contains('\\') || nome.Contains("..", StringComparison.Ordinal))
        {
            return false;
        }

        var posicaoDaExtensao = nome.LastIndexOf('.');
        if (posicaoDaExtensao <= 0)
        {
            return false;
        }

        var baseDoNome = nome[..posicaoDaExtensao];
        var extensao = nome[posicaoDaExtensao..];

        return baseDoNome.Length == 32
            && baseDoNome.All(char.IsAsciiHexDigitLower)
            && ExtensoesPermitidas.Contains(extensao, StringComparer.Ordinal);
    }

    private string ResolverCaminho(string nomeDoArquivo)
    {
        if (!NomeGeradoValido(nomeDoArquivo))
        {
            throw new ArgumentException(
                "Nome de arquivo de foto inválido.",
                nameof(nomeDoArquivo));
        }

        var caminho = Path.GetFullPath(Path.Combine(_raiz, nomeDoArquivo));
        var prefixo = _raiz.EndsWith(Path.DirectorySeparatorChar)
            ? _raiz
            : _raiz + Path.DirectorySeparatorChar;

        if (!caminho.StartsWith(prefixo, StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "Nome de arquivo de foto inválido.",
                nameof(nomeDoArquivo));
        }

        return caminho;
    }

    private static void TentarDescartar(string caminho)
    {
        try
        {
            if (File.Exists(caminho))
            {
                File.Delete(caminho);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
