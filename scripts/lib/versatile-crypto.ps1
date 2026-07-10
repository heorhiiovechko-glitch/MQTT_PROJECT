# AES encrypt/decrypt matching Versatile.Common

function Get-VersatileAes {
    $EncryptionKey = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ"
    $salt = [byte[]](0x49, 0x76, 0x61, 0x6e, 0x20, 0x4d, 0x65, 0x64, 0x76, 0x65, 0x64, 0x65, 0x76)
    $pdb = New-Object System.Security.Cryptography.Rfc2898DeriveBytes($EncryptionKey, $salt)
    $aes = [System.Security.Cryptography.Aes]::Create()
    $aes.Key = $pdb.GetBytes(32)
    $aes.IV = $pdb.GetBytes(16)
    return $aes
}

function Encrypt-VersatileString {
    param([Parameter(Mandatory)][string]$PlainText)
    if ([string]::IsNullOrEmpty($PlainText)) { return "" }
    $aes = Get-VersatileAes
    $encryptor = $aes.CreateEncryptor()
    $clearBytes = [System.Text.Encoding]::Unicode.GetBytes($PlainText)
    $ms = New-Object System.IO.MemoryStream
    $cs = New-Object System.Security.Cryptography.CryptoStream($ms, $encryptor, [System.Security.Cryptography.CryptoStreamMode]::Write)
    $cs.Write($clearBytes, 0, $clearBytes.Length)
    $cs.Close()
    return [Convert]::ToBase64String($ms.ToArray())
}

function Decrypt-VersatileString {
    param([Parameter(Mandatory)][string]$CipherText)
    if ([string]::IsNullOrEmpty($CipherText)) { return "" }
    $CipherText = $CipherText.Replace(" ", "+")
    $aes = Get-VersatileAes
    $decryptor = $aes.CreateDecryptor()
    $cipherBytes = [Convert]::FromBase64String($CipherText)
    $ms = New-Object System.IO.MemoryStream
    $cs = New-Object System.Security.Cryptography.CryptoStream($ms, $decryptor, [System.Security.Cryptography.CryptoStreamMode]::Write)
    $cs.Write($cipherBytes, 0, $cipherBytes.Length)
    $cs.Close()
    return [System.Text.Encoding]::Unicode.GetString($ms.ToArray())
}
