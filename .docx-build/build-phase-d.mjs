import {
  Document,
  Packer,
  Paragraph,
  TextRun,
  HeadingLevel,
  AlignmentType,
  Table,
  TableRow,
  TableCell,
  WidthType,
  BorderStyle,
  ShadingType,
  Header,
  Footer,
  PageNumber,
  TabStopType,
  TabStopPosition,
  ExternalHyperlink,
  LevelFormat,
} from "docx";
import { writeFileSync } from "node:fs";

/* ---------- Brand palette ---------- */
const BRAND = "1F4E5F";      // deep teal
const BRAND_LIGHT = "2E6F82";
const ACCENT = "C8A24B";     // muted gold
const HEADER_FILL = "1F4E5F";
const ROW_ALT = "EEF3F5";
const CODE_FILL = "F4F6F7";
const TEXT_MUTED = "5A6B70";
const FONT = "Calibri";
const MONO = "Consolas";

/* ---------- Helpers ---------- */
const H1 = (text) =>
  new Paragraph({
    heading: HeadingLevel.HEADING_1,
    spacing: { before: 320, after: 140 },
    children: [new TextRun({ text, bold: true, color: BRAND, font: FONT, size: 30 })],
    border: { bottom: { color: ACCENT, size: 8, space: 6, style: BorderStyle.SINGLE } },
  });

const H2 = (text) =>
  new Paragraph({
    heading: HeadingLevel.HEADING_2,
    spacing: { before: 220, after: 100 },
    children: [new TextRun({ text, bold: true, color: BRAND_LIGHT, font: FONT, size: 24 })],
  });

const P = (runs, opts = {}) =>
  new Paragraph({
    spacing: { after: 120, line: 276 },
    ...opts,
    children: Array.isArray(runs)
      ? runs
      : [new TextRun({ text: runs, font: FONT, size: 21, color: "222222" })],
  });

const t = (text, o = {}) =>
  new TextRun({ text, font: FONT, size: 21, color: "222222", ...o });

const bullet = (runs) =>
  new Paragraph({
    bullet: { level: 0 },
    spacing: { after: 60, line: 276 },
    children: Array.isArray(runs) ? runs : [t(runs)],
  });

const check = (text) =>
  new Paragraph({
    spacing: { after: 70, line: 276 },
    children: [
      new TextRun({ text: "\u25A1  ", font: FONT, size: 22, color: BRAND }),
      t(text),
    ],
  });

const codeBlock = (lines) =>
  new Paragraph({
    spacing: { before: 80, after: 160 },
    shading: { type: ShadingType.CLEAR, fill: CODE_FILL },
    border: {
      top: { color: "D5DDE0", size: 6, space: 4, style: BorderStyle.SINGLE },
      bottom: { color: "D5DDE0", size: 6, space: 4, style: BorderStyle.SINGLE },
      left: { color: ACCENT, size: 18, space: 8, style: BorderStyle.SINGLE },
      right: { color: "D5DDE0", size: 6, space: 4, style: BorderStyle.SINGLE },
    },
    children: lines.flatMap((ln, i) => {
      const run = new TextRun({ text: ln || " ", font: MONO, size: 18, color: "2B3A3F" });
      return i === 0 ? [run] : [new TextRun({ break: 1, font: MONO }), run];
    }),
  });

const noBorders = {
  top: { style: BorderStyle.NONE }, bottom: { style: BorderStyle.NONE },
  left: { style: BorderStyle.NONE }, right: { style: BorderStyle.NONE },
  insideHorizontal: { style: BorderStyle.NONE }, insideVertical: { style: BorderStyle.NONE },
};

const cellBorders = {
  top: { style: BorderStyle.SINGLE, size: 2, color: "D0D8DB" },
  bottom: { style: BorderStyle.SINGLE, size: 2, color: "D0D8DB" },
  left: { style: BorderStyle.SINGLE, size: 2, color: "D0D8DB" },
  right: { style: BorderStyle.SINGLE, size: 2, color: "D0D8DB" },
};

