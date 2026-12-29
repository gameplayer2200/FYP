# Run from a fresh PowerShell process: pwsh -NoProfile -File Tests/SpecimenStability.ps1
$ErrorActionPreference = 'Stop'
$source = Join-Path $PSScriptRoot '../Assets/Scripts/Content/SpecimenStability.cs'
Add-Type -LiteralPath $source

function Assert-Stability([bool] $condition, [string] $description) {
    if (-not $condition) { throw "SpecimenStability failed: $description" }
    $script:checks++
}

$checks = 0
$s = [SpecimenStability]::new()
Assert-Stability ($s.Stage -eq 0 -and $s.Amount -eq 0 -and -not $s.Due) 'initial state'
foreach ($step in 1, 2, 3) {
    $s.Add(@(.30, .30, .25)[$step - 1])
    Assert-Stability ($s.Stage -eq $step) "rise to $step"
    $s.Add(-.03)
    Assert-Stability ($s.Stage -eq $step) "hold $step"
    $s.Add(-.01)
    Assert-Stability ($s.Stage -eq ($step-1)) "fall from $step"
    $s.Add(.04)
}
$s.Tick(5, 0, $false)
$s.Tick(0, 1, $true)
$s.Tick(-1, 1, $true)
$s.Discharge()
Assert-Stability ($s.Stage -eq 3 -and $s.WarningRemaining -eq 1 -and -not $s.Due) 'pause and early dispatch'
$s.Tick(1, 0, $false)
Assert-Stability $s.Due 'six second warning'
$s.Tick(2, .3, $false)
Assert-Stability ($s.Due -and $s.Amount -eq 1) 'queue until accepted'
$s.Discharge()
$s.Add(1)
$s.Tick(1, 1, $false)
$s.Discharge()
Assert-Stability ($s.Stage -eq 1 -and $s.Amount -eq [float]0.4 -and $s.CooldownRemaining -eq 11) 'one discharge'
$s.Tick(1, -.1, $false)
Assert-Stability ($s.Amount -eq [float]0.3) 'recovery during cooldown'
$s.Tick(12, .1, $false)
Assert-Stability ($s.Amount -eq [float]0.5) 'only integrate time beyond cooldown'

$s = [SpecimenStability]::new()
$s.Add(100)
Assert-Stability ($s.Stage -eq 3 -and $s.WarningRemaining -eq 6 -and -not $s.Due) 'large pulse'
$s.Tick(6, 0, $false)
$s.Tick(.5, 1, $true)
$s.Add(1)
Assert-Stability ($s.Amount -eq [float]0.94 -and -not $s.Due -and $s.WarningRemaining -eq 0) 'suppression clears pending event'
$s.Tick(.25, 0, $false)
Assert-Stability ($s.WarningRemaining -eq 5.75) 'fresh warning after suppression'
$s.Tick(10, 2, $true)
Assert-Stability ($s.Stage -eq 0 -and $s.Amount -eq 0) 'suppression restores stability'
$s.Tick(30, 1, $false)
Assert-Stability ($s.WarningRemaining -eq 6 -and -not $s.Due) 'single long frame cannot skip warning'
$s.Resolve()
$s.Add(1)
$s.Tick(5, 1, $false)
Assert-Stability ($s.Stage -eq 0 -and $s.CooldownRemaining -eq 0 -and $s.Amount -eq 0) 'resolved'
$s.Add([float]::NaN)
$s.Add([float]::PositiveInfinity)
$s.Tick([float]::PositiveInfinity, 1, $false)
$s.Tick(1, [float]::NaN, $false)
$s.Add(-3)
Assert-Stability ($s.Amount -eq 0 -and -not $s.Due) 'invalid samples and lower bound'

foreach ($fps in 1, 24, 30, 60, 144) {
    $item = [SpecimenStability]::new()
    for ($i = 0; $i -lt (12 * $fps); $i++) { $item.Tick(1 / $fps, .1, $false) }
    Assert-Stability ($item.Stage -eq 3 -and [math]::Abs($item.WarningRemaining - 2.5) -lt .00001) "warning at $fps fps"
    $item.Tick(2.5, 0, $false)
    Assert-Stability $item.Due "due at $fps fps"
    $item.Add(-.50)
    $item.Add(1)
    Assert-Stability ($item.WarningRemaining -eq 6 -and -not $item.Due) 'leaving critical resets countdown'
}
Assert-Stability ($s.Amount -eq 0) 'independent items'
Write-Output "SpecimenStability PASS ($checks checks)"
