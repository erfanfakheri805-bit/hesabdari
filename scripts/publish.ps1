# Produces artifacts/AccountingERP-Windows-x64.zip (self-contained) and SHA256SUMS.txt (Windows).
param([string]$Configuration = "Release")
$ErrorActionPreference = "Stop"
Set-Location (Join-Path $PSScriptRoot "..")

dotnet publish src/AccountingERP.Presentation.Wpf/AccountingERP.Presentation.Wpf.csproj `
    -c $Configuration -r win-x64 --self-contained true -p:PublishReadyToRun=true -p:DebugType=none -p:DebugSymbols=false -o publish/win-x64
Copy-Item assets/START-HERE-FA.txt publish/win-x64/

New-Item -ItemType Directory -Force -Path artifacts | Out-Null
Compress-Archive -Path publish/win-x64/* -DestinationPath artifacts/AccountingERP-Windows-x64.zip -Force
$hash = (Get-FileHash artifacts/AccountingERP-Windows-x64.zip -Algorithm SHA256).Hash.ToLower()
"$hash  AccountingERP-Windows-x64.zip" | Out-File -FilePath artifacts/SHA256SUMS.txt -Encoding ascii
Write-Host "Created artifacts/AccountingERP-Windows-x64.zip"
