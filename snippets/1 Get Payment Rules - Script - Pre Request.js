// Current CSV row in the Runner; undefined for a single Send.
function csvValue(name) {
  const data = bru.runner && bru.runner.iterationData;
  if (!data || typeof data.get !== "function") return undefined;
  const value = data.get(name);
  return value === undefined || value === null ? undefined : String(value);
}

// Merchant from the CSV row, or from the "local" environment for a single Send.
const merchantId = csvValue("merchantId") ?? bru.getEnvVar("merchantId");
bru.setVar("caseMerchantId", encodeURIComponent(merchantId));
