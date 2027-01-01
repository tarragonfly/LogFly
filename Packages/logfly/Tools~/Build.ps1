$ErrorActionPreference = 'Stop'
$package = Split-Path -Parent $PSScriptRoot
$solution = Join-Path $package 'Source~/LogFly.Generator.sln'

& dotnet build $solution -c Release -nologo -v q
if ($LASTEXITCODE -ne 0) {
    Write-Error 'Build failed.' -ErrorAction Continue
    exit 1
}

$built = Join-Path $package 'Source~/src/LogFly.Generator/bin/Release/netstandard2.0/LogFly.Generator.dll'
$installed = Join-Path $package 'Runtime/LogFly.Generator.dll'
$sameBytes = (Test-Path -LiteralPath $installed) -and
    ((Get-FileHash -LiteralPath $built).Hash -eq (Get-FileHash -LiteralPath $installed).Hash)
if ($sameBytes) {
    Write-Host 'Runtime/LogFly.Generator.dll is up to date.'
}
else {
    Copy-Item -LiteralPath $built -Destination $installed -Force
    Write-Host 'Copied the new LogFly.Generator.dll into Runtime/. Unity recompiles on its next refresh.'
}
exit 0
