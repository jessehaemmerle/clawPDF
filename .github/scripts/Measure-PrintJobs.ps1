<#
  Prints real jobs to the installed clawPDF and measures how long they take. Used by the build
  workflow to compare the previous release with the new build on the same machine, and to check
  that both produce the same results.

  Every job starts a new clawPDF process, as it happens when a program prints one document after
  another. The profile saves automatically, so no window is involved.

  Scenarios
    plain        automatic saving only
    paper        paper from the paper library, profile from a central configuration file
    mail         as "paper", plus the e-mail action with automatic recipient detection
    unreachable  the central configuration is on a server that does not answer
    usersetting  the path of the central configuration comes from the user's application settings
                 (0.9.18 and later); a path published by the administrator must win over it

  Times (milliseconds, measured from the moment the document is handed to the spooler)
    pdf   until the PDF exists in the target folder
    exit  until clawPDF has finished (e-mail action, saving the settings)
#>
param(
    [Parameter(Mandatory)] [string] $Label,
    [string[]] $Scenarios = @('plain', 'paper', 'mail', 'unreachable'),
    [int] $Runs = 10,
    [string] $Root = (Join-Path $env:RUNNER_TEMP 'clawbench')
)

$ErrorActionPreference = 'Stop'

$installDir = "${env:ProgramFiles(x86)}\clawPDF"
$userKey = 'HKCU:\Software\clawSoft\clawPDF'
$settingsKey = "$userKey\Settings"
$policyKey = 'HKLM:\SOFTWARE\Policies\clawSoft\clawPDF'
$logFile = Join-Path $env:LOCALAPPDATA 'clawPDF\clawPDF.log'
$work = Join-Path $Root $Label
$results = Join-Path $Root 'results.jsonl'

$paperText = 'Firma GmbH - Musterstrasse 1 - office@firma.example'
$documentText = 'Rechnung 4711 an kunde@example.com'

New-Item -ItemType Directory $work -Force | Out-Null

function Stop-ClawPdf {
    Get-Process clawPDF, clawPDF.Bridge, OpenWith -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    $watch = [Diagnostics.Stopwatch]::StartNew()
    while ((Get-Process clawPDF -ErrorAction SilentlyContinue) -and $watch.Elapsed.TotalSeconds -lt 20) { Start-Sleep -Milliseconds 100 }
}

function Wait-ClawPdfExit([int] $seconds) {
    $watch = [Diagnostics.Stopwatch]::StartNew()
    while (Get-Process clawPDF -ErrorAction SilentlyContinue) {
        if ($watch.Elapsed.TotalSeconds -gt $seconds) { return $false }
        Start-Sleep -Milliseconds 25
    }
    return $true
}

