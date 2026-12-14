# Build de release para Google Play: AAB firmado con la clave de subida (la misma de Los Cocos Tycoon).
# Usa las contraseñas guardadas con tools\play\save-signing-passwords.ps1 (cifradas para tu usuario de
# Windows); si no hay, o con -AskPasswords, las pide. Corre BuildScript.BuildAndroidRelease en modo batch:
# Unity tiene que estar cerrado para ese proyecto.
#
#   powershell -ExecutionPolicy Bypass -File tools\play\build-release.ps1 -VersionName 1.0.0 -VersionCode 1
#
# -Root compila otra copia del repo (por ejemplo el worktree limpio de release). Para compilar y subir a
# Google Play de una vez: tools\play\publish.ps1. Ver docs/PLAY_STORE.md.
param(
    [Parameter(Mandatory = $true)][string]$VersionName,
    [Parameter(Mandatory = $true)][int]$VersionCode,
    [string]$Root = "",
    [string]$Keystore = "$env:USERPROFILE\keys\loscocos-upload.jks",
    [string]$Alias = "upload",
    [string]$Signing = "$env:USERPROFILE\keys\loscocos-signing.xml",
    [string]$Unity = "D:\Unity\Editors\6000.5.6f1\Editor\Unity.exe",
    [switch]$AskPasswords
)
$ErrorActionPreference = "Stop"
$root = if ($Root) { (Resolve-Path $Root).Path } else { Split-Path -Parent (Split-Path -Parent $PSScriptRoot) }
$project = Join-Path $root "unity"
if (-not (Test-Path $Keystore)) { throw "No existe la clave de subida: $Keystore" }

function ConvertTo-Plain([Security.SecureString]$secure) {
    $ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
    try { return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr) }
    finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr) }
}

$env:CLASSICCITY_KEYSTORE = $Keystore
$env:CLASSICCITY_KEY_ALIAS = $Alias
if (-not $AskPasswords -and (Test-Path $Signing)) {
    $saved = Import-Clixml $Signing
    $env:CLASSICCITY_KEYSTORE_PASS = ConvertTo-Plain (ConvertTo-SecureString $saved.StorePass)
    $env:CLASSICCITY_KEY_PASS = ConvertTo-Plain (ConvertTo-SecureString $saved.KeyPass)
    Write-Host "Contraseñas: las guardadas en $Signing"
}
else {
    $env:CLASSICCITY_KEYSTORE_PASS = ConvertTo-Plain (Read-Host -AsSecureString "Contraseña del keystore")
    $keyPass = ConvertTo-Plain (Read-Host -AsSecureString "Contraseña de la clave (Enter = la misma)")
    $env:CLASSICCITY_KEY_PASS = if ($keyPass) { $keyPass } else { $env:CLASSICCITY_KEYSTORE_PASS }
}

$out = Join-Path $root "Builds\Android"
$log = Join-Path $out "release.log"
New-Item -ItemType Directory -Force $out | Out-Null
Remove-Item (Join-Path $project "Temp\UnityLockfile") -ErrorAction SilentlyContinue
$unityArgs = @("-batchmode", "-quit", "-projectPath", "`"$project`"", "-buildTarget", "Android",
    "-executeMethod", "ClassicCity.EditorTools.BuildScript.BuildAndroidRelease", "-logFile", "`"$log`"",
    "-versionName", $VersionName, "-versionCode", $VersionCode)
Write-Host "Compilando $VersionName (código $VersionCode)... (log en $log)"
try { $p = Start-Process -FilePath $Unity -Wait -PassThru -NoNewWindow -ArgumentList $unityArgs }
finally { Remove-Item Env:CLASSICCITY_KEYSTORE_PASS, Env:CLASSICCITY_KEY_PASS -ErrorAction SilentlyContinue }

Select-String -Path $log -Pattern "\[ClassicCity\] (Build|Version)" | ForEach-Object { $_.Line }
$aab = Join-Path $out "ClassicCity-$VersionName-$VersionCode.aab"
$ok = Select-String -Path $log -Pattern "\[ClassicCity\] Build Android: Succeeded" -Quiet
if (-not $ok -or -not (Test-Path $aab)) { throw "El build falló (código $($p.ExitCode)). Ver $log" }
# Unity 6000.5 a veces se cae al cerrarse después de terminar bien el build: si el log dice Succeeded, sirve.
if ($p.ExitCode -ne 0) { Write-Warning "Unity terminó con código $($p.ExitCode) al cerrarse, pero el build dice Succeeded: sigo." }
# La escena y ProjectSettings quedan tocados por ProjectSetup/BuildScript: no son parte de la versión.
git -C $root checkout -q -- unity/Assets/Scenes/Game.unity
Get-Item $aab | Select-Object Name, Length
