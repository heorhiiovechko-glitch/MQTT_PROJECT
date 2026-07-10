import mqtt from "mqtt";

const broker = process.env.MQTT_URL ?? "mqtt://127.0.0.1:1883";
const modelType = Number(process.env.SAMPLE_MODEL_TYPE ?? 11);
const format = (process.env.SAMPLE_FORMAT ?? "attachment").toLowerCase();
const imei = process.env.SAMPLE_IMEI ?? (modelType === 11 ? "869988016655389" : "860123456789001");
const turbineId = process.env.SAMPLE_TURBINE_ID ?? (modelType === 11 ? "SAN 01" : "V00001");
const intervalMs = Number(process.env.SAMPLE_INTERVAL_MS ?? 1000);

function deviceDate(now) {
  const d = now.getUTCDate().toString().padStart(2, "0");
  const m = (now.getUTCMonth() + 1).toString().padStart(2, "0");
  return `${d}.${m}.${now.getUTCFullYear()}`;
}

function deviceTime(now) {
  return now.toISOString().slice(11, 19);
}

function displayDate(now) {
  return now.toLocaleDateString("en-GB", { day: "2-digit", month: "short", year: "2-digit" }).replace(/ /g, "-");
}

/** All 89 Type 11 tags per Attachment/MQTT_Type11_Specification.md Section 3 */
function buildType11Tags(now) {
  const d = deviceDate(now);
  const t = deviceTime(now);

  return {
    Message_ID: "WTWMD",
    IMEI: imei,
    Date_F: d,
    Time_F: t,
    Project_Version: "WTS",
    ID_Number: turbineId,
    tag_grpm: +(16 + Math.random() * 4).toFixed(1),
    tag_rrpm: +(18 + Math.random() * 5).toFixed(1),
    tag_windspd: +(7 + Math.random() * 4).toFixed(1),
    tag_pitch: +(1 + Math.random() * 2).toFixed(1),
    tag_react: +(10 + Math.random() * 5).toFixed(1),
    tag_date: displayDate(now),
    tag_time: t,
    tag_power: +(700 + Math.random() * 200).toFixed(1),
    tag_status: "Run",
    tag_warning: "",
    tag_prod_kwh: 1250000,
    tag_cons_kwh: 8500,
    tag_prod_kvarh: 42000,
    tag_cons_kvarh: 3100,
    tag_yaw_dir: "CW",
    tag_yaw_angle: 245,
    tag_r_vol: 392.5,
    tag_y_vol: 391.0,
    tag_b_vol: 393.2,
    tag_r_curr: 32.1,
    tag_y_curr: 31.8,
    tag_b_curr: 32.0,
    tag_freq: 49.95,
    tag_pow_factor: 0.92,
    tag_small_g_kwh: 450000,
    tag_big_g_kwh: 800000,
    tag_pow_10_mins: +(150 + Math.random() * 20).toFixed(1),
    tag_wind_10_mins: +(4 + Math.random() * 2).toFixed(1),
    tag_gw_temp: 42.5,
    tag_gv_temp: 41.0,
    tag_gu_temp: 40.5,
    tag_thy_temp: 38.0,
    tag_amb_temp: +(28 + Math.random() * 3).toFixed(1),
    tag_gearbox_temp: 52.0,
    tag_nacl_temp: 35.0,
    tag_gearbox_hss_temp: 48.0,
    tag_cap_pnl_temp: 36.5,
    tag_small_gw_temp: 39.0,
    tag_small_gv_temp: 38.5,
    tag_small_gu_temp: 38.0,
    tag_hub_bear_temp: 44.0,
    tag_fluid_couple_temp: 41.5,
    tag_gen_de_bear_temp: 43.0,
    tag_gen_nde_bear_temp: 42.0,
    tag_hss_otr_temp: 46.0,
    tag_intrnl_temp: 37.0,
    tag_gad_kwh: 400000,
    tag_gam_kwh: 420000,
    tag_gay_kwh: 430000,
    tag_total_hrs: 85000,
    tag_access_hrs: 82000,
    tag_work_hrs: 78000,
    tag_wtg_ok_hrs: 76000,
    tag_grid_ok_hrs: 75500,
    tag_mac_tdy_avblty: 98.5,
    tag_mac_mth_avblty: 97.2,
    tag_mac_yr_avblty: 96.8,
    tag_grid_tdy_avblty: 99.1,
    tag_grid_mth_avblty: 98.0,
    tag_grid_yr_avblty: 97.5,
    tag_capcty_tdy_avblty: 85.2,
    tag_capcty_mth_avblty: 82.1,
    tag_capcty_yr_avblty: 80.5,
    Log_Val: 0.0,
    Acc_Val: 0.0,
    Dummy1: "",
    Dummy2: "",
    Dummy3: "",
    Dummy4: "",
    Dummy5: "",
    Dummy6: "",
    Dummy7: "",
    Dummy8: "",
    Dummy9: "",
    Dummy10: "",
    Dummy11: "",
    Dummy12: "",
    Dummy13: "",
    Dummy14: "",
    Dummy15: "",
    Dummy16: "",
    Date_S: d,
    Time_S: t,
  };
}

