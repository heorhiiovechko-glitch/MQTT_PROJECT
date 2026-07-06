// Subtle role-switcher in the topbar. Hidden behind a small icon button so
// the production UI doesn't broadcast that it's a demo.

import { useState } from "react";
import {
  Box,
  Divider,
  IconButton,
  Menu,
  MenuItem,
  Stack,
  Tooltip,
  Typography,
} from "@mui/material";
import SwapHorizRoundedIcon from "@mui/icons-material/SwapHorizRounded";
import { useAuth } from "@/contexts/AuthContext";
import { ROLE_LABELS } from "@/features/auth/policies";

const SWITCHABLE_USERNAMES = [
  "viewer.demo",
  "operator.demo",
  "senior.operator.demo",
  "engineer.demo",
  "identity.admin.demo",
  "security.admin.demo",
  "auditor.demo",
  "vendor.demo",
];

export function DemoControls() {
  const { users, user, switchDemoUser } = useAuth();
  const [anchor, setAnchor] = useState<HTMLElement | null>(null);

  const switchable = users.filter((u) =>
    SWITCHABLE_USERNAMES.includes(u.username),
  );

  async function pick(username: string) {
    setAnchor(null);
    try {
      await switchDemoUser(username);
    } catch {
      // ignored
    }
  }

  return (
    <>
      <Tooltip title="Switch profile">
        <IconButton
          size="small"
          onClick={(e) => setAnchor(e.currentTarget)}
          aria-label="Switch profile"
        >
          <SwapHorizRoundedIcon fontSize="small" />
        </IconButton>
      </Tooltip>
      <Menu
        anchorEl={anchor}
        open={!!anchor}
        onClose={() => setAnchor(null)}
        slotProps={{ paper: { sx: { minWidth: 260 } } }}
      >
        <Box sx={{ px: 2, py: 1 }}>
          <Typography
            variant="caption"
            sx={{
              color: "text.secondary",
              textTransform: "uppercase",
              letterSpacing: "0.06em",
              fontSize: 10.5,
            }}
          >
            Switch profile
          </Typography>
        </Box>
        <Divider />
        {switchable.map((u) => {
          const active = u.id === user?.id;
          return (
            <MenuItem key={u.id} onClick={() => pick(u.username)} selected={active}>
              <Stack sx={{ minWidth: 0 }}>
                <Typography variant="body2" sx={{ fontWeight: 600 }}>
                  {u.displayName}
                </Typography>
                <Typography
                  variant="caption"
                  sx={{ color: "text.secondary", fontSize: 11 }}
                >
                  {ROLE_LABELS[u.roles[0]]}
                </Typography>
              </Stack>
            </MenuItem>
          );
        })}
      </Menu>
    </>
  );
}
