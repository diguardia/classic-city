# Publica una versión nueva de Classic City en Google Play con un solo comando:
#   1. revisa notas, ficha, imágenes, la cuenta de servicio y el código de versión (antes de compilar);
#   2. pone el worktree limpio de release (..\classic_city-release) en el commit pedido;
#   3. compila ahí el AAB firmado (tools\play\build-release.ps1, con las contraseñas guardadas);
#   4. lo sube a Play con las notas y los símbolos nativos, actualiza la ficha (textos, ícono, imagen
#      destacada y capturas en español e inglés) y confirma.
#
#   powershell -ExecutionPolicy Bypass -File tools\play\publish.ps1 -VersionName 1.0.0
#
# Notas de la versión: store\release-notes\<VersionName>\<idioma>.txt (es-419 y en-US, hasta 500
# caracteres cada una), commiteadas con el código. El código de versión de Android sale solo (el mayor
# que Play ya tiene + 1) salvo -VersionCode.
#   -Track       pista de Play (por defecto internal; production cuando esté probada).
#   -DryRun      hace todo menos confirmar: Play valida la subida y se descarta la edición.
#   -Aab <ruta>  no compila: sube ese AAB (el código de versión es el del AAB).
#   -Ref <rev>   qué commit compilar (por defecto HEAD de esta copia).
#   -SkipListing no toca la ficha (solo la versión).
# Configuración de una sola vez: docs/PLAY_STORE.md.
param(
    [Parameter(Mandatory = $true)][string]$VersionName,
    [int]$VersionCode = 0,
    [string]$Ref = "HEAD",
    [string]$Track = "internal",
    [string]$Aab = "",
    [string]$Worktree = "",
    [string]$Package = "com.loscocos.classiccity",
    [string]$ServiceAccount = "$env:USERPROFILE\keys\loscocos-play-publisher.json",
    [string]$Signing = "$env:USERPROFILE\keys\loscocos-signing.xml",
    [switch]$SkipListing,
    [switch]$DryRun
)
$ErrorActionPreference = "Stop"
. "$PSScriptRoot\play-api.ps1"
$repo = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$store = Join-Path $repo "store"
$languages = @("es-419", "en-US")
if (-not $Worktree) { $Worktree = Join-Path (Split-Path -Parent $repo) "classic_city-release" }
function Step([string]$text) { Write-Host ""; Write-Host "== $text" -ForegroundColor Cyan }
function Read-Text([string]$path) { (Get-Content -Raw -Encoding UTF8 $path).Trim() }

# --- 1. Todo lo que puede fallar, antes de los minutos de compilación ----------------------------
Step "Revisando antes de compilar"
if ($VersionName -notmatch '^\d+\.\d+\.\d+$') { throw "VersionName tiene que ser X.Y.Z (vino '$VersionName')" }
$notes = @{}
foreach ($lang in $languages) {
    $f = Join-Path $store "release-notes\$VersionName\$lang.txt"
    if (-not (Test-Path $f)) { throw "Faltan las notas de la versión: $f" }
    $text = Read-Text $f
    if (-not $text) { throw "Las notas están vacías: $f" }
    if ($text.Length -gt 500) { throw "Las notas $lang tienen $($text.Length) caracteres; Play acepta hasta 500." }
    $notes[$lang] = $text
    Write-Host "Notas $lang ($($text.Length) caracteres): $text"
}

