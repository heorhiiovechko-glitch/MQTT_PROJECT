$servicePath = 'D:\Scada\Lib\db_management_service.php'
$apiPath = 'D:\Scada\database_management_api.php'
$pagePath = 'D:\Scada\database_management.php'

$service = Get-Content $servicePath -Raw

if ($service -notmatch 'function dbmgmt_build_device_status') {
    $statusFuncs = @'

function dbmgmt_device_last_seen_epoch($device) {
    $date = isset($device['date_s']) ? trim((string)$device['date_s']) : '';
    $time = isset($device['time_s']) ? trim((string)$device['time_s']) : '';
    if ($date === '' || $time === '') {
        return null;
    }
    $timestamp = strtotime($date . ' ' . $time);
    return $timestamp !== false ? $timestamp : null;
}

function dbmgmt_device_live_state($lastSeenEpoch) {
    if ($lastSeenEpoch === null) {
        return 'No data';
    }
    $age = time() - $lastSeenEpoch;
    if ($age <= 900) {
        return 'Online';
    }
    return 'Offline';
}

function dbmgmt_fetch_latest_telemetry_status($db, $device) {
    $imei = isset($device['IMEI']) ? trim((string)$device['IMEI']) : '';
    $dbName = dbmgmt_sanitize_db_name(isset($device['db_name']) ? $device['db_name'] : '');
    $formatType = (int)(isset($device['Format_Type']) ? $device['Format_Type'] : 0);
    $table = dbmgmt_raw_data_table_for_format($formatType);
    if ($imei === '' || $dbName === null || $table === null) {
        return null;
    }

    $escapedDb = $db->real_escape_string($dbName);
    $escapedTable = $db->real_escape_string($table);
    $sql = "SELECT * FROM `$escapedDb`.`$escapedTable` WHERE IMEI = ? ORDER BY Record_Index DESC LIMIT 1";
    $stmt = $db->prepare($sql);
    if (!$stmt) {
        return null;
    }
    $stmt->bind_param('s', $imei);
    if (!$stmt->execute()) {
        return null;
    }
    $result = $stmt->get_result();
    if (!$result || !$result->num_rows) {
        return null;
    }
    $row = $result->fetch_assoc();
    $statusText = null;
    foreach (array('Status', 'tag_status') as $statusKey) {
        if (isset($row[$statusKey]) && trim((string)$row[$statusKey]) !== '') {
            $statusText = trim((string)$row[$statusKey]);
            break;
        }
    }
    return array(
        'status_text' => $statusText,
        'date' => isset($row['Date_S']) ? $row['Date_S'] : null,
        'time' => isset($row['Time_S']) ? $row['Time_S'] : null,
    );
}

function dbmgmt_build_device_status($db, $device) {
    $registerStatus = isset($device['Status']) ? (int)$device['Status'] : 0;
    $lastSeenEpoch = dbmgmt_device_last_seen_epoch($device);
    $lastDate = isset($device['date_s']) ? trim((string)$device['date_s']) : '';
    $lastTime = isset($device['time_s']) ? trim((string)$device['time_s']) : '';
    $telemetry = dbmgmt_fetch_latest_telemetry_status($db, $device);

    return array(
        'device_index' => (int)$device['Device_Index'],
        'status' => $registerStatus,
        'status_label' => $registerStatus === 1 ? 'Running' : 'Stopped',
        'live_state' => dbmgmt_device_live_state($lastSeenEpoch),
        'last_date' => $lastDate,
        'last_time' => $lastTime,
        'last_update' => trim($lastDate . ' ' . $lastTime),
        'telemetry_status' => $telemetry ? $telemetry['status_text'] : null,
        'checked_at' => date('Y-m-d H:i:s'),
    );
}

function dbmgmt_get_device_status($db, $deviceIndex) {
    $deviceIndex = (int)$deviceIndex;
    $device = dbmgmt_get_device($db, $deviceIndex);
    if (!$device) {
        return array('ok' => false, 'error' => 'Device not found.');
    }
    return array('ok' => true, 'device_status' => dbmgmt_build_device_status($db, $device));
}

function dbmgmt_list_device_statuses($db) {
    $statuses = array();
    $devices = dbmgmt_list_devices($db);
    foreach ($devices as $device) {
        $fresh = dbmgmt_get_device($db, (int)$device['Device_Index']);
        if ($fresh) {
            $statuses[] = dbmgmt_build_device_status($db, $fresh);
        }
    }
    return $statuses;
}

'@
    $service = $service -replace 'function dbmgmt_get_device\(\$db, \$deviceIndex\) \{', ($statusFuncs + 'function dbmgmt_get_device($db, $deviceIndex) {')
}

[System.IO.File]::WriteAllText($servicePath, $service)

$api = Get-Content $apiPath -Raw
if ($api -notmatch 'get_device_status') {
    $api = $api -replace "case 'get_device':", @'
case 'get_device_status':
        $deviceIndex = (int)(isset($input['device_index']) ? $input['device_index'] : 0);
        dbmgmt_json_response(dbmgmt_get_device_status($db, $deviceIndex));
        break;

    case 'list_device_statuses':
        dbmgmt_json_response(array('ok' => true, 'statuses' => dbmgmt_list_device_statuses($db)));
        break;

    case 'get_device':
'@
}
[System.IO.File]::WriteAllText($apiPath, $api)

$page = Get-Content $pagePath -Raw

