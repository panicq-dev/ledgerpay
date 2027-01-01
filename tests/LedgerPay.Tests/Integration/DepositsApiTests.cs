using System.Net;
using System.Net.Http.Json;
using LedgerPay.Application;
using LedgerPay.Domain;
using Microsoft.EntityFrameworkCore;

namespace LedgerPay.Tests.Integration;

public class DepositsApiTests(ApiFixture api)
{
    private static readonly CancellationToken Token = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Repeated_key_credits_only_once()
    {
        var client = api.CreateClient();
        var account = await AddAccount();
        var key = Guid.NewGuid().ToString();

        var first = await Send(client, key, account, 40m);
        var second = await Send(client, key, account, 40m);
        var different = await Send(client, key, account, 41m);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, different.StatusCode);
        var created = await first.Content.ReadFromJsonAsync<DepositResponse>(Token);
        var replayed = await second.Content.ReadFromJsonAsync<DepositResponse>(Token);
        Assert.Equal((created!.Id, 40m), (replayed!.Id, replayed.Balance));
        Assert.Equal(40m, await Balance(account));
    }

    [Fact]
    public async Task Simultaneous_requests_with_the_same_key_credit_only_once()
    {
        var client = api.CreateClient();
        var account = await AddAccount();
        var key = Guid.NewGuid().ToString();

        var responses = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => Send(client, key, account, 10m)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Equal(9, responses.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(10m, await Balance(account));
    }

    [Fact]
    public async Task Simultaneous_deposits_report_consecutive_balances()
    {
        var client = api.CreateClient();
        var account = await AddAccount();

        var responses = await Task.WhenAll(Enumerable.Range(0, 10)
            .Select(_ => Send(client, Guid.NewGuid().ToString(), account, 10m)));

        var balances = await Task.WhenAll(responses.Select(r => r.Content.ReadFromJsonAsync<DepositResponse>(Token)));
        Assert.Equal(Enumerable.Range(1, 10).Select(i => i * 10m), balances.Select(b => b!.Balance).Order());
    }

    [Fact]
    public async Task Bad_requests_and_unavailable_accounts_are_rejected()
    {
        var client = api.CreateClient();
        var inactive = await AddAccount(active: false);

        async Task<HttpStatusCode> Status(Guid account, decimal amount) =>
            (await Send(client, Guid.NewGuid().ToString(), account, amount)).StatusCode;

        Assert.Equal(HttpStatusCode.NotFound, await Status(Guid.NewGuid(), 1m));
        Assert.Equal(HttpStatusCode.Conflict, await Status(inactive, 1m));
        Assert.Equal(HttpStatusCode.BadRequest, await Status(inactive, 0m));
        Assert.Equal(HttpStatusCode.BadRequest, await Status(inactive, Deposit.MaxAmount + 1));
        var withoutKey = await client.PostAsJsonAsync("/deposits", new { accountId = inactive, amount = 1m }, Token);
        Assert.Equal(HttpStatusCode.BadRequest, withoutKey.StatusCode);
        Assert.Equal(0m, await Balance(inactive));
    }

    private static Task<HttpResponseMessage> Send(HttpClient client, string key, Guid accountId, decimal amount)
    {
        var message = new HttpRequestMessage(HttpMethod.Post, "/deposits")
        {
            Content = JsonContent.Create(new { accountId, amount })
        };
        message.Headers.Add("Idempotency-Key", key);

        return client.SendAsync(message, Token);
    }

    private async Task<Guid> AddAccount(bool active = true)
    {
        await using var db = api.CreateDbContext();
        var account = new Account("Test Holder", TransfersApiTests.NewCpf());
        if (!active) account.Deactivate();
        db.Accounts.Add(account);
        await db.SaveChangesAsync(Token);
        return account.Id;
    }

    private async Task<decimal> Balance(Guid accountId)
    {
        await using var db = api.CreateDbContext();
        return await db.LedgerEntries.Where(entry => entry.AccountId == accountId)
            .SumAsync(entry => entry.Type == EntryType.Credit ? entry.Amount : -entry.Amount, Token);
    }
}
