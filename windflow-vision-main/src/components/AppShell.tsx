import { type ReactNode, useMemo, useState } from "react";
import {
  Box,
  Button,
  Drawer,
  List,
  ListItemButton,
  ListItemIcon,
  ListItemText,
  Typography,
  IconButton,
  Tooltip,
  Chip,
  Avatar,
  Stack,
  useMediaQuery,
  useTheme,
} from "@mui/material";
import { Link, useRouterState } from "@tanstack/react-router";
import DashboardRoundedIcon from "@mui/icons-material/DashboardRounded";
import CycloneIcon from '@mui/icons-material/Cyclone';
import InsightsRoundedIcon from "@mui/icons-material/InsightsRounded";
import BoltRoundedIcon from "@mui/icons-material/BoltRounded";
import NotificationsActiveRoundedIcon from "@mui/icons-material/NotificationsActiveRounded";
import CloudRoundedIcon from "@mui/icons-material/CloudRounded";
import DescriptionRoundedIcon from "@mui/icons-material/DescriptionRounded";
import BuildRoundedIcon from "@mui/icons-material/BuildRounded";
import SettingsRoundedIcon from "@mui/icons-material/SettingsRounded";
import MenuRoundedIcon from "@mui/icons-material/MenuRounded";
import LightModeRoundedIcon from "@mui/icons-material/LightModeRounded";
import DarkModeRoundedIcon from "@mui/icons-material/DarkModeRounded";
import FiberManualRecordIcon from "@mui/icons-material/FiberManualRecord";
import VerifiedUserRoundedIcon from "@mui/icons-material/VerifiedUserRounded";
import LogoutRoundedIcon from "@mui/icons-material/LogoutRounded";
import ShieldOutlinedIcon from "@mui/icons-material/ShieldOutlined";
import GavelRoundedIcon from "@mui/icons-material/GavelRounded";
import DevicesRoundedIcon from "@mui/icons-material/DevicesRounded";
import HandymanRoundedIcon from "@mui/icons-material/HandymanRounded";
import WarningAmberRoundedIcon from "@mui/icons-material/WarningAmberRounded";
import PeopleAltRoundedIcon from "@mui/icons-material/PeopleAltRounded";
import KeyRoundedIcon from "@mui/icons-material/KeyRounded";
import { NotificationBell } from "@/components/auth/NotificationBell";
import { useThemeMode } from "@/contexts/ThemeModeContext";
import { useAuth } from "@/contexts/AuthContext";
import { ROLE_LABELS, userHasPermission } from "@/features/auth/policies";
import type { Permission } from "@/features/auth/types";
import { DemoControls } from "@/components/auth/DemoControls";

type NavItem = {
  to: string;
  label: string;
  icon: ReactNode;
  // If set, only render when current user has this permission.
  requirePermission?: Permission;
};

const NAV: ReadonlyArray<NavItem> = [
  { to: "/", label: "Overview", icon: <DashboardRoundedIcon /> },
  { to: "/turbines", label: "Turbines", icon: <CycloneIcon /> },
  { to: "/performance", label: "Performance", icon: <InsightsRoundedIcon /> },
  { to: "/energy", label: "Energy", icon: <BoltRoundedIcon /> },
  { to: "/alarms", label: "Alarms", icon: <NotificationsActiveRoundedIcon /> },
  { to: "/weather", label: "Weather", icon: <CloudRoundedIcon /> },
  { to: "/reports", label: "Reports", icon: <DescriptionRoundedIcon /> },
  { to: "/maintenance", label: "Maintenance", icon: <BuildRoundedIcon /> },
  { to: "/approvals", label: "Approvals", icon: <GavelRoundedIcon />, requirePermission: "command.request.high_impact" },
  { to: "/users", label: "Users", icon: <PeopleAltRoundedIcon />, requirePermission: "user.read" },
  { to: "/roles", label: "Roles", icon: <KeyRoundedIcon /> },
  { to: "/sessions", label: "Sessions", icon: <DevicesRoundedIcon />, requirePermission: "session.read" },
  { to: "/vendor-access", label: "Vendor Access", icon: <HandymanRoundedIcon />, requirePermission: "vendor.access.activate" },
  { to: "/audit", label: "Audit Trail", icon: <ShieldOutlinedIcon />, requirePermission: "audit.read" },
  { to: "/settings", label: "Settings", icon: <SettingsRoundedIcon /> },
];

const DRAWER_W = 248;
const DRAWER_W_COLLAPSED = 72;
const COLLAPSE_KEY = "windflow-sidebar-collapsed";
const DRAWER_TRANSITION = "260ms cubic-bezier(0.4, 0, 0.2, 1)";

