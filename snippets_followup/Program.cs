using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http.HttpResults;
using Payments.Api;
using Payments.Api.Contracts;

var builder = WebApplication.CreateBuilder(args);
var paymentOptions = builder.Configuration
    .GetSection(PaymentOptions.SectionName)
    .Get<PaymentOptions>() ?? new PaymentOptions();

builder.Services.AddSingleton(paymentOptions);
builder.Services.AddSingleton<PaymentService>();

// D1: reject JSON fields that are not in the contract (additionalProperties: false).
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow);

// D3: always raise body-binding errors so the middleware below can turn them into an ApiError.
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);

var app = builder.Build();

// D3: an invalid request body returns 400 with the documented ApiError body, never a stack trace.
app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (BadHttpRequestException) when (!context.Response.HasStarted)
    {
        context.Response.Clear();
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        await context.Response.WriteAsJsonAsync(
            new ApiError("invalid_request", "The request body does not match the payment contract."));
    }
});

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
