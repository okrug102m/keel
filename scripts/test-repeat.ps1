param(
    [int]$Count = 10,
    [string]$Solution = "Keel.sln"
)

$ErrorActionPreference = "Continue"
$root = Split-Path -Parent $PSScriptRoot
$out = Join-Path $root "artifacts/test-repeat"
New-Item -ItemType Directory -Force -Path $out | Out-Null

$passed = 0
$failed = 0
$started = Get-Date

for ($run = 1; $run -le $Count; $run++) {
    $log = Join-Path $out "run-$run.log"
    Write-Host -NoNewline "run $run/$Count ... "

    Push-Location $root
    try {
        & dotnet test $Solution -c Release --logger "console;verbosity=minimal" *> $log
        $ok = $LASTEXITCODE -eq 0
    }
    finally {
        Pop-Location
    }

    if ($ok) {
        $passed++
        Write-Host "passed"
    }
    else {
        $failed++
        Write-Host "FAILED"
    }

    Select-String -Path $log -Pattern "Passed!|Failed!|error [A-Z]+[0-9]+" |
        Select-Object -Last 1 |
        ForEach-Object { Write-Host $_.Line }
}

$elapsed = [int]((Get-Date) - $started).TotalSeconds
Write-Host ""
Write-Host "$Count run(s): $passed passed, $failed failed, $elapsed s"
Write-Host "logs: $out"

if ($failed -ne 0) { exit 1 }
