import mqtt from "mqtt";

const broker = process.env.MQTT_URL ?? "mqtt://127.0.0.1:1883";
const imei = process.env.SAMPLE_IMEI ?? "860123456789001";
const modelType = Number(process.env.SAMPLE_MODEL_TYPE ?? 1);

const client = mqtt.connect(broker, {
  username: process.env.MQTT_USERNAME,
  password: process.env.MQTT_PASSWORD,
});

client.on("connect", () => {
  console.log("Sample publisher connected:", broker);
  setInterval(() => {
    const now = new Date();
    const date = now.toISOString().slice(0, 10);
    const time = now.toISOString().slice(11, 19);

    const payload =
      modelType === 11
        ? {
            message_id: `WTS${imei}`,
            device_id: imei,
            model_type: 11,
            project_version: "00001",
            date_f: date,
            time_f: time,
            tag_grpm: 16 + Math.random() * 4,
            tag_rrpm: 18 + Math.random() * 5,
            tag_windspd: 7 + Math.random() * 4,
            tag_power: 700 + Math.random() * 200,
            tag_status: "RUNNING",
            date_s: date,
            time_s: time,
          }
        : {
            message_id: `WTV${imei}`,
            device_id: imei,
            model_type: modelType,
            project_version: "00001",
            date_f: date,
            time_f: time,
            grpm: 16 + Math.random() * 4,
            rrpm: 18 + Math.random() * 5,
            wind_speed: 7 + Math.random() * 4,
            pitch: 10 + Math.random() * 5,
            status: "RUNNING",
            power: 700 + Math.random() * 200,
            ambient_temp: 28 + Math.random() * 3,
            date_s: date,
            time_s: time,
          };

    const topic = `windops/devices/${imei}/telemetry`;
    client.publish(topic, JSON.stringify(payload), { qos: 1 });
    console.log("published", topic, payload.power ?? payload.tag_power);
  }, 1000);
});

client.on("error", (err) => console.error(err));
