import mqtt, { MqttClient } from "mqtt";
import { config } from "./config.js";
import type { TurbineCommand } from "./scada-commands.js";

let commandClient: MqttClient | null = null;

function commandTopic(imei: string): string {
  return config.mqttTopicCommand.replace("{imei}", imei).replace("+", imei);
}

async function getCommandClient(): Promise<MqttClient> {
  if (commandClient?.connected) return commandClient;

  return new Promise((resolve, reject) => {
    const client = mqtt.connect(config.mqttUrl, {
      username: config.mqttUsername || undefined,
      password: config.mqttPassword || undefined,
      reconnectPeriod: 5000,
    });
    const onError = (err: Error) => {
      client.off("connect", onConnect);
      reject(err);
    };
    const onConnect = () => {
      client.off("error", onError);
      commandClient = client;
      resolve(client);
    };
    client.once("connect", onConnect);
    client.once("error", onError);
  });
}

export async function publishMqttCommand(
  imei: string,
  command: TurbineCommand,
): Promise<{ channel: "mqtt"; topic: string }> {
  const client = await getCommandClient();
  const topic = commandTopic(imei);
  const payload = JSON.stringify({
    command,
    imei,
    ts: new Date().toISOString(),
    source: "windops-api",
  });

  await new Promise<void>((resolve, reject) => {
    client.publish(topic, payload, { qos: 1 }, (err) => (err ? reject(err) : resolve()));
  });

  return { channel: "mqtt", topic };
}
