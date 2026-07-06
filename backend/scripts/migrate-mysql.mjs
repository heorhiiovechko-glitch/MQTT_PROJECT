import fs from "node:fs";
import path from "node:path";
import mysql from "mysql2/promise";
import "dotenv/config";

const rootUrl = process.env.MYSQL_ROOT_URL ?? "mysql://root:@127.0.0.1:3306/mysql";
const match = rootUrl.match(/^mysql:\/\/([^:]*):([^@]*)@([^:/]+)(?::(\d+))?\/(.+)$/);
if (!match) {
  console.error("Invalid MYSQL_ROOT_URL");
  process.exit(1);
}

const conn = await mysql.createConnection({
  host: match[3],
  port: Number(match[4] ?? 3306),
  user: decodeURIComponent(match[1] || "root"),
  password: decodeURIComponent(match[2] || ""),
  multipleStatements: true,
});

const file = path.resolve("migrations/001_init_mysql.sql");
const sql = fs.readFileSync(file, "utf8");
await conn.query(sql);
await conn.end();
console.log("MySQL migration applied:", file);
