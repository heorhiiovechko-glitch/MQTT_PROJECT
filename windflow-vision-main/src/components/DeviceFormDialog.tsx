import { useEffect, useMemo, useState } from "react";
import {
  Alert,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  MenuItem,
  Stack,
  TextField,
  Typography,
} from "@mui/material";
import {
  hasWindopsApi,
  windopsApi,
  type RegisterTurbineInput,
  type RegisterTurbineResult,
} from "@/lib/windops-api";
import type { Turbine } from "@/lib/data";

const MODEL_TYPES = [
  { value: 1, label: "Type 1 — WTV" },
  { value: 11, label: "Type 11 — WTS" },
];

type FormState = {
  customerName: string;
  name: string;
  idNumber: string;
  imei: string;
  modelType: number;
  lat: string;
  lng: string;
  mqttPassword: string;
  autoPassword: boolean;
  provisionMqtt: boolean;
};

const DEFAULT_FORM: FormState = {
  customerName: "Demo Customer",
  name: "",
  idNumber: "",
  imei: "",
  modelType: 11,
  lat: "8.4",
  lng: "77.65",
  mqttPassword: "",
  autoPassword: true,
  provisionMqtt: true,
};

function suggestedPassword(name: string): string {
  const slug = name.replace(/[^a-zA-Z0-9]/g, "").toUpperCase().slice(0, 12) || "DEVICE";
  return `WindOps_${slug}_2026!`;
}

function turbineToForm(t: Turbine): FormState {
  return {
    customerName: "Demo Customer",
    name: t.name,
    idNumber: t.id_number ?? "",
    imei: t.imei ?? "",
    modelType: t.model_type ?? 11,
    lat: String(t.lat ?? 0),
    lng: String(t.lng ?? 0),
    mqttPassword: "",
    autoPassword: true,
    provisionMqtt: true,
  };
}

export type DeviceFormDialogProps = {
  open: boolean;
  mode: "create" | "edit";
  turbine?: Turbine | null;
  onClose: () => void;
  onSaved?: () => void;
};

