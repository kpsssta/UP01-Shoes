param([string]$Configuration = "Debug")
$ErrorActionPreference = "Stop"
$dll = Join-Path $PSScriptRoot "bin/$Configuration/WSUniversalLib.dll"
Add-Type -Path $dll
$tests = @(
    ,@(3, 1, 15, 200, 10, 5552)
    ,@(1, 1, 2, 4990, 3, 11167)
    ,@(1, 2, 2, 3244, 2, 7321)
    ,@(1, 1, 1, 100, 0, 116)
    ,@(2, 1, 1, 100, 0, 141)
    ,@(2, 2, 1, 100, 0, 141)
    ,@(3, 2, 1, 100, 0, 206)
    ,@(2, 1, 1, 997, 0, 1400)
    ,@(2, 2, 1, 2497, 0, 3500)
    ,@(1, 1, 2, 10.5, 12.5, 22)
    ,@(1, 1, 1, 500, 100, 0)
    ,@(0, 1, 1, 10, 0, -1)
    ,@(4, 1, 1, 10, 0, -1)
    ,@(1, 0, 1, 10, 0, -1)
    ,@(1, 3, 1, 10, 0, -1)
    ,@(1, 1, 0, 10, 0, -1)
    ,@(1, 1, -2, 10, 0, -1)
    ,@(1, 1, 1, 0, 0, -1)
    ,@(1, 1, 1, -1, 0, -1)
    ,@(1, 1, 1, 10, -1, -1)
    ,@(1, 1, 1, 10, 101, -1)
    ,@(1, 1, 1, [float]::NaN, 0, -1)
    ,@(1, 1, 1, 10, [float]::NaN, -1)
    ,@(1, 1, 1, [float]::PositiveInfinity, 0, -1)
    ,@(3, 2, 2147483647, 200, 10, -1)
)
foreach ($t in $tests) {
    $result = [WSUniversalLib.Calculation]::GetQuantityForOrder(
        $t[0], $t[1], $t[2], $t[3], $t[4])
    if ($result -ne $t[5]) { throw "Expected $($t[5]), got $result" }
}
Write-Output "Passed $($tests.Count) checks"
