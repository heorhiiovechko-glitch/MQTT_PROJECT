import { startApi } from "./api.js";
import { startIngestion } from "./ingestion.js";
import { pingDb } from "./db.js";
import { startEmbeddedBroker } from "./embedded-broker.js";

async function main() {
  await pingDb();
  console.log("[windops] database connected");
  await startEmbeddedBroker();
  await startIngestion();
  await startApi();
}

main().catch((err) => {
  console.error("[windops] fatal", err);
  process.exit(1);
});
