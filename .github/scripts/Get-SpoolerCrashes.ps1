<#
  Lists crashes and unexpected ends of the print spooler since a given time, one line each.
  The port monitor (clawmon.dll) runs inside the spooler: a crash there takes all printing down.
#>
param([Parameter(Mandatory)] [datetime] $Since)

$lines = @()

$errors = Get-WinEvent -FilterHashtable @{ LogName = 'Application'; ProviderName = 'Application Error'; StartTime = $Since } -ErrorAction SilentlyContinue |
    Where-Object { $_.Message -match 'spoolsv' }
foreach ($event in $errors) {
    $module = if ($event.Message -match 'Faulting module name: ([^,\r\n]+)') { $Matches[1] } else { '?' }
    $code = if ($event.Message -match 'Exception code: (0x[0-9a-fA-F]+)') { $Matches[1] } else { '?' }
    $offset = if ($event.Message -match 'Fault offset: (0x[0-9a-fA-F]+)') { $Matches[1] } else { '?' }
    $lines += "$($event.TimeCreated.ToString('HH:mm:ss')) crash in $module, exception $code, offset $offset"
}

$service = Get-WinEvent -FilterHashtable @{ LogName = 'System'; ProviderName = 'Service Control Manager'; Id = 7031, 7034; StartTime = $Since } -ErrorAction SilentlyContinue |
    Where-Object { $_.Message -match 'Spooler' }
foreach ($event in $service) {
    $lines += "$($event.TimeCreated.ToString('HH:mm:ss')) service ended unexpectedly (event $($event.Id))"
}

$lines | Sort-Object
