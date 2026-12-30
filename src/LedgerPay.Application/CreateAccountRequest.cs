using System.ComponentModel.DataAnnotations;
using LedgerPay.Domain;

namespace LedgerPay.Application;

public record CreateAccountRequest(
    [Required, StringLength(Account.HolderNameMaxLength)]
    [RegularExpression(@"[^\x00-\x1F]+", ErrorMessage = "The {0} field cannot contain control characters.")]
    string HolderName,
    [Required, Cpf] string Document);
