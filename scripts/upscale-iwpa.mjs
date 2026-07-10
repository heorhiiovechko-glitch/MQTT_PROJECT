#!/usr/bin/env node
/**
 * Upscale the flattened image inside Attachment/iwpa.pdf to a higher
 * resolution and wrap it into print-ready PDFs.
 *
 * The source PDF contains a single 1004 x 673 px JPEG. We cannot invent
 * detail that is not there, but a high-quality (bicubic) resample gives a
 * clean, larger raster that prints far better than the original, and we
 * emit it at a true 300 DPI page size.
 *
 * Usage:
 *   cd scripts && node upscale-iwpa.mjs
 *
 * Outputs (Attachment/):
 *   - iwpa_highres_4x.png        (4016 x 2692 px)
 *   - iwpa_highres_print.pdf     (300 DPI, full-bleed)
 *   - iwpa_highres_A4.pdf        (A4 landscape, centered, 300 DPI page)
 */

import puppeteer from "puppeteer";
import { fileURLToPath } from "node:url";
import path from "node:path";
import fs from "node:fs";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(__dirname, "..");
const ATT = path.join(ROOT, "Attachment");
const SRC = path.join(ATT, "iwpa_extracted.jpg");

const SCALE = 4; // 1004x673 -> 4016x2692

function findBrowser() {
  const candidates = [
    process.env.PUPPETEER_EXECUTABLE_PATH,
    "C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe",
    "C:\\Program Files (x86)\\Google\\Chrome\\Application\\chrome.exe",
    "C:\\Program Files\\Microsoft\\Edge\\Application\\msedge.exe",
    "C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe",
  ].filter(Boolean);
  return candidates.find((p) => fs.existsSync(p));
}

async function main() {
  if (!fs.existsSync(SRC)) {
    console.error("Missing source image:", SRC);
    process.exit(1);
  }

  const b64 = fs.readFileSync(SRC).toString("base64");
  const dataUri = `data:image/jpeg;base64,${b64}`;

  const browser = await puppeteer.launch({
    headless: true,
    executablePath: findBrowser(),
    args: ["--no-sandbox", "--disable-setuid-sandbox"],
  });

  try {
    const page = await browser.newPage();
    page.setDefaultTimeout(120_000);
    page.setDefaultNavigationTimeout(120_000);
    await page.setContent("<!doctype html><html><body></body></html>");

    // Decode natural size and produce a high-quality upscaled PNG via canvas.
    const { w, h, pngDataUri } = await page.evaluate(
      async (uri, scale) => {
        const img = new Image();
        img.src = uri;
        await img.decode();
        const w = img.naturalWidth * scale;
        const h = img.naturalHeight * scale;
        const canvas = document.createElement("canvas");
        canvas.width = w;
        canvas.height = h;
        const ctx = canvas.getContext("2d");
        ctx.imageSmoothingEnabled = true;
        ctx.imageSmoothingQuality = "high";
        ctx.drawImage(img, 0, 0, w, h);
        return { w, h, pngDataUri: canvas.toDataURL("image/png") };
      },
      dataUri,
      SCALE
    );

    const pngOut = path.join(ATT, "iwpa_highres_4x.png");
    const pngBuf = Buffer.from(pngDataUri.split(",")[1], "base64");
    fs.writeFileSync(pngOut, pngBuf);
    console.log(`PNG:  ${pngOut}  (${w} x ${h}px, ${(pngBuf.length / 1024 / 1024).toFixed(2)} MB)`);

    // Full-bleed PDF sized so the raster lands at exactly 300 DPI.
    const inW = (w / 300).toFixed(3);
    const inH = (h / 300).toFixed(3);
    await page.setContent(
      `<!doctype html><html><head><style>
        @page { margin: 0; }
        html,body{margin:0;padding:0;}
        img{display:block;width:100%;height:100%;}
      </style></head><body><img src="${pngDataUri}"></body></html>`,
      { waitUntil: "load" }
    );
    await page.evaluate(async () => {
      const im = document.querySelector("img");
      if (im && !im.complete) await im.decode().catch(() => {});
    });
    const pdfOut = path.join(ATT, "iwpa_highres_print.pdf");
    await page.pdf({
      path: pdfOut,
      width: `${inW}in`,
      height: `${inH}in`,
      printBackground: true,
      margin: { top: 0, right: 0, bottom: 0, left: 0 },
    });
    console.log(`PDF:  ${pdfOut}  (full-bleed, 300 DPI, ${inW}in x ${inH}in)`);

    // A4 landscape print PDF, image centered with small margin.
    await page.setContent(
      `<!doctype html><html><head><style>
        @page { size: A4 landscape; margin: 0; }
        html,body{margin:0;padding:0;height:100%;}
        .wrap{width:100%;height:100%;display:flex;align-items:center;justify-content:center;background:#fff;padding:8mm;}
        img{max-width:100%;max-height:100%;object-fit:contain;}
      </style></head><body><div class="wrap"><img src="${pngDataUri}"></div></body></html>`,
      { waitUntil: "load" }
    );
    await page.evaluate(async () => {
      const im = document.querySelector("img");
      if (im && !im.complete) await im.decode().catch(() => {});
    });
    const a4Out = path.join(ATT, "iwpa_highres_A4.pdf");
    await page.pdf({
      path: a4Out,
      format: "A4",
      landscape: true,
      printBackground: true,
      margin: { top: 0, right: 0, bottom: 0, left: 0 },
    });
    console.log(`PDF:  ${a4Out}  (A4 landscape, print-ready)`);
  } finally {
    await browser.close();
  }
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
