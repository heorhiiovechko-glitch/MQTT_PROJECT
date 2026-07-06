// Topbar bell — persistent feed so important notices aren't lost when a toast
// dismisses.

import { useState } from "react";
import {
  Badge,
  Box,
  Divider,
  IconButton,
  Menu,
  Stack,
  Typography,
  Button,
  Alert,
} from "@mui/material";
import NotificationsNoneRoundedIcon from "@mui/icons-material/NotificationsNoneRounded";
import { useNotify } from "@/contexts/NotificationContext";

export function NotificationBell() {
  const { feed, dismiss, clear } = useNotify();
  const [anchor, setAnchor] = useState<HTMLElement | null>(null);
  return (
    <>
      <IconButton size="small" onClick={(e) => setAnchor(e.currentTarget)}>
        <Badge badgeContent={feed.length} color="warning" max={9}>
          <NotificationsNoneRoundedIcon fontSize="small" />
        </Badge>
      </IconButton>
      <Menu
        anchorEl={anchor}
        open={!!anchor}
        onClose={() => setAnchor(null)}
        slotProps={{ paper: { sx: { width: 360, maxHeight: 460 } } }}
      >
        <Stack direction="row" alignItems="center" justifyContent="space-between" sx={{ px: 2, py: 1 }}>
          <Typography variant="caption" sx={{ color: "text.secondary", textTransform: "uppercase", letterSpacing: "0.06em", fontSize: 10.5 }}>
            Notifications
          </Typography>
          {feed.length > 0 && (
            <Button size="small" onClick={clear}>
              Clear
            </Button>
          )}
        </Stack>
        <Divider />
        {feed.length === 0 ? (
          <Box sx={{ px: 2, py: 3 }}>
            <Typography variant="body2" sx={{ color: "text.secondary", fontSize: 13 }}>
              No notifications.
            </Typography>
          </Box>
        ) : (
          <Stack sx={{ p: 1 }} spacing={0.75}>
            {feed.map((n) => (
              <Alert
                key={n.id}
                severity={n.severity}
                variant="outlined"
                onClose={() => dismiss(n.id)}
                sx={{ fontSize: 12.5, py: 0.25 }}
              >
                <Box>
                  <Typography variant="body2" sx={{ fontWeight: 500, fontSize: 13 }}>
                    {n.message}
                  </Typography>
                  <Typography variant="caption" sx={{ color: "text.secondary", fontSize: 11 }}>
                    {new Date(n.createdAt).toLocaleTimeString()}
                  </Typography>
                </Box>
              </Alert>
            ))}
          </Stack>
        )}
      </Menu>
    </>
  );
}
