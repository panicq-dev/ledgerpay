using LedgerPay.Domain;

namespace LedgerPay.Application;

internal class TransferService : ITransferService
{
    
    private readonly ITransferRepository _transferRepository;

    public TransferService(ITransferRepository transferRepository)
    {
        _transferRepository = transferRepository;
    }

    public async Task<TransferResult> CreateAsync(string idempotencyKey, TransferRequest request, CancellationToken ct)
    {
        // O construtor valida os dados e faz o Trim da chave.
        var transfer = new Transfer(
            idempotencyKey: idempotencyKey,
            fromAccountId: request.FromAccountId,
            toAccountId: request.ToAccountId,
            amount: request.Amount);

        var existing = await _transferRepository.GetByIdempotencyKeyAsync(transfer.IdempotencyKey!, ct);

        if (existing is null)
        {
            var result = await _transferRepository.ExecuteAsync(transfer, ct);
            if (result != TransferResult.DuplicateKey) return result;

            // Outra requisição gravou a mesma chave antes: compara com o que ela gravou.
            existing = (await _transferRepository.GetByIdempotencyKeyAsync(transfer.IdempotencyKey!, ct))!;
        }

        return existing.Matches(request.FromAccountId, request.ToAccountId, request.Amount)
            ? TransferResult.Created
            : TransferResult.KeyConflict;
    }
}
