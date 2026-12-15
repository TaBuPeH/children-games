param([switch]$Test, [switch]$Art)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    if ($Art) {
        if (Test-Path checks/tools/PIL) { $env:PYTHONPATH = (Resolve-Path checks/tools).Path }
        python src/art.py
        if ($LASTEXITCODE) { throw 'Art generation failed' }
        python src/tree_art.py
        if ($LASTEXITCODE) { throw 'Campaign art generation failed' }
    }
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    $sources = (Get-ChildItem src/*.cs).FullName
    $images = Get-ChildItem art/*.png | ForEach-Object { "/resource:$($_.FullName),$($_.Name)" }
    $options = @('/nologo','/platform:x64','/optimize+','/warnaserror+','/win32icon:art/sunpaw.ico','/reference:System.Drawing.dll','/reference:System.Windows.Forms.dll')
    # Include the official x64 runtime archive and license in the single executable.
    $version = '3.4.22'
    $hashes = @{
        x64 = '274a51d063f1e66dc4a529af80e52e5f9de382be3f045b84f0560d76b277f417'
    }
    $cache = New-Item -ItemType Directory -Force -Path checks/sdl
    $options += '/reference:System.IO.Compression.dll'
    foreach ($arch in 'x64') {
        $name = "SDL3-$version-win32-$arch.zip"
        $zip = Join-Path $cache.FullName $name
        if (-not (Test-Path -LiteralPath $zip)) {
            $url = "https://github.com/libsdl-org/SDL/releases/download/release-$version/$name"
            Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $zip
        }
        if ((Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash -ne $hashes[$arch]) {
            throw "Unexpected SDL archive checksum. Remove $zip and rebuild."
        }
        $options += "/resource:$zip,SDL3-$arch.zip"
    }
    & $compiler @options @images /target:winexe /out:SunpawDojo.exe @sources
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
