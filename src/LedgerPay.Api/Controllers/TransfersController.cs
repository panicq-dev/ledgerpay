using LedgerPay.Application;
using LedgerPay.Domain;
using Microsoft.AspNetCore.Mvc;

namespace LedgerPay.Api.Controllers;



[ApiController]
[Route("transfer")]
public class TransfersController : ControllerBase
{
    private TransferService _transfer;

    public TransfersController(TransferService transfer)
    {
        _transfer = transfer;
    }

    [HttpPost]
    public async Task<IActionResult> Transfer([FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, TransferRequest request,
        CancellationToken cancellationToken)
    {
        _transfer.Process(idempotencyKey, request);
        return Ok();
    }
}