$ErrorActionPreference = 'Stop'

$dataDir = Join-Path $env:APPDATA 'BlinkNote'
$localDir = Join-Path $env:LOCALAPPDATA 'BlinkNote'
$shortcutPath = Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\BlinkNote.lnk'
$cfgPath = Join-Path $dataDir 'config.ini'

# Detect custom notes directory if configured
$notesDir = Join-Path $dataDir 'notes'
$customNotesDir = ''
if (Test-Path $cfgPath) {
    foreach ($line in (Get-Content -Path $cfgPath -Encoding UTF8 -ErrorAction SilentlyContinue)) {
        if ($line -match '^CustomNotesDir=(.+)$') {
            $val = $Matches[1].Trim()
            if ($val.Length -gt 0) {
                $customNotesDir = $val
                $notesDir = $val
            }
        }
    }
}

Write-Host ''
Write-Host '==> BlinkNote Uninstaller' -ForegroundColor Cyan

# Check for non-empty notes or saved images and warn user before deleting
$nonEmptyFiles = @()
if (Test-Path $notesDir) {
    foreach ($f in (Get-ChildItem -Path $notesDir -Filter '*.txt' -File -ErrorAction SilentlyContinue)) {
        $txt = [System.IO.File]::ReadAllText($f.FullName, [System.Text.Encoding]::UTF8).Trim()
        if ($txt.Length -gt 0) {
            $nonEmptyFiles += $f
        }
    }
}
$savedImages = @()
$imagesDir = Join-Path $notesDir 'images'
if (Test-Path $imagesDir) {
    $savedImages = @(Get-ChildItem -Path $imagesDir -Filter '*.png' -File -ErrorAction SilentlyContinue)
}

if ($nonEmptyFiles.Count -gt 0 -or $savedImages.Count -gt 0) {
    Write-Host "WARNING: Found $($nonEmptyFiles.Count) non-empty note(s) and $($savedImages.Count) saved image(s) in: $notesDir" -ForegroundColor Yellow
    $answer = Read-Host 'Delete all notes/images and completely uninstall BlinkNote? (y/N)'
    if ($answer -notmatch '^(y|yes)$') {
        Write-Host 'Uninstall cancelled. Your data is untouched.' -ForegroundColor Gray
        return
    }
}

# 1. Stop running BlinkNote process
$running = Get-Process -Name 'BlinkNote' -ErrorAction SilentlyContinue
if ($running) {
    Write-Host 'Stopping BlinkNote...' -ForegroundColor Gray
    $running | Stop-Process -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 600
}

# 2. Remove auto-start registry value
$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
if (Test-Path $runKey) {
    Remove-ItemProperty -Path $runKey -Name 'BlinkNote' -ErrorAction SilentlyContinue
}

# 3. Remove Start Menu shortcut
if (Test-Path $shortcutPath) {
    Remove-Item -Force $shortcutPath -ErrorAction SilentlyContinue
}

# 4. Remove custom notes and managed images safely (only BlinkNote's own tracked files, never unrelated user files)
if ($customNotesDir.Length -gt 0 -and (Test-Path $customNotesDir)) {
    $tabsFile = Join-Path $customNotesDir '_tabs.tsv'
    $customImagesDir = Join-Path $customNotesDir 'images'
    if (Test-Path $tabsFile) {
        foreach ($line in (Get-Content -Path $tabsFile -Encoding UTF8 -ErrorAction SilentlyContinue)) {
            $id = ($line -split "`t")[0].Trim()
            if ($id -match '^\d{8}_\d{6}_[0-9a-fA-F]{4}$') {
                $nf = Join-Path $customNotesDir ($id + '.txt')
                if (Test-Path $nf) { Remove-Item -Force $nf -ErrorAction SilentlyContinue }
                if (Test-Path $customImagesDir) {
                    Get-ChildItem -Path $customImagesDir -Filter ($id + '__*.png') -File -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue
                }
            }
        }
        Remove-Item -Force $tabsFile -ErrorAction SilentlyContinue
    }
    if ((Test-Path $customImagesDir) -and (Get-ChildItem -Path $customImagesDir -Force -ErrorAction SilentlyContinue | Measure-Object).Count -eq 0) {
        Remove-Item -Force $customImagesDir -ErrorAction SilentlyContinue
    }
    # Remove custom dir only if empty
    if ((Get-ChildItem -Path $customNotesDir -Force -ErrorAction SilentlyContinue | Measure-Object).Count -eq 0) {
        Remove-Item -Force $customNotesDir -ErrorAction SilentlyContinue
    }
}

# 5. Remove AppData and LocalAppData BlinkNote directories
if (Test-Path $dataDir) {
    Remove-Item -Recurse -Force $dataDir -ErrorAction SilentlyContinue
}
if (Test-Path $localDir) {
    Remove-Item -Recurse -Force $localDir -ErrorAction SilentlyContinue
}

Write-Host ''
Write-Host 'BlinkNote has been completely uninstalled.' -ForegroundColor Green
Write-Host ''
