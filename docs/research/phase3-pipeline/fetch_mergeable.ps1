$ErrorActionPreference = "Stop"
$out = "url=https://github.com`n" | git credential fill 2>$null
$tok = ($out | Select-String '^password=').ToString().Substring(9)
$h = @{ Authorization = "Bearer $tok"; 'User-Agent' = 'opencode-agent'; Accept = "application/vnd.github+json" }
foreach ($n in 27,28,29,34,35) {
    $p = Invoke-RestMethod -Uri "https://api.github.com/repos/Nariman-Sayed/JSON-Schema-Similarity/pulls/$n" -Headers $h
    $c = Invoke-RestMethod -Uri "https://api.github.com/repos/Nariman-Sayed/JSON-Schema-Similarity/pulls/$n/commits?per_page=100" -Headers $h
    "PR #$n head=$($p.head.sha.Substring(0,7)) base=$($p.base.ref) mergeable=$($p.mergeable) state=$($p.mergeable_state) commits=$($c.Count) draft=$($p.draft)"
}
