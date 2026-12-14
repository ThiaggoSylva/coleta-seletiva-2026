using FluentResults;

namespace ColetaSeletiva.Application.Erros;

/// <summary>
/// Arquivo acima do limite de tamanho aceito pela importação (RNF-12; DT-43).
/// Mapeado para 413 na API.
/// </summary>
public sealed class ErroDeArquivoGrande : Error
{
    public ErroDeArquivoGrande(string mensagem)
        : base(mensagem)
    {
        Metadata["codigo"] = CodigosDeErro.ArquivoRecusado;
    }
}