function SidebarContent({
  pathname,
  onNav,
  collapsed,
  onToggleCollapse,
  navItems,
}: {
  pathname: string;
  onNav?: () => void;
  collapsed: boolean;
  onToggleCollapse?: () => void;
  navItems: ReadonlyArray<NavItem>;
}) {
  const theme = useTheme();
  const isDark = theme.palette.mode === "dark";

  return (
    <Box sx={{ height: "100%", display: "flex", flexDirection: "column", p: 1.5 }}>
      <Tooltip
        title={collapsed ? "Expand sidebar" : "Collapse sidebar"}
        placement="right"
        disableInteractive
      >
        <Box
          onClick={onToggleCollapse}
          sx={{
            display: "flex",
            alignItems: "center",
            gap: collapsed ? 0 : 1.5,
            px: collapsed ? 0 : 1,
            py: 1.5,
            cursor: onToggleCollapse ? "pointer" : "default",
            borderRadius: "6px",
            justifyContent: collapsed ? "center" : "flex-start",
            transition: `background-color 140ms ease, padding ${DRAWER_TRANSITION}, gap ${DRAWER_TRANSITION}`,
            "&:hover": onToggleCollapse
              ? {
                  backgroundColor: isDark
                    ? "rgba(226,232,240,0.04)"
                    : "rgba(15,23,42,0.03)",
                }
              : undefined,
          }}
        >
          <Box
            sx={{
              width: 32,
              height: 32,
              borderRadius: "6px",
              backgroundColor: "primary.main",
              display: "grid",
              placeItems: "center",
              flexShrink: 0,
            }}
          >
            <CycloneIcon sx={{ color: "primary.contrastText", fontSize: 20 }} />
          </Box>
          <Box
            sx={{
              minWidth: 0,
              opacity: collapsed ? 0 : 1,
              maxWidth: collapsed ? 0 : 200,
              overflow: "hidden",
              whiteSpace: "nowrap",
              transition: `opacity ${collapsed ? 80 : 240}ms ease ${collapsed ? 0 : 80}ms, max-width ${DRAWER_TRANSITION}`,
            }}
          >
            <Typography
              variant="subtitle1"
              sx={{ lineHeight: 1.1, fontWeight: 700, letterSpacing: "-0.01em" }}
            >
              Chennai WindOps
            </Typography>
            <Typography
              variant="caption"
              sx={{ color: "text.secondary", fontSize: 11 }}
            >
              Operations
            </Typography>
          </Box>
        </Box>
      </Tooltip>

      <List sx={{ mt: 2, flex: 1 }}>
        {navItems.map((item) => {
          const active = item.to === "/" ? pathname === "/" : pathname.startsWith(item.to);
          const button = (
            <ListItemButton
              key={item.to}
              component={Link}
              to={item.to}
              onClick={onNav}
              sx={{
                borderRadius: "6px",
                mb: 0.25,
                py: 0.85,
                px: collapsed ? 0 : 1.25,
                justifyContent: collapsed ? "center" : "flex-start",
                color: active ? "text.primary" : "text.secondary",
                backgroundColor: active
                  ? isDark
                    ? "rgba(226,232,240,0.06)"
                    : "rgba(15,23,42,0.05)"
                  : "transparent",
                transition: `padding ${DRAWER_TRANSITION}, background-color 140ms ease, color 140ms ease`,
                "&:hover": {
                  backgroundColor: isDark
                    ? "rgba(226,232,240,0.05)"
                    : "rgba(15,23,42,0.04)",
                  color: "text.primary",
                },
              }}
            >
              <ListItemIcon
                sx={{
                  color: active ? "primary.main" : "inherit",
                  minWidth: collapsed ? 0 : 32,
                  justifyContent: "center",
                  transition: `min-width ${DRAWER_TRANSITION}`,
                  "& svg": { fontSize: 20 },
                }}
              >
                {item.icon}
              </ListItemIcon>
              <Box
                sx={{
                  opacity: collapsed ? 0 : 1,
                  maxWidth: collapsed ? 0 : 200,
                  overflow: "hidden",
                  whiteSpace: "nowrap",
                  transition: `opacity ${collapsed ? 80 : 240}ms ease ${collapsed ? 0 : 80}ms, max-width ${DRAWER_TRANSITION}`,
                }}
              >
                <Typography
                  variant="body2"
                  sx={{ fontWeight: active ? 600 : 500, fontSize: 14 }}
                >
                  {item.label}
                </Typography>
              </Box>
            </ListItemButton>
          );
          return collapsed ? (
            <Tooltip
              key={item.to}
              title={item.label}
              placement="right"
              disableInteractive
            >
              {button}
            </Tooltip>
          ) : (
            button
          );
        })}
      </List>

      <Box
        sx={{
          p: collapsed ? 0 : 1.5,
          borderRadius: "6px",
          border: collapsed ? 0 : "1px solid",
          borderColor: "divider",
          opacity: collapsed ? 0 : 1,
          maxHeight: collapsed ? 0 : 200,
          overflow: "hidden",
          transition: `opacity ${collapsed ? 80 : 240}ms ease ${collapsed ? 0 : 80}ms, max-height ${DRAWER_TRANSITION}, padding ${DRAWER_TRANSITION}`,
        }}
      >
        <Stack direction="row" spacing={1} sx={{ alignItems: "center" }}>
          <FiberManualRecordIcon sx={{ color: "success.main", fontSize: 10 }} />
          <Typography variant="body2" sx={{ fontWeight: 600, fontSize: 13 }}>
            All systems nominal
          </Typography>
        </Stack>
        <Typography variant="caption" sx={{ color: "text.secondary", fontSize: 11.5 }}>
          No active alarms.
        </Typography>
      </Box>
    </Box>
  );
}

