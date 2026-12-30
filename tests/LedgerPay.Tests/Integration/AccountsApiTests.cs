using System.Net;
using System.Net.Http.Json;
using LedgerPay.Application;
using LedgerPay.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LedgerPay.Tests.Integration;

public class AccountsApiTests(ApiFixture api)
{
    private static readonly CancellationToken Token = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Created_account_can_be_read_back_with_a_masked_document()
    {
        var client = api.CreateClient();

        var response = await client.PostAsJsonAsync("/accounts", new { holderName = "Ada Lovelace", document = "529.982.247-25" }, Token);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var account = await client.GetFromJsonAsync<AccountResponse>(response.Headers.Location, Token);
        Assert.NotNull(account);
        Assert.Equal("Ada Lovelace", account.HolderName);
        Assert.Equal("***.982.247-**", account.Document);
    }

    [Fact]
    public async Task Duplicate_document_returns_conflict()
    {
        var client = api.CreateClient();
        await client.PostAsJsonAsync("/accounts", new { holderName = "Grace Hopper", document = "111.444.777-35" }, Token);

        var response = await client.PostAsJsonAsync("/accounts", new { holderName = "Someone Else", document = "11144477735" }, Token);

        await AssertProblem(response, HttpStatusCode.Conflict);
    }

    [Theory]
    [InlineData("""{"holderName":"","document":"12345678909"}""")]
    [InlineData("""{"holderName":"Ada\u0000","document":"12345678909"}""")]
    [InlineData("""{"holderName":"Ada","document":"12345678900"}""")]
    [InlineData("""{"holderName":"Ada"}""")]
    [InlineData("{}")]
    [InlineData("not json")]
    public async Task Invalid_input_returns_bad_request(string body)
    {
        var content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");

        var response = await api.CreateClient().PostAsync("/accounts", content, Token);

        await AssertProblem(response, HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("/accounts/00000000-0000-0000-0000-000000000001")]
    [InlineData("/accounts/00000000-0000-0000-0000-000000000001/balance")]
    [InlineData("/accounts/not-a-guid")]
    public async Task Unknown_account_returns_not_found(string url)
    {
        var response = await api.CreateClient().GetAsync(url, Token);

        await AssertProblem(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Balance_is_zero_without_entries()
    {
        var client = api.CreateClient();
        var account = await AddAccount("12345678909");

        Assert.Equal(0m, await GetBalance(client, account));
    }

    [Fact]
    public async Task Balance_is_credits_minus_debits_of_that_account_only()
    {
        var client = api.CreateClient();
        var account = await AddAccount("98765432100");
        var other = await AddAccount("11122233396");
        await using (var db = api.CreateDbContext())
        {
            db.LedgerEntries.AddRange(
                new LedgerEntry(account, EntryType.Credit, 100.10m),
                new LedgerEntry(account, EntryType.Credit, 0.20m),
                new LedgerEntry(account, EntryType.Debit, 30.05m),
                new LedgerEntry(other, EntryType.Credit, 999m));
            await db.SaveChangesAsync(Token);
        }

        Assert.Equal(70.25m, await GetBalance(client, account));
    }

    [Fact]
    public async Task Database_rejects_non_positive_amounts()
    {
        api.CreateClient();
        var account = await AddAccount("39053344705");
        await using var db = api.CreateDbContext();
        db.LedgerEntries.Add(new LedgerEntry(account, EntryType.Credit, 10m));
        await db.SaveChangesAsync(Token);

        var exception = await Assert.ThrowsAsync<Npgsql.PostgresException>(() =>
            db.LedgerEntries.Where(entry => entry.AccountId == account)
                .ExecuteUpdateAsync(set => set.SetProperty(entry => entry.Amount, -1m), Token));

        Assert.Equal(Npgsql.PostgresErrorCodes.CheckViolation, exception.SqlState);
    }

    [Fact]
    public async Task Unexpected_failure_does_not_leak_details()
    {
        await using var factory = ApiFixture.CreateFactory("Host=127.0.0.1;Port=1;Username=secret-user");

        var response = await factory.CreateClient().GetAsync($"/accounts/{Guid.NewGuid()}", Token);

        await AssertProblem(response, HttpStatusCode.InternalServerError);
        var body = await response.Content.ReadAsStringAsync(Token);
        Assert.DoesNotContain("Npgsql", body);
        Assert.DoesNotContain("127.0.0.1", body);
    }

    private async Task<Guid> AddAccount(string document)
    {
        await using var db = api.CreateDbContext();
        var account = new Account("Test Holder", document);
        db.Accounts.Add(account);
        await db.SaveChangesAsync(Token);
        return account.Id;
    }

    private static async Task<decimal> GetBalance(HttpClient client, Guid accountId) =>
        (await client.GetFromJsonAsync<BalanceResponse>($"/accounts/{accountId}/balance", Token))!.Balance;

    private static async Task AssertProblem(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Token);
        Assert.Equal((int)expected, problem!.Status);
    }
}
