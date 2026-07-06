const fs = require("fs");
const path = require("path");
const base = "D:/MQTT/Versatile 166ip Service/Vesratile.Common";
const specs = [
  ["Type1","FieldType",1,"WTV"],
  ["Type2","FieldType_M1",2,"WTN/WTP/WTC","M1"],
  ["Type2","FieldType_M2",2,"WTN/WTP/WTC","M2"],
  ["Type3","FieldType",3,"WTM"],
  ["Type4","FieldType",4,"WTN/WTP/WTC"],
  ["Type5","FieldType",5,"WTE"],
  ["Type6","FieldType",6,"WTV"],
  ["Type7","FieldType",7,"WTD"],
  ["Type8","FieldType",8,"WTD"],
  ["Type9","FieldType",9,"WTD"],
  ["Type10","FieldType",10,"WTV"],
  ["Type11","FieldType",11,"WTS"],
];
function extractFieldString(text, varName) {
  const lines = text.split(/\r?\n/);
  for (const line of lines) {
    const trimmed = line.trim();
    if (trimmed.startsWith("//")) continue;
    if (!trimmed.includes("string " + varName)) continue;
    const q1 = line.indexOf('"');
    const q2 = line.indexOf('"', q1 + 1);
    if (q1 >= 0 && q2 > q1) return line.slice(q1 + 1, q2);
  }
  throw new Error("missing " + varName);
}
const out = {};
for (const item of specs) {
  const [fname, varName, modelType, prefix, variant] = item;
  const text = fs.readFileSync(path.join(base, fname + ".cs"), "utf8");
  const raw = extractFieldString(text, varName);
  const fields = raw.split(",").map(s => s.trim().replace(/\u00a0/g, ""));
  const key = "type" + modelType + (variant ? "_" + variant : "");
  out[key] = { model_type: modelType, legacy_prefix: prefix, variant: variant || null, fields, count: fields.length };
}
fs.writeFileSync("D:/MQTT/docs/type_fields.json", JSON.stringify(out, null, 2));
console.log("type9 field 10:", out.type9.fields[9]);
console.log("type9 count:", out.type9.count);
