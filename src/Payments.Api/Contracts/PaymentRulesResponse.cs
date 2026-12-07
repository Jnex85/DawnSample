namespace Payments.Api.Contracts;

public sealed record PaymentRulesResponse(
    string MerchantId,
    decimal FeeRate,
    decimal MaxPaymentAmount,
    string Currency,
    string RoundingRule,
    string AmountNormalization);
