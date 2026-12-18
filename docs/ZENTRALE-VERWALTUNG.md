# clawPDF zentral verteilen (Intune / Gruppenrichtlinie)

Diese Anleitung zeigt, wie Profile, Drucker und Papiervorlagen von einer Stelle aus auf alle
Rechner kommen. clawPDF holt sich die zentralen Einstellungen danach bei jedem Start selbst,
ohne dass Benutzer etwas tun müssen.

| Was | Wo es herkommt |
|---|---|
| Programm | MSI, verteilt per Intune oder Gruppenrichtlinie |
| Drucker, z. B. „clawPDF Rechnung“ | automatisch aus der zentralen INI (ab 0.9.17), sonst MSI-Eigenschaft `PRINTERS` oder `SetupHelper.exe /Printer=Add` |
| Profile und Zuordnung Drucker → Profil/Papier | zentrale INI-Datei, Pfad in der Registry (`CentralConfigFile`) oder, ab 0.9.18, in den Anwendungseinstellungen |
| Papiervorlagen (Briefpapier usw.) | Ordner, Pfad in der Registry (`StationeryFolder`) |

## So funktioniert es

Bei jedem Start liest clawPDF den Registry-Wert `CentralConfigFile`:

| Schlüssel (der erste gefundene gilt) | Wert | Typ |
|---|---|---|
| `HKLM\SOFTWARE\Policies\clawSoft\clawPDF` | `CentralConfigFile` | REG_SZ |
| `HKLM\SOFTWARE\clawSoft\clawPDF` | `CentralConfigFile` | REG_SZ |

* Der Wert enthält den Pfad zur INI-Datei, z. B. `\\fileserver\clawPDF$\clawPDF-zentral.ini`
  oder `C:\ProgramData\clawPDF-Zentral\clawPDF-zentral.ini`. Umgebungsvariablen wie
  `%ProgramData%` sind erlaubt.
* clawPDF liest den Wert in der 64- und der 32-Bit-Ansicht der Registry. Es spielt also keine
  Rolle, ob ein Skript ihn als 32- oder 64-Bit-Prozess schreibt.
* clawPDF übernimmt aus der Datei **alle Profile und alle Drucker-Zuordnungen** (Profil und
  Papier je Drucker). Sie kommen **zusätzlich** zu den eigenen Profilen der Benutzer dazu und
  sind als zentral gekennzeichnet. Ein zentrales Profil ersetzt ein Benutzerprofil mit derselben
  Kennung, z. B. das Standardprofil.
* Die Datei wird **im Kontext des angemeldeten Benutzers** gelesen. Jeder Benutzer braucht
  deshalb Lesezugriff darauf.
* Ist die Datei nicht erreichbar (Laptop unterwegs, Server aus), bleibt der zuletzt übernommene
  Stand erhalten. clawPDF wartet höchstens 5 Sekunden auf eine Netzwerkfreigabe und fragt sie
  danach eine Minute lang nicht mehr, damit ein Druckauftrag nicht hängen bleibt.
* Wird der Registry-Wert entfernt, verschwinden die zentralen Profile und Zuordnungen beim
  nächsten Start wieder.
