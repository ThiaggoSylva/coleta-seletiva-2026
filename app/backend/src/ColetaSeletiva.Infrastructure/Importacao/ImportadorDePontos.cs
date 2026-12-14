using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using ColetaSeletiva.Application.Pontos;

namespace ColetaSeletiva.Infrastructure.Importacao;

public sealed class ImportadorDePontos : IImportadorDePontos
{
    private readonly int _tamanhoMaximoDeArquivo;
    private readonly int _numeroMaximoDeLinhas;

    public ImportadorDePontos(
        int tamanhoMaximoDeArquivo = LimitesDaImportacao.TamanhoMaximoDeArquivoEmBytes,
        int numeroMaximoDeLinhas = LimitesDaImportacao.NumeroMaximoDeLinhas)
    {
        _tamanhoMaximoDeArquivo = tamanhoMaximoDeArquivo;
        _numeroMaximoDeLinhas = numeroMaximoDeLinhas;
    }

    public Task<ResultadoDaImportacao> ImportarAsync(
        Stream conteudo,
        string nomeDoArquivo,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(conteudo);
        if (string.IsNullOrWhiteSpace(nomeDoArquivo))
        {
            throw new ArgumentException("Nome do arquivo é obrigatório.", nameof(nomeDoArquivo));
        }

        var extensao = Path.GetExtension(nomeDoArquivo).ToLowerInvariant();
        if (extensao is not (LimitesDaImportacao.ExtensaoCsv or LimitesDaImportacao.ExtensaoXlsx))
        {
            return Task.FromResult(new ResultadoDaImportacao(
                [],
                ["Extensão de arquivo não suportada. Use .csv ou .xlsx."]));
        }

        using var buffer = new MemoryStream();
        conteudo.CopyTo(buffer);
        var bytes = buffer.ToArray();

        if (bytes.Length == 0)
        {
            return Task.FromResult(new ResultadoDaImportacao(
                [],
                ["Arquivo vazio."]));
        }

        if (bytes.Length > _tamanhoMaximoDeArquivo)
        {
            return Task.FromResult(new ResultadoDaImportacao(
                [],
                [$"Arquivo excede o limite de {_tamanhoMaximoDeArquivo} bytes."]));
        }

        if (extensao == LimitesDaImportacao.ExtensaoXlsx)
        {
            // Assinatura ZIP (PK).
            if (bytes.Length < 4 || bytes[0] != 0x50 || bytes[1] != 0x4B)
            {
                return Task.FromResult(new ResultadoDaImportacao(
                    [],
                    ["Arquivo XLSX inválido: assinatura não reconhecida."]));
            }
        }

        try
        {
            return extensao == LimitesDaImportacao.ExtensaoCsv
                ? Task.FromResult(ImportarCsv(bytes))
                : Task.FromResult(ImportarXlsx(bytes));
        }
        catch (Exception excecao) when (excecao is not OperationCanceledException)
        {
            return Task.FromResult(new ResultadoDaImportacao(
                [],
                [$"Não foi possível ler o arquivo: {excecao.GetType().Name}."]));
        }
    }

    private ResultadoDaImportacao ImportarCsv(byte[] bytes)
    {
        // Remove BOM, se presente.
        var inicio = 0;
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            inicio = 3;
        }

        string texto;
        try
        {
            texto = Encoding.UTF8.GetString(bytes, inicio, bytes.Length - inicio);
        }
        catch (DecoderFallbackException)
        {
            return new ResultadoDaImportacao([], ["Codificação inválida: esperado UTF-8."]);
        }

        var linhasFisicas = QuebrarLinhasCsv(texto);
        if (linhasFisicas.Count == 0)
        {
            return new ResultadoDaImportacao([], ["Cabeçalho ausente."]);
        }

        var cabecalho = ParsearLinhaCsv(linhasFisicas[0]);
        var mapa = MapearCabecalho(cabecalho);
        if (mapa is null)
        {
            return new ResultadoDaImportacao(
                [],
                ["Cabeçalho inválido: coluna 'nome' é obrigatória."]);
        }

        var dados = linhasFisicas.Skip(1).ToList();
        if (dados.Count > _numeroMaximoDeLinhas)
        {
            return new ResultadoDaImportacao(
                [],
                [$"Número de linhas ({dados.Count}) excede o limite de {_numeroMaximoDeLinhas}."]);
        }

