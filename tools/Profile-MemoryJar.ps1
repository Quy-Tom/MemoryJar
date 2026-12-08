[CmdletBinding()]
param(
    [ValidateSet(3, 10, 30, 100)]
    [int]$FixtureSize = 3,
    [ValidateSet(15, 30, 60)]
    [int]$Fps = 30,
    [ValidateSet(10, 50, 100, 500, 1000)]
    [int]$MemoriesPerJar = 8,
    [int]$WarmupSeconds = 5,
    [int]$SampleSeconds = 30,
    [ValidateSet('Sakura', 'Galaxy', 'Ocean', 'Forest')]
    [string]$Theme,
    [string]$OutputPath = (Join-Path $PSScriptRoot '..\PERFORMANCE_BASELINE.json')
)

$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$fixtureRoot = Join-Path ([IO.Path]::GetTempPath()) "MemoryJarProfile-$PID-$FixtureSize"
$exe = (Resolve-Path (Join-Path $repoRoot 'bin\Release\net10.0-windows\MemoryJar.exe')).Path
$outputFullPath = if ([IO.Path]::IsPathRooted($OutputPath)) { [IO.Path]::GetFullPath($OutputPath) } else { [IO.Path]::GetFullPath((Join-Path (Get-Location) $OutputPath)) }

function New-Fixture {
    param([int]$Count, [int]$MemoryCount, [string]$Root)
    if (Test-Path -LiteralPath $Root) { Remove-Item -LiteralPath $Root -Recurse -Force }
    New-Item -ItemType Directory -Path (Join-Path $Root 'jars'), (Join-Path $Root 'backups') -Force | Out-Null
    $themes = @('Sakura', 'Galaxy', 'Ocean', 'Forest')
    $emotions = @('Happiness', 'Love', 'Peace', 'Sadness', 'Hope', 'Gratitude', 'Neutral')
    for ($i = 0; $i -lt $Count; $i++) {
        $id = [Guid]::NewGuid()
        $theme = $themes[$i % $themes.Count]
        $jarRoot = Join-Path $Root "jars\$($id.ToString('N'))"
        New-Item -ItemType Directory -Path $jarRoot -Force | Out-Null
        $spirit = [ordered]@{
            schemaVersion = 1; id = [Guid]::NewGuid(); jarId = $id; name = switch ($theme) { 'Galaxy' {'Luna'} 'Ocean' {'Bubbles'} 'Forest' {'Maple'} default {'Mochi'} }
            species = switch ($theme) { 'Galaxy' {'Cat'} 'Ocean' {'SeaTurtle'} 'Forest' {'Fox'} default {'Rabbit'} }
            personality = 'Gentle'; bondExperience = 0; bondLevel = 1; createdAtUtc = [DateTime]::UtcNow.ToString('o'); interactionCount = 0; memoriesCelebrated = 0
        }
        $jar = [ordered]@{
            schemaVersion = 1; id = $id; name = "$theme Fixture $($i + 1)"; theme = $theme; createdAtUtc = [DateTime]::UtcNow.ToString('o'); updatedAtUtc = [DateTime]::UtcNow.ToString('o')
            isFavorite = $false; coverImagePath = $null; shelfPage = [math]::Floor($i / 4); shelfSlot = $i % 4; spirit = $spirit
        }
        $memories = @()
        for ($m = 0; $m -lt $MemoryCount; $m++) {
            $emotion = $emotions[($i + $m) % $emotions.Count]
            $memories += [ordered]@{
                schemaVersion = 1; id = [Guid]::NewGuid(); jarId = $id; title = "Fixture memory $($i + 1)-$($m + 1)"; content = ('Representative profiling memory content. ' * 4).Trim()
                eventDate = [DateTime]::Today.AddDays(-$m).ToString('o'); createdAtUtc = [DateTime]::UtcNow.ToString('o'); updatedAtUtc = [DateTime]::UtcNow.ToString('o')
                emotion = $emotion; tags = @('fixture', $theme.ToLowerInvariant()); isFavorite = $false; excludeFromMemoryRain = $false; imageFileName = $null; photoFileName = $null; audioFileName = $null
                visualObject = 'Firefly'; worldX = 0.15 + (($m % 7) * 0.1); worldY = 0.3 + (($m % 6) * 0.08); lastResurfacedLocalDate = $null; resurfaceCount = 0
            }
        }
        $world = [ordered]@{ schemaVersion = 1; jarId = $id; lastOpenedAtUtc = [DateTime]::UtcNow.ToString('o'); experience = 8; unlockedDecorationCount = 2; spiritMood = 'Peaceful'; unlockedFeatures = @() }
        $memories | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $jarRoot 'memories.json') -Encoding utf8
        @() | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $jarRoot 'capsules.json') -Encoding utf8
        $world | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $jarRoot 'world.json') -Encoding utf8
        $jar | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $jarRoot 'jar.json') -Encoding utf8
    }
    $settings = [ordered]@{
        schemaVersion = 1; language = 'en-US'; targetFps = $Fps; enableMemoryRain = $false; enableAudio = $false; hasCompletedOnboarding = $true; enableAutomaticMemoryRain = $false
        worldTimeMode = 'Fixed'; fixedWorldTimePeriod = 'Afternoon'; reducedMotion = $false; masterVolume = 0; musicVolume = 0; ambientVolume = 0; effectsVolume = 0; globalMute = $true
        pauseAudioWhenMinimized = $true; automaticBackupsEnabled = $false; automaticBackupFrequency = 'Disabled'; automaticBackupRetention = 7; backupDestination = (Join-Path $Root 'backups'); lastAutomaticBackupUtc = $null; lastMemoryRainLocalDate = $null
    }
    $settings | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $Root 'settings.json') -Encoding utf8
}

