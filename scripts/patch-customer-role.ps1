$servicePath = 'D:\Scada\Lib\db_management_service.php'
$apiPath = 'D:\Scada\database_management_api.php'
$pagePath = 'D:\Scada\database_management.php'

# --- db_management_service.php ---
$service = Get-Content $servicePath -Raw

if ($service -notmatch 'function dbmgmt_list_user_types') {
    $userTypeFuncs = @'

function dbmgmt_list_user_types($db) {
    $types = array();
    $query = 'SELECT User_Type_ID, User_Type, User_Type_Description FROM va_master.user_type ORDER BY User_Type_ID ASC';
    if ($result = $db->query($query)) {
        while ($row = $result->fetch_assoc()) {
            $types[] = $row;
        }
    }
    return $types;
}

function dbmgmt_resolve_user_type_id($db, $userTypeId) {
    $userTypeId = (int)$userTypeId;
    if ($userTypeId <= 0) {
        return 4;
    }
    $stmt = $db->prepare('SELECT User_Type_ID FROM va_master.user_type WHERE User_Type_ID = ? LIMIT 1');
    $stmt->bind_param('i', $userTypeId);
    $stmt->execute();
    $result = $stmt->get_result();
    return $result->num_rows ? $userTypeId : 4;
}

'@
    $service = $service -replace 'function dbmgmt_list_customers\(\$db\) \{', ($userTypeFuncs + 'function dbmgmt_list_customers($db) {')
}

$service = $service -replace "SELECT u\.Account_ID, u\.Firstname, u\.Lastname, u\.Username, u\.E_Mail, u\.Phone, u\.Db_Name,\r?\n                     u\.User_Type_ID, u\.AdminAccess, u\.Valid_Till, u\.Date_Stamp,\r?\n                     \(SELECT COUNT\(\*\) FROM va_master\.device_register d WHERE d\.Account_ID = u\.Account_ID\) AS device_count\r?\n              FROM va_master\.user_master u\r?\n              WHERE u\.User_Type_ID = 4\r?\n                AND u\.Db_Name <> 'va_master'", @'
SELECT u.Account_ID, u.Firstname, u.Lastname, u.Username, u.E_Mail, u.Phone, u.Db_Name,
                     u.User_Type_ID, u.AdminAccess, u.Valid_Till, u.Date_Stamp,
                     ut.User_Type,
                     (SELECT COUNT(*) FROM va_master.device_register d WHERE d.Account_ID = u.Account_ID) AS device_count
              FROM va_master.user_master u
              LEFT JOIN va_master.user_type ut ON ut.User_Type_ID = u.User_Type_ID
              WHERE u.Db_Name <> 'va_master'
'@

$service = $service -replace '\$userType = 4;', '$userType = dbmgmt_resolve_user_type_id($db, isset($input[''user_type_id'']) ? $input[''user_type_id''] : 4);'

