import { config } from "./config.js";

function buildSmsUrl(mobile: string, message: string): string {
  let url = config.smsApiUrl;
  url = url.replace("{mobile}", encodeURIComponent(mobile));
  url = url.replace("{message}", encodeURIComponent(message));
  url = url.replace("{sender}", encodeURIComponent(config.smsSenderId));
  url = url.replace("{apikey}", encodeURIComponent(config.smsApiKey));
  url = url.replace("{clientid}", encodeURIComponent(config.smsClientId));
  return url;
}

export async function sendSmsAlert(mobile: string, message: string): Promise<boolean> {
  if (!config.smsEnabled || !config.smsApiUrl || !mobile) return false;

  const url = buildSmsUrl(mobile, message);
  const res = await fetch(url, { method: "GET" });
  if (!res.ok) {
    console.warn("[sms] send failed", res.status, await res.text().catch(() => ""));
    return false;
  }
  console.log("[sms] sent to", mobile);
  return true;
}

export async function notifyCriticalAlarm(
  imei: string,
  rawStatus: string,
  mobiles: string[],
): Promise<void> {
  if (!config.smsEnabled || mobiles.length === 0) return;
  const text = `WindOps ALERT IMEI ${imei}: ${rawStatus}`;
  for (const mobile of mobiles) {
    try {
      await sendSmsAlert(mobile, text);
    } catch (err) {
      console.warn("[sms] alert error", err);
    }
  }
}
