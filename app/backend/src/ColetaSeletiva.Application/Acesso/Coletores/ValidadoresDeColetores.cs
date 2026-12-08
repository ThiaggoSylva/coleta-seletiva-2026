using ColetaSeletiva.Domain.Identidade;
using FluentValidation;

namespace ColetaSeletiva.Application.Acesso.Coletores;

public sealed class CriarColetorValidator : AbstractValidator<CriarColetorEntrada>
{
    public const int NomeMaxLength = LimitesDeConta.NomeMaxLength;
    public const int UsuarioMaxLength = LimitesDeConta.UsuarioMaxLength;
    public const int EmailMaxLength = LimitesDeConta.EmailMaxLength;

    public CriarColetorValidator()
    {
        RuleFor(entrada => entrada.Nome)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Informe o nome.")
            .MaximumLength(NomeMaxLength)
            .WithMessage($"O nome deve ter no máximo {NomeMaxLength} caracteres.");

        RuleFor(entrada => entrada.Usuario)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Informe o usuário.")
            .MaximumLength(UsuarioMaxLength)
            .WithMessage($"O usuário deve ter no máximo {UsuarioMaxLength} caracteres.");

        RuleFor(entrada => entrada.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Informe o e-mail.")
            .MaximumLength(EmailMaxLength)
            .WithMessage($"O e-mail deve ter no máximo {EmailMaxLength} caracteres.")
            .EmailAddress()
            .WithMessage("Informe um e-mail válido.");

        RuleFor(entrada => entrada.Senha)
            .NotEmpty()
            .WithMessage("Informe a senha inicial.");
    }
}

public sealed class EditarColetorValidator : AbstractValidator<EditarColetorEntrada>
{
    public EditarColetorValidator()
    {
        RuleFor(entrada => entrada.Nome)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Informe o nome.")
            .MaximumLength(CriarColetorValidator.NomeMaxLength)
            .WithMessage(
                $"O nome deve ter no máximo {CriarColetorValidator.NomeMaxLength} caracteres.");

        RuleFor(entrada => entrada.Usuario)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Informe o usuário.")
            .MaximumLength(CriarColetorValidator.UsuarioMaxLength)
            .WithMessage(
                $"O usuário deve ter no máximo {CriarColetorValidator.UsuarioMaxLength} caracteres.");

        RuleFor(entrada => entrada.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Informe o e-mail.")
            .MaximumLength(CriarColetorValidator.EmailMaxLength)
            .WithMessage(
                $"O e-mail deve ter no máximo {CriarColetorValidator.EmailMaxLength} caracteres.")
            .EmailAddress()
            .WithMessage("Informe um e-mail válido.");
    }
}
