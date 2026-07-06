import pg from "pg";
import mysql from "mysql2/promise";
import { createClient, type Client } from "@libsql/client";
import { config } from "./config.js";

export const isMysql = config.databaseUrl.startsWith("mysql://");
export const isSqlite =
  config.databaseUrl.startsWith("file:") || config.databaseUrl.startsWith("sqlite:");

type QueryResult<T> = { rows: T[] };

let pgPool: pg.Pool | null = null;
let mysqlPool: mysql.Pool | null = null;
let libsql: Client | null = null;

function getPgPool() {
  if (!pgPool) pgPool = new pg.Pool({ connectionString: config.databaseUrl, max: 20 });
  return pgPool;
}

function getMysqlPool() {
  if (!mysqlPool) {
    const url = config.databaseUrl;
    const match = url.match(/^mysql:\/\/([^:]+):([^@]+)@([^:/]+)(?::(\d+))?\/(.+)$/);
    if (!match) throw new Error("Invalid MySQL DATABASE_URL");
    mysqlPool = mysql.createPool({
      host: match[3],
      port: Number(match[4] ?? 3306),
      user: decodeURIComponent(match[1]),
      password: decodeURIComponent(match[2]),
      database: match[5],
      waitForConnections: true,
      connectionLimit: 20,
    });
  }
  return mysqlPool;
}

function getLibsql() {
  if (!libsql) {
    const url = config.databaseUrl.startsWith("sqlite:")
      ? config.databaseUrl.replace(/^sqlite:/, "file:")
      : config.databaseUrl;
    libsql = createClient({ url });
  }
  return libsql;
}

function toPositional(sql: string, params: unknown[]): { sql: string; args: unknown[] } {
  const args: unknown[] = [];
  const converted = sql.replace(/\$(\d+)/g, (_, num) => {
    args.push(params[Number(num) - 1]);
    return "?";
  });
  return { sql: converted, args };
}

export async function query<T extends Record<string, unknown> = Record<string, unknown>>(
  text: string,
  params: unknown[] = [],
): Promise<QueryResult<T>> {
  if (isSqlite) {
    const { sql, args } = toPositional(text, params);
    const result = await getLibsql().execute({ sql, args: args as never[] });
    return { rows: result.rows as unknown as T[] };
  }
  if (isMysql) {
    const { sql, args } = toPositional(text, params);
    const [rows] = await getMysqlPool().query(sql, args);
    return { rows: rows as T[] };
  }
  return getPgPool().query<T>(text, params);
}

export async function pingDb(): Promise<void> {
  if (isSqlite) {
    await getLibsql().execute("SELECT 1");
    return;
  }
  if (isMysql) {
    await getMysqlPool().query("SELECT 1");
    return;
  }
  await getPgPool().query("SELECT 1");
}

export async function closeDb(): Promise<void> {
  if (libsql) {
    libsql.close();
    libsql = null;
  }
  if (mysqlPool) await mysqlPool.end();
  if (pgPool) await pgPool.end();
}

export function activeFilter(alias = ""): string {
  const col = alias ? `${alias}.is_active` : "is_active";
  if (isMysql || isSqlite) return `${col} = 1`;
  return `${col} = true`;
}
