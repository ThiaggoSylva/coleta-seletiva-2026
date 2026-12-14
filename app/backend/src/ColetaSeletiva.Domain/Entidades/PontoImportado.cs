namespace ColetaSeletiva.Domain.Entidades;

/// <summary>
/// Candidato de importação de ponto (DT-43, RN-14). Nunca é um <see cref="PontoDeColeta"/>;
/// só a aprovação cria o ponto. Invisível ao público enquanto Pendente ou Rejeitado.
/// </summary>
public sealed class PontoImportado : IEntidadeDaOrganizacao
{
    public const int NomeMaxLength = 120;
    public const int EnderecoMaxLength = 300;
    public const int NomeNormalizadoMaxLength = 120;
    public const int EnderecoNormalizadoMaxLength = 300;
    public const int IdentificadorNaFonteMaxLength = 200;
    public const int TiposLidosMaxLength = 500;
    public const int HorariosLidosMaxLength = 500;
    public const int AtribuicaoMaxLength = 200;
    public const int MotivoMaxLength = 500;

    private PontoImportado()
    {
    }

    public Guid Id { get; private set; }

    public Guid OrganizacaoId { get; private set; }

    public Guid LoteImportacaoId { get; private set; }

    public FonteImportacao Fonte { get; private set; }

    public string? IdentificadorNaFonte { get; private set; }

    public string Nome { get; private set; } = string.Empty;

    public string NomeNormalizado { get; private set; } = string.Empty;

    public string? Endereco { get; private set; }

    public string? EnderecoNormalizado { get; private set; }

    public double Latitude { get; private set; }

    public double Longitude { get; private set; }

    public string? TiposLidos { get; private set; }

    public string? HorariosLidos { get; private set; }

    /// <summary>Município resolvido na importação, usado no filtro da fila (RF-28; RN-14).</summary>
    public int? MunicipioId { get; private set; }

    /// <summary>Atribuição da fonte pública (ODbL) preservada por candidato (DT-35; DT-43).</summary>
    public string? Atribuicao { get; private set; }

    public SituacaoCandidato Situacao { get; private set; }

    public bool PendenciaDeTipo { get; private set; }

    public string? Motivo { get; private set; }

    public Guid? PontoDeColetaId { get; private set; }

    public Guid? DuplicadoDeId { get; private set; }

    public DateTimeOffset CriadoEmUtc { get; private set; }

