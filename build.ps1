$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'

if (-not (Test-Path $csc)) {
    throw "csc.exe not found: $csc"
}

$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force -Path $dist | Out-Null

$out = Join-Path $dist 'Antipatch.exe'
$icon = Join-Path $root 'assets\icon.ico'

$cscArgs = @(
    '/nologo'
    '/target:winexe'
    '/optimize+'
    "/out:$out"
    '/r:System.Windows.Forms.dll'
    '/r:System.Drawing.dll'
    (Join-Path $root 'src\Antipatch.cs')
    (Join-Path $root 'src\AssemblyInfo.cs')
)

if (Test-Path $icon) {
    $cscArgs = @('/win32icon:' + $icon) + $cscArgs
}

& $csc @cscArgs
if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code $LASTEXITCODE"
}

$hash = (Get-FileHash $out -Algorithm SHA256).Hash.ToLower()
"$hash  Antipatch.exe" | Set-Content (Join-Path $dist 'Antipatch.exe.sha256') -Encoding ascii

Write-Host "Built: $out"
Write-Host "SHA256: $hash"
