param([string]$OutputName = 'Nexus PC Care v1.4.0.exe')
$ErrorActionPreference = 'Stop'
$projectDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$outputDir = Join-Path $projectDir 'dist'
$target = Join-Path $outputDir $OutputName
$manifest = Join-Path $projectDir 'app.manifest'
$petOpen = Join-Path $projectDir 'Assets\nexus-companion-open.png'
$petBlink = Join-Path $projectDir 'Assets\nexus-companion-blink.png'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path -LiteralPath $compiler)) {
    throw 'The .NET Framework C# compiler was not found.'
}
if (-not (Test-Path -LiteralPath $petOpen) -or -not (Test-Path -LiteralPath $petBlink)) {
    throw 'The desktop companion artwork is missing.'
}
if (-not (Test-Path -LiteralPath $outputDir)) {
    New-Item -ItemType Directory -Path $outputDir | Out-Null
}

$sources = @(Get-ChildItem -LiteralPath $projectDir -Filter '*.cs' | ForEach-Object { $_.FullName })
$arguments = @(
    '/nologo', '/target:winexe', '/platform:anycpu', '/optimize+',
    ('/win32manifest:' + $manifest), ('/out:' + $target),
    '/reference:System.dll', '/reference:System.Core.dll',
    '/reference:System.Drawing.dll', '/reference:System.Windows.Forms.dll',
    '/reference:System.Xml.dll', '/reference:System.Management.dll',
    ('/resource:' + $petOpen + ',NexusPcCare.Assets.nexus-companion-open.png'),
    ('/resource:' + $petBlink + ',NexusPcCare.Assets.nexus-companion-blink.png')
) + $sources

& $compiler @arguments
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE."
}
Write-Output "Created $target"
