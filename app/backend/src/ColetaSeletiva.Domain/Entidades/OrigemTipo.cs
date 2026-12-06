namespace ColetaSeletiva.Domain.Entidades;

/// <summary>
/// Origem do ponto de coleta (DT-43). Cadastro manual é o padrão existente;
/// planilha e fonte pública vêm da curadoria de candidatos.
/// </summary>
public enum OrigemTipo
{
    Manual,
    Planilha,
    FontePublica,
}