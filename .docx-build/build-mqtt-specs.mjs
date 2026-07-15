import { md2docx } from "@md2docx/md2docx";
import { readFileSync, writeFileSync } from "node:fs";
import { dirname, join, resolve } from "node:path";
import { fileURLToPath } from "node:url";

const root = resolve(dirname(fileURLToPath(import.meta.url)), "..");

const specs = [
  {
    input: join(root, "Attachment/MQTT_Connection_Sheet.md"),
    output: join(root, "Attachment/MQTT_Connection_Sheet.docx"),
  },
  {
    input: join(root, "Attachment/MQTT_Type11_Specification.md"),
    output: join(root, "Attachment/MQTT_Type11_Specification.docx"),
  },
  {
    input: join(root, "Attachment/MQTT_Specification_Embedded_v1.md"),
    output: join(root, "Attachment/MQTT_Specification_Embedded_v1.docx"),
  },
];

for (const { input, output } of specs) {
  const markdown = readFileSync(input, "utf8");
  const docx = await md2docx(markdown);
  const bytes = Buffer.from(await docx.arrayBuffer());
  writeFileSync(output, bytes);
  console.log(`Wrote ${output}`);
}
