import { createServer } from "node:net";
import { createRequire } from "node:module";
import { config } from "./config.js";

const require = createRequire(import.meta.url);
const { createBroker } = require("aedes") as { createBroker: () => { handle: (stream: unknown) => void } };

export function startEmbeddedBroker(): Promise<void> {
  if (process.env.EMBEDDED_MQTT !== "true") {
    return Promise.resolve();
  }

  const broker = createBroker();
  const port = Number(process.env.EMBEDDED_MQTT_PORT ?? 1883);

  return new Promise((resolve, reject) => {
    const server = createServer(broker.handle);
    server.listen(port, "0.0.0.0", () => {
      console.log(`[mqtt] embedded broker listening on 0.0.0.0:${port}`);
      resolve();
    });
    server.on("error", reject);
  });
}
