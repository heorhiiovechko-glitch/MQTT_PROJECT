// Convenience wrapper around SecurityKeyCeremony for sensitive actions.
// Performs step-up authentication first, then runs the actual work.

import { SecurityKeyCeremony } from "./SecurityKeyCeremony";
import { useAuth } from "@/contexts/AuthContext";

export type StepUpDialogProps = {
  open: boolean;
  title: string;
  subtitle?: string;
  onConfirmed: () => Promise<void>;
  onClose: () => void;
};

export function StepUpDialog({
  open,
  title,
  subtitle,
  onConfirmed,
  onClose,
}: StepUpDialogProps) {
  const { stepUp } = useAuth();

  async function run() {
    const ok = await stepUp();
    if (!ok) throw new Error("Step-up verification failed.");
    await onConfirmed();
  }

  return (
    <SecurityKeyCeremony
      open={open}
      title={title}
      subtitle={subtitle}
      onConfirm={run}
      onClose={onClose}
    />
  );
}