# values are stored escaped (backslash doubled), like clawPDF does it
function Format-Value([string] $text) { $text.Replace('\', '\\') }

function Set-Value([string] $key, [string] $name, [string] $value) {
    if (-not (Test-Path $key)) { New-Item $key -Force | Out-Null }
    Set-ItemProperty -Path $key -Name $name -Value $value
}

function Remove-CentralConfiguration {
    if (Test-Path $policyKey) { Remove-ItemProperty -Path $policyKey -Name CentralConfigFile -ErrorAction SilentlyContinue }
}

# fresh default settings, written by clawPDF itself
function Reset-Settings {
    Stop-ClawPdf
    Remove-CentralConfiguration
    Remove-Item $userKey -Recurse -Force -ErrorAction SilentlyContinue
    $process = Start-Process "$installDir\clawPDF.exe" -ArgumentList '/InitializeSettings' -PassThru
    if (-not $process.WaitForExit(120000)) { $process.Kill(); throw 'clawPDF /InitializeSettings did not finish' }
    if (-not (Test-Path "$settingsKey\ConversionProfiles")) { throw 'clawPDF /InitializeSettings did not write settings' }
}

function Get-DefaultProfileKey {
    $key = Get-ChildItem "$settingsKey\ConversionProfiles" |
        Where-Object { (Get-ItemProperty $_.PSPath -ErrorAction SilentlyContinue).Guid -eq 'DefaultGuid' } |
        Select-Object -First 1
    if (-not $key) { throw 'default profile not found in the settings' }
    return $key.PSPath
}

function Set-Profile([string] $targetFolder, [bool] $paper, [bool] $mail) {
    New-Item -ItemType Directory $targetFolder -Force | Out-Null
    $profileKey = Get-DefaultProfileKey
    Set-Value $profileKey 'OpenViewer' 'False'
    Set-Value $profileKey 'ShowProgress' 'False'
    Set-Value "$profileKey\AutoSave" 'Enabled' 'True'
    Set-Value "$profileKey\AutoSave" 'EnsureUniqueFilenames' 'True'
    Set-Value "$profileKey\AutoSave" 'TargetDirectory' (Format-Value $targetFolder)
    Set-Value "$profileKey\BackgroundPage" 'Enabled' ([string] $paper)
    Set-Value "$profileKey\BackgroundPage" 'Stationery' ($(if ($paper) { 'Briefpapier' } else { '' }))
    Set-Value "$profileKey\EmailClient" 'Enabled' ([string] $mail)
    Set-Value "$profileKey\EmailClient" 'Autodetect' 'True'
    Set-Value "$profileKey\EmailClient" 'ClientType' 'NewOutlook'
    Set-Value "$profileKey\EmailClient" 'Subject' 'Test'
}

# the settings as an INI file, in the format of "Save settings to file"
function Export-Settings([string] $file) {
    $root = (Get-Item $settingsKey).Name
    $text = [Text.StringBuilder]::new()
    foreach ($key in Get-ChildItem $settingsKey -Recurse) {
        $names = $key.GetValueNames()
        if ($names.Count -eq 0) { continue }
        [void] $text.AppendLine('[' + $key.Name.Substring($root.Length + 1) + ']')
        foreach ($name in $names) { [void] $text.AppendLine($name + '=' + $key.GetValue($name)) }
        [void] $text.AppendLine()
    }
    [IO.File]::WriteAllText($file, $text.ToString(), [Text.UTF8Encoding]::new($false))
}

function Get-LogTail([int] $lines) {
    if (Test-Path $logFile) { Get-Content $logFile -Tail $lines } else { 'no log file' }
}

function Measure-Job([string] $targetFolder, [string] $text, [int] $timeoutSeconds) {
    if (-not (Wait-ClawPdfExit 60)) { Write-Host "::warning title=Benchmark::clawPDF of the previous job still runs, stopping it"; Stop-ClawPdf }
    Get-Process OpenWith -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue

    $before = @(Get-ChildItem $targetFolder -Filter *.pdf -ErrorAction SilentlyContinue).Count
    $watch = [Diagnostics.Stopwatch]::StartNew()
    $text | Out-Printer -Name clawPDF
    $printed = $watch.ElapsedMilliseconds

    while (@(Get-ChildItem $targetFolder -Filter *.pdf -ErrorAction SilentlyContinue).Count -le $before) {
        if ($watch.Elapsed.TotalSeconds -gt $timeoutSeconds) {
            Get-LogTail 40 | Write-Host
            throw "no PDF in $targetFolder after $timeoutSeconds seconds"
        }
        Start-Sleep -Milliseconds 20
    }
    $pdf = $watch.ElapsedMilliseconds

    if (-not (Wait-ClawPdfExit $timeoutSeconds)) { throw "clawPDF did not finish within $timeoutSeconds seconds" }
    $exit = $watch.ElapsedMilliseconds

    [pscustomobject]@{ Pdf = $pdf - $printed; Exit = $exit - $printed }
}

function Get-Median([double[]] $values) {
    $sorted = @($values | Sort-Object)
    $middle = [int][Math]::Floor($sorted.Count / 2)
    if ($sorted.Count % 2) { $sorted[$middle] } else { ($sorted[$middle - 1] + $sorted[$middle]) / 2 }
}

function Invoke-Scenario([string] $name, [string] $targetFolder, [string] $text, [int] $count, [int] $timeoutSeconds) {
    $jobs = @()
    for ($i = 1; $i -le $count; $i++) { $jobs += Measure-Job $targetFolder $text $timeoutSeconds }

    $newest = Get-ChildItem $targetFolder -Filter *.pdf | Sort-Object LastWriteTime | Select-Object -Last 1
    $result = [ordered]@{
        label      = $Label
        scenario   = $name
        runs       = $count
        pdfMedian  = [int](Get-Median ($jobs | ForEach-Object Pdf))
        pdfMin     = [int](($jobs | Measure-Object Pdf -Minimum).Minimum)
        pdfMax     = [int](($jobs | Measure-Object Pdf -Maximum).Maximum)
        exitMedian = [int](Get-Median ($jobs | ForEach-Object Exit))
        exitMin    = [int](($jobs | Measure-Object Exit -Minimum).Minimum)
        exitMax    = [int](($jobs | Measure-Object Exit -Maximum).Maximum)
        pdfBytes   = $newest.Length
        pdfTimes   = (($jobs | ForEach-Object Pdf) -join ', ')
    }
    ($result | ConvertTo-Json -Compress) | Add-Content $results
    Write-Host ("::notice title=Benchmark {0} / {1}::pdf {2} ms (min {3}, max {4}) | finished {5} ms (min {6}, max {7}) | {8} jobs: {10} | PDF {9} bytes" -f `
        $Label, $name, $result.pdfMedian, $result.pdfMin, $result.pdfMax, $result.exitMedian, $result.exitMin, $result.exitMax, $count, $result.pdfBytes, $result.pdfTimes)
    return $newest
}

$version = (Get-Item "$installDir\clawPDF.exe").VersionInfo.FileVersion
Write-Host "Measuring clawPDF $version as '$Label'"

try {
    # ---- plain ------------------------------------------------------------------------------
    $paperSource = $null
    if ($Scenarios -contains 'plain' -or $Scenarios -contains 'paper' -or $Scenarios -contains 'mail') {
        Reset-Settings
        Set-Profile "$work\plain" $false $false
        $count = $(if ($Scenarios -contains 'plain') { $Runs } else { 1 })
        $paperSource = Invoke-Scenario 'plain' "$work\plain" $paperText $count 120
    }

    # ---- paper library + central configuration --------------------------------------------------
    if ($Scenarios -contains 'paper' -or $Scenarios -contains 'mail') {
        $library = "$work\papier"
        New-Item -ItemType Directory $library -Force | Out-Null
        foreach ($name in 'Briefpapier', 'Rechnung', 'Angebot', 'Lieferschein', 'Mahnung', 'Gutschrift') {
            Copy-Item $paperSource.FullName (Join-Path $library "$name.pdf") -Force
        }
    }

    foreach ($scenario in 'paper', 'mail') {
        if ($Scenarios -notcontains $scenario) { continue }
        $mail = $scenario -eq 'mail'
        $central = "$work\$scenario-central"
        $user = "$work\$scenario-user"
        $ini = "$work\zentral-$scenario.ini"

        Reset-Settings
        Set-Value "$settingsKey\ApplicationSettings" 'StationeryFolder' (Format-Value $library)
        Set-Value "$settingsKey\ApplicationSettings" 'LoggingLevel' 'Info'

        # the central file says "central folder, with paper"; the user's own settings say otherwise
        Set-Profile $central $true $mail
        Export-Settings $ini
        Set-Profile $user $false $false
        Set-Value $policyKey 'CentralConfigFile' $ini

        if (Test-Path $logFile) { Clear-Content $logFile -ErrorAction SilentlyContinue }
        $cache = Join-Path $env:LOCALAPPDATA 'clawPDF\PaperAddresses.cache'
        Remove-Item $cache -Force -ErrorAction SilentlyContinue

        Invoke-Scenario $scenario $central $documentText $Runs 120 | Out-Null

        $inUser = @(Get-ChildItem $user -Filter *.pdf -ErrorAction SilentlyContinue).Count
        if ($inUser -gt 0) { throw "central configuration was not applied: $inUser PDF(s) in the user's folder" }

        $log = @(Get-LogTail 400)
        $centralLine = $log | Where-Object { $_ -match 'Central configuration .*profile\(s\)' } | Select-Object -Last 1
        Write-Host "::notice title=Check $Label / $scenario::central configuration applied (PDFs in the central folder) | log: $(($centralLine -replace '^.*Central configuration', 'Central configuration'))"

        if ($mail) {
            $detected = $log | Where-Object { $_ -match 'Detected e-mail addresses' } | Select-Object -Last 1
            $detected = $detected -replace '^.*Detected e-mail addresses', 'Detected e-mail addresses'
            $recipients = $log | Where-Object { $_ -match 'Recipients: To=' } | Select-Object -Last 1
            $recipients = $recipients -replace '^.*Recipients: ', 'Recipients: '
            $cacheText = $(if (Test-Path $cache) { "$(@(Get-Content $cache).Count - 1) paper(s) remembered" } else { 'no address cache' })
            Write-Host "::notice title=Check $Label / mail::$detected | $recipients | $cacheText"
            ([ordered]@{ label = $Label; scenario = 'mail-result'; detected = "$detected"; recipients = "$recipients" } | ConvertTo-Json -Compress) | Add-Content $results
        }
    }

    # ---- central configuration on a server that does not answer --------------------------------
    if ($Scenarios -contains 'unreachable') {
        Reset-Settings
        Set-Profile "$work\unreachable" $false $false
        # 192.0.2.0/24 is reserved for documentation: no host answers there
        Set-Value $policyKey 'CentralConfigFile' '\\192.0.2.55\clawpdf\zentral.ini'
        Invoke-Scenario 'unreachable' "$work\unreachable" $documentText 4 300 | Out-Null
    }

    # ---- path of the central configuration from the application settings -------------------------
    if ($Scenarios -contains 'usersetting') {
        $central = "$work\usersetting-central"
        $policy = "$work\usersetting-policy"
        $user = "$work\usersetting-user"
        # clawPDF is started by the spooler with the environment of the user: a variable of the
        # profile is used in the path, as a user or a logon script would write it
        $folder = Join-Path $env:LOCALAPPDATA 'clawPDF-usersetting'
        New-Item -ItemType Directory $folder -Force | Out-Null
        $typed = '%LOCALAPPDATA%\clawPDF-usersetting\zentral.ini'

        Reset-Settings
        Set-Value "$settingsKey\ApplicationSettings" 'LoggingLevel' 'Info'
        Set-Profile $central $false $false
        Export-Settings "$folder\zentral.ini"
        Set-Profile $policy $false $false
        Export-Settings "$folder\zentral-policy.ini"
        Set-Profile $user $false $false

        function Get-PdfCount([string] $path) { @(Get-ChildItem $path -Filter *.pdf -ErrorAction SilentlyContinue).Count }
        function Get-UserSetting { (Get-ItemProperty "$settingsKey\ApplicationSettings" -ErrorAction SilentlyContinue).CentralConfigFile }

        # 1. only the user's setting: the central file is used
        Set-Value "$settingsKey\ApplicationSettings" 'CentralConfigFile' (Format-Value $typed)
        Invoke-Scenario 'usersetting' $central $documentText 3 120 | Out-Null
        if ((Get-PdfCount $user) -gt 0) { throw "the central configuration from the settings was not applied: PDF(s) in the user's folder" }
        # clawPDF saves its settings when it ends: the path must stay as it was typed
        if ((Get-UserSetting) -ne (Format-Value $typed)) { throw "the path in the settings changed to '$(Get-UserSetting)'" }

        # 2. the administrator publishes another file: it wins, the user's setting stays stored
        Set-Value $policyKey 'CentralConfigFile' "$folder\zentral-policy.ini"
        $before = Get-PdfCount $central
        Invoke-Scenario 'usersetting-policy' $policy $documentText 2 120 | Out-Null
        if ((Get-PdfCount $central) -ne $before -or (Get-PdfCount $user) -gt 0) { throw 'the published path did not win over the path from the settings' }
        if ((Get-UserSetting) -ne (Format-Value $typed)) { throw "the published path changed the user's setting to '$(Get-UserSetting)'" }

        # 3. neither: the central profiles are gone, the user's own profile is used again
        Remove-CentralConfiguration
        Set-Value "$settingsKey\ApplicationSettings" 'CentralConfigFile' ''
        $process = Start-Process "$installDir\clawPDF.exe" -ArgumentList '/InitializeSettings' -PassThru
        if (-not $process.WaitForExit(120000)) { $process.Kill(); throw 'clawPDF /InitializeSettings did not finish' }
        $left = @(Get-ChildItem "$settingsKey\ConversionProfiles" | Where-Object { (Get-ItemProperty $_.PSPath).IsCentral -eq 'True' }).Count
        if ($left -gt 0) { throw "$left central profile(s) are left after the path was removed from the settings" }
        # the central profile had replaced the user's profile with the same id: set it up again
        Set-Profile $user $false $false
        Invoke-Scenario 'usersetting-off' $user $documentText 2 120 | Out-Null

        Write-Host "::notice title=Check $Label / usersetting::path from the settings ($typed) applied: $(Get-PdfCount $central) PDF(s) | published path wins: $(Get-PdfCount $policy) PDF(s) | switched off: $(Get-PdfCount $user) PDF(s) in the user's folder"
        Remove-Item $folder -Recurse -Force -ErrorAction SilentlyContinue
    }
}
finally {
    Stop-ClawPdf
    Remove-CentralConfiguration
}