function Invoke-ProfileRun {
    param([int]$Count, [int]$TargetFps)
    New-Fixture -Count $Count -MemoryCount $MemoriesPerJar -Root $fixtureRoot
    $probePath = Join-Path $fixtureRoot 'profile.json'
    $watch = [Diagnostics.Stopwatch]::StartNew()
    $arguments = @('--data-root', $fixtureRoot, '--profile-output', $probePath)
    if ($Theme) { $arguments += @('--profile-theme', $Theme) }
    $arguments += @('--profile-warmup-seconds', $WarmupSeconds, '--profile-sample-seconds', $SampleSeconds)
    $process = Start-Process -FilePath $exe -ArgumentList $arguments -PassThru
    $startupMs = $null
    while ($watch.Elapsed.TotalSeconds -lt 30) {
        Start-Sleep -Milliseconds 100
        $process.Refresh()
        if ($process.HasExited) { break }
        if ($process.MainWindowHandle -ne 0) { $startupMs = $watch.Elapsed.TotalMilliseconds; break }
    }
    if ($null -eq $startupMs) { throw "MemoryJar did not expose a main window within 30 seconds." }
    Start-Sleep -Seconds $WarmupSeconds
    $samples = [System.Collections.Generic.List[object]]::new()
    $previousCpu = $process.TotalProcessorTime.TotalSeconds
    $sampleWatch = [Diagnostics.Stopwatch]::StartNew()
    $endAt = $sampleWatch.Elapsed + [TimeSpan]::FromSeconds($SampleSeconds)
    $previousSampleAt = [Diagnostics.Stopwatch]::GetTimestamp()
    while ($sampleWatch.Elapsed -lt $endAt) {
        Start-Sleep -Milliseconds 250
        $process.Refresh()
        if ($process.HasExited) { break }
        $elapsed = $sampleWatch.Elapsed.TotalSeconds
        $nowSampleAt = [Diagnostics.Stopwatch]::GetTimestamp()
        $wallDelta = ($nowSampleAt - $previousSampleAt) / [Diagnostics.Stopwatch]::Frequency
        $previousSampleAt = $nowSampleAt
        $cpu = $process.TotalProcessorTime.TotalSeconds
        $samples.Add([ordered]@{ cpuPct = [math]::Max(0, 100 * ($cpu - $previousCpu) / [math]::Max(0.001, $wallDelta) / [Environment]::ProcessorCount); workingSetMiB = [math]::Round($process.WorkingSet64 / 1MB, 1); privateMiB = [math]::Round($process.PrivateMemorySize64 / 1MB, 1); threads = $process.Threads.Count; handles = $process.HandleCount })
        $previousCpu = $cpu
    }
    if (-not $process.HasExited) {
        $process.CloseMainWindow() | Out-Null
        $process.WaitForExit(5000) | Out-Null
    }
    if (-not $process.HasExited) { Stop-Process -Id $process.Id -Force }
    Start-Sleep -Milliseconds 300
    $probe = if (Test-Path $probePath) { Get-Content $probePath -Raw | ConvertFrom-Json } else { $null }
    $cpuValues = @($samples | ForEach-Object { [double]$_.cpuPct } | Sort-Object)
    $workingSetValues = @($samples | ForEach-Object { [double]$_.workingSetMiB } | Sort-Object)
    $privateValues = @($samples | ForEach-Object { [double]$_.privateMiB } | Sort-Object)
    function Get-Median([double[]]$values) {
        if ($values.Count -eq 0) { return $null }
        $middle = [math]::Floor($values.Count / 2)
        if (($values.Count % 2) -eq 1) { return $values[$middle] }
        return ($values[$middle - 1] + $values[$middle]) / 2
    }
    $probeDurationSeconds = if ($probe) {
        try { if ($probe.measurementDurationSeconds) { [double]$probe.measurementDurationSeconds } else { ([DateTimeOffset]$probe.endedAtUtc - [DateTimeOffset]$probe.startedAtUtc).TotalSeconds } } catch { 0 }
    } else { 0 }
    [ordered]@{
        fixtureJars = $Count; memoriesPerJar = $MemoriesPerJar; profileTheme = $Theme; targetFps = $TargetFps; startupMs = [math]::Round($startupMs, 0); warmupSeconds = $WarmupSeconds; sampleSeconds = $SampleSeconds
        samples = $samples.Count; actualSampleSeconds = [math]::Round($sampleWatch.Elapsed.TotalSeconds, 2); cpuAveragePct = [math]::Round(($samples.cpuPct | Measure-Object -Average).Average, 2); cpuPeakPct = [math]::Round(($samples.cpuPct | Measure-Object -Maximum).Maximum, 2)
        cpuMedianPct = [math]::Round((Get-Median $cpuValues), 2)
        workingSetMinMiB = [math]::Round(($samples.workingSetMiB | Measure-Object -Minimum).Minimum, 1); workingSetMaxMiB = [math]::Round(($samples.workingSetMiB | Measure-Object -Maximum).Maximum, 1)
        workingSetMedianMiB = [math]::Round((Get-Median $workingSetValues), 1)
        privateMinMiB = [math]::Round(($samples.privateMiB | Measure-Object -Minimum).Minimum, 1); privateMaxMiB = [math]::Round(($samples.privateMiB | Measure-Object -Maximum).Maximum, 1)
        privateMedianMiB = [math]::Round((Get-Median $privateValues), 1)
        threadsMax = ($samples.threads | Measure-Object -Maximum).Maximum; handlesMax = ($samples.handles | Measure-Object -Maximum).Maximum
        animationCallbacks = if ($probe) { $probe.animationCallbacks } else { $null }; worldRenderCount = if ($probe) { $probe.worldRenderCount } else { $null }
        animationCallbacksPerSecond = if ($probeDurationSeconds -gt 0) { [math]::Round($probe.animationCallbacks / $probeDurationSeconds, 2) } else { $null }
        worldRendersPerSecond = if ($probeDurationSeconds -gt 0) { [math]::Round($probe.worldRenderCount / $probeDurationSeconds, 2) } else { $null }
        memoryCacheRebuilds = if ($probe) { $probe.memoryCacheRebuilds } else { $null }
        memoryCacheHits = if ($probe) { $probe.memoryCacheHits } else { $null }
        memoryCacheMisses = if ($probe) { $probe.memoryCacheMisses } else { $null }
        assetCacheHits = if ($probe) { $probe.assetCacheHits } else { $null }
        assetCacheMisses = if ($probe) { $probe.assetCacheMisses } else { $null }
        assetCacheEvictions = if ($probe) { $probe.assetCacheEvictions } else { $null }
        assetCacheEntries = if ($probe) { $probe.assetCacheEntries } else { $null }
        assetCacheDecodedBytes = if ($probe) { $probe.assetCacheDecodedBytes } else { $null }
        jsonReads = if ($probe) { $probe.jsonReads } else { $null }
        jsonWrites = if ($probe) { $probe.jsonWrites } else { $null }
        jsonBytesRead = if ($probe) { $probe.jsonBytesRead } else { $null }
        jsonBytesWritten = if ($probe) { $probe.jsonBytesWritten } else { $null }
    }
}

try {
    New-Item -ItemType Directory -Path (Split-Path $outputFullPath -Parent) -Force | Out-Null
    $result = Invoke-ProfileRun -Count $FixtureSize -TargetFps $Fps
    $result | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $outputFullPath -Encoding utf8
    $result | ConvertTo-Json -Depth 8
}
finally {
    if (Test-Path -LiteralPath $fixtureRoot) { Remove-Item -LiteralPath $fixtureRoot -Recurse -Force }
}
