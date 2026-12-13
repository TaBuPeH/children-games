param([switch]$Test, [switch]$Art)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    if ($Art) {
        python src/art.py
        if ($LASTEXITCODE) { throw 'Art generation failed' }
    }
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    $sources = (Get-ChildItem src/*.cs).FullName
    $images = Get-ChildItem art/*.png | ForEach-Object { "/resource:$($_.FullName),$($_.Name)" }
    $options = @('/nologo','/optimize+','/warnaserror+','/win32icon:art/wolf.ico','/reference:System.Drawing.dll','/reference:System.Windows.Forms.dll')
    & $compiler @options @images /target:winexe /out:EggShift.exe @sources
    if ($LASTEXITCODE) { throw 'Compilation failed' }
    if ($Test) {
        New-Item -ItemType Directory -Force -Path checks | Out-Null
        & $compiler @options @images /target:exe /main:Tests /out:checks/Tests.exe @sources Tests.cs
        if ($LASTEXITCODE) { throw 'Test compilation failed' }
        & .\checks\Tests.exe
        if ($LASTEXITCODE) { throw 'Checks failed' }
    }
} finally {
    Pop-Location
}