$service = $service -replace '\$password = trim\(isset\(\$input\[''password''\]\) \? \$input\[''password''\] : ''''\);\r?\n\r?\n    \$newDbName', @'
$password = trim(isset($input['password']) ? $input['password'] : '');
    $userType = dbmgmt_resolve_user_type_id($db, isset($input['user_type_id']) ? $input['user_type_id'] : $existing['User_Type_ID']);

    $newDbName
'@

$service = $service -replace 'SET Firstname = \?, Lastname = \?, Username = \?, Password = \?, E_Mail = \?, Phone = \?, Db_Name = \?\r?\n            WHERE Account_ID = \? AND Db_Name <> ''va_master''\);\r?\n        \$stmt->bind_param\(''sssssssi'', \$firstname, \$lastname, \$username, \$password, \$email, \$phone, \$newDbName, \$accountId\);', @'
SET Firstname = ?, Lastname = ?, Username = ?, Password = ?, E_Mail = ?, Phone = ?, Db_Name = ?, User_Type_ID = ?
            WHERE Account_ID = ? AND Db_Name <> ''va_master'');
        $stmt->bind_param('sssssssii', $firstname, $lastname, $username, $password, $email, $phone, $newDbName, $userType, $accountId);
'@

$service = $service -replace 'SET Firstname = \?, Lastname = \?, Username = \?, E_Mail = \?, Phone = \?, Db_Name = \?\r?\n            WHERE Account_ID = \? AND Db_Name <> ''va_master''\);\r?\n        \$stmt->bind_param\(''ssssssi'', \$firstname, \$lastname, \$username, \$email, \$phone, \$newDbName, \$accountId\);', @'
SET Firstname = ?, Lastname = ?, Username = ?, E_Mail = ?, Phone = ?, Db_Name = ?, User_Type_ID = ?
            WHERE Account_ID = ? AND Db_Name <> ''va_master'');
        $stmt->bind_param('ssssssii', $firstname, $lastname, $username, $email, $phone, $newDbName, $userType, $accountId);
'@

[System.IO.File]::WriteAllText($servicePath, $service)

# --- database_management_api.php ---
$api = Get-Content $apiPath -Raw
if ($api -notmatch 'list_user_types') {
    $api = $api -replace "case 'list_format_types':", @'
case 'list_user_types':
        dbmgmt_json_response(array('ok' => true, 'user_types' => dbmgmt_list_user_types($db)));
        break;

    case 'list_format_types':
'@
}
[System.IO.File]::WriteAllText($apiPath, $api)

# --- database_management.php ---
$page = Get-Content $pagePath -Raw

if ($page -notmatch 'customer-user-type') {
    $page = $page -replace '<div class="field"><label>Phone</label><input type="text" name="phone" id="customer-phone"></div>', @'
<div class="field"><label>Phone</label><input type="text" name="phone" id="customer-phone"></div>
                <div class="field"><label>Role *</label><select name="user_type_id" id="customer-user-type" required></select></div>
'@
}

$page = $page -replace 'let customerOptions = \[\];', "let customerOptions = []`nlet userTypes = [];"

$page = $page -replace '<td data-label="Database"><span class="badge">\$\{escapeHtml\(c\.Db_Name\)\}</span></td>', '<td data-label="Database"><span class="badge">${escapeHtml(c.Db_Name)}</span></td>`n            <td data-label="Role">${escapeHtml(c.User_Type || c.User_Type_ID)}</td>'

$page = $page -replace '<th>ID</th><th>Name</th><th>Username</th><th>Database</th><th>Email</th><th>Devices</th><th>Actions</th>', '<th>ID</th><th>Name</th><th>Username</th><th>Database</th><th>Role</th><th>Email</th><th>Devices</th><th>Actions</th>'

$ensureCustomerMeta = @'

function ensureCustomerMetaLoaded(callback) {
    if (userTypes.length) {
        callback();
        return;
    }
    api('list_user_types').then(res => {
        if (!res.ok) throw new Error(res.error || 'Failed to load roles');
        userTypes = res.user_types || [];
        callback();
    }).catch(err => showAlert(document.getElementById('global-alert'), err.message, 'error'));
}

function fillUserTypeSelect(select, selectedValue) {
    if (!userTypes.length) {
        select.innerHTML = '<option value="4">Customer</option>';
        return;
    }
    fillSelect(select, userTypes, selectedValue || 4, 'User_Type_ID', opt => opt.User_Type + (opt.User_Type_Description ? ' - ' + opt.User_Type_Description : ''));
}

'@

if ($page -notmatch 'function ensureCustomerMetaLoaded') {
    $page = $page -replace 'function openCustomerModal\(customer\) \{', ($ensureCustomerMeta + 'function openCustomerModal(customer) {')
}

$page = $page -replace "document\.getElementById\('customer-phone'\)\.value = customer \? customer\.Phone : '';", @'
document.getElementById('customer-phone').value = customer ? customer.Phone : '';
    fillUserTypeSelect(document.getElementById('customer-user-type'), customer ? customer.User_Type_ID : 4);
'@

$page = $page -replace "document\.getElementById\('btn-add-customer'\)\.addEventListener\('click', \(\) => openCustomerModal\(null\)\);", "document.getElementById('btn-add-customer').addEventListener('click', () => ensureCustomerMetaLoaded(() => openCustomerModal(null)));"

$page = $page -replace "const editBtn = e\.target\.closest\('\.btn-edit-customer'\);", @'
const editBtn = e.target.closest('.btn-edit-customer');
'@

$page = $page -replace "if \(customer\) openCustomerModal\(customer\);", 'if (customer) ensureCustomerMetaLoaded(() => openCustomerModal(customer));'

$page = $page -replace "db_name: document\.getElementById\('customer-db-name'\)\.value\.trim\(\)", "db_name: document.getElementById('customer-db-name').value.trim(),`n        user_type_id: document.getElementById('customer-user-type').value"

$page = $page -replace "if \(sectionId === 'section-customers'\) loadCustomers\(\);", "if (sectionId === 'section-customers') { ensureCustomerMetaLoaded(() => {}); loadCustomers(); }"

[System.IO.File]::WriteAllText($pagePath, $page)

Write-Output 'Customer role patch applied'
