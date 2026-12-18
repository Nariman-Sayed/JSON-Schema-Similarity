param(
    [Parameter(Mandatory = $true)][string]$Path
)

$json = Get-Content -LiteralPath $Path -Raw | ConvertFrom-Json
$run = $json.run

"FILE=$Path"
"algorithm=$($run.algorithm) granularity=$($run.granularity) canonicalize=$($run.canonicalize) threshold=$($run.threshold)"
"fileCount=$($run.fileCount) fingerprintedCount=$($run.fingerprintedCount) failedCount=$($run.failedCount) comparedPairs=$($run.comparedPairs) incomparablePairs=$($run.incomparablePairs)"
"repoCommit=$($run.repoCommit) blazeCommit=$($run.blazeCommit)"

$failureGroups = $json.failures | Group-Object reason | Sort-Object Count -Descending
"failureReasons=$($failureGroups.Count)"
foreach ($group in $failureGroups) {
    "FAIL count=$($group.Count) reason=$($group.Name)"
}
if ($failureGroups.Count -gt 0) {
    "FIRST_FAILURE_ID=$($json.failures[0].id)"
}

$pairs = @($json.pairs)
"pairsInFile=$($pairs.Count)"

$bands = [ordered]@{
    '100'         = 0
    '95-99.99'    = 0
    '90-94.99'    = 0
    '85-89.99'    = 0
    '80-84.99'    = 0
    'below80'     = 0
}
foreach ($pair in $pairs) {
    $score = [double]$pair.score
    if ($score -ge 100) { $bands['100']++ }
    elseif ($score -ge 95) { $bands['95-99.99']++ }
    elseif ($score -ge 90) { $bands['90-94.99']++ }
    elseif ($score -ge 85) { $bands['85-89.99']++ }
    elseif ($score -ge 80) { $bands['80-84.99']++ }
    else { $bands['below80']++ }
}
foreach ($key in $bands.Keys) {
    "BAND $key=$($bands[$key])"
}
