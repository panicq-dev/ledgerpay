using LedgerPay.Domain;

namespace LedgerPay.Tests.Unit;

public class DepositTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(0.001)]
    [InlineData(1_000_000.01)]
    public void Invalid_amount_is_rejected(double amount) =>
        Assert.ThrowsAny<ArgumentException>(() => new Deposit("key", Guid.NewGuid(), (decimal)amount));

    [Fact]
    public void Apply_creates_the_matching_credit()
    {
        var deposit = new Deposit("key", Guid.NewGuid(), 10m);

        var entry = deposit.Apply(currentBalance: 5m);

        Assert.Equal((deposit.AccountId, EntryType.Credit, 10m), (entry.AccountId, entry.Type, entry.Amount));
        Assert.Equal(entry.Id, deposit.LedgerEntryId);
        Assert.Equal(15m, deposit.BalanceAfter);
    }
}
