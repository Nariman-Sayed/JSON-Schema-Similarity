$ErrorActionPreference = "Stop"
$out = "url=https://github.com`n" | git credential fill 2>$null
$tok = ($out | Select-String '^password=').ToString().Substring(9)
$h = @{ Authorization = "Bearer $tok"; 'User-Agent' = 'opencode-agent'; Accept = "application/vnd.github+json" }
$repo = "Nariman-Sayed/JSON-Schema-Similarity"

$prs = Invoke-RestMethod -Uri "https://api.github.com/repos/$repo/pulls?state=open&per_page=100" -Headers $h
foreach ($p in ($prs | Sort-Object number)) {
    "PR #$($p.number) | $($p.title) | author=$($p.user.login) | updated=$($p.updated_at) | base=$($p.base.ref) | head=$($p.head.ref) | files=$($p.changed_files) | sha=$($p.head.sha.Substring(0,7))"

    $issueComments = Invoke-RestMethod -Uri "https://api.github.com/repos/$repo/issues/$($p.number)/comments?per_page=100" -Headers $h
    $reviewComments = Invoke-RestMethod -Uri "https://api.github.com/repos/$repo/pulls/$($p.number)/comments?per_page=100" -Headers $h
    $reviews = Invoke-RestMethod -Uri "https://api.github.com/repos/$repo/pulls/$($p.number)/reviews?per_page=100" -Headers $h
    "  issueComments=$($issueComments.Count) reviewComments=$($reviewComments.Count) reviews=$($reviews.Count)"

    foreach ($c in $issueComments) {
        $body = ($c.body -replace "\s+", " ").Trim()
        "  ISSUE_COMMENT by=$($c.user.login) at=$($c.created_at) body=$body"
    }
    foreach ($c in $reviewComments) {
        $body = ($c.body -replace "\s+", " ").Trim()
        "  REVIEW_COMMENT by=$($c.user.login) at=$($c.created_at) path=$($c.path) line=$($c.line) body=$body"
    }
    foreach ($r in $reviews) {
        $body = ($r.body -replace "\s+", " ").Trim()
        "  REVIEW by=$($r.user.login) at=$($r.submitted_at) state=$($r.state) body=$body"
    }
}

"--- MENTION SCAN ---"
$texts = New-Object System.Collections.Generic.List[string]
foreach ($p in $prs) {
    foreach ($c in (Invoke-RestMethod -Uri "https://api.github.com/repos/$repo/issues/$($p.number)/comments?per_page=100" -Headers $h)) { $texts.Add("PR#$($p.number) issue $($c.user.login): $($c.body)") }
    foreach ($c in (Invoke-RestMethod -Uri "https://api.github.com/repos/$repo/pulls/$($p.number)/comments?per_page=100" -Headers $h)) { $texts.Add("PR#$($p.number) review $($c.user.login): $($c.body)") }
    foreach ($r in (Invoke-RestMethod -Uri "https://api.github.com/repos/$repo/pulls/$($p.number)/reviews?per_page=100" -Headers $h)) { $texts.Add("PR#$($p.number) reviewbody $($r.user.login): $($r.body)") }
}
$eyad = $texts | Where-Object { $_ -match "Eyad" }
$nariman = $texts | Where-Object { $_ -match "Nariman" }
"EYAD_MATCHES=$($eyad.Count)"
$eyad | ForEach-Object { "EYAD: $_" }
"NARIMAN_MATCHES=$($nariman.Count)"
$nariman | ForEach-Object { "NARIMAN: $_" }
