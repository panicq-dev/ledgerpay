using LedgerPay.Domain;

namespace LedgerPay.Application;

public record AccountResponse(Guid Id, string HolderName, string Document, DateTimeOffset CreatedAt)
{
    public static AccountResponse From(Account account) =>
        new(account.Id, account.HolderName, Mask(account.Document), account.CreatedAt);

    // Same pattern Pix receipts use: only the middle digits are shown.
    private static string Mask(string cpf) => $"***.{cpf[3..6]}.{cpf[6..9]}-**";
}