export function DeviceFormDialog({ open, mode, turbine, onClose, onSaved }: DeviceFormDialogProps) {
  const [form, setForm] = useState<FormState>(DEFAULT_FORM);
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [result, setResult] = useState<RegisterTurbineResult | null>(null);

  useEffect(() => {
    if (!open) return;
    setError(null);
    setResult(null);
    setSubmitting(false);
    setForm(mode === "edit" && turbine ? turbineToForm(turbine) : DEFAULT_FORM);
  }, [open, mode, turbine]);

  const previewPassword = useMemo(
    () => (form.autoPassword ? suggestedPassword(form.name) : form.mqttPassword),
    [form.autoPassword, form.mqttPassword, form.name],
  );

  function update<K extends keyof FormState>(key: K, value: FormState[K]) {
    setForm((prev) => ({ ...prev, [key]: value }));
  }

  function buildPayload(): RegisterTurbineInput {
    return {
      customerName: form.customerName.trim(),
      imei: form.imei.trim(),
      name: form.name.trim(),
      modelType: form.modelType,
      lat: Number(form.lat) || 0,
      lng: Number(form.lng) || 0,
      idNumber: form.idNumber.trim() || undefined,
      mqttPassword: form.autoPassword ? undefined : form.mqttPassword.trim(),
      provisionMqtt: form.provisionMqtt,
    };
  }

  async function handleSubmit() {
    if (!hasWindopsApi()) {
      setError("WindOps API is not configured.");
      return;
    }
    if (!/^\d{15}$/.test(form.imei.trim())) {
      setError("IMEI must be exactly 15 digits.");
      return;
    }
    if (!form.name.trim()) {
      setError("Device name is required.");
      return;
    }

    setError(null);
    setSubmitting(true);
    try {
      const payload = buildPayload();
      const res =
        mode === "edit" && turbine
          ? await windopsApi.updateTurbine(turbine.id, payload)
          : await windopsApi.registerTurbine(payload);
      setResult(res);
      onSaved?.();
    } catch (e) {
      setError(e instanceof Error ? e.message : "Save failed.");
    } finally {
      setSubmitting(false);
    }
  }

  async function copyCredentials() {
    if (!result) return;
    const text = [
      `Device: ${form.name}`,
      `IMEI: ${result.imei}`,
      `Broker: mqtts://103.38.50.172:8883`,
      `Username: ${result.mqttUsername}`,
      `Password: ${result.mqttPassword}`,
      `Telemetry: ${result.mqttTopicTelemetry}`,
    ].join("\n");
    await navigator.clipboard.writeText(text);
  }

  const title = mode === "edit" ? "Edit device" : "Register device";

  return (
    <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>{result ? `${title} — saved` : title}</DialogTitle>
      <DialogContent>
        {result ? (
          <Stack spacing={2} sx={{ pt: 0.5 }}>
            <Alert severity={result.emqxProvisioned ? "success" : "warning"}>
              Database updated.
              {result.emqxProvisioned ? " EMQX user provisioned." : " EMQX not provisioned — check server EMQX_API_URL."}
            </Alert>
            {result.mqttPassword && (
              <Typography variant="body2" sx={{ fontFamily: "monospace" }}>
                {result.mqttUsername} / {result.mqttPassword}
              </Typography>
            )}
          </Stack>
        ) : (
          <Stack spacing={2} sx={{ pt: 0.5 }}>
            {error && <Alert severity="error">{error}</Alert>}
            <TextField
              label="Customer"
              value={form.customerName}
              onChange={(e) => update("customerName", e.target.value)}
              fullWidth
              required
            />
            <Stack direction={{ xs: "column", sm: "row" }} spacing={2}>
              <TextField
                label="Device name"
                value={form.name}
                onChange={(e) => update("name", e.target.value)}
                fullWidth
                required
              />
              <TextField
                label="ID number"
                value={form.idNumber}
                onChange={(e) => update("idNumber", e.target.value)}
                fullWidth
              />
            </Stack>
            <TextField
              label="IMEI"
              value={form.imei}
              onChange={(e) => update("imei", e.target.value.replace(/\D/g, "").slice(0, 15))}
              fullWidth
              required
            />
            <TextField
              select
              label="Model type"
              value={form.modelType}
              onChange={(e) => update("modelType", Number(e.target.value))}
              fullWidth
            >
              {MODEL_TYPES.map((m) => (
                <MenuItem key={m.value} value={m.value}>
                  {m.label}
                </MenuItem>
              ))}
            </TextField>
            <Stack direction={{ xs: "column", sm: "row" }} spacing={2}>
              <TextField label="Latitude" value={form.lat} onChange={(e) => update("lat", e.target.value)} fullWidth />
              <TextField label="Longitude" value={form.lng} onChange={(e) => update("lng", e.target.value)} fullWidth />
            </Stack>
            <TextField
              select
              label="MQTT password"
              value={form.autoPassword ? "auto" : "custom"}
              onChange={(e) => update("autoPassword", e.target.value === "auto")}
              fullWidth
            >
              <MenuItem value="auto">Auto-generate</MenuItem>
              <MenuItem value="custom">Custom</MenuItem>
            </TextField>
            {!form.autoPassword && (
              <TextField
                label="Custom MQTT password"
                value={form.mqttPassword}
                onChange={(e) => update("mqttPassword", e.target.value)}
                fullWidth
              />
            )}
            {form.autoPassword && (
              <Typography variant="body2" color="text.secondary">
                Password preview: <strong>{previewPassword || "—"}</strong>
              </Typography>
            )}
            <TextField
              select
              label="Sync to EMQX"
              value={form.provisionMqtt ? "yes" : "no"}
              onChange={(e) => update("provisionMqtt", e.target.value === "yes")}
              fullWidth
            >
              <MenuItem value="yes">Yes — provision MQTT user</MenuItem>
              <MenuItem value="no">No — database only</MenuItem>
            </TextField>
          </Stack>
        )}
      </DialogContent>
      <DialogActions sx={{ px: 3, pb: 2 }}>
        {result ? (
          <>
            {result.mqttPassword && (
              <Button onClick={() => void copyCredentials()}>Copy credentials</Button>
            )}
            <Button variant="contained" onClick={onClose}>
              Done
            </Button>
          </>
        ) : (
          <>
            <Button onClick={onClose}>Cancel</Button>
            <Button variant="contained" onClick={() => void handleSubmit()} disabled={submitting}>
              {submitting ? "Saving…" : mode === "edit" ? "Save changes" : "Register device"}
            </Button>
          </>
        )}
      </DialogActions>
    </Dialog>
  );
}