export function AppShell({ children }: { children: ReactNode }) {
  const theme = useTheme();
  const isMobile = useMediaQuery(theme.breakpoints.down("md"));
  const [open, setOpen] = useState(false);
  const [collapsed, setCollapsed] = useState<boolean>(() => {
    if (typeof window === "undefined") return false;
    return window.localStorage.getItem(COLLAPSE_KEY) === "1";
  });
  const pathname = useRouterState({ select: (s) => s.location.pathname });
  const { mode, toggle } = useThemeMode();
  const isDark = mode === "dark";
  const { user, session, signOut, adapter, refresh } = useAuth();
  const isBreakGlass = session?.assurance === "break_glass";

  const navItems = useMemo(
    () =>
      NAV.filter(
        (n) => !n.requirePermission || (user && userHasPermission(user, n.requirePermission)),
      ),
    [user],
  );

  const primaryRole = user?.roles[0];
  const assuranceLabel =
    session?.assurance === "break_glass"
      ? "Break-glass"
      : session?.assurance === "step_up"
        ? "Step-up active"
        : session?.assurance === "temporary"
          ? "Temporary access"
          : "Hardware key verified";

  const handleToggleCollapse = () => {
    setCollapsed((prev) => {
      const next = !prev;
      if (typeof window !== "undefined") {
        window.localStorage.setItem(COLLAPSE_KEY, next ? "1" : "0");
      }
      return next;
    });
  };

  const drawerBg = isDark ? "#0F141C" : "#FFFFFF";
  const desktopWidth = collapsed ? DRAWER_W_COLLAPSED : DRAWER_W;

  return (
    <Box sx={{ display: "flex", minHeight: "100vh" }}>
      {isMobile ? (
        <Drawer
          open={open}
          onClose={() => setOpen(false)}
          slotProps={{
            paper: {
              sx: {
                width: DRAWER_W,
                backgroundColor: drawerBg,
                borderRight: "1px solid",
                borderColor: "divider",
              },
            },
          }}
        >
          <SidebarContent
            pathname={pathname}
            onNav={() => setOpen(false)}
            collapsed={false}
            navItems={navItems}
          />
        </Drawer>
      ) : (
        <Drawer
          variant="permanent"
          slotProps={{
            paper: {
              sx: {
                width: desktopWidth,
                backgroundColor: drawerBg,
                borderRight: "1px solid",
                borderColor: "divider",
                overflowX: "hidden",
                transition: `width ${DRAWER_TRANSITION}`,
              },
            },
          }}
          sx={{
            width: desktopWidth,
            flexShrink: 0,
            transition: `width ${DRAWER_TRANSITION}`,
          }}
        >
          <SidebarContent
            pathname={pathname}
            collapsed={collapsed}
            onToggleCollapse={handleToggleCollapse}
            navItems={navItems}
          />
        </Drawer>
      )}

      <Box component="main" sx={{ flex: 1, minWidth: 0 }}>
        <Stack
          direction="row"
          sx={{
            alignItems: "center",
            justifyContent: "space-between",
            px: { xs: 2, sm: 2.5, md: 3 },
            py: 1.25,
            minHeight: 56,
            borderBottom: "1px solid",
            borderColor: "divider",
            backgroundColor: "background.default",
            position: "sticky",
            top: 0,
            zIndex: 10,
          }}
        >
          <Stack direction="row" spacing={1.5} sx={{ alignItems: "center", minWidth: 0 }}>
            {isMobile && (
              <IconButton onClick={() => setOpen(true)} size="small">
                <MenuRoundedIcon />
              </IconButton>
            )}
            <Chip
              size="small"
              variant="outlined"
              icon={
                <FiberManualRecordIcon
                  sx={{ fontSize: 8, color: "success.main !important" }}
                />
              }
              label="Live"
              sx={{ fontWeight: 500 }}
            />
            <Typography
              variant="body2"
              sx={{
                color: "text.secondary",
                display: { xs: "none", md: "block" },
                whiteSpace: "nowrap",
              }}
            >
              {new Date().toLocaleDateString("en-US", {
                weekday: "long",
                month: "long",
                day: "numeric",
              })}
            </Typography>
          </Stack>

          <Stack direction="row" spacing={{ xs: 0.5, sm: 1 }} sx={{ alignItems: "center", flexShrink: 0 }}>
            {user && (
              <Chip
                size="small"
                variant="outlined"
                icon={<VerifiedUserRoundedIcon sx={{ fontSize: 14 }} />}
                label={assuranceLabel}
                color={session?.assurance === "break_glass" ? "warning" : "default"}
                sx={{ fontWeight: 500, display: { xs: "none", lg: "inline-flex" } }}
              />
            )}
            <DemoControls />
            <NotificationBell />
            <Tooltip title={isDark ? "Switch to light mode" : "Switch to dark mode"}>
              <IconButton onClick={toggle} size="small">
                {isDark ? <LightModeRoundedIcon fontSize="small" /> : <DarkModeRoundedIcon fontSize="small" />}
              </IconButton>
            </Tooltip>
            {user && (
              <Stack
                direction="row"
                spacing={1}
                alignItems="center"
                sx={{ pl: { xs: 0.5, sm: 1.25 }, ml: { xs: 0.25, sm: 0.5 }, borderLeft: 1, borderColor: "divider" }}
              >
                <Avatar
                  sx={{
                    width: 30,
                    height: 30,
                    fontSize: 12,
                    fontWeight: 700,
                    backgroundColor: "primary.main",
                    color: "primary.contrastText",
                  }}
                >
                  {initials(user.displayName)}
                </Avatar>
                <Box sx={{ display: { xs: "none", md: "block" }, minWidth: 0, lineHeight: 1.1 }}>
                  <Typography variant="body2" sx={{ fontWeight: 600, lineHeight: 1.1, whiteSpace: "nowrap" }}>
                    {user.displayName}
                  </Typography>
                  <Typography variant="caption" sx={{ color: "text.secondary", fontSize: 11, whiteSpace: "nowrap" }}>
                    {primaryRole ? ROLE_LABELS[primaryRole] : ""}
                  </Typography>
                </Box>
                <Tooltip title="Sign out">
                  <IconButton size="small" onClick={() => void signOut()}>
                    <LogoutRoundedIcon fontSize="small" />
                  </IconButton>
                </Tooltip>
              </Stack>
            )}
          </Stack>
        </Stack>

        <Box sx={{ px: { xs: 2, sm: 2.5, md: 3 }, py: { xs: 2, sm: 2.5, md: 3 }, maxWidth: 1600, mx: "auto" }}>
          {isBreakGlass && (
            <Box
              sx={{
                mb: 1.5,
                px: 2,
                py: 1,
                borderRadius: "6px",
                border: "1px solid",
                borderColor: "warning.main",
                backgroundColor: (t) =>
                  t.palette.mode === "dark"
                    ? "rgba(245,158,11,0.10)"
                    : "rgba(245,158,11,0.08)",
                display: "flex",
                alignItems: "center",
                gap: 1.5,
                justifyContent: "space-between",
                flexWrap: "wrap",
              }}
            >
              <Stack direction="row" spacing={1} alignItems="center">
                <WarningAmberRoundedIcon color="warning" fontSize="small" />
                <Typography variant="body2" sx={{ fontWeight: 600 }}>
                  Break-glass session active — all activity is logged. Emergency
                  credentials must be rotated after use.
                </Typography>
              </Stack>
              <Button
                size="small"
                variant="contained"
                color="warning"
                onClick={async () => {
                  await adapter.endBreakGlassSession();
                  await refresh();
                }}
              >
                End emergency session
              </Button>
            </Box>
          )}
          {children}
        </Box>
      </Box>
    </Box>
  );
}

function initials(name: string): string {
  const parts = name.trim().split(/\s+/);
  if (parts.length === 0) return "?";
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase();
  return (parts[0][0] + parts[parts.length - 1][0]).toUpperCase();
}