function makeTable(headers, rows, widths) {
  const totalW = 100;
  const w = widths || headers.map(() => Math.floor(totalW / headers.length));
  const headerRow = new TableRow({
    tableHeader: true,
    children: headers.map((h, i) =>
      new TableCell({
        width: { size: w[i], type: WidthType.PERCENTAGE },
        shading: { type: ShadingType.CLEAR, fill: HEADER_FILL },
        margins: { top: 60, bottom: 60, left: 100, right: 100 },
        borders: cellBorders,
        children: [
          new Paragraph({
            children: [new TextRun({ text: h, bold: true, color: "FFFFFF", font: FONT, size: 20 })],
          }),
        ],
      })
    ),
  });

  const bodyRows = rows.map((cells, ri) =>
    new TableRow({
      children: cells.map((c, ci) =>
        new TableCell({
          width: { size: w[ci], type: WidthType.PERCENTAGE },
          shading: ri % 2 === 1 ? { type: ShadingType.CLEAR, fill: ROW_ALT } : undefined,
          margins: { top: 50, bottom: 50, left: 100, right: 100 },
          borders: cellBorders,
          children: renderCell(c),
        })
      ),
    })
  );

  return new Table({
    width: { size: 100, type: WidthType.PERCENTAGE },
    rows: [headerRow, ...bodyRows],
  });
}

function renderCell(c) {
  // c can be a string or {text, bold, color}
  if (typeof c === "string") {
    return [new Paragraph({ children: parseInline(c) })];
  }
  return [
    new Paragraph({
      children: [new TextRun({ text: c.text, font: FONT, size: 20, bold: !!c.bold, color: c.color || "222222" })],
    }),
  ];
}

// minimal **bold** parsing inside table cells
function parseInline(str) {
  const parts = str.split(/(\*\*[^*]+\*\*)/g).filter(Boolean);
  return parts.map((p) => {
    if (p.startsWith("**") && p.endsWith("**")) {
      return new TextRun({ text: p.slice(2, -2), bold: true, font: FONT, size: 20, color: BRAND });
    }
    return new TextRun({ text: p, font: FONT, size: 20, color: "222222" });
  });
}

const spacer = (after = 120) => new Paragraph({ spacing: { after }, children: [t("")] });

/* ---------- Cover page ---------- */
function coverPage() {
  return [
    new Paragraph({ spacing: { before: 1400 }, children: [t("")] }),
    new Paragraph({
      alignment: AlignmentType.LEFT,
      spacing: { after: 60 },
      children: [new TextRun({ text: "CHENNAI WINDOPS", bold: true, color: ACCENT, font: FONT, size: 26, characterSpacing: 60 })],
    }),
    new Paragraph({
      alignment: AlignmentType.LEFT,
      spacing: { after: 220 },
      children: [new TextRun({ text: "Central Server HMI — 300 Turbines", bold: true, color: BRAND, font: FONT, size: 56 })],
    }),
    new Paragraph({
      spacing: { after: 500 },
      border: { bottom: { color: ACCENT, size: 12, space: 8, style: BorderStyle.SINGLE } },
      children: [new TextRun({ text: "Phase D — Proposal & Roadmap for Client Approval", color: BRAND_LIGHT, font: FONT, size: 30, italics: true })],
    }),
    metaLine("Project", "Chennai WindOps / Way 2 extension"),
    metaLine("Server", "103.38.50.83  (Versatile-SRV1)"),
    metaLine("Date", "10 July 2026"),
    metaLine("Status", "Ready to start after client inputs (Section 5)"),
    metaLine("Document version", "1.0"),
    new Paragraph({ spacing: { before: 2600 }, children: [
      new TextRun({ text: "Prepared for client review. Confidential.", color: TEXT_MUTED, font: FONT, size: 18, italics: true }),
    ]}),
  ];
}

function metaLine(label, value) {
  return new Paragraph({
    spacing: { after: 90 },
    tabStops: [{ type: TabStopType.LEFT, position: 2200 }],
    children: [
      new TextRun({ text: label.toUpperCase(), bold: true, color: TEXT_MUTED, font: FONT, size: 18, characterSpacing: 30 }),
      new TextRun({ text: "\t", font: FONT }),
      new TextRun({ text: value, color: "222222", font: FONT, size: 22 }),
    ],
  });
}

