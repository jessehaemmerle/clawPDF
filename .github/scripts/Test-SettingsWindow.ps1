<#
  Operates the application settings window of the installed clawPDF like a user would (UI Automation)
  and checks the field for the central configuration file:

    1. Nothing is published for the computer: the field can be edited. A path is typed, the settings
       are saved. clawPDF must take over the profiles of the file at once, offer to create the printer
       that the file names, and create it.
    2. The administrator published a path (registry): the field shows that path and is locked,
       the user's own setting stays stored.

  Needs Windows PowerShell (UI Automation assemblies) and administrator rights without a UAC prompt,
  as on the build machine.
#>
$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes

$installDir = "${env:ProgramFiles(x86)}\clawPDF"
$userKey = 'HKCU:\Software\clawSoft\clawPDF'
$settingsKey = "$userKey\Settings"
$policyKey = 'HKLM:\SOFTWARE\Policies\clawSoft\clawPDF'
$logFile = Join-Path $env:LOCALAPPDATA 'clawPDF\clawPDF.log'
$folder = Join-Path $env:LOCALAPPDATA 'clawPDF-uitest'
$typed = '%LOCALAPPDATA%\clawPDF-uitest\zentral.ini'
$printerName = 'clawPDF UI-Test'
$profileGuid = 'UiTestGuid'

$automation = [System.Windows.Automation.AutomationElement]
$scope = [System.Windows.Automation.TreeScope]

function Stop-ClawPdf {
    Get-Process clawPDF -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    $watch = [Diagnostics.Stopwatch]::StartNew()
    while ((Get-Process clawPDF -ErrorAction SilentlyContinue) -and $watch.Elapsed.TotalSeconds -lt 20) { Start-Sleep -Milliseconds 100 }
}

# an element of the given process by its name in the XAML file; $null if it does not exist (yet)
function Find-Element([int] $processId, [string] $id) {
    try {
        $ofProcess = New-Object System.Windows.Automation.PropertyCondition($automation::ProcessIdProperty, $processId)
        $withId = New-Object System.Windows.Automation.PropertyCondition($automation::AutomationIdProperty, $id)
        foreach ($window in $automation::RootElement.FindAll($scope::Children, $ofProcess)) {
            if ($window.Current.AutomationId -eq $id) { return $window }
            $element = $window.FindFirst($scope::Descendants, $withId)
            if ($element) { return $element }
        }
    }
    catch {
        # the window is busy or was closed in this moment
    }
    return $null
}

function Wait-Element([int] $processId, [string] $id, [int] $seconds) {
    $watch = [Diagnostics.Stopwatch]::StartNew()
    while ($watch.Elapsed.TotalSeconds -lt $seconds) {
        $element = Find-Element $processId $id
        if ($element) { return $element }
        Start-Sleep -Milliseconds 250
    }
    throw "the element '$id' did not appear within $seconds seconds"
}

# WPF keeps collapsed elements in the automation tree: shown means that the element has a place in the window
function Test-Shown($element) {
    if (-not $element) { return $false }
    try { return (-not $element.Current.IsOffscreen) -or (-not $element.Current.BoundingRectangle.IsEmpty) }
    catch { return $false }
}

function Invoke-Element($element) {
    $element.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
}

function Get-Text($element) {
    $element.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).Current.Value
}

function Start-ClawPdf {
    $process = Start-Process "$installDir\clawPDF.exe" -PassThru
    Wait-Element $process.Id 'AppSettingsButton' 90 | Out-Null
    return $process
}

function Open-Settings([int] $processId) {
    Invoke-Element (Wait-Element $processId 'AppSettingsButton' 30)
    return Wait-Element $processId 'CentralConfigFileTextBox' 60
}

function Close-ClawPdf($process) {
    try {
        $process.Refresh()
        $window = $automation::FromHandle($process.MainWindowHandle)
        $window.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close()
    }
    catch { }
    if (-not $process.WaitForExit(30000)) { Write-Host '::warning title=Settings window::clawPDF did not close, it is stopped'; Stop-ClawPdf }
}

