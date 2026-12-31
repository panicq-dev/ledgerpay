using LedgerPay.Domain;

namespace LedgerPay.Application;

public class TransferService
{
    
    private readonly ITransferRepository _transferRepository;

    public TransferService(ITransferRepository transferRepository)
    {
        _transferRepository = transferRepository;
    }

    // Criação do objeto transferência
    public async Task<TransferResponse> Create(string idempotencyKey, TransferRequest request)
    {
        var existingTransfer = await _transferRepository.GetByIdempotencyKeyAsync(idempotencyKey);
        
        // Não existe uma chave de idempotência igual.
        if (existingTransfer is null) 
        {
            var transfer = new Transfer(
                idempotencyKey: idempotencyKey,
                amount: request.Amount,
                fromAccountId:  request.FromAccountId,
                toAccountId:  request.ToAccountId
            );
            await _transferRepository.AddAndSaveAsync(transfer);

            var transferResponse = new TransferResponse()
            {
                Id = transfer.Id,
                Amount = transfer.Amount,
                FromAccountId = transfer.FromAccountId,
                ToAccountId = transfer.ToAccountId,
                CreatedAt = transfer.CreatedAt
            };
            
            return transferResponse;
        }
        
        // Existe uma chave de idempotência igual.
        return new TransferResponse()
        {
            Id = existingTransfer.Id,
            Amount = existingTransfer.Amount,
            FromAccountId = existingTransfer.FromAccountId,
            ToAccountId = existingTransfer.ToAccountId,
            CreatedAt = existingTransfer.CreatedAt
        };
    }
    
    public async Task Process(string idempotencyKey, TransferRequest request)
    {
        var transfer = await Create(idempotencyKey, request);
        
    }
}