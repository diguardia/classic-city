# Funciones para la Google Play Developer API (androidpublisher v3), sin dependencias: se cargan con
#   . "$PSScriptRoot\play-api.ps1"
# Se autentica con una cuenta de servicio (archivo JSON fuera del repo, por defecto
# %USERPROFILE%\keys\loscocos-play-publisher.json, la misma de Los Cocos Tycoon) que en Play Console
# tiene permiso para publicar. Copiado de loscocostycoon/tools/play-api.ps1, más la ficha y las imágenes.
# Ver docs/PLAY_STORE.md.

[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
$script:PlayBase = "https://androidpublisher.googleapis.com/androidpublisher/v3/applications"
$script:PlayUploadBase = "https://androidpublisher.googleapis.com/upload/androidpublisher/v3/applications"

function ConvertTo-Base64Url([byte[]]$bytes) {
    [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_')
}

# Token OAuth de la cuenta de servicio (JWT firmado con su clave RSA, vale una hora).
function Get-PlayToken([string]$KeyFile) {
    if (-not (Test-Path $KeyFile)) { throw "No existe la clave de la cuenta de servicio: $KeyFile (ver docs/PLAY_STORE.md)" }
    $sa = Get-Content -Raw $KeyFile | ConvertFrom-Json
    $tokenUri = if ($sa.token_uri) { $sa.token_uri } else { "https://oauth2.googleapis.com/token" }
    $now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    $utf8 = [Text.Encoding]::UTF8
    $header = '{"alg":"RS256","typ":"JWT"}'
    $claims = @{ iss = $sa.client_email; scope = "https://www.googleapis.com/auth/androidpublisher"; aud = $tokenUri; iat = $now; exp = $now + 3600 } | ConvertTo-Json -Compress
    $unsigned = (ConvertTo-Base64Url $utf8.GetBytes($header)) + "." + (ConvertTo-Base64Url $utf8.GetBytes($claims))
    $der = [Convert]::FromBase64String(($sa.private_key -replace '-----[A-Z ]+-----', '' -replace '\s', ''))
    $key = [Security.Cryptography.CngKey]::Import($der, [Security.Cryptography.CngKeyBlobFormat]::Pkcs8PrivateBlob)
    $rsa = New-Object Security.Cryptography.RSACng $key
    try {
        $sig = $rsa.SignData($utf8.GetBytes($unsigned), [Security.Cryptography.HashAlgorithmName]::SHA256, [Security.Cryptography.RSASignaturePadding]::Pkcs1)
    }
    finally { $rsa.Dispose(); $key.Dispose() }
    $jwt = $unsigned + "." + (ConvertTo-Base64Url $sig)
    $body = "grant_type=urn%3Aietf%3Aparams%3Aoauth%3Agrant-type%3Ajwt-bearer&assertion=$jwt"
    try { $r = Invoke-RestMethod -Method Post -Uri $tokenUri -ContentType "application/x-www-form-urlencoded" -Body $body }
    catch { throw "Google no dio el token de la cuenta de servicio: $(if ($_.ErrorDetails.Message) { $_.ErrorDetails.Message } else { $_.Exception.Message })" }
    return $r.access_token
}

function Invoke-Play {
    param([string]$Token, [string]$Method, [string]$Url, $Body = $null, [string]$InFile = "", [int]$TimeoutSec = 300)
    $req = @{ Method = $Method; Uri = $Url; Headers = @{ Authorization = "Bearer $Token" }; TimeoutSec = $TimeoutSec }
    if ($InFile) { $req.InFile = $InFile; $req.ContentType = "application/octet-stream" }
    elseif ($null -ne $Body) {
        $req.ContentType = "application/json; charset=utf-8"
        $req.Body = [Text.Encoding]::UTF8.GetBytes(($Body | ConvertTo-Json -Depth 10 -Compress))
    }
    try { return Invoke-RestMethod @req }
    catch {
        $msg = if ($_.ErrorDetails.Message) { $_.ErrorDetails.Message } else { $_.Exception.Message }
        throw "Play API $Method $($Url -replace '\?.*$', ''): $msg"
    }
}

function New-PlayEdit([string]$Token, [string]$Package) {
    (Invoke-Play $Token Post "$script:PlayBase/$Package/edits" @{}).id
}

function Remove-PlayEdit([string]$Token, [string]$Package, [string]$Edit) {
    Invoke-Play $Token Delete "$script:PlayBase/$Package/edits/$Edit" | Out-Null
}

# El versionCode más alto que Play ya conoce (en cualquier pista o subido sin publicar).
function Get-PlayMaxVersionCode([string]$Token, [string]$Package, [string]$Edit) {
    $codes = @(0)
    $tracks = Invoke-Play $Token Get "$script:PlayBase/$Package/edits/$Edit/tracks"
    foreach ($t in @($tracks.tracks)) { foreach ($r in @($t.releases)) { foreach ($c in @($r.versionCodes)) { if ($c) { $codes += [long]$c } } } }
    $bundles = Invoke-Play $Token Get "$script:PlayBase/$Package/edits/$Edit/bundles"
    foreach ($b in @($bundles.bundles)) { if ($b.versionCode) { $codes += [long]$b.versionCode } }
    return ($codes | Measure-Object -Maximum).Maximum
}

# Subidas grandes con curl.exe (viene con Windows): Invoke-RestMethod de PowerShell 5.1 corta la
# conexión con los ~60 MB del AAB. El token va en un archivo de encabezados, no en la línea de comandos.
function Send-PlayFile([string]$Token, [string]$Url, [string]$File, [string]$ContentType = "application/octet-stream") {
    $headers = [IO.Path]::GetTempFileName()
    $out = [IO.Path]::GetTempFileName()
    try {
        [IO.File]::WriteAllText($headers, "Authorization: Bearer $Token`r`nContent-Type: $ContentType`r`n")
        $status = & curl.exe -sS --retry 3 --retry-all-errors --max-time 3600 -X POST -H "@$headers" `
            --data-binary "@$File" -o $out -w "%{http_code}" $Url
        $body = Get-Content -Raw -Encoding UTF8 $out
        if ($LASTEXITCODE -ne 0 -or $status -notmatch '^2') {
            throw "Play API Post $($Url -replace '\?.*$', ''): curl $LASTEXITCODE, HTTP $status $body"
        }
        return $body | ConvertFrom-Json
    }
    finally { Remove-Item $headers, $out -ErrorAction SilentlyContinue }
}

function Send-PlayBundle([string]$Token, [string]$Package, [string]$Edit, [string]$Aab) {
    Send-PlayFile $Token "$script:PlayUploadBase/$Package/edits/$Edit/bundles?uploadType=media" $Aab
}

# Símbolos nativos (el .zip de IL2CPP), para que los crashes de Android vitals se lean.
function Send-PlayNativeSymbols([string]$Token, [string]$Package, [string]$Edit, [long]$VersionCode, [string]$Zip) {
    Send-PlayFile $Token "$script:PlayUploadBase/$Package/edits/$Edit/apks/$VersionCode/deobfuscationFiles/nativeCode?uploadType=media" $Zip | Out-Null
}

# Notes: hashtable idioma -> texto. Devuelve el estado con que quedó: "completed", o "draft" si la app
# todavía es un borrador en Play (nunca publicada): Google solo acepta versiones en borrador ahí, y se
# terminan de lanzar a mano desde Play Console.
function Set-PlayTrackRelease {
    param([string]$Token, [string]$Package, [string]$Edit, [string]$Track, [string]$Name, [long]$VersionCode, [hashtable]$Notes)
    $releaseNotes = @($Notes.GetEnumerator() | Sort-Object Name | ForEach-Object { @{ language = $_.Name; text = $_.Value } })
    foreach ($status in @("completed", "draft")) {
        $body = @{
            track    = $Track
            releases = @(@{ name = $Name; versionCodes = @("$VersionCode"); status = $status; releaseNotes = $releaseNotes })
        }
        try {
            Invoke-Play $Token Put "$script:PlayBase/$Package/edits/$Edit/tracks/$Track" $body | Out-Null
            return $status
        }
        catch { if ($status -ne "completed" -or "$_" -notmatch "draft app") { throw } }
    }
}

# Textos de la ficha en un idioma (título <= 30, descripción corta <= 80, completa <= 4000).
function Set-PlayListing([string]$Token, [string]$Package, [string]$Edit, [string]$Language, [string]$Title, [string]$Short, [string]$Full) {
    $body = @{ language = $Language; title = $Title; shortDescription = $Short; fullDescription = $Full }
    Invoke-Play $Token Put "$script:PlayBase/$Package/edits/$Edit/listings/$Language" $body | Out-Null
}

# Reemplaza las imágenes de un tipo (icon, featureGraphic, phoneScreenshots, sevenInchScreenshots...) por los PNG dados.
function Set-PlayImages([string]$Token, [string]$Package, [string]$Edit, [string]$Language, [string]$Type, [string[]]$Files) {
    Invoke-Play $Token Delete "$script:PlayBase/$Package/edits/$Edit/listings/$Language/$Type" | Out-Null
    foreach ($f in $Files) {
        Send-PlayFile $Token "$script:PlayUploadBase/$Package/edits/$Edit/listings/$Language/${Type}?uploadType=media" $f "image/png" | Out-Null
    }
}

function Test-PlayEdit([string]$Token, [string]$Package, [string]$Edit) {
    Invoke-Play $Token Post "$script:PlayBase/$Package/edits/${Edit}:validate" | Out-Null
}

# Confirma la edición. Con la publicación administrada apagada, esto la manda sola a revisión.
# Si Google no deja mandarla sola (por ejemplo, hay algo rechazado), la guarda sin mandar y
# devuelve $false: hay que tocar "Enviar a revisión" en el Resumen de publicación.
function Complete-PlayEdit([string]$Token, [string]$Package, [string]$Edit) {
    try {
        Invoke-Play $Token Post "$script:PlayBase/$Package/edits/${Edit}:commit" | Out-Null
        return $true
    }
    catch {
        if ("$_" -notmatch "changesNotSentForReview") { throw }
        Invoke-Play $Token Post "$script:PlayBase/$Package/edits/${Edit}:commit?changesNotSentForReview=true" | Out-Null
        return $false
    }
}
