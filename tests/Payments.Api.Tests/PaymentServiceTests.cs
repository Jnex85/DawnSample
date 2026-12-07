using Payments.Api;
using Payments.Api.Contracts;
using Xunit;

namespace Payments.Api.Tests;

public sealed class PaymentServiceTests
{
    private static PaymentService CreateService() => new(new PaymentOptions());

    [Fact]
    public void FeeAtAnExactHalfCentRoundsAwayFromZero()
    {
        var result = CreateService().CreatePayment(new CreatePaymentRequest("demo-merchant", 0.50m));

        Assert.Equal(201, result.StatusCode);
        Assert.Equal(0.50m, result.Payment!.Amount);
        Assert.Equal(0.01m, result.Payment.Fee);
        Assert.Equal(0.49m, result.Payment.NetAmount);
    }

    [Fact]
    public void AmountWithMoreThanTwoDecimalsIsNormalizedBeforeFeeCalculation()
    {
        var result = CreateService().CreatePayment(new CreatePaymentRequest("demo-merchant", 1.005m));

        Assert.Equal(201, result.StatusCode);
        Assert.Equal(1.01m, result.Payment!.Amount);
        Assert.Equal(0.01m, result.Payment.Fee);
        Assert.Equal(1.00m, result.Payment.NetAmount);
    }

    [Theory]
    [InlineData(999.99)]
    [InlineData(1000.00)]
    public void AcceptsAmountsAtOrBelowTheMerchantLimit(decimal amount)
    {
        var result = CreateService().CreatePayment(new CreatePaymentRequest("demo-merchant", amount));

        Assert.Equal(201, result.StatusCode);
    }

    [Fact]
    public void RejectsAmountAboveTheMerchantLimit()
    {
        var result = CreateService().CreatePayment(new CreatePaymentRequest("demo-merchant", 1000.01m));

        Assert.Equal(422, result.StatusCode);
        Assert.Equal("payment_limit_exceeded", result.Error!.Code);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void RejectsNonPositiveAmounts(decimal amount)
    {
        var result = CreateService().CreatePayment(new CreatePaymentRequest("demo-merchant", amount));

        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public void RejectsAnAmountThatRoundsToZero()
    {
        var result = CreateService().CreatePayment(new CreatePaymentRequest("demo-merchant", 0.004m));

        Assert.Equal(400, result.StatusCode);
        Assert.Equal("amount_rounds_to_zero", result.Error!.Code);
    }

    [Fact]
    public void AmountEqualsFeePlusNetAmountToTheCent()
    {
        var result = CreateService().CreatePayment(new CreatePaymentRequest("demo-merchant", 19.995m));

        Assert.Equal(201, result.StatusCode);
        Assert.Equal(result.Payment!.Amount, result.Payment.Fee + result.Payment.NetAmount);
    }

    [Fact]
    public void RejectsUnknownMerchants()
    {
        var result = CreateService().CreatePayment(new CreatePaymentRequest("unknown", 10.00m));

        Assert.Equal(404, result.StatusCode);
        Assert.Equal("merchant_not_found", result.Error!.Code);
    }
}
