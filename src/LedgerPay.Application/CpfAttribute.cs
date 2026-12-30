using System.ComponentModel.DataAnnotations;
using LedgerPay.Domain;

namespace LedgerPay.Application;

public class CpfAttribute() : ValidationAttribute("The {0} field must be a valid CPF.")
{
    // Null is left to [Required].
    public override bool IsValid(object? value) => value is null || value is string text && Cpf.IsValid(text);
}