/* ================= BODY ================= */
const body = [];

// 1. Goal
body.push(H1("1.  Goal"));
body.push(P([
  t("Build a "), t("central web HMI", { bold: true }),
  t(" on the server so operators can "),
  t("view and control the full fleet", { bold: true }),
  t(" (target "), t("300 turbines", { bold: true }),
  t(") from one dashboard — without replacing the "),
  t("local HMI", { bold: true }), t(" at each remote site."),
]));
body.push(P([t("Confirmed client topology:", { bold: true, color: BRAND_LIGHT })]));
body.push(codeBlock([
  "Remote site (each turbine)",
  "  Local HMI  <-- RS232/RS485 -->  Main controller",
  "                                        ^",
  "  IP IoT gateway (1 IMEI / turbine) ----+",
  "                                        |",
  "                                        v",
  "  Central server  --  WindOps dashboard (view + control)",
]));
body.push(bullet([t("HMI stays on-site; the server does "), t("not", { bold: true }), t(" connect to the HMI over RS485.")]));
body.push(bullet([t("Server talks to the "), t("IoT gateway", { bold: true }), t(", which talks to the "), t("controller", { bold: true }), t(".")]));
body.push(bullet([t("One IMEI per turbine.", { bold: true })]));
body.push(bullet([t("New protocol", { bold: true }), t(" (not Type 11 only).")]));

// 2. Where we are today
body.push(H1("2.  Where we are today  (Way 2 + Phase B/C)"));
body.push(makeTable(
  ["Capability", "Status", "Success rate"],
  [
    ["MQTT broker + device auth (8883)", "Live", "~90%"],
    ["Telemetry ingest \u2192 API \u2192 dashboard", "Live (pilot)", "~90%"],
    ["Unified install package (logs, MySQL, SMS config, ports)", "Live", "~85%"],
    ["Remote commands (TCP + MQTT API)", "Live (Phase C)", "~70%"],
    ["**300 turbines + new protocol + server HMI parity**", "Not started", "~20%"],
    ["**Overall vs full client vision**", "In progress", "**~45\u201350%**"],
  ],
  [58, 24, 18]
));
body.push(spacer(60));
body.push(P([t("Pilot devices today: ", { bold: true }), t("4 registered in WindOps DB (SAN 01/07 + test seeds).")]));
body.push(P([t("Legacy TCP (8888/8881): ", { bold: true }), t("continues in parallel during migration.")]));

// 3. Deliverables
body.push(H1("3.  Phase D Deliverables"));
body.push(makeTable(
  ["#", "Deliverable", "Outcome for client"],
  [
    ["D1", "**New protocol parser**", "IoT payloads decoded into standard tags"],
    ["D2", "**Tag & command master**", "Same parameters/controls as local HMI (data dictionary)"],
    ["D3", "**300-turbine registry**", "Full fleet visible on dashboard (IMEI, site, IP, model)"],
    ["D4", "**Per-turbine HMI page**", "Web screen: live parameters, trends, alarms, control buttons"],
    ["D5", "**Fleet overview**", "Map/list of 300 turbines — status, power, faults"],
    ["D6", "**Command governance**", "Audit log, optional approval, local vs remote priority rules"],
    ["D7", "**Field pilot sign-off**", "1 real turbine: server view + Start/Stop proven end-to-end"],
    ["D8", "**Rollout waves**", "10 \u2192 50 \u2192 300 turbines with monitoring and support runbook"],
  ],
  [8, 30, 62]
));