    public DateTimeOffset AtualizadoEmUtc { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    Guid? IEntidadeDaOrganizacao.OrganizacaoId
    {
        get => OrganizacaoId == Guid.Empty ? null : OrganizacaoId;
        set => OrganizacaoId = value
            ?? throw new ArgumentNullException(nameof(value), "A organização do candidato é obrigatória.");
    }

    public static PontoImportado Criar(
        Guid loteImportacaoId,
        FonteImportacao fonte,
        string? identificadorNaFonte,
        string nome,
        string? endereco,
        double latitude,
        double longitude,
        string? tiposLidos,
        string? horariosLidos,
        int? municipioId,
        string? atribuicao,
        bool pendenciaDeTipo,
        string? nomeNormalizado,
        string? enderecoNormalizado,
        Guid? duplicadoDeId,
        DateTimeOffset agora)
    {
        if (loteImportacaoId == Guid.Empty)
        {
            throw new ArgumentException("O lote do candidato é obrigatório.", nameof(loteImportacaoId));
        }

        if (string.IsNullOrWhiteSpace(nome))
        {
            throw new ArgumentException("O nome do candidato é obrigatório.", nameof(nome));
        }

        if (latitude is < -90 or > 90)
        {
            throw new ArgumentOutOfRangeException(nameof(latitude), latitude, "Latitude fora do intervalo válido.");
        }

        if (longitude is < -180 or > 180)
        {
            throw new ArgumentOutOfRangeException(nameof(longitude), longitude, "Longitude fora do intervalo válido.");
        }

        var nomeNormalizadoFinal = string.IsNullOrWhiteSpace(nomeNormalizado)
            ? nome.Trim()
            : nomeNormalizado.Trim();
        if (nomeNormalizadoFinal.Length > NomeNormalizadoMaxLength)
        {
            throw new ArgumentException(
                $"O nome normalizado deve ter no máximo {NomeNormalizadoMaxLength} caracteres.",
                nameof(nomeNormalizado));
        }

        string? enderecoNormalizadoFinal = null;
        if (!string.IsNullOrWhiteSpace(enderecoNormalizado))
        {
            enderecoNormalizadoFinal = enderecoNormalizado.Trim();
            if (enderecoNormalizadoFinal.Length > EnderecoNormalizadoMaxLength)
            {
                throw new ArgumentException(
                    $"O endereço normalizado deve ter no máximo {EnderecoNormalizadoMaxLength} caracteres.",
                    nameof(enderecoNormalizado));
            }
        }

        string? identificadorNormalizado = null;
        if (!string.IsNullOrWhiteSpace(identificadorNaFonte))
        {
            identificadorNormalizado = identificadorNaFonte.Trim();
            if (identificadorNormalizado.Length > IdentificadorNaFonteMaxLength)
            {
                throw new ArgumentException(
                    $"O identificador na fonte deve ter no máximo {IdentificadorNaFonteMaxLength} caracteres.",
                    nameof(identificadorNaFonte));
            }
        }

        string? tiposNormalizados = null;
        if (!string.IsNullOrWhiteSpace(tiposLidos))
        {
            tiposNormalizados = tiposLidos.Trim();
            if (tiposNormalizados.Length > TiposLidosMaxLength)
            {
                throw new ArgumentException(
                    $"Os tipos lidos devem ter no máximo {TiposLidosMaxLength} caracteres.",
                    nameof(tiposLidos));
            }
        }

        string? horariosNormalizados = null;
        if (!string.IsNullOrWhiteSpace(horariosLidos))
        {
            horariosNormalizados = horariosLidos.Trim();
            if (horariosNormalizados.Length > HorariosLidosMaxLength)
            {
                throw new ArgumentException(
                    $"Os horários lidos devem ter no máximo {HorariosLidosMaxLength} caracteres.",
                    nameof(horariosLidos));
            }
        }

        if (municipioId is <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(municipioId),
                municipioId,
                "O município do candidato deve ser válido.");
        }

        string? atribuicaoNormalizada = null;
        if (!string.IsNullOrWhiteSpace(atribuicao))
        {
            atribuicaoNormalizada = atribuicao.Trim();
            if (atribuicaoNormalizada.Length > AtribuicaoMaxLength)
            {
                throw new ArgumentException(
                    $"A atribuição deve ter no máximo {AtribuicaoMaxLength} caracteres.",
                    nameof(atribuicao));
            }
        }

        string? enderecoNormalizadoValor = null;
        if (!string.IsNullOrWhiteSpace(endereco))
        {
            enderecoNormalizadoValor = endereco.Trim();
            if (enderecoNormalizadoValor.Length > EnderecoMaxLength)
            {
                throw new ArgumentException(
                    $"O endereço deve ter no máximo {EnderecoMaxLength} caracteres.",
                    nameof(endereco));
            }
        }

        var nomeFinal = nome.Trim();
        if (nomeFinal.Length > NomeMaxLength)
        {
            throw new ArgumentException($"O nome deve ter no máximo {NomeMaxLength} caracteres.", nameof(nome));
        }

        return new PontoImportado
        {
            Id = Guid.NewGuid(),
            LoteImportacaoId = loteImportacaoId,
            Fonte = fonte,
            IdentificadorNaFonte = identificadorNormalizado,
            Nome = nomeFinal,
            NomeNormalizado = nomeNormalizadoFinal,
            Endereco = enderecoNormalizadoValor,
            EnderecoNormalizado = enderecoNormalizadoFinal,
            Latitude = latitude,
            Longitude = longitude,
            TiposLidos = tiposNormalizados,
            HorariosLidos = horariosNormalizados,
            MunicipioId = municipioId,
            Atribuicao = atribuicaoNormalizada,
            Situacao = SituacaoCandidato.Pendente,
            PendenciaDeTipo = pendenciaDeTipo,
            DuplicadoDeId = duplicadoDeId,
            CriadoEmUtc = agora.ToUniversalTime(),
            AtualizadoEmUtc = agora.ToUniversalTime(),
        };
    }

    public void LiberarDuplicata()
    {
        DuplicadoDeId = null;
        AtualizadoEmUtc = DateTimeOffset.UtcNow;
    }

