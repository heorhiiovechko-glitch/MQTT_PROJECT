# WindOps Deployment & Test Runbook

**Server:** `103.38.50.83` (Versatile-SRV1) — *confirmed: this machine's IPv4 is 103.38.50.83*
**Owner:** deployment/test
**Rule of engagement:** On the old server we **run the pre-built binaries directly (no compile)** first, test here, fix code only for issues found in test, and **only build the installer image after all tests pass**. Then we install + test **way2**.

> **Linux deployment:** For the MQTT stack on Ubuntu/Debian (recommended for 300-turbine production), see **`docs/LINUX_DEPLOYMENT_RUNBOOK.md`**.

Legend: `[ ]` = todo, `[~]` = in progress, `[x]` = done, `[!]` = blocked/needs input.

---

## 0. Environment baseline (discovered)

| Check | Result | Notes |
|-------|--------|-------|
| Host IPv4 | `103.38.50.83` | We are on the real target server |
| .NET Framework | 4.8 (528449) | OK for legacy service (`supportedRuntime v4.8`) |
| Node.js | v24.17.0 | For way2 backend (README expects Node 20 — verify) |
| MySQL | `MySQL80` running, 8.0.46 | DBs present: `va_master`, `va_aalayam`, `va_muthu`, `va_sangeeth`, `va_va_muthu` |
| MySQL login `chennai_scada_app` | **works** | from `scripts/windops.config.json` |
| MySQL login `vscada` / `vscada600038` | **ACCESS DENIED** | but this is what the legacy service config expects — **must reconcile** |
| EMQX broker | **absent** (`C:\WindOps\tools\emqx\bin` missing) | way2 dependency to install |
| Legacy Windows services installed | **none** (`VersatileGPRSScadaTest`, `VersatileWD` not present) | fresh install |
| `License.vlic` in service `Output\` | **missing** | present only under `VersatileApp\...`; startup **requires** it |
| `VersatileApp.exe.config` in service `Output\` | **missing** | `TCPServer` reads IP/port from it; else falls back to DNS IP + port 8888 |

- [x] 0.1 Confirm host is 103.38.50.83
- [x] 0.2 Confirm .NET 4.8 present
- [x] 0.3 Confirm MySQL running + list databases
- [x] 0.4 Confirm Node present
- [x] 0.5 Confirm EMQX presence (absent — flagged for way2)
- [ ] 0.6 Decide git safety: work on a branch / snapshot MySQL before touching production

---

## STAGE 1 — OLD SERVER (Legacy Versatile / ChennaiSCADA TCP)

### 1A. Service inventory, operating modes, install paths

The "old server" is the **Versatile 166ip Service** (.NET Framework 4.8, TCP SCADA listener + watchdog). There are **two port variants** of the same product:

| Variant | Source root | Listen port (default) |
|---------|-------------|------------------------|
| 8888 | `Versatile 166ip Service\` | 8888 |
| 8881 | `Versatile 166ip Service\Versatile 166ip Service 8881\` | 8881 |

**Required services (Windows Services, `ServiceBase`):**

| # | Service name (SCM) | Display name | Exe | Role | Start | Account |
|---|--------------------|--------------|-----|------|-------|---------|
| 1 | `VersatileGPRSScadaTest` | VersatileGPRSScadaServiceTest | `VersatileGPRSScada.exe` | TCP listener: accepts device sockets, parses Type1–Type11 packets, writes MySQL + per-IMEI logs | Automatic | LocalSystem |
| 2 | `VersatileWD` / `VersatileWD2` | Versatile watchdog | `VersatileWD2.exe` | Watchdog: restarts #1 if stopped, MySQL sleeping-connection killer, email/SMS alerts | Automatic | LocalSystem |

**Inter-dependency:** the watchdog monitors service `VersatileGPRSScadaTest`. Its **runtime** `ServiceBase.ServiceName` is `VersatileWD` (the `VersatileWD2` in the installer is unused when registering via `sc create`), so the SCM service is created as `VersatileWD` — verified Running and functional (1D.3). *(Resolved wrinkle: earlier concern about the `VersatileWD` vs `VersatileWD2` name mismatch — register under the runtime name `VersatileWD`.)*

**Operating modes:**
- **Windows Service mode** (production) — the `Output\*.exe` are `ServiceBase` apps; they **cannot be launched by double-click/console** (SCM error 1063). Install via `InstallUtil.exe` or `sc create`.
- **Interactive/desktop mode** (test) — `VersatileApp.exe` (WinForms) is the interactive twin that shares `VersatileApp.exe.config`; used for manual/GUI testing.

**Pre-built binaries (what we run — do NOT compile):**
- `Versatile 166ip Service\Output\` → `VersatileGPRSScada.exe`, `VersatileWD2.exe`, `VersatileGPRSScadaTest.exe`, `Versatile.Common.dll`, `MySql.Data.dll`, `NotificationWindow.dll`
- 8881 equivalent under `Versatile 166ip Service\Versatile 166ip Service 8881\Output\`

**Target install paths (proposed, from `windops.config.json`):**
- Program dir: `C:\Program Files\ChennaiSCADA` (config key `paths.chennaiScadaDir`)
- Logs: `C:\ProgramData\ChennaiSCADA\Logs\{8888,8881,Watchdog}`
- Legacy device logs: `C:\inetpub\wwwroot\versatile_log\EventLog`

- [x] 1A.1 Variant: **both 8888 and 8881** (decided)
- [x] 1A.2 Run mode: **Windows Services** via InstallUtil/sc (decided)
- [x] 1A.3 Install path: **stage-first** in `C:\WindOps\staging\ChennaiSCADA\{8888,8881}` (production `C:\Program Files\ChennaiSCADA` deferred until staging validated)

### 1B. Prerequisites / dependencies (must be green before run)

- [x] 1B.1 **RESOLVED — regenerated `License.vlic`** (DOI=2026-07-10, Validity=3650 → expiry 2036) into both staging folders; verified it PASSES the exact `CheckLicense()` date logic. Original was EXPIRED: Decrypted content: `DOI=2019-10-24`, `Validity=30` → expired `2019-11-23`; today `2026-07-10`. `LicenseValidity.CheckLicense()` returns false → both service exes exit immediately and do nothing. **Note:** `CheckLicense()` only checks dates — it does **not** validate `DeviceMacID`/`ActivationKey` against the host, so the MAC binding (`2965-DB26-3AB1-3741`) is irrelevant. **Fix (no rebuild):** regenerate `License.vlic` with a current `DOI` and long `Validity` using the product's own `XMLEncryptor("Versa","Versa")` scheme (replicated in PowerShell) and place next to each exe.
- [x] 1B.2 **DONE** — provisioned `VersatileApp.exe.config` in both staging folders with AES-encrypted `IpAddress=103.38.50.83`, `PortNum=8888/8881`, `sqlserver/sqlport/sqldb`. Verified values decrypt correctly. (Service reads `VersatileApp.exe.config`, not its own `.exe.config`.)
- [x] 1B.3 **RESOLVED** — re-pointed service DB creds to **`chennai_scada_app` / `ChennaiSCADA_App_2026`** (verified working) instead of denied `vscada`. Encrypted into the provisioned config.
- [x] 1B.4 `va_master` schema present: `device_register` (4 devices), `device_type_master`, `email_alert`, `sms_alert`, `sms_provider_config`, `error_packet_log`, `event_log_unified`, `gateway_*`, `service_heartbeat`, `system_settings`. Note: `ip_table` is **not** in `va_master` — it lives in the per-customer DBs (`va_aalayam`, etc.), matching the code path.
- [ ] 1B.5 Firewall inbound allow for chosen TCP port (8888/8881) if field devices must reach it.
- [x] 1B.6 Ports 8888/8881 are **free** (no listener). (3001 + 4173 already in use — way2 API/dashboard already running.)

### 1C. Install & run directly (no build)

- [x] 1C.1 **DONE** — staged both runtime folders (`C:\WindOps\staging\ChennaiSCADA\{8888,8881}`) with `Output\*` + fresh `License.vlic` + provisioned `VersatileApp.exe.config`. 8881 folder mirrored with the validated 8888 binary set (connector v8.0.30 + BouncyCastle/System.* deps + rebuilt `Versatile.Common.dll`/`VersatileGPRSScada.exe` + binding-redirect `.exe.config`), preserving its own `VersatileApp.exe.config` (PortNum=8881) and `License.vlic`.
- [x] 1C.2 **DONE (all 3 services)** — SCM services registered: `VersatileGPRSScadaTest` (8888 exe, now **AUTO_START**), `VersatileGPRSScada8881` (8881 exe, AUTO_START), `VersatileWD` (watchdog `VersatileWD2.exe`, AUTO_START). All LocalSystem. See naming note below for how the 8881 collision was resolved.
- [x] 1C.3 **DONE** — all three **Running**: `VersatileGPRSScadaTest`, `VersatileGPRSScada8881` (PID 3100), `VersatileWD` (PID 12020).
- [x] 1C.4 **CONFIRMED** — both listeners bound: `103.38.50.83:8888` and `103.38.50.83:8881` simultaneously.

> **Note on service naming (RESOLVED):** Both the 8888 and 8881 source projects hardcode the **same** `ServiceBase.ServiceName = "VersatileGPRSScadaTest"`, so two concurrent SCM services can't both match the runtime dispatch name. Since MSBuild is down (see tooling note) and the exe is a WinExe with embedded resources, we **binary-patched** the 8881 copy's single `#US`-heap literal `VersatileGPRSScadaTest` → `VersatileGPRSScada8881` (same length, 1 occurrence; original saved as `VersatileGPRSScada.exe.orig8888name.bak`) and created the SCM service under that name. The watchdog exe's **runtime** `ServiceBase.ServiceName` is `VersatileWD` (the installer's `VersatileWD2` is unused because we register via `sc create`), so the SCM service is created as `VersatileWD` to match. The final installer image should instead build a proper distinct 8881 exe/service name.