$listing = @{}
if (-not $SkipListing) {
    foreach ($lang in $languages) {
        $dir = Join-Path $store "listing\$lang"
        $l = @{ title = Read-Text "$dir\title.txt"; short = Read-Text "$dir\short.txt"; full = Read-Text "$dir\full.txt" }
        if ($l.title.Length -gt 30) { throw "Título ${lang}: $($l.title.Length) caracteres (máximo 30)" }
        if ($l.short.Length -gt 80) { throw "Descripción corta ${lang}: $($l.short.Length) caracteres (máximo 80)" }
        if ($l.full.Length -gt 4000) { throw "Descripción completa ${lang}: $($l.full.Length) caracteres (máximo 4000)" }
        if ("$($l.title) $($l.short) $($l.full)" -match "(?i)sim\s*city") { throw "La ficha $lang nombra SimCity: no se puede (marca de EA)." }
        $l.shots = @(Get-ChildItem (Join-Path $store "screenshots\$lang") -Filter *.png -ErrorAction SilentlyContinue | Sort-Object Name | ForEach-Object FullName)
        if ($l.shots.Count -lt 2 -or $l.shots.Count -gt 8) { throw "Capturas ${lang}: hay $($l.shots.Count); Play pide de 2 a 8 (store\screenshots\$lang)" }
        $listing[$lang] = $l
    }
    foreach ($img in @("play-icon-512.png", "feature.png")) {
        if (-not (Test-Path (Join-Path $store $img))) { throw "Falta store\$img (ver docs/PLAY_STORE.md, Recursos gráficos)" }
    }
    Write-Host "Ficha: títulos, descripciones, ícono, imagen destacada y capturas en $($languages -join ', ')."
}

if ($Aab) {
    if (-not (Test-Path $Aab)) { throw "No existe el AAB: $Aab" }
    $Aab = (Resolve-Path $Aab).Path
}
elseif (-not (Test-Path $Signing)) {
    Write-Warning "No hay contraseñas guardadas ($Signing): el build las va a pedir. Para no tipearlas: tools\play\save-signing-passwords.ps1"
}

$token = Get-PlayToken $ServiceAccount
try { $edit = New-PlayEdit $token $Package }
catch {
    if ("$_" -match "404|not found|No se encontr") {
        throw "Google Play no conoce $Package (o la cuenta de servicio no tiene permiso en esa app). Crear la app en Play Console y darle permiso a la cuenta de servicio: docs/PLAY_STORE.md, 'Configuración de una sola vez'."
    }
    throw
}
try { $maxCode = Get-PlayMaxVersionCode $token $Package $edit }
finally { Remove-PlayEdit $token $Package $edit }
Write-Host "Play: la cuenta de servicio entra; el código de versión más alto que hay es $maxCode."
if (-not $Aab) {
    if ($VersionCode -le 0) { $VersionCode = $maxCode + 1 }
    if ($VersionCode -le $maxCode) { throw "El código $VersionCode ya no sirve: Play ya tiene el $maxCode." }
    Write-Host "Versión a publicar: $VersionName (código $VersionCode) en '$Track'."
}

# --- 2 y 3. Worktree limpio y build firmado ------------------------------------------------------
if (-not $Aab) {
    $commit = (git -C $repo rev-parse --verify "$Ref^{commit}").Trim()
    if ($LASTEXITCODE -ne 0) { throw "No encuentro el commit '$Ref'" }
    if ($Ref -eq "HEAD" -and (git -C $repo status --porcelain --untracked-files=no)) {
        Write-Warning "Esta copia tiene cambios sin commitear: no entran en la versión (se compila el commit $($commit.Substring(0,7)))."
    }

    Step "Worktree de release en $($commit.Substring(0,7))"
    if (-not (Test-Path $Worktree)) {
        git -C $repo worktree add -B "release/$VersionName" $Worktree $commit
        if ($LASTEXITCODE -ne 0) { throw "No se pudo crear el worktree $Worktree" }
        Write-Host "Worktree nuevo: la primera compilación importa todo el proyecto y tarda más."
    }
    else {
        if (git -C $Worktree status --porcelain) {
            git -C $Worktree stash push --include-untracked -m "restos antes de publicar $VersionName" | Out-Null
            Write-Host "Había cambios en el worktree: quedaron en un stash."
        }
        git -C $Worktree checkout -q -B "release/$VersionName" $commit
        if ($LASTEXITCODE -ne 0) { throw "No se pudo poner el worktree en $commit" }
    }

    Step "Compilando el AAB firmado"
    & "$PSScriptRoot\build-release.ps1" -Root $Worktree -VersionName $VersionName -VersionCode $VersionCode -Signing $Signing | Out-Host
    $Aab = Join-Path $Worktree "Builds\Android\ClassicCity-$VersionName-$VersionCode.aab"
    if (-not (Test-Path $Aab)) { throw "El build no dejó $Aab" }
}
# Unity nombra los símbolos "<nombre del AAB>-<versión>-v<código>-IL2CPP.symbols.zip".
$symbols = Join-Path (Split-Path $Aab) ("{0}*-IL2CPP.symbols.zip" -f [IO.Path]::GetFileNameWithoutExtension($Aab))
$symbols = @(Get-ChildItem $symbols -ErrorAction SilentlyContinue | Sort-Object LastWriteTime | Select-Object -Last 1 -ExpandProperty FullName)[0]

