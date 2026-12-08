using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Payments.Api.Contracts;

/// <summary>
/// Reads the payment amount from the raw JSON text instead of letting System.Text.Json
/// parse it straight into a decimal.
/// - Only JSON numbers are accepted (a string such as "10.00" is rejected) - fixes D2.
/// - Digits after the third decimal are dropped before parsing. Half-away-from-zero rounding
///   to cents depends only on the third decimal, so this keeps the correct result and avoids
///   the double rounding of very long decimals (10.00499...9 -> 10.01) - fixes D4.
/// - Numbers too large for a decimal become decimal.MaxValue / MinValue, so the normal
///   limit and positive-amount checks answer with an ApiError - part of D3.
/// </summary>
public sealed class AmountJsonConverter : JsonConverter<decimal>
{
    public override decimal Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.Number)
        {
            throw new JsonException("amount must be a JSON number.");
        }

        var text = reader.HasValueSequence
            ? System.Text.Encoding.UTF8.GetString(System.Buffers.BuffersExtensions.ToArray(reader.ValueSequence))
            : System.Text.Encoding.UTF8.GetString(reader.ValueSpan);

        if (text.Contains('e') || text.Contains('E'))
        {
            var value = double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
            if (value >= (double)decimal.MaxValue) return decimal.MaxValue;
            if (value <= (double)decimal.MinValue) return decimal.MinValue;
            return decimal.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        var dot = text.IndexOf('.');
        if (dot >= 0 && text.Length - dot - 1 > 3)
        {
            text = text[..(dot + 4)];
        }

        return decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount)
            ? amount
            : text.StartsWith('-') ? decimal.MinValue : decimal.MaxValue;
    }

    public override void Write(Utf8JsonWriter writer, decimal value, JsonSerializerOptions options) =>
        writer.WriteNumberValue(value);
}
