namespace Payments.Api.Contracts;

public sealed record CreatePaymentRequest(string? MerchantId, decimal Amount);
