using Payments.Api.Contracts;

namespace Payments.Api;

public sealed class PaymentService(PaymentOptions options)
{
    private readonly HashSet<string> _merchantIds = new(options.MerchantIds, StringComparer.Ordinal);

    public PaymentRulesResponse? GetRules(string merchantId)
    {
        if (!_merchantIds.Contains(merchantId))
        {
            return null;
        }

        return new PaymentRulesResponse(
            merchantId,
            options.FeeRate,
            options.MaxPaymentAmount,
            options.Currency,
            "HALF_AWAY_FROM_ZERO",
            "Round the submitted amount to two decimals before checking the limit and calculating the fee.");
    }

    public PaymentOperationResult CreatePayment(CreatePaymentRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.MerchantId))
        {
            return Failure(400, "merchant_id_required", "A merchantId is required.");
        }

        var merchantId = request.MerchantId.Trim();
        if (!_merchantIds.Contains(merchantId))
        {
            return Failure(404, "merchant_not_found", "The requested merchant was not found.");
        }

        if (request.Amount <= 0m)
        {
            return Failure(400, "amount_must_be_positive", "Amount must be greater than zero.");
        }

        var amount = RoundToCents(request.Amount);
        if (amount <= 0m)
        {
            return Failure(400, "amount_rounds_to_zero", "Amount must round to at least 0.01.");
        }

        if (amount > options.MaxPaymentAmount)
        {
            return Failure(422, "payment_limit_exceeded", "The normalized amount exceeds the merchant's per-payment limit.");
        }

        var fee = RoundToCents(amount * options.FeeRate);
        var netAmount = amount - fee;
        var payment = new PaymentResponse(
            Guid.NewGuid(),
            merchantId,
            amount,
            fee,
            netAmount,
            options.Currency,
            "approved");

        return new PaymentOperationResult(201, Payment: payment);
    }

    public static decimal RoundToCents(decimal amount) =>
        decimal.Round(amount, 2, MidpointRounding.AwayFromZero);

    private static PaymentOperationResult Failure(int statusCode, string code, string message) =>
        new(statusCode, Error: new ApiError(code, message));
}
