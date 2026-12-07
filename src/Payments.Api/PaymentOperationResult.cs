using Payments.Api.Contracts;

namespace Payments.Api;

public sealed record PaymentOperationResult(
    int StatusCode,
    PaymentResponse? Payment = null,
    ApiError? Error = null);
