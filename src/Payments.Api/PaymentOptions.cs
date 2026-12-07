namespace Payments.Api;

public sealed class PaymentOptions
{
    public const string SectionName = "PaymentRules";

    public string[] MerchantIds { get; set; } = ["demo-merchant"];
    public decimal FeeRate { get; set; } = 0.01m;
    public decimal MaxPaymentAmount { get; set; } = 1000.00m;
    public string Currency { get; set; } = "EUR";
}
