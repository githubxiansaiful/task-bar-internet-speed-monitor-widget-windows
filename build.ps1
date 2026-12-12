$ErrorActionPreference = 'Stop'
$compiler = Join-Path ([Runtime.InteropServices.RuntimeEnvironment]::GetRuntimeDirectory()) 'csc.exe'
$output = Join-Path $PSScriptRoot 'SpeedMonitor.exe'
$sources = 'Program.cs', 'TrafficMeter.cs', 'TrayMonitor.cs', 'TrayBadge.cs', 'DetailsPopup.cs' |
    ForEach-Object { Join-Path $PSScriptRoot $_ }

& $compiler /nologo /target:winexe /optimize+ /warnaserror+ "/out:$output" /reference:System.Drawing.dll /reference:System.Windows.Forms.dll $sources
if ($LASTEXITCODE -ne 0) {
    throw "Build failed with compiler exit code $LASTEXITCODE."
}

Get-Item -LiteralPath $output
