#!/usr/bin/env node
// Prints every URL the dev server will be reachable on, plus VPN-bypass tips.
// Helps when a system VPN (Astrill OpenWeb, etc.) hijacks `localhost` in the
// browser — visiting a LAN IP usually bypasses the proxy.

import os from "node:os";

const PORT = Number(process.env.PORT) || 8080;

const reset = "\x1b[0m";
const bold = "\x1b[1m";
const dim = "\x1b[2m";
const cyan = "\x1b[36m";
const yellow = "\x1b[33m";
const green = "\x1b[32m";

const nets = os.networkInterfaces();
const lanIPv4 = [];
const lanIPv6 = [];
for (const [name, addrs] of Object.entries(nets)) {
  for (const a of addrs ?? []) {
    if (a.internal) continue;
    if (a.family === "IPv4") lanIPv4.push({ name, address: a.address });
    else if (a.family === "IPv6" && !a.address.startsWith("fe80"))
      lanIPv6.push({ name, address: a.address });
  }
}

const line = (label, url) =>
  `  ${green}${label.padEnd(10)}${reset} ${cyan}${url}${reset}`;

console.log("");
console.log(`${bold}Dev server URLs (port ${PORT})${reset}`);
console.log(line("Local:", `http://localhost:${PORT}/`));
console.log(line("Local:", `http://127.0.0.1:${PORT}/`));
for (const { name, address } of lanIPv4) {
  console.log(line("Network:", `http://${address}:${PORT}/  ${dim}(${name})${reset}`));
}
for (const { name, address } of lanIPv6) {
  console.log(
    line("Network:", `http://[${address}]:${PORT}/  ${dim}(${name})${reset}`),
  );
}

console.log("");
console.log(`${bold}${yellow}Behind a VPN and can't open the site?${reset}`);
console.log(`  ${dim}System-wide VPN proxies often hijack ${reset}localhost${dim}. Try in order:${reset}`);
console.log(`    1. Open ${cyan}http://127.0.0.1:${PORT}/${reset} (raw IP often bypasses proxy hijack)`);
if (lanIPv4[0]) {
  console.log(
    `    2. Open ${cyan}http://${lanIPv4[0].address}:${PORT}/${reset} (LAN IP — bypasses browser proxy entirely)`,
  );
}
console.log(`    3. Astrill OpenWeb: Settings -> Site Filter -> add ${cyan}localhost${reset}, ${cyan}127.0.0.1${reset}`);
console.log(`    4. Windows proxy bypass: Settings -> Network -> Proxy ->`);
console.log(`    5. Firefox: about:preferences -> Network Settings -> "No proxy for"`);
console.log(`       add ${cyan}localhost, 127.0.0.1${reset}`);
console.log("");
console.log(`  ${dim}If HMR fails over LAN/VPN, set ${reset}VITE_HMR_HOST=<your-lan-ip>${dim} before running dev.${reset}`);
console.log("");
