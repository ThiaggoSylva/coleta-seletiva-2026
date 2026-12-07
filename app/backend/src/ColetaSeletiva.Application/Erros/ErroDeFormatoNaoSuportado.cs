using FluentResults;

namespace ColetaSeletiva.Application.Erros;

/// <summary>
/// Upload cuja assinatura não corresponde a uma imagem suportada ou que não decodifica
/// (RF-09; DT-48). Mapeado para 415 na API.
/// </summary>
public sealed class ErroDeFormatoNaoSuportado : Error
{
    public ErroDeFormatoNaoSuportado(string mensagem)
        : base(mensagem)
    {
        Metadata["codigo"] = CodigosDeErro.FormatoNaoSuportado;
    }
}
