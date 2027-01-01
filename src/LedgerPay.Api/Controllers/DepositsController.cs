using LedgerPay.Application;
using Microsoft.AspNetCore.Mvc;

namespace LedgerPay.Api.Controllers;

[ApiController]
[Route("deposits")]
public class DepositsController(IDepositService deposits) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<DepositResponse>(StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType<DepositResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<DepositResponse>> Create(
        [FromHeader(Name = "Idempotency-Key")] string idempotencyKey,
        DepositRequest request,
        CancellationToken cancellationToken)
    {
        DepositOutcome outcome;
        try
        {
            outcome = await deposits.CreateAsync(idempotencyKey, request, cancellationToken);
        }
        // Input refused by the domain rules.
        catch (ArgumentException exception)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, detail: exception.Message);
        }

        return outcome.Result switch
        {
            DepositResult.Created => StatusCode(StatusCodes.Status201Created, outcome.Deposit),
            DepositResult.Replayed => Ok(outcome.Deposit),
            DepositResult.AccountNotFound => Problem(statusCode: StatusCodes.Status404NotFound, detail: "Account not found."),
            DepositResult.AccountInactive => Problem(statusCode: StatusCodes.Status409Conflict, detail: "Account is inactive."),
            DepositResult.KeyConflict => Problem(statusCode: StatusCodes.Status409Conflict, detail: "This idempotency key was used with different data."),
            _ => throw new InvalidOperationException($"Unexpected deposit result: {outcome.Result}.")
        };
    }
}
