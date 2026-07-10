#!/usr/bin/env node
/**
 * Export V-SCADA brochure HTML to high-resolution PNG and print-ready PDF.
 *
 * Usage:
 *   cd scripts && npm install && npm run export:v-scada
 *
 * Outputs (Attachment/):
 *   - V-SCADA_Brochure_4K.png      (3840 × 2455 px)
 *   - V-SCADA_Brochure_A4.pdf      (A4 landscape, print-ready)
 */

import puppeteer from "puppeteer";
import { fileURLToPath } from "node:url";
import path from "node:path";
import fs from "node:fs";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(__dirname, "..");
const HTML = path.join(__dirname, "v-scada-brochure.html");
const OUT_DIR = path.join(ROOT, "Attachment");

const WIDTH = 3840;
const HEIGHT = 2455;

async function main() {
  if (!fs.existsSync(HTML)) {
    console.error("Missing template:", HTML);
    process.exit(1);
  }

  fs.mkdirSync(OUT_DIR, { recursive: true });

  const pngOut = path.join(OUT_DIR, "V-SCADA_Brochure_4K.png");
  const pdfOut = path.join(OUT_DIR, "V-SCADA_Brochure_A4.pdf");

  console.log("Launching headless browser…");

  const chromePaths = [
    process.env.PUPPETEER_EXECUTABLE_PATH,
    "C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe",
    "C:\\Program Files (x86)\\Google\\Chrome\\Application\\chrome.exe",
    "C:\\Program Files\\Microsoft\\Edge\\Application\\msedge.exe",
    "C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe",
  ].filter(Boolean);

  const executablePath = chromePaths.find((p) => fs.existsSync(p));

  const browser = await puppeteer.launch({
    headless: true,
    executablePath,
    args: ["--no-sandbox", "--disable-setuid-sandbox"],
  });

  try {
    const page = await browser.newPage();
    await page.setViewport({ width: WIDTH, height: HEIGHT, deviceScaleFactor: 1 });

    const fileUrl = "file:///" + HTML.replace(/\\/g, "/");
    console.log("Loading:", fileUrl);
    await page.goto(fileUrl, { waitUntil: "networkidle0", timeout: 30_000 });

    // Allow inline turbine script to render
    await page.waitForSelector("#turbines g", { timeout: 10_000 }).catch(() => {});

    console.log("Capturing PNG (%d × %d)…", WIDTH, HEIGHT);
    await page.screenshot({ path: pngOut, type: "png", clip: { x: 0, y: 0, width: WIDTH, height: HEIGHT } });

    console.log("Generating A4 landscape PDF…");
    await page.pdf({
      path: pdfOut,
      width: `${WIDTH}px`,
      height: `${HEIGHT}px`,
      printBackground: true,
      margin: { top: 0, right: 0, bottom: 0, left: 0 },
    });

    const pngStat = fs.statSync(pngOut);
    const pdfStat = fs.statSync(pdfOut);
    console.log("\nDone.");
    console.log("  PNG:", pngOut, `(${(pngStat.size / 1024 / 1024).toFixed(2)} MB)`);
    console.log("  PDF:", pdfOut, `(${(pdfStat.size / 1024).toFixed(0)} KB)`);
  } finally {
    await browser.close();
  }
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
