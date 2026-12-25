$ErrorActionPreference = 'Stop'

# Enable TLS 1.2 for Windows PowerShell 5.1 compatibility
try {
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
} catch {
}

$repo = 'Crayon-hua/BlinkNote'
$installDir = Join-Path $env:LOCALAPPDATA 'BlinkNote'
$exePath = Join-Path $installDir 'BlinkNote.exe'
$tempPath = Join-Path $installDir 'BlinkNote.exe.download'

Write-Host ''
Write-Host '==> BlinkNote Installer' -ForegroundColor Cyan
Write-Host 'Fetching latest release info from GitHub...' -ForegroundColor Gray

$headers = @{
    'User-Agent' = 'BlinkNote-Installer'
    'Accept'     = 'application/vnd.github+json'
}

$release = Invoke-RestMethod -Uri "https://api.github.com/repos/$repo/releases/latest" -Headers $headers
$tag = $release.tag_name
$asset = $release.assets | Where-Object { $_.name -eq 'BlinkNote.exe' } | Select-Object -First 1

if (-not $asset) {
    $downloadUrl = "https://github.com/$repo/releases/latest/download/BlinkNote.exe"
} else {
    $downloadUrl = $asset.browser_download_url
}

New-Item -ItemType Directory -Force -Path $installDir | Out-Null

Write-Host "Downloading BlinkNote $tag ..." -ForegroundColor Gray
Invoke-WebRequest -Uri $downloadUrl -OutFile $tempPath -UseBasicParsing -Headers $headers

# Verify downloaded file is a valid Windows PE executable
$bytes = [System.IO.File]::ReadAllBytes($tempPath)
if ($bytes.Length -lt 10240 -or $bytes[0] -ne 0x4D -or $bytes[1] -ne 0x5A) {
    Remove-Item -Force $tempPath -ErrorAction SilentlyContinue
    throw 'Downloaded file validation failed. Please try again or download manually from GitHub Releases.'
}

# Stop existing BlinkNote process if currently running
$running = Get-Process -Name 'BlinkNote' -ErrorAction SilentlyContinue
if ($running) {
    Write-Host 'Stopping running BlinkNote instance...' -ForegroundColor Gray
    $running | Stop-Process -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 600
}

Move-Item -Path $tempPath -Destination $exePath -Force

# Update auto-start path if already enabled so it always points to the latest installed copy
try {
    $runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
    $existing = Get-ItemProperty -Path $runKey -Name 'BlinkNote' -ErrorAction SilentlyContinue
    if ($existing -and $existing.BlinkNote) {
        Set-ItemProperty -Path $runKey -Name 'BlinkNote' -Value "`"$exePath`" --silent"
    }
} catch {
}

# Create Start Menu shortcut
try {
    $startMenuDir = Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs'
    $shortcutPath = Join-Path $startMenuDir 'BlinkNote.lnk'
    $wsh = New-Object -ComObject WScript.Shell
    $sc = $wsh.CreateShortcut($shortcutPath)
    $sc.TargetPath = $exePath
    $sc.WorkingDirectory = $installDir
    $sc.Description = 'BlinkNote - Lightweight Windows Scratchpad'
    $sc.Save()
} catch {
}

Write-Host ''
Write-Host "Installed BlinkNote $tag successfully!" -ForegroundColor Green
Write-Host "Location : $exePath" -ForegroundColor White
Write-Host 'Hotkey   : Alt + Q (Show/Hide) | Esc (Hide to Tray)' -ForegroundColor White
Write-Host ''
Write-Host 'Launching BlinkNote...' -ForegroundColor Cyan
Start-Process -FilePath $exePath
