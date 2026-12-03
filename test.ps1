<#
.SYNOPSIS
    Runs every test: .NET (unit + integration) and Angular.
.PARAMETER SkipIntegration
    Skips the tests that need Docker (Category=Integration).
#>
param([switch] $SkipIntegration)

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$dotnetArgs = @('test', '--solution', 'VenueBookings.slnx')
if ($SkipIntegration) { $dotnetArgs += @('--', '--filter-not-trait', 'Category=Integration', '--ignore-exit-code', '8') }
Push-Location backend
try {
    dotnet @dotnetArgs
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}
finally {
    Pop-Location
}

Push-Location web
try {
    if (-not (Test-Path node_modules)) { npm ci; if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE } }
    npm test -- --watch=false
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}
finally {
    Pop-Location
}

Write-Host 'All tests passed.' -ForegroundColor Green
