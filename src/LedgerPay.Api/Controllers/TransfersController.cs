using LedgerPay.Application;
using Microsoft.AspNetCore.Mvc;

namespace LedgerPay.Api.Controllers;



[ApiController]
[Route("transfer")]
public class TransfersController : ControllerBase
{
    private readonly ITransferService _transfer;

    public TransfersController(ITransferService transfer)
    {
        _transfer = transfer;
    }

    [HttpPost]
    public async Task<IActionResult> Transfer([FromHeader(Name = "Idempotency-Key")] string idempotencyKey, TransferRequest request,
        CancellationToken ct)
    {
        TransferResult result;
        try
        {
            result = await _transfer.CreateAsync(idempotencyKey, request, ct);
        }
        // Dados recusados pelas regras do domínio.
        catch (ArgumentException exception)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, detail: exception.Message);
        }

        return result switch
        {
            TransferResult.Created => Ok(),
            TransferResult.AccountNotFound => Problem(statusCode: StatusCodes.Status404NotFound, detail: "Account not found."),
            TransferResult.AccountInactive => Problem(statusCode: StatusCodes.Status409Conflict, detail: "Account is inactive."),
            TransferResult.InsufficientFunds => Problem(statusCode: StatusCodes.Status422UnprocessableEntity, detail: "Insufficient funds."),
            TransferResult.KeyConflict => Problem(statusCode: StatusCodes.Status409Conflict, detail: "This idempotency key was used with different data."),
            _ => throw new InvalidOperationException($"Unexpected transfer result: {result}.")
        };
    }
}
