$ErrorActionPreference = 'Stop'
$game = Join-Path $PSScriptRoot 'SunpawDojo.exe'
if (-not (Test-Path -LiteralPath $game -PathType Leaf)) {
    throw 'SunpawDojo.exe is missing. Run .\build.ps1 first.'
}

# Let the Windows desktop launch the game so ending a short-lived terminal
# session cannot close the game along with its child processes.
Start-Process -FilePath (Join-Path $env:WINDIR 'explorer.exe') -ArgumentList ('"{0}"' -f $game)
