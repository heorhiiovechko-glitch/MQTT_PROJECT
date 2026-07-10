import fs from "node:fs";
import path from "node:path";
import { createClient } from "@libsql/client";
import "dotenv/config";

const raw = process.env.DATABASE_URL ?? "file:./data/windops.db";
const url = raw.startsWith("sqlite:") ? raw.replace(/^sqlite:/, "file:") : raw;
const filePath = url.replace(/^file:/, "");
if (filePath !== ":memory:") {
  fs.mkdirSync(path.dirname(path.resolve(filePath)), { recursive: true });
}

const sql1 = fs.readFileSync(path.resolve("migrations/001_init_sqlite.sql"), "utf8");
const sql2 = fs.readFileSync(path.resolve("migrations/002_command_log_sqlite.sql"), "utf8");
const client = createClient({ url });
for (const sql of [sql1, sql2]) {
  const statements = sql.split(/;\s*\n/).map((s) => s.trim()).filter(Boolean);
  for (const statement of statements) {
    await client.execute(statement);
  }
}
client.close();
console.log("SQLite migration applied:", url);
