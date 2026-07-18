import { useState } from "react";
import { Button } from "@mui/material";
import AddRoundedIcon from "@mui/icons-material/AddRounded";
import { DeviceFormDialog } from "@/components/DeviceFormDialog";

export function RegisterDeviceButton({ onRegistered }: { onRegistered?: () => void }) {
  const [open, setOpen] = useState(false);
  return (
    <>
      <Button variant="contained" startIcon={<AddRoundedIcon />} onClick={() => setOpen(true)}>
        Register device
      </Button>
      <DeviceFormDialog
        open={open}
        mode="create"
        onClose={() => setOpen(false)}
        onSaved={onRegistered}
      />
    </>
  );
}
