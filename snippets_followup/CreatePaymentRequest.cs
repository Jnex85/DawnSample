using System.Text.Json.Serialization;

namespace Payments.Api.Contracts;

public sealed record CreatePaymentRequest(
    string? MerchantId,
    [property: JsonConverter(typeof(AmountJsonConverter))] decimal Amount);
