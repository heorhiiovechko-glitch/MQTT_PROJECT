import fs from "node:fs";
import path from "node:path";
import pg from "pg";
import "dotenv/config";

const databaseUrl = process.env.DATABASE_URL;
if (!databaseUrl) {
  console.error("DATABASE_URL is required");
  process.exit(1);
}

const file = path.resolve("migrations/001_init.sql");
const sql = fs.readFileSync(file, "utf8");
const client = new pg.Client({ connectionString: databaseUrl });
await client.connect();
try {
  await client.query(sql);
  console.log("Migration applied:", file);
} finally {
  await client.end();
}