/** Attachment/MQTT_Type11_Specification.md Section 3 telemetry envelope */
function buildType11AttachmentTelemetry(now) {
  return {
    schema_version: 1,
    message_type: "telemetry",
    model_type: 11,
    project_version: "WTS",
    device_id: imei,
    turbine_id: turbineId,
    timestamp: {
      utc: now.toISOString(),
      device_date: deviceDate(now),
      device_time: deviceTime(now),
    },
    tags: buildType11Tags(now),
  };
}

function buildAttachmentTelemetry(now) {
  if (modelType === 11) return buildType11AttachmentTelemetry(now);

  return {
    schema_version: 1,
    message_type: "telemetry",
    model_type: modelType,
    project_version: "WTV",
    device_id: imei,
    turbine_id: turbineId,
    timestamp: {
      utc: now.toISOString(),
      device_date: deviceDate(now),
      device_time: deviceTime(now),
    },
    tags: {
      Message_ID: "WTWMD",
      IMEI: imei,
      Date_F: deviceDate(now),
      Time_F: deviceTime(now),
      Project_Version: "WTV",
      ID_Number: turbineId,
      GRPM: +(16 + Math.random() * 4).toFixed(1),
      RRPM: +(18 + Math.random() * 5).toFixed(1),
      WindSpeed: +(7 + Math.random() * 4).toFixed(1),
      Power: +(700 + Math.random() * 200).toFixed(1),
      Status: "Run",
      Ambient_Temp: +(28 + Math.random() * 3).toFixed(1),
      Date_S: deviceDate(now),
      Time_S: deviceTime(now),
    },
  };
}

function buildFlatTelemetry(now) {
  const date = now.toISOString().slice(0, 10);
  const time = now.toISOString().slice(11, 19);

  if (modelType === 11) {
    return {
      device_id: imei,
      model_type: 11,
      project_version: "WTS",
      date_f: date,
      time_f: time,
      ...buildType11Tags(now),
    };
  }

  return {
    message_id: `WTV${imei}`,
    device_id: imei,
    model_type: modelType,
    project_version: "WTV",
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
}

function buildPayload(now) {
  return format === "flat" ? buildFlatTelemetry(now) : buildAttachmentTelemetry(now);
}

function readPower(payload) {
  if (payload.tags) return payload.tags.tag_power ?? payload.tags.Power;
  return payload.tag_power ?? payload.power;
}

const client = mqtt.connect(broker, {
  username: process.env.MQTT_USERNAME || undefined,
  password: process.env.MQTT_PASSWORD || undefined,
});

client.on("connect", () => {
  console.log("Sample publisher connected:", broker);
  console.log("IMEI:", imei, "| model:", modelType, "| format:", format, "| turbine:", turbineId);
  if (modelType === 11 && format === "attachment") {
    const tagCount = Object.keys(buildType11Tags(new Date())).length;
    console.log("Type 11 Attachment tags:", tagCount, "(spec requires 89)");
  }
  setInterval(() => {
    const now = new Date();
    const payload = buildPayload(now);
    const topic = `windops/devices/${imei}/telemetry`;
    client.publish(topic, JSON.stringify(payload), { qos: 1 });
    console.log("published", topic, readPower(payload));
  }, intervalMs);
});

client.on("error", (err) => console.error(err));