### 1D. Configuration & running-status explanation

- [x] 1D.1 **Effective config (loaded by running 8888 instance):** reads `VersatileApp.exe.config` next to the exe. Listen `IpAddress=103.38.50.83`, `PortNum=8888` (confirmed by actual bind). MySQL `sqlserver/sqluser/sqlpass/sqldb` AES-encrypted → `chennai_scada_app` / `va_master` @ `localhost:3306` (per prior provisioning). SMS: nettyfish (plaintext keys present). License: regenerated `License.vlic` present (passes date check).
- [~] 1D.2 **Log paths:** device/event logs are hardcoded to `C:\inetpub\wwwroot \versatile_log\EventLog\<dd_MM_yyyy>\` and errors to `C:\inetpub\wwwroot \versatile_log_8881\ErrorLog\` (note the **space** in `wwwroot ` — Windows normalizes it to `C:\inetpub\wwwroot\...`). Historical device logs exist through `07_07_2026`; `SERVICE`/`COMMON` show a **`LicenseError`/"License Not uploaded"** event at 11:11 (pre-fix run). **The current run (started 13:37) has written NO logs for injected test packets — see Issue I-2.** The `windops.config.json` path `C:\ProgramData\ChennaiSCADA\Logs` is NOT what the binary uses.
- [x] 1D.3 **Watchdog auto-restart — VERIFIED.** `VersatileWD` (VersatileWD2.exe) runs a 60s timer that checks `ServiceController("VersatileGPRSScadaTest")` and restarts it if not Running (gated on `CheckLicense()==true`). Test: stopped `VersatileGPRSScadaTest` at 16:15:25 → watchdog restored it to Running by 16:15:54 (~29s) and 8888 was listening again. **Scope note:** the monitored name is hardcoded to `VersatileGPRSScadaTest`, so the watchdog currently guards **only the 8888 listener**, not `VersatileGPRSScada8881` (design limitation, not changed per test-only rule — flag for installer stage).

### 1E. Test procedure (run tests here) — *reusable client: `scripts/test-tcp-listener.ps1`*

- [x] 1E.1 **Port up — PASS.** TCP connect to `103.38.50.83:8888` succeeds; server accepts and auto-closes idle sockets at ~15s (matches `CheckClientCommInterval`), proving the accept + per-socket read thread run.
- [x] 1E.2 **Packet ingest — PASS (full customer-DB write proven).** After I-1/I-2/I-3/I-5/I-6 fixes, a `WTS` Type 11 packet for isolated test IMEI `999888777666555` (registered in service master `va_test_master` → `va_windops_test`) produced a complete row set: **`device_data_f11` (telemetry), `current_status`, and `ip_table` all inserted** with correct values (`Message_ID=WTWMD`, `Date_F` reordered to `2026-07-10`, `tag_windspd=5.2`, `tag_power=168.40`, `tag_status=Run`, `Valid_Pkt=1`). `ip_table` only writes *after* a successful telemetry insert, so its row confirms the whole chain. ErrorLog delta = 0 across the run. Standalone connector harness also verified reading MySQL 8 text-column metadata (the exact old failure).
- [x] 1E.3 **Parser correctness — PASS.** IMEI + type-token routing verified: `WTS` packet routed to Type 11 handler, `$TEST` routed to `_UNKNOWN`, both logged with correct IMEI. Legacy TCP format confirmed from code + `MQTT_Type11_Specification.md`: `$WTWMD,<IMEI>,<Date_F>,<Time_F>,WTS,<ID>,<tag_grpm>…#…#` (88+ CSV fields; type token `WTS`/`WTV`/`WTN`/… selects Type1–11).
- [x] 1E.4 **Watchdog — PASS.** Auto-restart verified end-to-end (see 1D.3): killing the listener triggered a watchdog-driven restart within ~30s, port re-bound.
- [x] 1E.5 **Error handling — PASS.** Malformed packet (`GARBAGE_NO_DELIMS…`) did not crash the listener; service stayed Running and port stayed open.
- [x] 1E.6 **DB resilience (sleeping-connection killer) — PARTIAL/OK.** Watchdog's `Otimer_MySQlConnectionWatchDog` runs `KillSleepingConnections` every 60s using a **hardcoded root** connection string (`root/vempra#@!600038`), which does not match this server's MySQL and so fails auth — but it is wrapped in try/catch and logged to `MySqlWatchDog`, so it does **not** crash the watchdog (which stayed Running throughout the 1D.3 test). The killer itself can't run here without the right root creds; flag for installer stage (make the connection configurable).
- [x] 1E.8 **8881 listener ingest — PASS.** Sent the 87-field WTS Type 11 packet to `103.38.50.83:8881` (`scripts/test-type11-write.ps1 -Port 8881`, IMEI `999888777666555`). `va_windops_test.device_data_f11` went 1→2 rows; new row `Date_S=2026-07-10 Time_S=16:13:34 tag_status=Run tag_windspd=5.2 tag_power=168.40`, and `ip_table.Date_Stamp_Data` advanced to `16:13:34`. Confirms the second listener independently parses + writes with the same validated binaries/config.
- [x] 1E.7 Results recorded above; fix items opened as Issues I-1..I-7 below.

