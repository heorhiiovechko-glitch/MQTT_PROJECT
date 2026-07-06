$old = 'D:\NextgenScada_8881_SGRESCADA\Versatile.Common.dll'
$new = 'D:\MQTT\Versatile 166ip Service\Versatile 166ip Service 8881\Vesratile.Common\bin\Release\Versatile.Common.dll'
foreach ($p in @($old, $new)) {
    $a = [Reflection.Assembly]::LoadFile($p)
    $len = (Get-Item $p).Length
    Write-Host "$p"
    Write-Host "  Version: $($a.GetName().Version)"
    Write-Host "  Runtime: $($a.ImageRuntimeVersion)"
    Write-Host "  Length:  $len"
}
