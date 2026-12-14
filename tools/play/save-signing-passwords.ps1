# Guarda las contraseñas de la clave de subida, cifradas con tu usuario de Windows (DPAPI),
# para que build-release.ps1 y publish.ps1 (Classic City y Los Cocos Tycoon comparten la clave de subida) no las pidan en cada versión. Se corre una sola vez
# (o de nuevo si cambian). Antes de guardarlas las prueba con keytool.
#
#   powershell -ExecutionPolicy Bypass -File tools\play\save-signing-passwords.ps1
#
# El archivo (por defecto %USERPROFILE%\keys\loscocos-signing.xml) solo lo puede leer tu usuario
# en esta computadora: copiado a otra máquina o a otro usuario no sirve. Para dejar de usarlo,
# borrarlo: build-release.ps1 vuelve a pedir las contraseñas.
param(
    [string]$Out = "$env:USERPROFILE\keys\loscocos-signing.xml",
    [string]$Keystore = "$env:USERPROFILE\keys\loscocos-upload.jks",
    [string]$Alias = "upload",
    [string]$Unity = "D:\Unity\Editors\6000.5.6f1\Editor\Unity.exe"
)
$ErrorActionPreference = "Stop"
if (-not (Test-Path $Keystore)) { throw "No existe la clave de subida: $Keystore" }
$keytool = Join-Path (Split-Path $Unity) "Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe"

function ConvertTo-Plain([Security.SecureString]$s) {
    $ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($s)
    try { return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr) }
    finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr) }
}

$store = Read-Host -AsSecureString "Contraseña del keystore"
$key = Read-Host -AsSecureString "Contraseña de la clave (Enter = la misma)"
if ($key.Length -eq 0) { $key = $store }

if (Test-Path $keytool) {
    $env:LOSCOCOS_CHECK_PASS = ConvertTo-Plain $store
    try {
        & $keytool -list -keystore $Keystore -alias $Alias -storepass:env LOSCOCOS_CHECK_PASS | Out-Null
        $ok = $LASTEXITCODE -eq 0
    }
    finally { Remove-Item Env:LOSCOCOS_CHECK_PASS -ErrorAction SilentlyContinue }
    if (-not $ok) { throw "keytool no pudo abrir el keystore con esa contraseña: no se guardó nada." }
    Write-Host "keytool: la contraseña del keystore es correcta."
}
else { Write-Warning "No encontré keytool ($keytool): se guarda sin probar." }

New-Item -ItemType Directory -Force (Split-Path $Out) | Out-Null
[pscustomobject]@{
    Keystore = $Keystore
    Alias    = $Alias
    StorePass = ConvertFrom-SecureString $store
    KeyPass   = ConvertFrom-SecureString $key
} | Export-Clixml -Path $Out
Write-Host "Guardadas (cifradas para tu usuario) en $Out"