    /// <summary>Aponta a duplicata para outro candidato do mesmo lote (RN-14; DT-44).</summary>
    public void MarcarDuplicado(Guid duplicadoDeId)
    {
        if (Situacao != SituacaoCandidato.Pendente)
        {
            throw new InvalidOperationException("Somente candidato Pendente pode ser marcado como duplicado.");
        }

        DuplicadoDeId = duplicadoDeId;
        AtualizadoEmUtc = DateTimeOffset.UtcNow;
    }

    public void MarcarAprovado(Guid pontoDeColetaId, DateTimeOffset agora)
    {
        if (Situacao != SituacaoCandidato.Pendente)
        {
            throw new InvalidOperationException("Somente candidato Pendente pode ser aprovado.");
        }

        if (PendenciaDeTipo)
        {
            throw new InvalidOperationException("Candidato com PendenciaDeTipo não pode ser aprovado.");
        }

        if (DuplicadoDeId is not null)
        {
            throw new InvalidOperationException("Candidato duplicado não pode ser aprovado.");
        }

        PontoDeColetaId = pontoDeColetaId;
        Situacao = SituacaoCandidato.Aprovada;
        AtualizadoEmUtc = agora.ToUniversalTime();
    }

    public void Rejeitar(string motivo, DateTimeOffset agora)
    {
        if (Situacao != SituacaoCandidato.Pendente)
        {
            throw new InvalidOperationException("Somente candidato Pendente pode ser rejeitado.");
        }

        if (string.IsNullOrWhiteSpace(motivo))
        {
            throw new ArgumentException("O motivo da rejeição é obrigatório.", nameof(motivo));
        }

        var motivoNormalizado = motivo.Trim();
        if (motivoNormalizado.Length > MotivoMaxLength)
        {
            throw new ArgumentException($"O motivo deve ter no máximo {MotivoMaxLength} caracteres.", nameof(motivo));
        }

        Motivo = motivoNormalizado;
        Situacao = SituacaoCandidato.Rejeitada;
        AtualizadoEmUtc = agora.ToUniversalTime();
    }

    public void Corrigir(
        string nome,
        string? endereco,
        double latitude,
        double longitude,
        string? tiposLidos,
        string? horariosLidos,
        bool pendenciaDeTipo,
        string? nomeNormalizado,
        string? enderecoNormalizado,
        DateTimeOffset agora)
    {
        if (Situacao != SituacaoCandidato.Pendente)
        {
            throw new InvalidOperationException("Somente candidato Pendente pode ser corrigido.");
        }

        if (string.IsNullOrWhiteSpace(nome))
        {
            throw new ArgumentException("O nome do candidato é obrigatório.", nameof(nome));
        }

        if (latitude is < -90 or > 90)
        {
            throw new ArgumentOutOfRangeException(nameof(latitude), latitude, "Latitude fora do intervalo válido.");
        }

        if (longitude is < -180 or > 180)
        {
            throw new ArgumentOutOfRangeException(nameof(longitude), longitude, "Longitude fora do intervalo válido.");
        }

        Nome = nome.Trim();
        if (Nome.Length > NomeMaxLength)
        {
            throw new ArgumentException($"O nome deve ter no máximo {NomeMaxLength} caracteres.", nameof(nome));
        }

        if (string.IsNullOrWhiteSpace(endereco))
        {
            Endereco = null;
        }
        else
        {
            Endereco = endereco.Trim();
            if (Endereco.Length > EnderecoMaxLength)
            {
                throw new ArgumentException($"O endereço deve ter no máximo {EnderecoMaxLength} caracteres.", nameof(endereco));
            }
        }

        Latitude = latitude;
        Longitude = longitude;

        TiposLidos = string.IsNullOrWhiteSpace(tiposLidos) ? null : tiposLidos.Trim();
        HorariosLidos = string.IsNullOrWhiteSpace(horariosLidos) ? null : horariosLidos.Trim();

        PendenciaDeTipo = pendenciaDeTipo;

        if (!string.IsNullOrWhiteSpace(nomeNormalizado))
        {
            NomeNormalizado = nomeNormalizado.Trim();
        }

        if (!string.IsNullOrWhiteSpace(enderecoNormalizado))
        {
            EnderecoNormalizado = enderecoNormalizado.Trim();
        }

        AtualizadoEmUtc = agora.ToUniversalTime();
    }
}