        var resultado = new List<LinhaDeImportacao>(dados.Count);
        for (var i = 0; i < dados.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(dados[i]))
            {
                continue;
            }

            var campos = ParsearLinhaCsv(dados[i]);
            resultado.Add(ConverterLinha(i + 2, campos, mapa));
        }

        return new ResultadoDaImportacao(resultado, []);
    }

    private ResultadoDaImportacao ImportarXlsx(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(stream);
        var worksheet = workbook.Worksheets.FirstOrDefault();
        if (worksheet is null)
        {
            return new ResultadoDaImportacao([], ["Planilha sem abas."]);
        }

        var primeiraLinha = worksheet.FirstRowUsed();
        if (primeiraLinha is null)
        {
            return new ResultadoDaImportacao([], ["Cabeçalho ausente."]);
        }

        var cabecalho = primeiraLinha.Cells()
            .Select(celula => celula.GetString())
            .ToList();

        var mapa = MapearCabecalho(cabecalho);
        if (mapa is null)
        {
            return new ResultadoDaImportacao(
                [],
                ["Cabeçalho inválido: coluna 'nome' é obrigatória."]);
        }

        var linhas = new List<LinhaDeImportacao>();
        var ultimaLinha = worksheet.LastRowUsed()?.RowNumber() ?? primeiraLinha.RowNumber();
        var totalDeDados = ultimaLinha - primeiraLinha.RowNumber();
        if (totalDeDados > _numeroMaximoDeLinhas)
        {
            return new ResultadoDaImportacao(
                [],
                [$"Número de linhas ({totalDeDados}) excede o limite de {_numeroMaximoDeLinhas}."]);
        }

        for (var row = primeiraLinha.RowNumber() + 1; row <= ultimaLinha; row++)
        {
            var worksheetRow = worksheet.Row(row);
            if (worksheetRow.IsEmpty())
            {
                continue;
            }

            var campos = Enumerable.Range(1, cabecalho.Count)
                .Select(coluna => worksheetRow.Cell(coluna).GetString())
                .ToList();

            linhas.Add(ConverterLinha(row, campos, mapa));
        }

        return new ResultadoDaImportacao(linhas, []);
    }

    private static Dictionary<int, string>? MapearCabecalho(IReadOnlyList<string> cabecalho)
    {
        var mapa = new Dictionary<int, string>();
        var temNome = false;

        for (var i = 0; i < cabecalho.Count; i++)
        {
            var normalizado = NormalizarCabecalho(cabecalho[i]);
            var campo = normalizado switch
            {
                "nome" or "name" or "ponto" or "nome_do_ponto" => "nome",
                "municipio" or "município" or "cidade" or "city" => "municipio",
                "uf" or "estado" or "state" => "uf",
                "bairro" or "district" or "neighborhood" or "neighbourhood" => "bairro",
                "rua" or "logradouro" or "street" or "endereco" or "endereço" => "rua",
                "numero" or "número" or "number" or "num" => "numero",
                "complemento" or "complement" => "complemento",
                "cep" or "zip" or "zipcode" or "postal" => "cep",
                "latitude" or "lat" => "latitude",
                "longitude" or "lon" or "lng" or "long" => "longitude",
                "observacoes" or "observações" or "obs" or "notes" or "observacao" => "observacoes",
                "tipos" or "tipos_residuo" or "tipos_de_residuo" or "residuos" or "materials" or "materials_accepted" or "tipos_aceitos" => "tipos",
                "horarios" or "horario" or "horario_de_funcionamento" or "horarios_de_funcionamento" or "opening_hours" => "horarios",
                "identificador" or "id_origem" or "origem_id" or "source_id" or "id" => "identificador",
                _ => null,
            };

            if (campo is not null)
            {
                mapa[i] = campo;
                if (campo == "nome")
                {
                    temNome = true;
                }
            }
        }

        return temNome ? mapa : null;
    }

    private static string NormalizarCabecalho(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return string.Empty;
        }

        var normalizado = valor.Trim().ToLowerInvariant();
        normalizado = normalizado.Replace(' ', '_')
            .Replace('-', '_');
        // Remove acentos básicos.
        normalizado = normalizado
            .Replace("á", "a").Replace("à", "a").Replace("ã", "a").Replace("â", "a")
            .Replace("é", "e").Replace("ê", "e")
            .Replace("í", "i")
            .Replace("ó", "o").Replace("ô", "o").Replace("õ", "o")
            .Replace("ú", "u")
            .Replace("ç", "c");
        return normalizado;
    }

    private static LinhaDeImportacao ConverterLinha(
        int numeroDaLinha,
        IReadOnlyList<string> campos,
        IReadOnlyDictionary<int, string> mapa)
    {
        string? Obter(string campo)
        {
            foreach (var (indice, nome) in mapa)
            {
                if (nome == campo && indice < campos.Count)
                {
                    var valor = campos[indice]?.Trim();
                    if (!string.IsNullOrEmpty(valor))
                    {
                        return valor;
                    }
                }
            }
            return null;
        }

        var erros = new List<string>();
        var nome = Obter("nome");
        if (string.IsNullOrWhiteSpace(nome))
        {
            erros.Add("Nome obrigatório.");
        }

        double? latitude = null;
        var latTexto = Obter("latitude");
        if (latTexto is not null)
        {
            if (double.TryParse(latTexto, NumberStyles.Float, CultureInfo.InvariantCulture, out var lat))
            {
                latitude = lat;
            }
            else
            {
                erros.Add("Latitude inválida.");
            }
        }

        double? longitude = null;
        var lonTexto = Obter("longitude");
        if (lonTexto is not null)
        {
            if (double.TryParse(lonTexto, NumberStyles.Float, CultureInfo.InvariantCulture, out var lon))
            {
                longitude = lon;
            }
            else
            {
                erros.Add("Longitude inválida.");
            }
        }

        var tiposTexto = Obter("tipos");
        var tipos = tiposTexto is null
            ? new List<string>()
            : tiposTexto
                .Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();

        return new LinhaDeImportacao(
            NumeroDaLinha: numeroDaLinha,
            Nome: nome,
            Municipio: Obter("municipio"),
            Uf: Obter("uf")?.ToUpperInvariant(),
            Bairro: Obter("bairro"),
            Rua: Obter("rua"),
            Numero: Obter("numero"),
            Complemento: Obter("complemento"),
            Cep: Obter("cep"),
            Latitude: latitude,
            Longitude: longitude,
            Observacoes: Obter("observacoes"),
            Tipos: tipos,
            IdentificadorNaOrigem: Obter("identificador"),
            HorariosLidos: Obter("horarios"),
            Atribuicao: null,
            Erros: erros);
    }

    private static List<string> QuebrarLinhasCsv(string texto)
    {
        var linhas = new List<string>();
        var atual = new StringBuilder();
        var emAspas = false;

        for (var i = 0; i < texto.Length; i++)
        {
            var c = texto[i];
            if (c == '"')
            {
                emAspas = !emAspas;
                atual.Append(c);
            }
            else if ((c == '\n' || c == '\r') && !emAspas)
            {
                if (atual.Length > 0 || linhas.Count > 0)
                {
                    linhas.Add(atual.ToString());
                    atual.Clear();
                }
                if (c == '\r' && i + 1 < texto.Length && texto[i + 1] == '\n')
                {
                    i++;
                }
            }
            else
            {
                atual.Append(c);
            }
        }

        if (atual.Length > 0)
        {
            linhas.Add(atual.ToString());
        }

        return linhas;
    }

    private static List<string> ParsearLinhaCsv(string linha)
    {
        var campos = new List<string>();
        var atual = new StringBuilder();
        var emAspas = false;
        var inicioDoCampo = true;

        for (var i = 0; i < linha.Length; i++)
        {
            var c = linha[i];
            if (emAspas)
            {
                if (c == '"')
                {
                    if (i + 1 < linha.Length && linha[i + 1] == '"')
                    {
                        atual.Append('"');
                        i++;
                    }
                    else
                    {
                        emAspas = false;
                    }
                }
                else
                {
                    atual.Append(c);
                }
            }
            else
            {
                if (inicioDoCampo && c == '"')
                {
                    emAspas = true;
                    inicioDoCampo = false;
                }
                else if (c == ',')
                {
                    campos.Add(atual.ToString());
                    atual.Clear();
                    inicioDoCampo = true;
                }
                else
                {
                    atual.Append(c);
                    inicioDoCampo = false;
                }
            }
        }

        campos.Add(atual.ToString());
        return campos;
    }
}
