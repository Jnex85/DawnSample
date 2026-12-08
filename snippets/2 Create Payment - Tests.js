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

const inRunner = csvValue("caseId") !== undefined;
const caseId = inRunner ? csvValue("caseId") : "manual";
const body = res.getBody();
const status = res.getStatus();

// Expectations come from the CSV row; a single Send only checks the contract.
const expectedStatus = inRunner ? Number(csvValue("expectedStatus")) : status;
const expectedErrorCode = inRunner ? (csvValue("expectedErrorCode") ?? "").trim() : "";

if (inRunner) {
  test(`${caseId}: HTTP status is ${expectedStatus}`, function () {
    expect(status).to.equal(expectedStatus);
  });
}

if (expectedStatus === 201) {
  const paymentSchema = {
    type: "object",
    required: ["paymentId", "merchantId", "amount", "fee", "netAmount", "currency", "status"],
    properties: {
      paymentId: { type: "string", format: "uuid" },
      merchantId: { type: "string" },
      amount: { type: "number", minimum: 0.01 },
      fee: { type: "number", minimum: 0 },
      netAmount: { type: "number", minimum: 0 },
      currency: { type: "string", enum: ["EUR"] },
      status: { type: "string", enum: ["approved"] }
    }
  };

  test(`${caseId}: payment response matches the OpenAPI schema`, function () {
    expect(body).to.have.jsonSchema(paymentSchema);
  });
  if (inRunner) {
    test(`${caseId}: amount is ${csvValue("expectedAmountCents")} cents`, function () {
      expect(toCents(body.amount)).to.equal(BigInt(csvValue("expectedAmountCents")));
    });
    test(`${caseId}: fee is ${csvValue("expectedFeeCents")} cents`, function () {
      expect(toCents(body.fee)).to.equal(BigInt(csvValue("expectedFeeCents")));
    });
    test(`${caseId}: net amount is ${csvValue("expectedNetAmountCents")} cents`, function () {
      expect(toCents(body.netAmount)).to.equal(BigInt(csvValue("expectedNetAmountCents")));
    });
  }
  test(`${caseId}: amount equals fee plus net amount to the cent`, function () {
    expect(toCents(body.amount)).to.equal(toCents(body.fee) + toCents(body.netAmount));
  });
} else {
  test(`${caseId}: error body is an ApiError (code and message)`, function () {
    expect(body).to.have.jsonSchema({
      type: "object",
      required: ["code", "message"],
      properties: { code: { type: "string" }, message: { type: "string" } }
    });
  });
  if (expectedErrorCode) {
    test(`${caseId}: error code is ${expectedErrorCode}`, function () {
      expect(body.code).to.equal(expectedErrorCode);
    });
  }
}
