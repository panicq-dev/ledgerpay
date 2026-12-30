using LedgerPay.Domain;

namespace LedgerPay.Tests.Unit;

public class DomainTests
{
    [Theory]
    [InlineData("52998224725", true)]
    [InlineData("529.982.247-25", true)]
    [InlineData("52998224735", false)] // wrong first check digit
    [InlineData("52998224724", false)] // wrong second check digit
    [InlineData("11111111111", false)]
    [InlineData("5299822472", false)]
    [InlineData("5299822472a", false)]
    [InlineData("", false)]
    public void Cpf_is_validated(string value, bool expected) =>
        Assert.Equal(expected, Cpf.IsValid(value));

    [Fact]
    public void Account_normalizes_its_input()
    {
        var account = new Account("  Ada Lovelace ", "529.982.247-25");

        Assert.Equal("Ada Lovelace", account.HolderName);
        Assert.Equal("52998224725", account.Document);
    }

    [Theory]
    [InlineData(" ", "52998224725")]
    [InlineData("Ada Lovelace", "123")]
    public void Account_rejects_invalid_input(string holderName, string document) =>
        Assert.ThrowsAny<ArgumentException>(() => new Account(holderName, document));

    [Theory]
    [InlineData("0")]
    [InlineData("-10")]
    [InlineData("10.001")]
    public void Ledger_entry_rejects_invalid_amounts(string amount) =>
        Assert.ThrowsAny<ArgumentException>(() =>
            new LedgerEntry(Guid.NewGuid(), EntryType.Credit, decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture)));
}
