# Быстрая настройка БД EduPractice2 (Windows PowerShell)
param(
    [string]$PgPassword = "postgres"
)

$ErrorActionPreference = "Stop"
$Root = $PSScriptRoot

Write-Host "=== EduPractice2: PostgreSQL setup ===" -ForegroundColor Cyan

if (-not (Get-Command python -ErrorAction SilentlyContinue)) {
    Write-Error "Python was not found. Install Python 3 and add it to PATH."
}

$env:PGHOST = "localhost"
$env:PGPORT = "5432"
$env:PGUSER = "postgres"
$env:PGPASSWORD = $PgPassword
$env:PGDATABASE = "EducationPracticeCompany"

python -m pip install -r "$Root\sql\requirements.txt"
python "$Root\sql\run_setup.py"

Write-Host ""
Write-Host "Done. Check connection string in EduPractice2/App.axaml.cs" -ForegroundColor Green
Write-Host ("Run: dotnet run --project ""{0}\EduPractice2\EduPractice2.csproj""" -f $Root)
