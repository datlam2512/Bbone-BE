namespace Bbone.Application;

public sealed record ReturnItemInput(Guid OrderLineId, int Quantity);
public sealed record ReturnInput(Guid OrderId, string Reason, ReturnItemInput[] Lines);
public sealed record ReturnDecision(Guid Version, bool Approve, string Reason);
public sealed record ReturnReceiptItem(Guid OrderLineId, int RestockQuantity, Guid? StockBatchId);
public sealed record ReturnReceipt(Guid Version, string Evidence, ReturnReceiptItem[] Lines);
public sealed record StockBatchInput(Guid ProductId, string LotNumber, DateOnly ExpiresOn, int Quantity);
public sealed record QuarantineBatchRequest(Guid Version, bool Quarantined, string Reason);
