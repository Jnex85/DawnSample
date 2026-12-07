using Microsoft.AspNetCore.Http.HttpResults;
using Payments.Api;
using Payments.Api.Contracts;

var builder = WebApplication.CreateBuilder(args);
var paymentOptions = builder.Configuration
    .GetSection(PaymentOptions.SectionName)
    .Get<PaymentOptions>() ?? new PaymentOptions();

builder.Services.AddSingleton(paymentOptions);
builder.Services.AddSingleton<PaymentService>();

var app = builder.Build();

app.MapGet("/health", () => TypedResults.Ok(new { status = "ok", service = "DawnSample Payments API" }))
    .WithName("HealthCheck")
    .WithSummary("Check that the local API is running.");

app.MapGet("/api/merchants/{merchantId}/payment-rules", Results<Ok<PaymentRulesResponse>, NotFound<ApiError>> (string merchantId, PaymentService service) =>
    service.GetRules(merchantId) is { } rules
        ? TypedResults.Ok(rules)
        : TypedResults.NotFound(new ApiError("merchant_not_found", "The requested merchant was not found.")))
    .WithName("GetPaymentRules")
    .WithSummary("Get the configured fee and per-payment limit for a merchant.");

app.MapPost("/api/payments", (CreatePaymentRequest request, PaymentService service) =>
    {
        var result = service.CreatePayment(request);
        IResult response = result.StatusCode switch
        {
            StatusCodes.Status201Created => TypedResults.Created($"/api/payments/{result.Payment!.PaymentId}", result.Payment),
            StatusCodes.Status400BadRequest => TypedResults.BadRequest(result.Error!),
            StatusCodes.Status404NotFound => TypedResults.NotFound(result.Error!),
            StatusCodes.Status422UnprocessableEntity => TypedResults.UnprocessableEntity(result.Error!),
            _ => TypedResults.Problem("Unexpected payment result.")
        };
        return response;
    })
    .WithName("CreatePayment")
    .WithSummary("Calculate a payment fee and net amount without charging or persisting a payment.")
    .Accepts<CreatePaymentRequest>("application/json")
    .Produces<PaymentResponse>(StatusCodes.Status201Created)
    .Produces<ApiError>(StatusCodes.Status400BadRequest)
    .Produces<ApiError>(StatusCodes.Status404NotFound)
    .Produces<ApiError>(StatusCodes.Status422UnprocessableEntity);

app.Run();

public partial class Program { }