if ($page -notmatch 'device-status-wrap') {
    $page = $page.Replace('.badge-off{background:#ffebee;color:#c62828}', @'
.badge-off{background:#ffebee;color:#c62828}
.badge-live-online{background:#e3f2fd;color:#1565c0}
.badge-live-offline{background:#eceff1;color:#607d8b}
.badge-live-nodata{background:#fff3e0;color:#ef6c00}
.device-status-wrap{display:flex;flex-direction:column;gap:6px;align-items:flex-start}
.device-status-meta{font-size:12px;color:#666;line-height:1.4}
.btn-refresh-device-status{min-height:28px;padding:4px 10px;font-size:12px}
.btn-refresh-device-status.is-loading{opacity:.7;pointer-events:none}
'@)

    $page = $page.Replace('<td data-label="Status"><span class="badge ${d.Status == 1 ? ''badge-on'' : ''badge-off''}">${d.Status == 1 ? ''Running'' : ''Stopped''}</span></td>', @'
<td data-label="Status" class="device-status-cell" data-device-index="${d.Device_Index}">
                <div class="device-status-wrap">
                    <span class="badge ${d.Status == 1 ? ''badge-on'' : ''badge-off''}" id="device-status-badge-${d.Device_Index}">${d.Status == 1 ? ''Running'' : ''Stopped''}</span>
                    <div class="device-status-meta" id="device-status-meta-${d.Device_Index}">Checking status...</div>
                    <button type="button" class="btn btn-muted btn-refresh-device-status" data-id="${d.Device_Index}"><i class="fa-solid fa-rotate"></i> Refresh</button>
                </div>
            </td>
'@)

    $page = $page.Replace('let customerOptions = [];', @'
let customerOptions = [];
let deviceStatusTimer = null;
const DEVICE_STATUS_REFRESH_MS = 60000;
'@)

    $deviceStatusJs = @'

function liveStateBadgeClass(liveState) {
    if (liveState === 'Online') return 'badge-live-online';
    if (liveState === 'Offline') return 'badge-live-offline';
    return 'badge-live-nodata';
}

function formatDeviceStatusMeta(status) {
    const parts = [];
    if (status.live_state) {
        parts.push(status.live_state);
    }
    if (status.telemetry_status) {
        parts.push(status.telemetry_status);
    }
    if (status.last_update) {
        parts.push('Last: ' + status.last_update);
    } else if (status.live_state === 'No data') {
        parts.push('No packets received');
    }
    if (status.checked_at) {
        parts.push('Checked: ' + status.checked_at);
    }
    return parts.join(' · ');
}

function applyDeviceStatus(status) {
    const badge = document.getElementById('device-status-badge-' + status.device_index);
    const meta = document.getElementById('device-status-meta-' + status.device_index);
    if (!badge || !meta) return;
    badge.className = 'badge ' + (Number(status.status) === 1 ? 'badge-on' : 'badge-off');
    badge.textContent = status.status_label || (Number(status.status) === 1 ? 'Running' : 'Stopped');
    meta.textContent = formatDeviceStatusMeta(status);
}

function refreshDeviceStatus(deviceIndex, button) {
    if (button) {
        button.classList.add('is-loading');
    }
    return api('get_device_status', { device_index: deviceIndex }).then(res => {
        if (!res.ok) throw new Error(res.error || 'Failed to refresh device status');
        applyDeviceStatus(res.device_status);
        return res.device_status;
    }).catch(err => {
        const meta = document.getElementById('device-status-meta-' + deviceIndex);
        if (meta) meta.textContent = err.message;
    }).finally(() => {
        if (button) button.classList.remove('is-loading');
    });
}

function refreshAllDeviceStatuses() {
    const section = document.getElementById('section-devices');
    if (!section || !section.classList.contains('active')) return;
    return api('list_device_statuses').then(res => {
        if (!res.ok) throw new Error(res.error || 'Failed to refresh device statuses');
        (res.statuses || []).forEach(applyDeviceStatus);
    }).catch(err => {
        showAlert(document.getElementById('global-alert'), err.message, 'error');
    });
}

function startDeviceStatusAutoRefresh() {
    stopDeviceStatusAutoRefresh();
    refreshAllDeviceStatuses();
    deviceStatusTimer = setInterval(refreshAllDeviceStatuses, DEVICE_STATUS_REFRESH_MS);
}

function stopDeviceStatusAutoRefresh() {
    if (deviceStatusTimer) {
        clearInterval(deviceStatusTimer);
        deviceStatusTimer = null;
    }
}

'@

    if ($page -notmatch 'function refreshDeviceStatus') {
        $page = $page.Replace('function renderDevices(devices) {', ($deviceStatusJs + 'function renderDevices(devices) {'))
    }

    $page = $page.Replace('        renderDevices(devicesRes.devices || []);', @'
        renderDevices(devicesRes.devices || []);
        startDeviceStatusAutoRefresh();
'@)

    $page = $page.Replace("    if (sectionId === 'section-devices') loadDevices();", @'
    if (sectionId === 'section-devices') {
        loadDevices();
    } else {
        stopDeviceStatusAutoRefresh();
    }
'@)

    $page = $page.Replace('document.getElementById(''devices-table-wrap'').addEventListener(''click'', e => {', @'
document.getElementById('devices-table-wrap').addEventListener('click', e => {
    const refreshBtn = e.target.closest('.btn-refresh-device-status');
    if (refreshBtn) {
        e.stopPropagation();
        refreshDeviceStatus(refreshBtn.dataset.id, refreshBtn);
        return;
    }
'@)
}

if ($page -notmatch 'font-awesome') {
    $page = $page.Replace('<link href="https://fonts.googleapis.com/css2?family=Roboto:wght@300;400;500;700&display=swap" rel="stylesheet">', '<link href="https://fonts.googleapis.com/css2?family=Roboto:wght@300;400;500;700&display=swap" rel="stylesheet">' + "`n" + '<link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/font-awesome/6.5.0/css/all.min.css">')
}

[System.IO.File]::WriteAllText($pagePath, $page)
Write-Output 'device status refresh patch applied'
