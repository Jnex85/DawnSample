# DawnSample Payments API — Bruno regression and contract test report

**Status:** Completed — 24 CSV cases run in the Bruno Runner with the CSV data file. 6 cases fail: 4 API defects confirmed; 2 contract gaps recorded.
**Scope:** `GET /api/merchants/{merchantId}/payment-rules`, `POST /api/payments` (OpenAPI `openapi.yaml` v1.0.0). API code not changed in this task.

## Run summary

| Item | Result |
|---|---|
| Runner (24 iterations × Health Check, Get Payment Rules, Create Payment) | 72 requests — 66 passed, 6 failed; tests 185 / 201; assertions 48 / 48 |
| CSV cases | 24 — 18 pass, 6 fail (all on Create Payment) |
| Original boundary cases (fee half-cent, > 2 decimals, limit 999.99 / 1000.00 / 1000.01, zero, negative, unknown merchant) | 17 / 17 pass |
| Invariant `amountCents = feeCents + netAmountCents` | Holds for every 201 response |

Every failure was reproduced with plain `curl` and the same JSON body, so it is not caused by Bruno.

## Defects (API violates the documented contract)

| ID | Case(s) | Expected (contract) | Actual | Impact | Recommended fix |
|---|---|---|---|---|---|
| D1 — High | `unsupported_currency_field` | `CreatePaymentRequest` has `additionalProperties: false` → 400 ApiError | 201, `currency: "EUR"`; the `"currency": "USD"` field is silently ignored | A client that asks for USD gets an approved EUR breakdown: wrong currency, wrong money | Reject unknown members (`JsonUnmappedMemberHandling.Disallow`) and return 400 ApiError, e.g. `unknown_field` |
| D2 — Medium | `amount_sent_as_string` | `amount` is `type: number` → 400 ApiError | 201 for `"amount": "10.00"` | Contract is looser than documented; clients may depend on string amounts that other services reject | Set `JsonNumberHandling.Strict` for the API's JSON options |
| D3 — Medium | `amount_null`, `amount_out_of_decimal_range` | 400 / 422 responses use the `ApiError` schema (`code`, `message`) | 400 `text/plain`; in Development the body is the full exception stack trace | Clients cannot read an error code; internal details leak in Development | Handle body-binding failures (`BadHttpRequestException`) and return ApiError, e.g. `invalid_amount` |
| D4 — Low | `long_decimal_rounds_down`, `long_decimal_at_limit` | Half-away-from-zero on the submitted value: 10.00499…9 → 10.00; 1000.00499…9 → 1000.00 (201) | 10.01 (+1 cent); 1000.00499…9 rejected 422 `payment_limit_exceeded` | Double rounding: `decimal` keeps ~28–29 significant digits, so the value is rounded once while parsing and again to cents | Reject amounts with more than a documented number of decimals (e.g. 6), or parse the raw JSON text before rounding |

## Contract gaps (behaviour not specified — needs a product decision, not a fix)

- **G1 — Missing `amount`** (`amount_missing`, passes): returns 400 `amount_must_be_positive`, because the missing field binds to 0. The contract lists `amount` as required but defines no error codes; a `amount_required` code would be clearer.
- **G2 — Precision and range of `amount`:** the contract does not state the maximum number of decimals or the largest accepted value (D3, D4 depend on it).
- **Observation:** `POST /api/payments` trims spaces in `merchantId`; `GET …/payment-rules` does not (" demo-merchant " → 201 vs 404). Not specified in the contract.

## Recommendation for handover

Do not hand over to the frontend team until D1 is fixed; fix D2–D4 in the next defect-fix task, add error codes and amount precision to `openapi.yaml`, then update the CSV expectations that depend on G1/G2 and rerun this Bruno suite until all 72 requests pass.