# --- 4. Subida a Play -----------------------------------------------------------------------------
Step "Subiendo a Google Play ($([math]::Round((Get-Item $Aab).Length / 1MB)) MB)"
$token = Get-PlayToken $ServiceAccount
$edit = New-PlayEdit $token $Package
$committed = $false
try {
    $bundle = Send-PlayBundle $token $Package $edit $Aab
    $code = [long]$bundle.versionCode
    if ($VersionCode -gt 0 -and $code -ne $VersionCode) { throw "El AAB subido tiene el código $code y se esperaba $VersionCode." }
    Write-Host "AAB subido: código $code."
    if ($symbols -and (Test-Path $symbols)) {
        try { Send-PlayNativeSymbols $token $Package $edit $code $symbols; Write-Host "Símbolos nativos subidos." }
        catch { Write-Warning "No se pudieron subir los símbolos (la versión sigue igual): $_" }
    }
    $status = Set-PlayTrackRelease -Token $token -Package $Package -Edit $edit -Track $Track -Name "$VersionName ($code)" `
        -VersionCode $code -Notes $notes
    if ($status -eq "draft") { Write-Warning "La app todavía es un borrador en Play: la versión queda en borrador y se lanza a mano en Play Console la primera vez." }

    if (-not $SkipListing) {
        foreach ($lang in $languages) {
            $l = $listing[$lang]
            Set-PlayListing $token $Package $edit $lang $l.title $l.short $l.full
            Set-PlayImages $token $Package $edit $lang "icon" @((Join-Path $store "play-icon-512.png"))
            Set-PlayImages $token $Package $edit $lang "featureGraphic" @((Join-Path $store "feature.png"))
            Set-PlayImages $token $Package $edit $lang "phoneScreenshots" $l.shots
            Write-Host "Ficha $lang actualizada ($($l.shots.Count) capturas)."
        }
    }

    Test-PlayEdit $token $Package $edit
    Write-Host "Play validó la edición."
    if ($DryRun) {
        Step "Prueba (-DryRun): no se publica nada"
    }
    else {
        $sent = Complete-PlayEdit $token $Package $edit
        $committed = $true
        Step "Listo"
        if ($sent) { Write-Host "$VersionName ($code) quedó en '$Track'." }
        else { Write-Warning "$VersionName ($code) quedó guardada en '$Track' pero Google no la dejó mandar sola: tocar 'Enviar a revisión' en Play Console > Resumen de publicación." }
    }
}
finally {
    if (-not $committed) { try { Remove-PlayEdit $token $Package $edit } catch { } }
}

# El build deja cambios en el worktree (ajustes de Unity): se guardan aparte para que el próximo arranque limpio.
if ((Test-Path $Worktree) -and (git -C $Worktree status --porcelain)) {
    git -C $Worktree stash push -m "restos del build $VersionName" | Out-Null
}