// 4. Timeline
body.push(H1("4.  Proposed Timeline"));
body.push(P([t("Indicative durations, starting after client inputs are received.", { italics: true, color: TEXT_MUTED })]));
body.push(makeTable(
  ["Wave", "Duration", "Scope"],
  [
    ["**D0 — Inputs**", "1\u20132 weeks", "Protocol doc, HMI tag list, 300 CSV, pilot device assigned"],
    ["**D1 — Parser + registry**", "2\u20133 weeks", "New protocol in backend; import 300 devices"],
    ["**D2 — Server HMI (1 turbine)**", "2\u20133 weeks", "HMI-style web page matches parameter list for one pilot"],
    ["**D3 — Commands + pilot**", "1\u20132 weeks", "Server control verified on field IoT + controller"],
    ["**D4 — Fleet scale**", "3\u20134 weeks", "Fleet UI, performance, alarms, SMS rules"],
    ["**D5 — Rollout**", "Ongoing", "10 \u2192 50 \u2192 300 with client/OEM support"],
  ],
  [26, 18, 56]
));
body.push(spacer(40));
body.push(P([t("Dates depend on protocol complexity and firmware readiness.", { italics: true, color: TEXT_MUTED, size: 19 })]));

// 5. Client inputs
body.push(H1("5.  What the Client Must Provide"));
body.push(P([
  new TextRun({ text: "These items are blocking. ", bold: true, color: "9A2A2A", font: FONT, size: 21 }),
  t("Development cannot start D1 until all P1 items are received."),
]));
body.push(makeTable(
  ["Priority", "Item"],
  [
    ["**P1**", "New **protocol specification** + sample packets / JSON"],
    ["**P1**", "**HMI parameter list** (all monitored values, units, ranges)"],
    ["**P1**", "**HMI command list** (Start, Stop, Reset, etc. + controller codes)"],
    ["**P1**", "**300-turbine registry** CSV: IMEI, name, site/farm, IP (if known), controller model"],
    ["**P1**", "**One pilot turbine** (IoT gateway + controller) for lab/field test"],
    ["P2", "Alarm/fault code list + SMS numbers for critical alerts"],
    ["P2", "Rule when **local HMI** and **server** both command (priority / interlock)"],
    ["P2", "Timezone (IST vs UTC) for logs and trends"],
  ],
  [16, 84]
));

// 6. Technical approach
body.push(H1("6.  Technical Approach  (no platform change)"));
body.push(P([t("Extend the existing stack — "), t("no rip-and-replace:", { bold: true })]));
body.push(codeBlock([
  "IP IoT device -> EMQX (8883) / ChennaiSCADA (8888) -> WindOps backend",
  "                                                   -> Tag DB + history",
  "                                                   -> React Server HMI",
  "Dashboard control -> API -> MQTT command topic + TCP queue (Phase C)",
]));
body.push(P([
  t("The local HMI remains on RS232/RS485 to the controller. The server HMI provides "),
  t("functional parity", { bold: true }),
  t(" (same data + controls) — not a pixel copy of vendor screens unless requested."),
]));

// 7. Success criteria
body.push(H1("7.  Success Criteria  (Phase D sign-off)"));
[
  "300 turbines listed on central dashboard",
  "Pilot turbine: all agreed parameters updating live",
  "Pilot turbine: Start/Stop (and agreed commands) from server \u2192 controller",
  "Command audit log visible",
  "Alarms + agreed SMS on critical faults",
  "Client written acceptance on pilot \u2192 rollout plan approved",
].forEach((c) => body.push(check(c)));

// 8. URLs
body.push(H1("8.  Current Pilot Server"));
body.push(makeTable(
  ["Service", "URL"],
  [
    ["Dashboard", "http://103.38.50.83:4173/"],
    ["API", "http://103.38.50.83:3001/api/turbines"],
    ["MQTT (devices)", "mqtts://103.38.50.83:8883"],
    ["TCP (legacy)", "103.38.50.83:8888"],
  ],
  [28, 72]
));
body.push(spacer(40));
body.push(P([t("Connection sheet: ", { color: TEXT_MUTED }), t("Attachment/MQTT_Connection_Sheet.md", { font: MONO, size: 19, color: BRAND_LIGHT })]));
body.push(P([t("Deployment package: ", { color: TEXT_MUTED }), t("Attachment/WindOps_Deployment_Package.md", { font: MONO, size: 19, color: BRAND_LIGHT })]));

