# Runs one WindowOracleStudy batch entry point headlessly. Unity must not have this project open.
# Usage: powershell -File Experiments\run_unity_batch.ps1 BatchValidate|BatchDevelopment|BatchHeldout
param([Parameter(Mandatory=$true)][string]$Method)
$project = Split-Path -Parent $PSScriptRoot
$unity = "C:\Program Files\Unity\Hub\Editor\6000.5.9f1\Editor\Unity.exe"
$logDir = Join-Path $project "Experiments\WindowOracle\logs"
New-Item -ItemType Directory -Force $logDir | Out-Null
$log = Join-Path $logDir ("{0}_{1:yyyyMMdd_HHmmss}.log" -f $Method, (Get-Date))
# Piping to Out-Null makes PowerShell wait for the editor itself (not the licensing client it leaves running).
& $unity -batchmode -nographics -projectPath $project -executeMethod "ThesisBoss.Editor.WindowOracleStudy.$Method" -logFile $log | Out-Null
"exit=$LASTEXITCODE log=$log"
Select-String -Path $log -Pattern 'WINDOW_ORACLE|error CS|passed|Regression|identical|Exception:' | Select-Object -First 40 | ForEach-Object { $_.Line }
