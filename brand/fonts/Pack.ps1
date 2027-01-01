param([string]$OutputFile)
$ErrorActionPreference = 'Stop'
# WPF resolves embedded font families from lower-case pack resource paths.
$writer = New-Object System.Resources.ResourceWriter($OutputFile)
try {
    foreach ($name in 'Amiri-Regular.ttf','NotoNastaliqUrdu.ttf','amiri-OFL.txt','notonastaliqurdu-OFL.txt') {
        $stream = [IO.File]::OpenRead((Join-Path $PSScriptRoot $name))
        $writer.AddResource("fonts/" + $name.ToLowerInvariant(), $stream, $true)
    }
} finally {
    $writer.Dispose()
}
