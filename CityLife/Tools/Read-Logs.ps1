param([string]$Session, [switch]$All, [string]$Root = (Join-Path $PSScriptRoot '..\..\Logs'))
# Старые запуски лежат прямо в Logs. В схеме 3 сначала идёт город.
if ($Session) { $dirs = Get-Item -LiteralPath $Session -ErrorAction Stop }
else {
    $dirs = foreach ($city in Get-ChildItem -LiteralPath $Root -Directory) {
        if (Test-Path -LiteralPath (Join-Path $city.FullName 'events.log')) { $city }
        else { Get-ChildItem -LiteralPath $city.FullName -Directory }
    }
}
$runs = foreach ($dir in $dirs) {
    $json = Join-Path $dir.FullName 'session.json'
    $meta = $null
    if (Test-Path -LiteralPath $json) {
        try {
            $meta = Get-Content -LiteralPath $json -Raw -Encoding UTF8 | ConvertFrom-Json -ErrorAction Stop
            $date = [DateTimeOffset]$meta.started_at
        } catch { Write-Warning "Broken session metadata in $dir"; continue }
    } elseif (Test-Path -LiteralPath (Join-Path $dir.FullName 'events.log')) {
        $date = [DateTimeOffset](Get-Item -LiteralPath (Join-Path $dir.FullName 'events.log')).LastWriteTime
    } else { continue }
    [pscustomobject]@{ FullName=$dir.FullName; Name=$dir.Name; Date=$date; Meta=$meta }
}
$runs = $runs | Sort-Object Date -Descending
if (!$All) { $runs = $runs | Select-Object -First 1 }
if (!$runs) { Write-Warning 'No structured sessions yet.' }
foreach ($run in $runs) {
    if ($run.Meta) {
        $meta = $run.Meta
        $state = $meta.status
        if ($state -eq 'open') {
            try {
                $handle = [IO.File]::OpenRead((Join-Path $run.FullName '.active'))
                $handle.Close()
                $state = 'interrupted'
            } catch [IO.FileNotFoundException] { $state='interrupted' }
              catch [IO.IOException] { $state='active' }
        }
        $path = Join-Path $run.FullName 'City\population.csv'
        $points = @()
        if (Test-Path -LiteralPath $path) {
            $points = @(Import-Csv -LiteralPath $path -Encoding UTF8 | Where-Object { $_.district_id -eq '0' -and $_.population -match '^\d+$' })
        }
        [pscustomobject]@{
            Session=$run.Name
            City=$meta.city_name
            Load=$meta.session_id
            Status=$state
            Samples=$points.Count
            District0=if ($points.Count) { [long]$points[-1].population }
            Change=if ($points.Count -gt 1) { [long]$points[-1].population - [long]$points[0].population }
            FrameDelta=if ($null -ne $meta.first_frame) { [long]$meta.last_frame - [long]$meta.first_frame }
            GameTime=$meta.game_to
            Errors=$meta.errors
            Dropped=$meta.dropped_batches
            Rollback=$meta.possible_rollback
            Summary=Join-Path $run.FullName 'summary.md'
        }
        continue
    }
    $events = Join-Path $run.FullName 'events.log'
    $csv = Join-Path $run.FullName 'population.csv'
    Write-Host $run.FullName
    if (Test-Path $events) {
        Select-String -LiteralPath $events -Pattern '\[(WARN|ERROR)\]' -Encoding UTF8 |
            ForEach-Object { Write-Warning $_.Line }
    } else { Write-Warning 'Missing events.log' }
    if (!(Test-Path $csv)) { Write-Warning 'No population data'; continue }
    $sim = Join-Path $run.FullName 'simulation.csv'
    $states = @{}
    if (Test-Path $sim) {
        Import-Csv $sim -Encoding UTF8 | Group-Object load_id | ForEach-Object { $states[$_.Name] = $_.Group }
    }
    $groups = Import-Csv -LiteralPath $csv -Encoding UTF8 |
        Where-Object { $_.district_id -eq '0' -and $_.population -match '^\d+$' } |
        Group-Object load_id
    if (!$groups) { Write-Warning 'No district 0 samples'; continue }
    foreach ($group in $groups) {
        $first = $group.Group[0]
        $last = $group.Group[-1]
        $state = $states[$group.Name]
        if ($group.Count -eq 1) { Write-Warning "Only one population sample for $($group.Name). Change unknown." }
        [pscustomobject]@{
            Session = $run.Name
            Load = $group.Name
            Samples = $group.Count
            LastCapture = $last.captured_at
            GameTime = $last.game_time
            District0 = [long]$last.population
            Change = if ($group.Count -gt 1) { [long]$last.population - [long]$first.population }
            FrameDelta = if ($state.Count -gt 1) { [long]$state[-1].frame - [long]$state[0].frame }
            PausedSamples = if ($state) { @($state | Where-Object { $_.paused -eq 'True' -or $_.forced_pause -eq 'True' }).Count }
            LastSpeed = if ($state) { $state[-1].actual_speed }
        }
    }
}
