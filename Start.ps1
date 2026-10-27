$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
try { $response=Invoke-WebRequest 'http://127.0.0.1:5187/api/config' -TimeoutSec 1 -UseBasicParsing; $running=$response.StatusCode -eq 200 } catch { $running=$false }
if($running){ Start-Process 'http://127.0.0.1:5187'; Write-Host 'Workbench is already running.'; exit }
# Browser opens only after the app responds, including on the first compile.
$job=Start-Job { for($attempt=0;$attempt -lt 90;$attempt++){ try { $response=Invoke-WebRequest 'http://127.0.0.1:5187/api/config' -TimeoutSec 1 -UseBasicParsing; if($response.StatusCode -eq 200){Start-Process 'http://127.0.0.1:5187';break} }catch{}; Start-Sleep -Seconds 1 } }
try { dotnet run --project Bouquet.Workbench.csproj --no-launch-profile }
finally { Stop-Job $job -ErrorAction SilentlyContinue; Remove-Job $job -Force -ErrorAction SilentlyContinue }
