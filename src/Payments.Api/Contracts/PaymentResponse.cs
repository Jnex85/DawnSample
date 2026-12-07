namespace Payments.Api.Contracts;

public sealed record PaymentResponse(
    Guid PaymentId,
    string MerchantId,
    decimal Amount,
    decimal Fee,
    decimal NetAmount,
    string Currency,
    string Status);
