using System.Net;
using System.Net.Http.Json;
using LedgerPay.Domain;
using Microsoft.EntityFrameworkCore;

namespace LedgerPay.Tests.Integration;

public class TransfersApiTests(ApiFixture api)
{
    private static readonly CancellationToken Token = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Repeated_key_moves_the_money_only_once()
    {
        var client = api.CreateClient();
        var (from, to) = (await AddAccount(100m), await AddAccount(0m));
        var key = Guid.NewGuid().ToString();

        Assert.Equal(HttpStatusCode.OK, await Send(client, key, from, to, 40m));
        Assert.Equal(HttpStatusCode.OK, await Send(client, key, from, to, 40m));
        Assert.Equal(HttpStatusCode.Conflict, await Send(client, key, from, to, 41m));

        Assert.Equal(60m, await Balance(from));
        Assert.Equal(40m, await Balance(to));

        // One debit and one credit, both pointing to the single transfer.
        await using var db = api.CreateDbContext();
        var transfer = await db.Transfers.SingleAsync(t => t.IdempotencyKey == key, Token);
        var entries = await db.LedgerEntries.Where(e => e.TransferId == transfer.Id).ToListAsync(Token);
        Assert.Equal(2, entries.Count);
        Assert.Contains(entries, e => e.AccountId == from && e.Type == EntryType.Debit && e.Amount == 40m);
        Assert.Contains(entries, e => e.AccountId == to && e.Type == EntryType.Credit && e.Amount == 40m);
    }

    [Fact]
    public async Task Simultaneous_transfers_in_opposite_directions_all_succeed()
    {
        var client = api.CreateClient();
        var (first, second) = (await AddAccount(100m), await AddAccount(100m));

        var statuses = await Task.WhenAll(Enumerable.Range(0, 20).Select(i =>
            Send(client, Guid.NewGuid().ToString(), i % 2 == 0 ? first : second, i % 2 == 0 ? second : first, 10m)));

        Assert.All(statuses, status => Assert.Equal(HttpStatusCode.OK, status));
        Assert.Equal(100m, await Balance(first));
        Assert.Equal(100m, await Balance(second));
    }

    [Fact]
    public async Task Simultaneous_transfers_cannot_overdraw_the_account()
    {
        var client = api.CreateClient();
        var (from, to) = (await AddAccount(100m), await AddAccount(0m));

        var statuses = await Task.WhenAll(Enumerable.Range(0, 10)
            .Select(_ => Send(client, Guid.NewGuid().ToString(), from, to, 80m)));

        Assert.Single(statuses, HttpStatusCode.OK);
        Assert.Equal(9, statuses.Count(status => status == HttpStatusCode.UnprocessableEntity));
        Assert.Equal(20m, await Balance(from));
    }

    [Fact]
    public async Task Simultaneous_requests_with_the_same_key_all_succeed_once()
    {
        var client = api.CreateClient();
        var (from, to) = (await AddAccount(100m), await AddAccount(0m));
        var key = Guid.NewGuid().ToString();

        var statuses = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => Send(client, key, from, to, 80m)));

        Assert.All(statuses, status => Assert.Equal(HttpStatusCode.OK, status));
        Assert.Equal(20m, await Balance(from));
    }

    [Fact]
    public async Task Unknown_account_and_invalid_amount_are_rejected()
    {
        var client = api.CreateClient();
        var from = await AddAccount(100m);

        Assert.Equal(HttpStatusCode.NotFound, await Send(client, Guid.NewGuid().ToString(), from, Guid.NewGuid(), 1m));
        Assert.Equal(HttpStatusCode.BadRequest, await Send(client, Guid.NewGuid().ToString(), from, Guid.NewGuid(), -1m));
        Assert.Equal(100m, await Balance(from));
    }

    [Fact]
    public async Task Inactive_account_cannot_send_or_receive()
    {
        var client = api.CreateClient();
        var (active, inactive) = (await AddAccount(100m), await AddAccount(100m));
        await using (var db = api.CreateDbContext())
        {
            (await db.Accounts.SingleAsync(a => a.Id == inactive, Token)).Deactivate();
            await db.SaveChangesAsync(Token);
        }

        Assert.Equal(HttpStatusCode.Conflict, await Send(client, Guid.NewGuid().ToString(), active, inactive, 1m));
        Assert.Equal(HttpStatusCode.Conflict, await Send(client, Guid.NewGuid().ToString(), inactive, active, 1m));
        Assert.Equal(100m, await Balance(active));
        Assert.Equal(100m, await Balance(inactive));
    }

    private static async Task<HttpStatusCode> Send(HttpClient client, string key, Guid from, Guid to, decimal amount)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, "/transfer")
        {
            Content = JsonContent.Create(new { fromAccountId = from, toAccountId = to, amount })
        };
        message.Headers.Add("Idempotency-Key", key);

        using var response = await client.SendAsync(message, Token);
        return response.StatusCode;
    }

    private async Task<Guid> AddAccount(decimal balance)
    {
        await using var db = api.CreateDbContext();
        var account = new Account("Test Holder", NewCpf());
        db.Accounts.Add(account);
        if (balance > 0)
            db.LedgerEntries.Add(new LedgerEntry(account.Id, EntryType.Credit, balance));
        await db.SaveChangesAsync(Token);
        return account.Id;
    }

    private async Task<decimal> Balance(Guid accountId)
    {
        await using var db = api.CreateDbContext();
        return await db.LedgerEntries.Where(entry => entry.AccountId == accountId)
            .SumAsync(entry => entry.Type == EntryType.Credit ? entry.Amount : -entry.Amount, Token);
    }

    internal static string NewCpf()
    {
        var cpf = Random.Shared.Next(100_000_000, 999_999_999).ToString();
        for (var length = 9; length < 11; length++)
        {
            var sum = cpf.Select((digit, i) => (digit - '0') * (length + 1 - i)).Sum();
            cpf += sum * 10 % 11 % 10;
        }

        return cpf;
    }
}
