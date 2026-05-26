# Быстрая настройка БД EduPractice2 (Windows PowerShell)
param(
    [string]$PgPassword = "postgres"
)

$ErrorActionPreference = "Stop"
$Root = $PSScriptRoot

Write-Host "=== EduPractice2: настройка PostgreSQL ===" -ForegroundColor Cyan

if (-not (Get-Command python -ErrorAction SilentlyContinue)) {
    Write-Error "Python не найден. Установите Python 3 и добавьте в PATH."
}

$env:PGHOST = "localhost"
$env:PGPORT = "5432"
$env:PGUSER = "postgres"
$env:PGPASSWORD = $PgPassword
$env:PGDATABASE = "EducationPracticeCompany"

python -m pip install -r "$Root\sql\requirements.txt"
python "$Root\sql\run_setup.py"

Write-Host ""
Write-Host "Готово. Проверьте строку подключения в EduPractice2/App.axaml.cs" -ForegroundColor Green
Write-Host "Запуск: dotnet run --project `"$Root\EduPractice2\EduPractice2.csproj`""
