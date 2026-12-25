param(
    [string]$Version = '1.0.0',
    [string]$OutFile = ''
)

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'

if (-not (Test-Path $csc)) {
    throw "未找到 .NET Framework 4.x 编译器: $csc"
}

$cleanVersion = $Version.TrimStart('v')
if ($cleanVersion -notmatch '^\d+\.\d+\.\d+(\.\d+)?$') {
    $cleanVersion = '1.0.0'
}
$asmVersion = if (($cleanVersion -split '\.').Count -eq 3) { "$cleanVersion.0" } else { $cleanVersion }

# Generate AssemblyInfo metadata
$asmInfoPath = Join-Path $root 'src\AssemblyInfo.g.cs'
@"
using System.Reflection;

[assembly: AssemblyTitle("瞬笺 BlinkNote")]
[assembly: AssemblyDescription("极致轻量的 Windows 随手记悬浮便签")]
[assembly: AssemblyProduct("BlinkNote")]
[assembly: AssemblyVersion("$asmVersion")]
[assembly: AssemblyFileVersion("$asmVersion")]
"@ | Set-Content -Path $asmInfoPath -Encoding UTF8

# Generate clean multi-size PNG-in-ICO file for the executable icon
Add-Type -AssemblyName System.Drawing
$assetsDir = Join-Path $root 'assets'
if (-not (Test-Path $assetsDir)) { New-Item -ItemType Directory -Path $assetsDir | Out-Null }
$icoPath = Join-Path $assetsDir 'BlinkNote.ico'

$sizes = @(16, 32, 48, 64)
$pngBlobs = @()
foreach ($sz in $sizes) {
    $bmp = New-Object System.Drawing.Bitmap($sz, $sz)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::Transparent)

    $pad = [int][Math]::Max(1, [Math]::Round($sz * 0.06))
    $w = $sz - $pad * 2
    $r = [int][Math]::Max(2, [Math]::Round($sz * 0.22))
    $d = $r * 2
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc($pad, $pad, $d, $d, 180, 90)
    $path.AddArc($pad + $w - $d, $pad, $d, $d, 270, 90)
    $path.AddArc($pad + $w - $d, $pad + $w - $d, $d, $d, 0, 90)
    $path.AddArc($pad, $pad + $w - $d, $d, $d, 90, 90)
    $path.CloseFigure()

    $rect = New-Object System.Drawing.Rectangle($pad, $pad, $w, $w)
    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        $rect,
        [System.Drawing.Color]::FromArgb(98, 158, 255),
        [System.Drawing.Color]::FromArgb(62, 108, 232),
        45.0
    )
    $g.FillPath($brush, $path)

    $penW = [float][Math]::Max(1.2, $sz * 0.07)
    $pen = New-Object System.Drawing.Pen([System.Drawing.Color]::White, $penW)
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $g.DrawLine($pen, [float]($sz * 0.28), [float]($sz * 0.34), [float]($sz * 0.69), [float]($sz * 0.34))
    $g.DrawLine($pen, [float]($sz * 0.28), [float]($sz * 0.50), [float]($sz * 0.69), [float]($sz * 0.50))
    $g.DrawLine($pen, [float]($sz * 0.28), [float]($sz * 0.66), [float]($sz * 0.50), [float]($sz * 0.66))

    $dotBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 224, 112))
    $dotSz = [float]($sz * 0.14)
    $g.FillEllipse($dotBrush, [float]($sz * 0.61), [float]($sz * 0.60), $dotSz, $dotSz)

    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngBlobs += ,($ms.ToArray())

    $ms.Dispose(); $dotBrush.Dispose(); $pen.Dispose(); $brush.Dispose(); $path.Dispose(); $g.Dispose(); $bmp.Dispose()
}

$icoStream = [System.IO.File]::Create($icoPath)
$bw = New-Object System.IO.BinaryWriter($icoStream)
$bw.Write([UInt16]0)
$bw.Write([UInt16]1)
$bw.Write([UInt16]$sizes.Count)

$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $sz = $sizes[$i]
    $blob = $pngBlobs[$i]
    $bw.Write([byte]($(if ($sz -ge 256) { 0 } else { $sz })))
    $bw.Write([byte]($(if ($sz -ge 256) { 0 } else { $sz })))
    $bw.Write([byte]0)
    $bw.Write([byte]0)
    $bw.Write([UInt16]1)
    $bw.Write([UInt16]32)
    $bw.Write([UInt32]$blob.Length)
    $bw.Write([UInt32]$offset)
    $offset += $blob.Length
}
foreach ($blob in $pngBlobs) {
    $bw.Write($blob)
}
$bw.Dispose()
$icoStream.Dispose()

$outExe = if ([string]::IsNullOrWhiteSpace($OutFile)) { Join-Path $root 'BlinkNote.exe' } else { $OutFile }
$sources = @(
    $asmInfoPath,
    (Join-Path $root 'src\NativeMethods.cs'),
    (Join-Path $root 'src\AppConfig.cs'),
    (Join-Path $root 'src\NoteStore.cs'),
    (Join-Path $root 'src\EditorHelpers.cs'),
    (Join-Path $root 'src\InlineImageHelper.cs'),
    (Join-Path $root 'src\NoteRichEditor.cs'),
    (Join-Path $root 'src\DetachedNoteForm.cs'),
    (Join-Path $root 'src\Theme.cs'),
    (Join-Path $root 'src\UpdateChecker.cs'),
    (Join-Path $root 'src\Uninstaller.cs'),
    (Join-Path $root 'src\HotkeyDialog.cs'),
    (Join-Path $root 'src\MainForm.cs'),
    (Join-Path $root 'src\Program.cs')
)

& $csc `
    /nologo `
    /target:winexe `
    /optimize+ `
    /platform:anycpu `
    /codepage:65001 `
    /utf8output `
    /win32icon:$icoPath `
    /out:$outExe `
    /reference:System.dll `
    /reference:System.Core.dll `
    /reference:System.Drawing.dll `
    /reference:System.Windows.Forms.dll `
    $sources

if ($LASTEXITCODE -ne 0) {
    throw "编译失败，退出码: $LASTEXITCODE"
}

$info = Get-Item $outExe
Write-Host ("编译成功: {0} ({1:N1} KB, v{2})" -f $info.FullName, ($info.Length / 1KB), $asmVersion) -ForegroundColor Green
