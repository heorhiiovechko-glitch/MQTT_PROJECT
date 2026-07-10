export type MysqlConnConfig = {
  host: string;
  port: number;
  user: string;
  password: string;
  database?: string;
};

export function parseMysqlUrl(url: string): MysqlConnConfig {
  const u = new URL(url.replace(/^mysql:\/\//, "http://"));
  return {
    host: u.hostname,
    port: Number(u.port || 3306),
    user: decodeURIComponent(u.username),
    password: decodeURIComponent(u.password),
    database: u.pathname.replace(/^\//, "") || undefined,
  };
}
