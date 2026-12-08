using System.Text.Json;
using Payments.Api.Contracts;
using Xunit;

namespace Payments.Api.Tests;

public sealed class AmountJsonConverterTests
{
    private static CreatePaymentRequest Read(string json) =>
        JsonSerializer.Deserialize<CreatePaymentRequest>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

    [Fact]
    public void LongDecimalIsNotRoundedTwice()
    {
        var request = Read("""{ "merchantId": "demo-merchant", "amount": 10.00499999999999999999999999999 }""");

        Assert.Equal(10.00m, PaymentService.RoundToCents(request.Amount));
    }

    [Fact]
    public void AmountSentAsStringIsRejected()
    {
        Assert.Throws<JsonException>(() => Read("""{ "merchantId": "demo-merchant", "amount": "10.00" }"""));
    }

    [Fact]
    public void AmountTooLargeForDecimalBecomesMaxValue()
    {
        var request = Read("""{ "merchantId": "demo-merchant", "amount": 1e30 }""");

        Assert.Equal(decimal.MaxValue, request.Amount);
    }
}
