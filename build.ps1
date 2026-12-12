param([string]$OutputName = 'SpeedMonitor.exe')

$ErrorActionPreference = 'Stop'
$runtime = [Runtime.InteropServices.RuntimeEnvironment]::GetRuntimeDirectory()
$compiler = Join-Path $runtime 'csc.exe'
$output = Join-Path $PSScriptRoot $OutputName
$manifest = Join-Path $PSScriptRoot 'app.manifest'
$icon = Join-Path $PSScriptRoot 'SpeedMonitor.ico'
$sources = 'Program.cs', 'TrafficMeter.cs', 'TrayMonitor.cs', 'TrayBadge.cs', 'DetailsPopup.cs', 'StartupRegistration.cs', 'TaskbarLayout.cs', 'TaskbarText.cs' |
    ForEach-Object { Join-Path $PSScriptRoot $_ }
$references = 'PresentationFramework', 'PresentationCore', 'WindowsBase', 'UIAutomationClient', 'UIAutomationTypes' |
    ForEach-Object { '/reference:' + (Join-Path $runtime "WPF\$_.dll") }

& $compiler /nologo /target:winexe /optimize+ /warnaserror+ "/out:$output" "/win32manifest:$manifest" "/win32icon:$icon" /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Xaml.dll $references $sources
if ($LASTEXITCODE -ne 0) {
    throw "Build failed with compiler exit code $LASTEXITCODE."
}

Get-Item -LiteralPath $output
