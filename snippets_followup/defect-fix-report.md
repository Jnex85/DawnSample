# DawnSample Payments API — defect fix and Bruno re-run report

**Status:** Fixed and verified — Bruno Runner with `test-data/payment-cases.csv`: 24 iterations, **72 / 72 requests passed** (before the fix: 66 passed, 6 failed). xUnit: 13 / 13 passed.

## Fixes

| Defect | Cause | Fix (file) | Verified by |
|---|---|---|---|
| D1 — unknown `currency: "USD"` ignored, 201 in EUR | Default JSON options skip unknown members | `UnmappedMemberHandling = Disallow` → 400 `invalid_request` (`Program.cs`) | iteration 21 `unsupported_currency_field` → 400 |
| D2 — amount as string `"10.00"` accepted | Web JSON defaults read numbers from strings | `AmountJsonConverter` accepts only JSON numbers (`Contracts/AmountJsonConverter.cs`) | iteration 20 `amount_sent_as_string` → 400 |
| D3 — `null` / invalid body returned plain-text stack trace | Body-binding errors bypassed `ApiError` | Middleware turns `BadHttpRequestException` into ApiError 400 `invalid_request`; `ThrowOnBadRequest = true` (`Program.cs`) | iteration 23 `amount_null` → ApiError |
| D3/G2 — `1e30` returned 400 plain text | Value too large for `decimal` | Converter maps it to `decimal.MaxValue`, so the normal limit check answers 422 `payment_limit_exceeded` | iteration 24 → 422 ApiError |
| D4 — `10.00499…9` became 10.01; `1000.00499…9` rejected | `decimal` parsing rounded the long value before `RoundToCents` (double rounding) | Converter keeps only 3 decimals from the raw JSON text before parsing; half-away-from-zero to cents depends only on the 3rd decimal | iterations 18–19 → 201, 1000 and 100000 cents |

New xUnit tests: `AmountJsonConverterTests` (long decimal not rounded twice, string rejected, out-of-range amount).

## Still open (contract decision, not code)

- **G1:** a missing `amount` still returns 400 `amount_must_be_positive`; add an `amount_required` code to `openapi.yaml` if product wants it.
- Document the new `invalid_request` error code and the 3-decimal precision rule in `openapi.yaml`.

## Handover

All four defects from the Bruno regression report are fixed and verified with the same CSV and collection. The API is ready for the frontend handover; the next task in the chain is the k6 load test.
