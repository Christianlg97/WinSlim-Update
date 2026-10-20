<#
  Restaura las claves ElevationPolicy de ClickOnce (dfsvc.exe de .NET 4) que KB5127694
  (.NET Framework 3.5/4.8.1 para Windows 11 26H2) espera encontrar. Valores tomados de los
  manifiestos de Microsoft amd64/wow64_dfsvc 4.0.15928.125 y 4.0.15920.100 de WinSxS.

  - Solo crea claves que falten; no modifica las existentes.
  - Antes de escribir exporta una copia de seguridad de ElevationPolicy (64 y 32 bits).
  - -Comprobar: solo informa, no escribe nada.
#>
param([switch]$Comprobar)
$ErrorActionPreference = 'Stop'

$net64 = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319\'
$net32 = Join-Path $env:SystemRoot 'Microsoft.NET\Framework\v4.0.30319\'
$policy64 = 'SOFTWARE\Microsoft\Internet Explorer\Low Rights\ElevationPolicy'
$policy32 = 'SOFTWARE\Wow6432Node\Microsoft\Internet Explorer\Low Rights\ElevationPolicy'
$clsid = '{20FD4E26-8E0F-4F73-A0E0-F27B8C57BE6F}'

$keys = @(
    @{ Path = "$policy64\{1F1E561D-AF17-4510-B996-351BBA0862A7}"; Values = [ordered]@{ CLSID = $clsid; Policy = 3 } },
    @{ Path = "$policy64\{C8999AEC-AECE-4E27-9BCB-5358B13F9FF9}"; Values = [ordered]@{ AppPath = $net64; AppName = 'dfsvc.exe'; Policy = 3 } },
    @{ Path = "$policy32\{C8999AED-AECE-4E27-9BCB-5358B13F9FF9}"; Values = [ordered]@{ AppName = 'dfsvc.exe'; AppPath = $net64; Policy = 3 } },
    @{ Path = "$policy32\{C8999AEC-AECE-4E27-9BCB-5358B13F9FF9}"; Values = [ordered]@{ Policy = 3; AppName = 'dfsvc.exe'; AppPath = $net32 } },
    @{ Path = "$policy32\{1F1E561D-AF17-4510-B996-351BBA0862A7}"; Values = [ordered]@{ CLSID = $clsid; Policy = 3 } }
)

$hklm = [Microsoft.Win32.RegistryKey]::OpenBaseKey('LocalMachine', [Microsoft.Win32.RegistryView]::Registry64)
$missing = @($keys | Where-Object { $null -eq $hklm.OpenSubKey($_.Path) })
foreach ($key in $keys) {
    $state = if ($missing -contains $key) { 'FALTA' } else { 'OK   ' }
    Write-Host "$state HKLM\$($key.Path)"
}
if ($missing.Count -eq 0) { Write-Host 'No falta ninguna clave. No se ha cambiado nada.'; return }
if ($Comprobar) { Write-Host "Faltan $($missing.Count) claves. Ejecuta sin -Comprobar para crearlas."; return }
$admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $admin) { throw 'Ejecuta PowerShell como administrador para crear las claves.' }

$backup = Join-Path $PSScriptRoot ("ElevationPolicy-backup-{0:yyyyMMdd-HHmmss}" -f (Get-Date))
& reg.exe export "HKLM\$policy64" "$backup-64.reg" /y | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'No se pudo exportar la copia de seguridad de 64 bits.' }
& reg.exe export "HKLM\$policy32" "$backup-32.reg" /y | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'No se pudo exportar la copia de seguridad de 32 bits.' }
Write-Host "Copia de seguridad: $backup-64.reg / $backup-32.reg"

foreach ($key in $missing) {
    $created = $hklm.CreateSubKey($key.Path)
    try {
        foreach ($name in $key.Values.Keys) {
            $value = $key.Values[$name]
            $kind = if ($value -is [int]) { [Microsoft.Win32.RegistryValueKind]::DWord } else { [Microsoft.Win32.RegistryValueKind]::String }
            $created.SetValue($name, $value, $kind)
        }
    } finally { $created.Close() }
    Write-Host "Creada HKLM\$($key.Path)"
}
Write-Host ''
Write-Host 'Siguiente paso: reinicia, instala KB5127694 desde WinSlim Update y reinicia cuando lo pida.'
Write-Host 'Si vuelve a fallar, copia C:\Windows\Logs\CBS\CBS.log antes de que se limpie.'