# the settings as an INI file, in the format of "Save settings to file"
function Export-Settings {
    $root = (Get-Item $settingsKey).Name
    $text = [Text.StringBuilder]::new()
    foreach ($key in Get-ChildItem $settingsKey -Recurse) {
        $names = $key.GetValueNames()
        if ($names.Count -eq 0) { continue }
        [void] $text.AppendLine('[' + $key.Name.Substring($root.Length + 1) + ']')
        foreach ($name in $names) { [void] $text.AppendLine($name + '=' + $key.GetValue($name)) }
        [void] $text.AppendLine()
    }
    return $text.ToString()
}

function Get-UserSetting { (Get-ItemProperty "$settingsKey\ApplicationSettings" -ErrorAction SilentlyContinue).CentralConfigFile }

function Get-Values([string] $subKey) {
    @(Get-ChildItem "$settingsKey\$subKey" -ErrorAction SilentlyContinue | ForEach-Object { Get-ItemProperty $_.PSPath })
}

$process = $null
try {
    # ---- preparation: fresh settings, a central file with its own profile and a printer that is missing ----
    Stop-ClawPdf
    Remove-ItemProperty -Path $policyKey -Name CentralConfigFile -ErrorAction SilentlyContinue
    Remove-Item $userKey -Recurse -Force -ErrorAction SilentlyContinue
    $init = Start-Process "$installDir\clawPDF.exe" -ArgumentList '/InitializeSettings' -PassThru
    if (-not $init.WaitForExit(120000)) { $init.Kill(); throw 'clawPDF /InitializeSettings did not finish' }
    New-ItemProperty -Path "$settingsKey\ApplicationSettings" -Name LoggingLevel -Value 'Info' -Force | Out-Null

    $ini = Export-Settings
    $ini = [regex]::Replace($ini, '(?m)^Guid=DefaultGuid(?=\r?$)', "Guid=$profileGuid")
    $ini = [regex]::Replace($ini, '(?m)^Name=[^\r\n]*', 'Name=Zentral aus dem UI-Test')
    if ($ini -notmatch "(?m)^Guid=$profileGuid") { throw 'the exported settings have no default profile' }
    $mappings = [regex]::Match($ini, '(?m)^\[ApplicationSettings\\PrinterMappings\]\r?\nnumClasses=(\d+)')
    if (-not $mappings.Success) { throw 'the exported settings have no printer mappings' }
    $count = [int] $mappings.Groups[1].Value
    $ini = $ini.Remove($mappings.Groups[1].Index, $mappings.Groups[1].Length).Insert($mappings.Groups[1].Index, [string]($count + 1))
    $ini += "`r`n[ApplicationSettings\PrinterMappings\$count]`r`nPrinterName=$printerName`r`nProfileGuid=$profileGuid`r`n"
    New-Item -ItemType Directory $folder -Force | Out-Null
    [IO.File]::WriteAllText("$folder\zentral.ini", $ini, [Text.UTF8Encoding]::new($false))
    Copy-Item "$folder\zentral.ini" "$folder\zentral-policy.ini"

    if (Get-Printer -Name $printerName -ErrorAction SilentlyContinue) { throw "the printer '$printerName' exists already" }

    # ---- 1. the user enters the path ---------------------------------------------------------------
    $process = Start-ClawPdf
    $field = Open-Settings $process.Id
    $editable = $field.Current.IsEnabled
    $empty = (Get-Text $field) -eq ''
    $hint = Test-Shown (Find-Element $process.Id 'CentralConfigManagedText')
    if (-not $editable -or -not $empty -or $hint) { throw "without a published path the field must be empty and editable (editable: $editable, empty: $empty, hint for a managed path: $hint)" }

    $field.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue($typed)
    Invoke-Element (Wait-Element $process.Id 'SaveButton' 10)

    # clawPDF asks whether the missing printer is to be created
    $message = (Wait-Element $process.Id 'MessageText' 60).Current.Name
    $yes = Find-Element $process.Id 'LeftButton'
    if ($message -notmatch [regex]::Escape($printerName) -or -not (Test-Shown $yes)) { throw "expected the question about the printer '$printerName', got: $message" }
    Write-Host "Question of clawPDF: $($message -replace '\s+', ' ')"
    Invoke-Element $yes

    $watch = [Diagnostics.Stopwatch]::StartNew()
    while (-not (Get-Printer -Name $printerName -ErrorAction SilentlyContinue)) {
        if ($watch.Elapsed.TotalSeconds -gt 180) { throw "the printer '$printerName' was not created within 180 seconds" }
        Start-Sleep -Seconds 1
    }
    $printerSeconds = [int] $watch.Elapsed.TotalSeconds

    # no message may follow (it would say that the printer could not be added)
    while ((Get-Process SetupHelper -ErrorAction SilentlyContinue) -and $watch.Elapsed.TotalSeconds -lt 180) { Start-Sleep -Milliseconds 500 }
    Start-Sleep -Seconds 12
    $after = Find-Element $process.Id 'MessageText'
    if ($after) { throw "clawPDF shows a message after the printer was added: $($after.Current.Name)" }
    Close-ClawPdf $process

    $stored = Get-UserSetting
    $profile = Get-Values 'ConversionProfiles' | Where-Object Guid -eq $profileGuid
    $mapping = Get-Values 'ApplicationSettings\PrinterMappings' | Where-Object PrinterName -eq $printerName
    if ($stored -ne $typed.Replace('\', '\\')) { throw "the settings hold '$stored' instead of the typed path" }
    if (-not $profile -or $profile.IsCentral -ne 'True') { throw 'the profile of the central file was not taken over' }
    if (-not $mapping -or $mapping.ProfileGuid -ne $profileGuid) { throw "the new printer has no settings from the central file" }
    Write-Host "::notice title=Settings window / own path::field editable, path saved as typed ($typed) | profile '$($profile.Name)' taken over at once | printer '$printerName' offered and created in $printerSeconds s, assigned to the central profile"

    # ---- 2. the administrator publishes a path -------------------------------------------------------
    if (-not (Test-Path $policyKey)) { New-Item $policyKey -Force | Out-Null }
    Set-ItemProperty -Path $policyKey -Name CentralConfigFile -Value "$folder\zentral-policy.ini"

    $process = Start-ClawPdf
    $field = Open-Settings $process.Id
    $shown = Get-Text $field
    $locked = -not $field.Current.IsEnabled
    $browseLocked = -not (Wait-Element $process.Id 'CentralConfigBrowseButton' 10).Current.IsEnabled
    $hint = Find-Element $process.Id 'CentralConfigManagedText'
    # read while the window is open
    $hintText = $(if ($hint) { $hint.Current.Name } else { '' })
    if (-not $hintText) { throw 'the hint for a path set by the administrator has no text' }
    if ($shown -ne "$folder\zentral-policy.ini" -or -not $locked -or -not $browseLocked -or -not (Test-Shown $hint)) {
        throw "with a published path the field must show it and be locked (shown: '$shown', locked: $locked, browse locked: $browseLocked, hint: $(Test-Shown $hint))"
    }
    Invoke-Element (Wait-Element $process.Id 'SaveButton' 10)
    Start-Sleep -Seconds 5
    $after = Find-Element $process.Id 'MessageText'
    if ($after) { throw "clawPDF shows a message although nothing was changed: $($after.Current.Name)" }
    Close-ClawPdf $process

    if ((Get-UserSetting) -ne $typed.Replace('\', '\\')) { throw "the published path changed the user's own setting to '$(Get-UserSetting)'" }
    Write-Host "::notice title=Settings window / published path::field shows the path of the administrator and is locked, hint: '$hintText' | the user's own path stays stored"
}
catch {
    Write-Host "::error title=Settings window::$($_.Exception.Message)"
    Write-Host '---- clawPDF.log ----'
    if (Test-Path $logFile) { Get-Content $logFile -Tail 60 | Write-Host }
    Write-Host '---- SetupHelper.log ----'
    Get-Content "$installDir\SetupHelper.log" -Tail 20 -ErrorAction SilentlyContinue | Write-Host
    throw
}
finally {
    Stop-ClawPdf
    Remove-ItemProperty -Path $policyKey -Name CentralConfigFile -ErrorAction SilentlyContinue
    Remove-Item $folder -Recurse -Force -ErrorAction SilentlyContinue
}