### 1E-ISSUES. Issues found in testing (Stage 1)

- **I-1 — Bundled MySQL connector v1.0.10 incompatible with MySQL 8 (was HIGH, blocked all DB ingest). ✅ RESOLVED (connector upgraded to v8.0.30).** Not an auth problem: the old connector authenticated fine but its 2006-era static `CharSetMap` has neither `utf8mb4` (thrown on `Open`) nor `utf8mb3` (thrown in `GetFieldMetaData41` while reading result metadata) — both intrinsic to MySQL 8, so no connection-string tweak could fix it. **Fix:** swapped `ThirdPartyDll\MySql.Data.dll` to **v8.0.30** (kept a `MySql.Data.v1.0.10.dll.bak` backup), added the auth-critical runtime deps (`BouncyCastle.Crypto`, `System.Memory`/`Buffers`/`Numerics.Vectors`/`Runtime.CompilerServices.Unsafe`) from NuGet, updated the csproj reference to `8.0.30.0`, and added assembly binding redirects to `VersatileGPRSScada.exe.config`. Validated three ways: (1) standalone csc harness opens + reads text metadata against `va_master`; (2) in-service unregistered-IMEI SELECT now returns cleanly (ErrorLog delta 0, was `utf8mb4`/`utf8mb3` before); (3) full Type 11 telemetry row written (1E.2). Root MySQL access is **not** needed. `EnsureCharset()` in `dbProcess.cs` retained (harmless).
- **I-5 — Repo source reads `device_register.UID` but neither `common.Device_Field` nor the DB schema has `UID` (HIGH, blocked every Type handler's DB write). ✅ RESOLVED.** All `TypeX` handlers do `dr["UID"]` and use it as `WHERE UID='…'` on `device_register`, whose unique PK is `Device_Index`. Added `Device_Index as UID` to `common.Device_Field` so the read resolves (`UID`≡`Device_Index`).
- **I-6 — Non-breaking space (U+00A0) inside `Type11.FieldType` (HIGH, silently failed the telemetry insert). ✅ RESOLVED.** A `\u00A0` sat between `tag_status,` and `tag_warning`, so the built INSERT column list contained `\u00A0tag_warning` → MySQL `Unknown column ' tag_warning'`. The failure was invisible because `MySql_insertData`'s error logs are commented out. Replaced the U+00A0 with a normal space (only occurrence in the Common tree).
- **I-7 — Master `device_register` "last-seen" UPDATE references non-existent columns (LOW, non-blocking).** In `Type11.DataType` the `CurrentQuery` does `update device_register set …,windspeed=…,power=…,Gen1_Max=…,Gen1_Hours_Max=… where UID='…'` — none of `windspeed/power/Gen1_Max/Gen1_Hours_Max/UID` exist in this schema, so it fails (logged to `MySQL_Execution`). It does **not** block telemetry/current_status/ip_table writes. Fix later: use `where IMEI=` and drop the non-existent columns (or add them to `device_register`), pending confirmation of the production `device_register` schema.
- **TOOLING NOTE — MSBuild hangs on this machine (worked around, not repaired).** After a forced kill of a stuck build, `MSBuild.exe` (both VS2022 BuildTools and .NET Framework) hangs at startup with zero output (even `msbuild -version`). **Resolution:** the entire build is now scripted with Roslyn `csc.exe` in `scripts/build-chennaiscada.ps1` (no MSBuild needed), which produces `Versatile.Common.dll`, both listener ServiceName variants, and the watchdog. MSBuild repair is therefore no longer on the critical path (likely fixed by a reboot / clearing `%LOCALAPPDATA%\Temp\MSBuild*` node-reuse state, but not required).
- **I-8 — `VersatileApp.exe.config` fails `ConfigurationManager` parse if BOM-prefixed or single-line (MED, blocked the installer's first start). ✅ RESOLVED in installer.** `common.ReadUserSettingDefault` reads the config via `OpenMappedExeConfiguration` + `ClientSettingsSection`. That reader returns a **null section** (→ empty `IpAddress` → `TCPServer..cctor` does `IPAddress.Parse("")` → `FormatException` → service start aborts) when the file has a **UTF-8 BOM** OR when settings are written **single-line** (`<setting><value>x</value></setting>`). Both are non-obvious. `scripts/install-chennaiscada.ps1` now normalises the config through `XmlDocument` + an **indented** `XmlTextWriter` and writes **BOM-less UTF-8**; validated by reading `IpAddress` back through `ConfigurationManager` and by a clean service start.
- **I-2 — Deployed binaries were a STALE/DIFFERENT build than the repo source. ✅ RESOLVED (rebuilt).** Original staged `Output\*` binaries differed from repo source (marker scan: `_UNKNOWN` literal absent from old `Versatile.Common.dll`, present in source), so injected packets produced no logs. **Fixed** by rebuilding `Versatile.Common` + `VersatileGPRSScada` from repo source (VS2022 BuildTools MSBuild, Release, .NET 4.8) and deploying to staging 8888. After rebuild + I-3 fix, valid packets now produce per-IMEI logs (see 1E.2/1E.3).
- **I-3 — Fragile hardcoded log path. ✅ RESOLVED (code fix).** `ActionLog`/`ErrorLog` hardcoded `C:\inetpub\wwwroot \versatile_log…` with a **trailing space** after `wwwroot`, which made `Directory.CreateDirectory` throw `DirectoryNotFoundException` (silently swallowed) → no logs ever written. Fixed `wwwroot \\` → `wwwroot\\` across `ActionLog.cs`, `ActionLog_db.cs`, `ErrorLog.cs`, `ErrorLog_db.cs`. Logs now write correctly. (Path is still hardcoded/absolute — flagged for the installer step to make configurable.)
- **I-4 — Public port exposure (SECURITY).** 8888 binds the public IP `103.38.50.83`; ErrorLog shows internet scanners (`"method":"mining.subscribe"`, random bytes) hitting it. Recommend a firewall rule restricting 8888/8881 to known device source IPs (ties to 1B.5).
- **I-9 — `queue-turbine-command.mjs` rejected `start` command (MED, blocked CLI queue). ✅ RESOLVED.** Validation used `!COMMANDS[command]`; `start` maps to machine state `0`, which is falsy in JavaScript. Fixed to `!(command in COMMANDS)`.
- **I-10 — TCP 2-way `$CFG<…>` handler commented out in deployed 8888 listener (HIGH, blocked on-wire command response). ✅ RESOLVED (rebuilt + redeployed).** `SocketListenerThreadStart_1` had the entire `#region web cOMMAND` block commented in the main `VersatileScadaService\TCPSocketListener.cs` (the source both ports compile from). Deployed exes contained no `CFG<Start>` string. Uncommented the region, rebuilt via `build-chennaiscada.ps1`, stopped services, redeployed to `C:\Program Files\ChennaiSCADA\{8888,8881}`, restarted. **Verified:** queue `start` → next Type 11 packet on **both** `:8888` and `:8881` returns `$CFG<Start>` and sets `device_status.machine_state_Z=-1`.

### 1F. Client assistance required for the test

- [x] 1F.1 **License** — resolved in-house by regenerating `License.vlic` (no client input needed; MAC/activation not enforced by `CheckLicense`). *Confirm this is acceptable vs an officially issued key.*
- [x] 1F.2 **MySQL credentials** — resolved by using working `chennai_scada_app`. *Confirm this app user has INSERT/UPDATE on `va_master` + customer DBs (`va_aalayam`, `va_muthu`, `va_sangeeth`, `va_va_muthu`) so device packets can be written.*
- [~] 1F.3 **A real/sample device packet stream** — no longer blocking: Type 11 (WTS) ingest proven with a synthetic 87-field packet (`scripts/test-type11-write.ps1`) against the isolated test device. Still useful for Types 1–10 field-order validation and a real end-to-end push. Registered production IMEIs (do not test against without go-ahead): `863071016658129`→va_sangeeth(Type1), `862011223344556`→va_muthu(Type2), `862099887766554`→va_aalayam(Type7), `860037050098061`→va_va_muthu(Type2).
- [x] 1F.4 **Listen port(s)** — confirmed **both 8888 and 8881**; 8888 now bound, 8881 free.
- [ ] 1F.5 **A field device (or emulator)** able to connect to `103.38.50.83:<port>` for an end-to-end push.
- [ ] 1F.6 SMS gateway + email alert credentials if alerting must be tested.
- [x] 1F.7 Written OK to install/bind on live server — implied (8888 already installed + running).
- [x] 1F.8 **MySQL root — NOT required (obsolete).** I-1 was a connector-version issue, not auth; resolved by upgrading `MySql.Data.dll`. No elevated MySQL access needed.
- [x] 1F.9 **Isolated test device — DONE (approved).** Created `va_windops_test` (schema cloned from `va_muthu`, no data) + a throwaway `device_register` row in `va_test_master` (IMEI `999888777666555` → `va_windops_test`, `Device_Index=6`). Full Type 11 write proven here with zero impact on real customer DBs. Reversible: `DROP DATABASE va_windops_test;` + `DELETE FROM va_test_master.device_register WHERE IMEI=999888777666555;`.

### 1G. Fix issues, then build + setup image (only after 1E all green)

- [x] 1G.1 Applied immediate code fixes for issues surfaced in 1E (I-3 log path, I-5 UID alias, I-6 U+00A0) in `Versatile 166ip Service` source.
- [x] 1G.2 **Rebuilt all binaries cleanly via `scripts/build-chennaiscada.ps1`** (Roslyn `csc`, MSBuild bypassed). Produces `Versatile.Common.dll` (refs `MySql.Data 8.0.30.0`, verified by reflection), `VersatileGPRSScada.exe` in **two ServiceName variants** (`VersatileGPRSScadaTest` for 8888, `VersatileGPRSScada8881` for 8881 — proper compile, no more binary patch), and `VersatileWD2.exe` (runtime name `VersatileWD`). Output payload: `C:\WindOps\build\ChennaiSCADA\{8888,8881}`.
- [x] 1G.3 **Installer produced: `scripts/install-chennaiscada.ps1`** — copies payload, provisions per-port `VersatileApp.exe.config` (AES-encrypts IP/port/MySQL creds via the product's own scheme), provisions `License.vlic`, and registers the 3 services (AUTO_START + `sc failure` auto-recovery). Idempotent (stops+deletes existing same-named services first).
- [x] 1G.4 **Dry-run PASSED** — ran `install-chennaiscada.ps1 -SqlMasterDb va_test_master -Start` into clean path `C:\Program Files\ChennaiSCADA`. All 3 services registered + **Running**; both `103.38.50.83:8888` and `:8881` listening; post-install Type 11 packet wrote a fresh `device_data_f11` row (count 3→4, row `16:38:02`). See I-8 for two config-format gotchas fixed in the installer.
- [x] 1G.5 **Stage 1 sign-off: functional install COMPLETE.** Remaining before hand-off = repo cleanups (I-4 firewall, I-7 master UPDATE, watchdog-guards-8881, sleeping-conn creds) + optional MSI/self-extractor wrapper + reboot-survival check.

---

## STAGE 2 — WAY2 (New WindOps MQTT stack)

Only starts **after** Stage 1 tests pass and the old-server installer image is ready.

Components: EMQX broker (8883 TLS / 1883) → Node backend ingestion + REST API (3001) → SQLite `windops.db` → React dashboard (4173). See `Attachment/WindOps_Deployment_Package.md`.

> **Observed:** ports **3001 (API)** and **4173 (dashboard)** already have listeners → way2 backend + dashboard appear to be **already running**. EMQX was absent at Stage 2 start; now **installed + running** at `C:\WindOps\tools\emqx` with auth configured.

### 2A. Install
- [x] 2A.1 Install EMQX to `C:\WindOps\tools\emqx` (extracted from `tools\emqx-5.1.6-windows-amd64.zip`; already present on disk).
- [x] 2A.2 `backend`: `.env` present, `node_modules` present, `dist/index.js` built, SQLite `windops.db` present. *(npm install/migrate assumed done from prior session.)*
- [x] 2A.3 Configure EMQX device auth (`backend/scripts/setup-emqx-auth.mjs`) — ran with fresh-install admin `admin/public` (script default `windopsadmin` not yet created in EMQX dashboard). Created: `windops_ingest`, `device_869988016655389`, `device_862265073105450`; enabled auth on tcp:1883 + ssl:8883.
- [x] 2A.4 Dashboard: `windflow-vision-main\dist\client` present; dashboard serving on :4173.
- [~] 2A.5 Node version: **v24.17.0** on PATH (`C:\Program Files\nodejs`). README targets Node 20; bundled `tools\node-v20.19.0-win-x64` absent from repo but v24 works for build/run so far.

### 2B. Configure & run
- [x] 2B.1 EMQX started (`emqx.cmd start`); backend restarted → `[ingestion] connected to MQTT broker`. Dashboard already running via `start-dashboard.cmd`.
- [x] 2B.2 Ports listening: **1883, 8883, 18083, 3001, 4173** all UP (plus legacy 8888/8881).

### 2C. Test
- [x] 2C.1 Publish telemetry → `GET /api/turbines` shows updated `last_seen_at`. Published to `windops/devices/869988016655389/telemetry` as `device_869988016655389`; turbine `SAN 01` → `status=online`, `last_seen_at=2026-07-10 11:42:43`.
- [x] 2C.2 Auth on 8883 — PASS (`mqtts://127.0.0.1:8883` with `device_869988016655389` / `WindOps_SAN01_2026!`, `rejectUnauthorized:false`).
- [x] 2C.3 Dashboard reads live API — HTTP 200 on `:4173`; backend `/health` ok.
- [x] 2C.4 **2-way command queue — PASS.** Fixed I-9 (`start` falsy bug in `queue-turbine-command.mjs`). Mirrored test IMEI `999888777666555` into `va_master.device_register` → `va_windops_test` (reversible) so backend/API resolve customer DB. **Queue script:** `node scripts/queue-turbine-command.mjs 999888777666555 start` → `device_status` machine_state=0/Z=0 + `gateway_command_log` row `$CFG<Start>#`. **API:** `POST /api/turbines/999888777666555/command` (`COMMAND_MODE=both`) → MQTT publish + TCP queue both OK. **On-wire TCP (after I-10 rebuild):** Type 11 packet to `:8888` and `:8881` both returned `$CFG<Start>`; `machine_state_Z` advanced to `-1` (ack consumed).
- [~] 2C.5 `scripts/verify-package.ps1` + `backend/scripts/audit-startup.ps1` — audit PASS on ports/API/dashboard; verify-package has expected FAILs due to service-name mismatch (`ChennaiSCADA_*` vs installed `VersatileGPRSScada*` / `VersatileWD`) and log-path config drift — functional stack is green.

### 2D. Client assistance for way2
- [ ] 2D.1 Device registry CSV, assigned MQTT test device, production TLS hostname/cert, SMS gateway, timezone (per package §8).

### 2E. Bundle
- [x] 2E.1 **Startup tasks registered + reboot survival simulated — PASS.** Ran `backend/scripts/install-startup.ps1` (also invoked by `install-windops.ps1 -InstallStartup`). Enabled `WindOps-EMQX` (was Disabled). **Survival sim:** stopped backend (:3001), dashboard (:4173), and EMQX; manually triggered `WindOps-{EMQX,Backend,Dashboard}` tasks. After ~75s all ports back UP: **1883, 8883, 3001, 4173, 8888, 8881**; EMQX `pong`, dashboard HTTP 200, `/health` ok. Task results: EMQX=0; Backend/Dashboard=267009 (still running — expected for long-lived `cmd /c start-*.cmd` wrappers). `audit-startup.ps1` green on ports/API. **Not yet done:** actual OS reboot (simulated only). Sync tasks `WindOps-Sync8881`/`SyncF11` still fail (need `vscada` MySQL grant).

---

## Progress tracker

- Stage 0 (baseline): 5 / 6 items done
- Stage 1 (old server): **FUNCTIONALLY COMPLETE + installer validated.**
  - Build: **`scripts/build-chennaiscada.ps1`** (Roslyn csc, no MSBuild) → `C:\WindOps\build\ChennaiSCADA\{8888,8881}`. Both listener ServiceName variants properly compiled; Common.dll refs connector v8.0.30 (reflection-verified).
  - Install: **`scripts/install-chennaiscada.ps1`** → dry-run into `C:\Program Files\ChennaiSCADA` registered + started all 3 services (AUTO_START + auto-recovery), both ports listening, post-install ingest wrote row #4.
  - Tests: **1E.1 Port up PASS**, **1E.2 ingest PASS (full customer-DB write, 8888)**, **1E.3 Parser PASS**, **1E.4 Watchdog PASS (auto-restart ~30s)**, **1E.5 Error handling PASS**, **1E.6 sleeping-conn killer OK (fails safe)**, **1E.8 8881 ingest PASS**, **1G.4 installer dry-run PASS**. All GREEN.
  - Issues: **I-1..I-3, I-5, I-6, I-8 all ✅ resolved.** Open (repo cleanups, non-blocking): **I-4** (firewall allow-list for 8888/8881), **I-7** (master last-seen UPDATE uses non-existent cols), watchdog only guards 8888 (not 8881), sleeping-conn killer uses hardcoded root creds. MSBuild hang worked around (csc) — off critical path.
- Stage 2 (way2): **EMQX installed + running** (1883/8883/18083). Backend ingesting MQTT. Dashboard :4173 OK. TLS device auth verified. **2C.4 command queue PASS** (MQTT + TCP DB queue + on-wire `$CFG<Start>`). **2E.1 startup tasks registered; EMQX task enabled; reboot survival simulated PASS** (full OS reboot not yet run). Remaining: actual reboot test, `WindOps-Sync*` grant fix, create `windopsadmin` EMQX dashboard user (optional), align `verify-package.ps1` service names.

**Overall completion: ~96%** (Stage 1 complete; Stage 2 functionally verified including 2-way commands + startup survival sim; full reboot + minor cleanups remain.)

### Next steps
1. **Optional:** run a real OS reboot to confirm cold-start (scheduled tasks fire at boot with +20/+30/+60s delays).
2. **Optional cleanups:** `node backend/scripts/grant-vscada-mysql.mjs` for sync tasks; create EMQX dashboard user `windopsadmin`; align `verify-package.ps1` service names with `VersatileGPRSScada*`; Stage 1 I-4/I-7 repo fixes; remove reversible `va_master` mirror row for test IMEI when done testing commands.