* Gibt es keinen Registry-Wert, gilt der Pfad aus den Anwendungseinstellungen des Benutzers
  (ab 0.9.18, siehe [Pfad in den Einstellungen](#pfad-in-den-einstellungen)).
* **Die Drucker der INI werden automatisch angelegt** (ab 0.9.17, siehe nächster Abschnitt).
  Eine Zuordnung wirkt erst, wenn es den Drucker auf dem Rechner gibt.
* Programmeinstellungen wie Sprache oder Design werden nicht übernommen.

> **Sicherheit:** Wer die zentrale INI ändern darf, bestimmt die Profile aller Benutzer,
> einschließlich Aktionen wie „Skript ausführen“. Schreibrechte auf die Datei bekommt deshalb
> nur die IT. Die Datei ist für alle Benutzer lesbar: **keine Passwörter** (SMTP, FTP) in
> zentralen Profilen speichern.

## Pfad in den Einstellungen

Ab Version 0.9.18 lässt sich der Pfad auch in clawPDF selbst eintragen:
**Anwendungseinstellungen → Allgemein → „Zentrale Konfiguration“**. Pfad eintippen oder mit
„Durchsuchen“ wählen, dann speichern. Das geht ohne Administratorrechte und gilt für den
angemeldeten Benutzer. Die Verteilung per Registry funktioniert unverändert weiter.

Welcher Pfad gilt (der erste vorhandene):

| Rang | Quelle | Gilt für | Im Einstellungsfenster |
|---|---|---|---|
| 1 | `HKLM\SOFTWARE\Policies\clawSoft\clawPDF`, Wert `CentralConfigFile` | alle Benutzer des Rechners | Feld zeigt diesen Pfad und ist gesperrt |
| 2 | `HKLM\SOFTWARE\clawSoft\clawPDF`, Wert `CentralConfigFile` | alle Benutzer des Rechners | Feld zeigt diesen Pfad und ist gesperrt |
| 3 | Feld „Zentrale Konfiguration“ in den Anwendungseinstellungen | den Benutzer | Feld ist frei änderbar |

* **Der verteilte Pfad gewinnt immer.** Ist ein Registry-Wert gesetzt, kann der Benutzer den
  Pfad nicht ändern. Sein eigener Eintrag bleibt gespeichert und gilt wieder, sobald der
  Registry-Wert entfernt wird.
* **Sofort wirksam:** Nach dem Speichern übernimmt clawPDF die Profile und Zuordnungen der Datei
  gleich, nicht erst beim nächsten Start. Ist die Datei gerade nicht lesbar, weist clawPDF darauf
  hin; der Pfad bleibt gespeichert und wird bei jedem Start erneut versucht.
* **Fehlende Drucker:** Nennt die Datei Drucker, die es auf dem Rechner nicht gibt, bietet
  clawPDF nach dem Speichern an, sie anzulegen. Dafür fragt Windows nach Administratorrechten.
  Die geplante Aufgabe „clawPDF central printers“ läuft als SYSTEM und kennt nur den Pfad aus
  der Registry. **Bei einem Pfad aus den Einstellungen legt sie keine Drucker an.** Kommt später
  ein Drucker in der Datei dazu, legt ihn ein Administrator an (Anwendungseinstellungen →
  Drucker oder `SetupHelper.exe /Printer=Add /Name="…"`), oder man verteilt den Pfad per Registry.
* **Abschalten:** Feld leeren und speichern. Die zentralen Profile verschwinden sofort.
* Umgebungsvariablen wie `%USERPROFILE%` oder `%LOGONSERVER%` sind erlaubt. Anführungszeichen um
  den Pfad werden ignoriert.
* „Einstellungen aus Datei laden“ (Debug) ändert den eingetragenen Pfad nicht. Eine fremde
  Einstellungsdatei kann clawPDF also nicht auf eine andere zentrale Datei umlenken.

Wofür das gedacht ist:

* **Testen vor dem Verteilen:** die neue INI am eigenen Rechner eintragen und prüfen, bevor der
  Registry-Wert für alle gesetzt wird.
* **Kleine Umgebungen ohne Gruppenrichtlinie oder Intune:** Jeder trägt den Pfad einmal ein.
* **Vorgabe, die Benutzer ändern dürfen:** Den Wert statt in `HKLM` beim Benutzer vorbelegen,
  z. B. mit einem Registrierungselement der Gruppenrichtlinie (Benutzerkonfiguration, „Einmalig
  anwenden“). Schlüssel `HKCU\Software\clawSoft\clawPDF\Settings\ApplicationSettings`, Wert
  `CentralConfigFile` (REG_SZ). In diesem Schlüssel speichert clawPDF Backslashes doppelt:
  `\\\\fileserver\\clawPDF$\\clawPDF-zentral.ini`. Setzen, während clawPDF nicht läuft, sonst
  überschreibt es den Wert beim Beenden.

Soll der Pfad **verbindlich** sein, gehört er in die Registry unter `HKLM` (Schritt 3a/3b). Nur
dann ist das Feld gesperrt und nur dann legt die geplante Aufgabe die Drucker ohne Zutun an.

## Drucker aus der zentralen INI

clawPDF selbst läuft mit den Rechten des Benutzers und kann keine Drucker anlegen. Das Setup
richtet deshalb die geplante Aufgabe **„clawPDF central printers“** ein. Sie läuft als SYSTEM

* beim Rechnerstart,
* bei jeder Benutzeranmeldung,
* einmal täglich um 12 Uhr (wird nachgeholt, wenn der Rechner da aus war),
* und einmal direkt bei der Installation oder dem Update von clawPDF.

Die Aufgabe liest die zentrale INI und legt jeden dort zugeordneten Drucker an, den es auf dem
Rechner noch nicht gibt. Ein neuer Drucker muss also nur noch in die INI. Ohne den Registry-Wert
`CentralConfigFile` tut die Aufgabe nichts, auch dann nicht, wenn ein Benutzer einen Pfad in den
Einstellungen eingetragen hat (siehe oben).

* **Es wird nur angelegt, nie entfernt.** Ein Drucker, der aus der INI verschwindet, bleibt auf
  den Rechnern. Zum Entfernen: `SetupHelper.exe /Printer=Remove /Name="clawPDF Alt"` als
  Administrator, oder in clawPDF unter Anwendungseinstellungen → Drucker.
* **Der Rechner braucht Lesezugriff auf die Datei.** SYSTEM greift mit dem Computerkonto auf
  eine Freigabe zu. Die Freigabe muss also „Domänencomputer“ lesen lassen. Reine Cloud-Geräte
  erreichen eine Freigabe so nicht; für sie die INI lokal verteilen (Intune, Variante B).
  Pfade mit benutzerbezogenen Variablen wie `%LOGONSERVER%` oder `%USERPROFILE%` funktionieren
  für die Aufgabe nicht.
* **Kurze Druckunterbrechung:** Wenn ein Drucker angelegt wurde, startet die Druckwarteschlange
  einmal neu. Das passiert nur an dem Tag, an dem ein neuer Drucker dazukommt.
* **Alle Drucker der Datei:** Die mit „Einstellungen in Datei speichern“ erzeugte INI enthält
  jeden clawPDF-Drucker des Referenz-PCs, auch Testdrucker. Vor dem Speichern dort aufräumen.
  Es werden höchstens 50 Drucker aus einer Datei angelegt, ungültige Namen werden übersprungen.
* **Abschalten:** Registry-Wert `CentralPrinters` = `0` (REG_DWORD oder REG_SZ) im selben
  Schlüssel wie `CentralConfigFile`. Die Profile und Zuordnungen werden dann weiter übernommen,
  die Drucker verteilst du selbst.
* **Sofort auslösen** (als Administrator), statt auf Anmeldung oder Neustart zu warten:

  ```bat
  schtasks /Run /TN "clawPDF central printers"
  ```

* Was die Aufgabe getan hat, steht in `C:\Program Files (x86)\clawPDF\SetupHelper.log`
  (Zeilen mit `Central printers:`).

> **Sicherheit:** Wer die zentrale INI ändern darf, legt damit auf allen Rechnern Drucker an.
> Es sind nur clawPDF-Drucker, und die Namen werden geprüft. Schreibrechte auf die Datei bleiben
> trotzdem der IT vorbehalten.

## Schritt 1: Zentrale INI erstellen

Am besten an einem Referenz-PC, auf dem die zentrale Verwaltung (noch) **nicht** aktiv ist.

1. clawPDF installieren und dieselben Drucker anlegen wie später auf allen Rechnern, z. B.:

   ```bat
   msiexec /i clawPDF_0.9.17_setup.msi PRINTERS="clawPDF Rechnung,clawPDF Briefpapier"
   ```

2. In clawPDF unter **Profileinstellungen** die Profile anlegen (z. B. Outlook-Mail,
   Dateiname, Papier).
3. Unter **Anwendungseinstellungen → Drucker** jedem Drucker sein Profil und sein **Papier**
   zuordnen.
4. **Anwendungseinstellungen → Debug → „Einstellungen in Datei speichern“** und die Datei als
   `clawPDF-zentral.ini` speichern.

Gibt es auf dem Referenz-PC bereits eine zentrale Konfiguration, überschreibt clawPDF beim
nächsten Start die lokalen Änderungen an zentralen Profilen. Dort also direkt nach dem Ändern
speichern, ohne clawPDF dazwischen neu zu starten. Oder den Registry-Wert vorher vorübergehend
entfernen.

## Schritt 2: Ablageort wählen

**A – Netzwerkfreigabe** (Rechner in der Domäne oder Hybrid-Join, Freigabe erreichbar)

* Freigabe z. B. `\\fileserver\clawPDF$` (oder ein DFS-Pfad).
* Rechte: *Domänen-Benutzer* lesen, nur die IT darf ändern.
* Papiervorlagen in einen Unterordner legen, z. B. `\\fileserver\clawPDF$\Papier`.
* Vorteil: Eine geänderte Datei gilt beim nächsten Start von clawPDF überall, ohne Verteilung.

**B – Lokal auf jedem Gerät** (reine Cloud-Geräte ohne Zugriff auf Dateifreigaben)

* Die Datei wird nach `C:\ProgramData\clawPDF-Zentral\clawPDF-zentral.ini` kopiert, die
  Papiervorlagen nach `C:\ProgramData\clawPDF-Zentral\Papier`.
* Jede Änderung wird als neue Paketversion verteilt (siehe Intune, Variante B).

## Schritt 3a: Verteilung per Gruppenrichtlinie

Ein Gruppenrichtlinienobjekt, z. B. „clawPDF“, mit der OU der Computer verknüpfen.

### Programm und Drucker

Die GPO-Softwareinstallation kann keine MSI-Eigenschaften wie `PRINTERS` übergeben. Einfacher
ist ein **Startskript**:
**Computerkonfiguration → Richtlinien → Windows-Einstellungen → Skripts → Starten →
Registerkarte „Skripts“ → Hinzufügen**:

| Feld | Wert |
|---|---|
| Skriptname | `powershell.exe` |
| Skriptparameter | `-ExecutionPolicy Bypass -NoProfile -File \\fileserver\clawPDF$\Install-clawPDF.ps1` |

So läuft das Skript unabhängig von der PowerShell-Ausführungsrichtlinie der Rechner.

`Install-clawPDF.ps1` (z. B. in `\\fileserver\clawPDF$`; die Computerkonten, also
*Domänencomputer*, brauchen Lesezugriff):

```powershell
$msi      = '\\fileserver\clawPDF$\clawPDF_0.9.17_setup.msi'
$version  = [version]'0.9.17.0'
$printers = 'clawPDF Rechnung,clawPDF Briefpapier'

$dir = "${env:ProgramFiles(x86)}\clawPDF"
$exe = Join-Path $dir 'clawPDF.exe'
$installed = if (Test-Path $exe) { [version](Get-Item $exe).VersionInfo.FileVersion } else { [version]'0.0' }

if ($installed -lt $version) {
    Start-Process msiexec.exe -Wait -ArgumentList "/i `"$msi`" /qn /norestart /l*v `"$env:SystemRoot\Temp\clawPDF-install.log`""
}

# legt nur fehlende Drucker an, vorhandene bleiben unverändert
if (Test-Path (Join-Path $dir 'SetupHelper.exe')) {
    Start-Process (Join-Path $dir 'SetupHelper.exe') -Wait -ArgumentList "/Printer=Add /Name=`"$printers`""
}
```

Für ein Update die neue MSI auf die Freigabe legen und `$msi` und `$version` anpassen. Einen
neuen Drucker in `$printers` ergänzen.

### Registry-Wert für die zentrale INI

**Computerkonfiguration → Einstellungen → Windows-Einstellungen → Registrierung → Neu →
Registrierungselement**:

| Feld | Wert |
|---|---|
| Aktion | Ersetzen |
| Struktur | HKEY_LOCAL_MACHINE |
| Schlüsselpfad | `SOFTWARE\Policies\clawSoft\clawPDF` |
| Wertname | `CentralConfigFile` |
| Werttyp | REG_SZ |
| Wertdaten | `\\fileserver\clawPDF$\clawPDF-zentral.ini` |

Auf der Registerkarte **Gemeinsame Optionen** „Element entfernen, wenn es nicht mehr angewendet
wird“ aktivieren. Fällt ein Rechner aus der Richtlinie heraus, verschwinden dann auch die
zentralen Profile.

Für die Papiervorlagen ein zweites Element nach demselben Muster:

| Feld | Wert |
|---|---|
| Schlüsselpfad | `SOFTWARE\clawSoft\clawPDF` (ohne `Policies`) |
| Wertname | `StationeryFolder` |
| Wertdaten | `\\fileserver\clawPDF$\Papier` |

Für Ablage **B** die Datei zusätzlich mit **Einstellungen → Windows-Einstellungen → Dateien**
nach `C:\ProgramData\clawPDF-Zentral\clawPDF-zentral.ini` kopieren und diesen Pfad als
Wertdaten eintragen.

Wirksam nach `gpupdate /force`. Das Startskript läuft beim nächsten Neustart.

## Schritt 3b: Verteilung per Intune

### Programm und Drucker (Win32-App)

1. Die MSI mit dem [Microsoft Win32 Content Prep Tool](https://github.com/microsoft/Microsoft-Win32-Content-Prep-Tool)
   verpacken:

   ```bat
   IntuneWinAppUtil.exe -c C:\Pakete\clawPDF -s clawPDF_0.9.17_setup.msi -o C:\Pakete\out
   ```

2. Intune Admin Center → **Apps → Windows → Hinzufügen → Windows-App (Win32)**, die
   `.intunewin`-Datei hochladen.
3. Programm:

   | Feld | Wert |
   |---|---|
   | Installationsbefehl | `msiexec /i "clawPDF_0.9.17_setup.msi" PRINTERS="clawPDF Rechnung,clawPDF Briefpapier" /qn /norestart` |
   | Deinstallationsbefehl | wird bei einer MSI automatisch eingetragen (`msiexec /x {Produktcode} /qn`) |
   | Installationsverhalten | System |

4. Erkennungsregel: **MSI**, der Produktcode wird automatisch übernommen.
5. Als **Erforderlich** einer Gerätegruppe zuweisen.

Für ein Update eine neue App mit der neuen MSI anlegen und unter **Ersetzung** (Supersedence)
die alte App ersetzen lassen, **ohne** „Deinstallieren“. Das MSI ersetzt die alte Version
selbst, Einstellungen und zusätzliche Drucker bleiben erhalten.

### Zentrale INI, Variante A: Netzwerkfreigabe

Wenn die Geräte die Freigabe erreichen (Hybrid-Join oder Cloud-Kerberos-Vertrauensstellung),
genügt ein Plattformskript, das den Registry-Wert setzt:
**Geräte → Skripts und Korrekturen (Scripts and remediations) → Plattformskripts → Hinzufügen → Windows 10 und höher**.

```powershell
$hklm = [Microsoft.Win32.RegistryKey]::OpenBaseKey('LocalMachine', 'Registry64')

$key = $hklm.CreateSubKey('SOFTWARE\Policies\clawSoft\clawPDF')
$key.SetValue('CentralConfigFile', '\\fileserver\clawPDF$\clawPDF-zentral.ini', 'String')
$key.Close()

# optional: Papiervorlagen
$key = $hklm.CreateSubKey('SOFTWARE\clawSoft\clawPDF')
$key.SetValue('StationeryFolder', '\\fileserver\clawPDF$\Papier', 'String')
$key.Close()
```

Einstellungen: „Skript mit den Anmeldeinformationen des angemeldeten Benutzers ausführen“ =
**Nein**, „Skript in 64-Bit-PowerShell-Host ausführen“ = **Ja**. Änderungen an der INI auf der
Freigabe gelten danach ohne erneute Verteilung.

### Zentrale INI, Variante B: Datei lokal verteilen (empfohlen für reine Cloud-Geräte)

Ein eigenes Win32-Paket „clawPDF Zentralkonfiguration“ bringt die Datei auf jedes Gerät und
setzt den Registry-Wert. Paketordner, z. B. `C:\Pakete\clawPDF-Zentral`:

```
clawPDF-zentral.ini
Install.ps1
Uninstall.ps1
Papier\            (optional: Papiervorlagen und Regeln.txt)
```

`Install.ps1`:

```powershell
# Stand dieses Pakets: bei jeder Änderung der INI oder der Papiervorlagen erhöhen
# (und in der Erkennungsregel anpassen)
$Version = '2026-12-17'

$ErrorActionPreference = 'Stop'
try {
    $target = Join-Path $env:ProgramData 'clawPDF-Zentral'
    New-Item -ItemType Directory -Path $target -Force | Out-Null

    # Benutzer dürfen lesen, nur SYSTEM und Administratoren schreiben
    # (SIDs statt Gruppennamen, damit es in jeder Windows-Sprache funktioniert)
    & icacls.exe $target /inheritance:r /grant:r '*S-1-5-18:(OI)(CI)F' '*S-1-5-32-544:(OI)(CI)F' '*S-1-5-32-545:(OI)(CI)RX' | Out-Null

    Copy-Item -Path (Join-Path $PSScriptRoot 'clawPDF-zentral.ini') -Destination $target -Force

    $hklm = [Microsoft.Win32.RegistryKey]::OpenBaseKey('LocalMachine', 'Registry64')
    $key = $hklm.CreateSubKey('SOFTWARE\Policies\clawSoft\clawPDF')
    $key.SetValue('CentralConfigFile', (Join-Path $target 'clawPDF-zentral.ini'), 'String')
    $key.SetValue('CentralConfigVersion', $Version, 'String')
    $key.Close()

    $paper = Join-Path $PSScriptRoot 'Papier'
    if (Test-Path $paper) {
        & robocopy.exe $paper (Join-Path $target 'Papier') /MIR /NJH /NJS /NP | Out-Null
        if ($LASTEXITCODE -ge 8) { throw "robocopy failed ($LASTEXITCODE)" }
        $key = $hklm.CreateSubKey('SOFTWARE\clawSoft\clawPDF')
        $key.SetValue('StationeryFolder', (Join-Path $target 'Papier'), 'String')
        $key.Close()
    }
    exit 0
}
catch {
    Write-Error $_
    exit 1
}
```

`Uninstall.ps1`:

```powershell
$hklm = [Microsoft.Win32.RegistryKey]::OpenBaseKey('LocalMachine', 'Registry64')
$key = $hklm.OpenSubKey('SOFTWARE\Policies\clawSoft\clawPDF', $true)
if ($key) {
    $key.DeleteValue('CentralConfigFile', $false)
    $key.DeleteValue('CentralConfigVersion', $false)
    $key.Close()
}
$key = $hklm.OpenSubKey('SOFTWARE\clawSoft\clawPDF', $true)
if ($key) { $key.DeleteValue('StationeryFolder', $false); $key.Close() }
Remove-Item (Join-Path $env:ProgramData 'clawPDF-Zentral') -Recurse -Force -ErrorAction SilentlyContinue
exit 0
```

Verpacken und anlegen:

```bat
IntuneWinAppUtil.exe -c C:\Pakete\clawPDF-Zentral -s Install.ps1 -o C:\Pakete\out
```

| Feld | Wert |
|---|---|
| Installationsbefehl | `powershell.exe -ExecutionPolicy Bypass -NoProfile -File .\Install.ps1` |
| Deinstallationsbefehl | `powershell.exe -ExecutionPolicy Bypass -NoProfile -File .\Uninstall.ps1` |
| Installationsverhalten | System |
| Erkennungsregel | Registrierung: Schlüsselpfad `HKEY_LOCAL_MACHINE\SOFTWARE\Policies\clawSoft\clawPDF`, Wertname `CentralConfigVersion`, Zeichenfolgenvergleich, **Gleich** `2026-12-17`, „Einer 32-Bit-App auf 64-Bit-Clients zugeordnet“ = **Nein** |
| Abhängigkeit (optional) | die clawPDF-App, damit die Drucker vorher da sind |

**INI ändern:** neue `clawPDF-zentral.ini` in den Paketordner legen, `$Version` in
`Install.ps1` erhöhen, neu verpacken, in Intune bei der App die neue `.intunewin`-Datei
hochladen und den Wert der Erkennungsregel anpassen. Die Geräte erkennen den alten Stand als
„nicht installiert“ und installieren das Paket neu.

## Schritt 4: Am Client prüfen

```powershell
# Registry-Wert gesetzt?
reg query "HKLM\SOFTWARE\Policies\clawSoft\clawPDF" /v CentralConfigFile

# Datei für den Benutzer lesbar? (als normaler Benutzer ausführen)
Test-Path '\\fileserver\clawPDF$\clawPDF-zentral.ini'

# Drucker vorhanden?
Get-Printer | Where-Object DriverName -eq 'clawPDF Virtual Printer' | Format-Table Name
```

Dann clawPDF öffnen:

* **Profileinstellungen:** Zentrale Profile zeigen den Hinweis „Dieses Profil wird zentral von
  Ihrer IT verwaltet“.
* **Anwendungseinstellungen → Drucker:** Jeder Drucker hat sein Profil und Papier.
* **Anwendungseinstellungen → Debug:** Protokollniveau auf **Info** stellen, clawPDF neu
  starten, „Protokolldatei anzeigen“. Dort steht z. B.
  `Central configuration \\fileserver\clawPDF$\clawPDF-zentral.ini: 3 profile(s), 2 printer mapping(s)`.
  Diese Meldungen der Startphase erscheinen ab Version 0.9.16.1. Ältere Versionen schreiben sie
  wegen eines Fehlers nicht ins Protokoll.

## Änderungen und Abschalten

* **INI auf der Freigabe:** Datei überschreiben. Gilt beim nächsten Start von clawPDF.
* **INI lokal (Intune Variante B):** neue Paketversion wie oben.
* **Neuer Drucker:** am Referenz-PC anlegen und zuordnen, INI neu speichern und verteilen. Die
  Rechner legen ihn bei der nächsten Anmeldung, beim nächsten Start oder spätestens am nächsten
  Tag an (ab 0.9.17). `PRINTERS` und das Startskript müssen dafür nicht mehr geändert werden.
* **Zentrale Verwaltung beenden:** Registry-Wert entfernen (GPO-Element löschen bzw. Intune-Paket
  deinstallieren). Die zentralen Profile verschwinden beim nächsten Start.

## Fehlersuche

Was die Installation an Druckern, Treiber und Druckwarteschlange getan hat, steht ab Version
0.9.16.1 in `C:\Program Files (x86)\clawPDF\SetupHelper.log`. Die Datei hilft, wenn nach einer
Installation oder einem Update ein Drucker fehlt.

| Beobachtung | Ursache und Lösung |
|---|---|
| Feld „Zentrale Konfiguration“ ist ausgegraut | Der Pfad ist per Registry (`HKLM`) für den Rechner festgelegt und hat Vorrang. Ändern lässt er sich nur dort. |
| Pfad in den Einstellungen eingetragen, aber ein neuer Drucker erscheint nicht | Die geplante Aufgabe verwendet nur den Registry-Pfad. Drucker als Administrator anlegen oder den Pfad per Registry verteilen. |
| Keine zentralen Profile | Registry-Wert fehlt oder Pfad falsch (`reg query` oben). Der Benutzer hat keinen Lesezugriff. Im Protokoll (Niveau „Warn“): `The central configuration … is not reachable` oder `… does not answer`. |
| Profile da, aber ein Drucker hat nicht sein Profil/Papier | Der Drucker ist auf dem Rechner (noch) nicht installiert. Im Protokoll (Niveau „Info“): `The printer '…' is not installed on this computer`. Die Aufgabe „clawPDF central printers“ legt ihn an; in `SetupHelper.log` steht, warum nicht (Datei für den Rechner nicht erreichbar, ungültiger Name, abgeschaltet). |
| Neuer Drucker erscheint nicht | Aufgabe von Hand auslösen (`schtasks /Run /TN "clawPDF central printers"`) und `SetupHelper.log` lesen. Häufigste Ursache: Das Computerkonto darf die Freigabe nicht lesen. |
| Änderungen am Referenz-PC sind nach Neustart weg | Dort ist die zentrale Verwaltung aktiv und hat die zentralen Profile wieder überschrieben. Siehe Schritt 1. |
| Laptop zeigt alten Stand | Die Datei war nicht erreichbar, der letzte Stand wird verwendet. Aktualisiert sich, sobald die Datei wieder erreichbar ist. |
| Umlaute in Profil- oder Druckernamen falsch | Die INI als UTF-8 speichern. Seit 0.9.16 werden auch ANSI-Dateien erkannt. |