// 9. Next step
body.push(H1("9.  Next Steps"));
body.push(new Paragraph({
  numbering: { reference: "steps", level: 0 },
  spacing: { after: 80 },
  children: [t("Client sends "), t("P1 items", { bold: true }), t(" (Section 5).")],
}));
body.push(new Paragraph({
  numbering: { reference: "steps", level: 0 },
  spacing: { after: 80 },
  children: [t("Joint review call — confirm command priority and pilot turbine.")],
}));
body.push(new Paragraph({
  numbering: { reference: "steps", level: 0 },
  spacing: { after: 80 },
  children: [t("Kick off "), t("D1", { bold: true }), t(" (parser + registry import).")],
}));
body.push(spacer(120));
body.push(new Paragraph({
  spacing: { before: 120, after: 120 },
  shading: { type: ShadingType.CLEAR, fill: ROW_ALT },
  border: { left: { color: ACCENT, size: 18, space: 10, style: BorderStyle.SINGLE } },
  children: [
    new TextRun({ text: "Contact for technical handoff:  ", bold: true, color: BRAND, font: FONT, size: 21 }),
    t("share protocol + HMI lists to the embedded / server team via the agreed channel."),
  ],
}));

/* ---------- Header & Footer ---------- */
const docHeader = new Header({
  children: [
    new Paragraph({
      tabStops: [{ type: TabStopType.RIGHT, position: TabStopPosition.MAX }],
      border: { bottom: { color: "D5DDE0", size: 4, space: 4, style: BorderStyle.SINGLE } },
      children: [
        new TextRun({ text: "Chennai WindOps — Phase D", bold: true, color: BRAND, font: FONT, size: 16 }),
        new TextRun({ text: "\tCentral Server HMI (300 Turbines)", color: TEXT_MUTED, font: FONT, size: 16 }),
      ],
    }),
  ],
});

const docFooter = new Footer({
  children: [
    new Paragraph({
      tabStops: [
        { type: TabStopType.CENTER, position: 4680 },
        { type: TabStopType.RIGHT, position: TabStopPosition.MAX },
      ],
      border: { top: { color: "D5DDE0", size: 4, space: 4, style: BorderStyle.SINGLE } },
      children: [
        new TextRun({ text: "Confidential — for client review", color: TEXT_MUTED, font: FONT, size: 16 }),
        new TextRun({ text: "\tv1.0", color: TEXT_MUTED, font: FONT, size: 16 }),
        new TextRun({ text: "\tPage ", color: TEXT_MUTED, font: FONT, size: 16 }),
        new TextRun({ children: [PageNumber.CURRENT], color: TEXT_MUTED, font: FONT, size: 16 }),
        new TextRun({ text: " of ", color: TEXT_MUTED, font: FONT, size: 16 }),
        new TextRun({ children: [PageNumber.TOTAL_PAGES], color: TEXT_MUTED, font: FONT, size: 16 }),
      ],
    }),
  ],
});

/* ---------- Document ---------- */
const doc = new Document({
  creator: "Chennai WindOps",
  title: "Phase D — Central Server HMI (300 Turbines)",
  description: "Client proposal and roadmap",
  numbering: {
    config: [
      {
        reference: "steps",
        levels: [
          {
            level: 0,
            format: LevelFormat.DECIMAL,
            text: "%1.",
            alignment: AlignmentType.START,
            style: { run: { bold: true, color: BRAND, font: FONT }, paragraph: { indent: { left: 460, hanging: 260 } } },
          },
        ],
      },
    ],
  },
  styles: {
    default: {
      document: { run: { font: FONT, size: 21, color: "222222" } },
    },
  },
  sections: [
    {
      properties: { page: { margin: { top: 1000, bottom: 1000, left: 1100, right: 1100 } } },
      children: coverPage(),
    },
    {
      properties: { page: { margin: { top: 1200, bottom: 1000, left: 1100, right: 1100 } } },
      headers: { default: docHeader },
      footers: { default: docFooter },
      children: body,
    },
  ],
});

const out = "../Attachment/Phase_D_Server_HMI_Roadmap.docx";
const buffer = await Packer.toBuffer(doc);
writeFileSync(out, buffer);
console.log("Wrote", out, "(" + buffer.length + " bytes)");
