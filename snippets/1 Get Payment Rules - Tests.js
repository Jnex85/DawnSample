// Current CSV row in the Runner; undefined for a single Send.
function csvValue(name) {
  const data = bru.runner && bru.runner.iterationData;
  if (!data || typeof data.get !== "function") return undefined;
  const value = data.get(name);
  return value === undefined || value === null ? undefined : String(value);
}

// Decimal-safe conversion of a 2-decimal money value to integer cents.
// Never compare money with fee === amount * rate: JavaScript numbers are binary floating point.
function toCents(value) {
  const text = String(value).trim();
  const match = /^(-?)(\d+)(?:\.(\d{1,2}))?$/.exec(text);
  if (!match) throw new Error(`Not a money value with at most 2 decimals: ${text}`);
  const cents = BigInt(match[2]) * 100n + BigInt((match[3] || "").padEnd(2, "0"));
  return match[1] === "-" ? -cents : cents;
}

const caseId = csvValue("caseId") ?? "manual";
const merchantId = csvValue("merchantId") ?? bru.getEnvVar("merchantId");
const expectedStatus = merchantId === "demo-merchant" ? 200 : 404;
const body = res.getBody();

test(`${caseId}: rules status is ${expectedStatus} for merchant "${merchantId}"`, function () {
  expect(res.getStatus()).to.equal(expectedStatus);
});

if (expectedStatus === 200) {
  const rulesSchema = {
    type: "object",
    required: ["merchantId", "feeRate", "maxPaymentAmount", "currency", "roundingRule", "amountNormalization"],
    properties: {
      merchantId: { type: "string" },
      feeRate: { type: "number", minimum: 0, maximum: 1 },
      maxPaymentAmount: { type: "number", minimum: 0.01 },
      currency: { type: "string", enum: ["EUR"] },
      roundingRule: { type: "string", enum: ["HALF_AWAY_FROM_ZERO"] },
      amountNormalization: { type: "string" }
    }
  };

  test(`${caseId}: rules response matches the OpenAPI schema`, function () {
    expect(body).to.have.jsonSchema(rulesSchema);
  });
  test(`${caseId}: fee rate is 1%, currency EUR, rounding half away from zero`, function () {
    expect(String(body.feeRate)).to.equal("0.01");
    expect(body.currency).to.equal("EUR");
    expect(body.roundingRule).to.equal("HALF_AWAY_FROM_ZERO");
  });
  test(`${caseId}: per-payment limit is exactly 100000 cents`, function () {
    expect(toCents(body.maxPaymentAmount)).to.equal(100000n);
  });
} else {
  test(`${caseId}: unknown merchant returns an ApiError body`, function () {
    expect(body).to.have.jsonSchema({
      type: "object",
      required: ["code", "message"],
      properties: { code: { type: "string" }, message: { type: "string" } }
    });
    expect(body.code).to.equal("merchant_not_found");
  });
}
