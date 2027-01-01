using LedgerPay.Application;
using Microsoft.AspNetCore.Mvc;

namespace LedgerPay.Api.Controllers;

[ApiController]
[Route("accounts")]
public class AccountsController(IAccountService accounts) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<AccountResponse>(StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<AccountResponse>> Create(CreateAccountRequest request, CancellationToken cancellationToken)
    {
        var account = await accounts.CreateAsync(request, cancellationToken);

        return account is null
            ? Problem(statusCode: StatusCodes.Status409Conflict, detail: "An account with this document already exists.")
            : CreatedAtAction(nameof(Find), new { id = account.Id }, account);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<AccountResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<AccountResponse>> Find(Guid id, CancellationToken cancellationToken)
    {
        var account = await accounts.FindAsync(id, cancellationToken);

        return account is null ? AccountNotFound(id) : account;
    }

    [HttpGet("{id:guid}/balance")]
    [ProducesResponseType<BalanceResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<BalanceResponse>> GetBalance(Guid id, CancellationToken cancellationToken)
    {
        var balance = await accounts.GetBalanceAsync(id, cancellationToken);

        return balance is null ? AccountNotFound(id) : balance;
    }

    private ObjectResult AccountNotFound(Guid id) =>
        Problem(statusCode: StatusCodes.Status404NotFound, detail: $"Account '{id}' was not found.");
}
