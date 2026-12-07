# DawnSample Payments API

A small, local ASP.NET Core API for exercising payment fee, limit, and rounding rules. It calculates a payment breakdown only: it does not charge a card, persist payments, or connect to a processor.

## Requirements

- .NET 10 SDK for macOS x64 (Intel). Microsoft's current .NET 10 support matrix lists macOS 14 Sonoma and newer; check the machine's macOS version before installing the SDK.
- Visual Studio Code. The included `.vscode` files provide a build task and a launch configuration when the C# extension is installed.

## Run from VS Code on Mac Intel

1. Open the `DawnSample` folder in VS Code.
2. Open **Terminal → New Terminal**.
3. Run:

   ```sh
   dotnet run --project src/Payments.Api/Payments.Api.csproj
   ```

The API listens at `http://localhost:5000`. Check `http://localhost:5000/health` for a health response. Press `Ctrl+C` in the integrated terminal to stop it. Alternatively, select **Run and Debug → Launch Payments API**.

## Payment rules

The local sample merchant is `demo-merchant`. Its configuration is in `src/Payments.Api/appsettings.json`:

- Currency: EUR
- Fee rate: 1% of the normalized amount
- Maximum payment amount: EUR 1,000.00
- Normalize the submitted amount to two decimals using midpoint rounding away from zero before checking the limit or calculating the fee.
- Round the fee to two decimals using midpoint rounding away from zero.
- Calculate `netAmount = amount - fee`, so `amount = fee + netAmount` exactly to the cent.

Requests with a non-positive amount are rejected with `400`. Unknown merchants receive `404`. An amount over the configured per-payment limit receives `422`.

## Endpoints

| Method | Path | Purpose |
| --- | --- | --- |
| `GET` | `/health` | Local health check |
| `GET` | `/api/merchants/{merchantId}/payment-rules` | Read the sample merchant's fee, currency, rounding, and limit rules |
| `POST` | `/api/payments` | Calculate a payment breakdown |

Example request:

```sh
curl -X POST http://localhost:5000/api/payments \
  -H 'Content-Type: application/json' \
  -d '{"merchantId":"demo-merchant","amount":0.50}'
```

At the default 1% fee rate, an amount of `0.50` produces a fee of `0.01` because the unrounded fee is exactly half a cent and the rule is half away from zero.

## OpenAPI and Bruno

Import the repository's `openapi.yaml` file into Bruno. It documents both the rules endpoint and the payment endpoint, including success and error responses.

## Tests

The repository includes xUnit unit tests for the half-cent fee, amounts with more than two decimals, limit boundaries, validation, and the cent-level amount invariant. To run them:

```sh
dotnet test tests/Payments.Api.Tests/Payments.Api.Tests.csproj
```

No database, API key, or external payment service is required.
