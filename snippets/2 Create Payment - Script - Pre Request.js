// Current CSV row in the Runner; undefined for a single Send.
function csvValue(name) {
  const data = bru.runner && bru.runner.iterationData;
  if (!data || typeof data.get !== "function") return undefined;
  const value = data.get(name);
  return value === undefined || value === null ? undefined : String(value);
}

// In the Runner, build the JSON body from the CSV row AS TEXT, so the amount is sent
// exactly as written: a JavaScript number would silently round long decimals.
// For a single Send (no CSV row), the body typed in the Body tab is sent unchanged.
if (csvValue("caseId") !== undefined) {
  const amount = (csvValue("amount") ?? "").trim();
  const amountType = (csvValue("amountType") ?? "").trim() || "number";
  const parts = [`"merchantId": ${JSON.stringify(csvValue("merchantId") ?? "")}`];

  if (amountType === "number") parts.push(`"amount": ${amount}`);
  if (amountType === "string") parts.push(`"amount": ${JSON.stringify(amount)}`);
  if (amountType === "null") parts.push(`"amount": null`);
  // amountType "missing" leaves the amount out of the body.

  const extraCurrency = (csvValue("extraCurrency") ?? "").trim();
  if (extraCurrency) parts.push(`"currency": ${JSON.stringify(extraCurrency)}`);

  req.setBody(`{ ${parts.join(", ")} }`, { raw: true });
}
