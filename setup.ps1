<#
.SYNOPSIS
    Creates the local secrets once: .env for Docker Compose and user-secrets for running the projects from the IDE.
.DESCRIPTION
    Generates a random JWT signing key and Postgres password into .env (git-ignored). Running it again keeps the
    values already in .env and only re-applies them to the user-secrets of the projects.
#>
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

function New-RandomSecret([int] $bytes) {
    $buffer = New-Object byte[] $bytes
    [System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($buffer)
    return [Convert]::ToBase64String($buffer).TrimEnd('=').Replace('+', '-').Replace('/', '_')
}

$envFile = Join-Path $PSScriptRoot '.env'
$values = [ordered]@{}
if (Test-Path $envFile) {
    foreach ($line in Get-Content $envFile) {
        if ($line -match '^\s*([A-Z_]+)=(.*)$') { $values[$Matches[1]] = $Matches[2] }
    }
}
if (-not $values['JWT_SIGNING_KEY']) { $values['JWT_SIGNING_KEY'] = New-RandomSecret 48 }
if (-not $values['POSTGRES_PASSWORD']) { $values['POSTGRES_PASSWORD'] = New-RandomSecret 24 }
if (-not $values['POSTGRES_PORT']) { $values['POSTGRES_PORT'] = '5432' }

$content = ($values.GetEnumerator() | ForEach-Object { "$($_.Key)=$($_.Value)" }) -join "`n"
[System.IO.File]::WriteAllText($envFile, "$content`n", (New-Object System.Text.UTF8Encoding($false)))
Write-Host '.env is ready (git-ignored).'

$connectionString = "Host=localhost;Port=$($values['POSTGRES_PORT']);Database=venue_bookings;Username=venue_bookings;Password=$($values['POSTGRES_PASSWORD'])"
foreach ($api in 'VenueBookings.Identity.Api', 'VenueBookings.Bookings.Api') {
    dotnet user-secrets set 'Jwt:SigningKey' $values['JWT_SIGNING_KEY'] --project "backend/src/$api" | Out-Null
    dotnet user-secrets set 'ConnectionStrings:VenueBookings' $connectionString --project "backend/src/$api" | Out-Null
}
dotnet user-secrets set 'ConnectionStrings:VenueBookings' $connectionString --project 'backend/src/VenueBookings.DbSetup' | Out-Null
Write-Host 'User-secrets set for both APIs and DbSetup.'
