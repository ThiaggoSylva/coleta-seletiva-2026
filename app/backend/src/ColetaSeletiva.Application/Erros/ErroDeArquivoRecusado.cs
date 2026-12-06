using FluentResults;

namespace ColetaSeletiva.Application.Erros;

/// <summary>
/// Arquivo válido como imagem, mas recusado por limite de tamanho ou dimensões
/// (RF-09; CA-04; DT-48). Mapeado para 422 na API.
/// </summary>
public sealed class ErroDeArquivoRecusado : Error
{
    public ErroDeArquivoRecusado(string mensagem)
        : base(mensagem)
    {
        Metadata["codigo"] = CodigosDeErro.ArquivoRecusado;
    }
}
