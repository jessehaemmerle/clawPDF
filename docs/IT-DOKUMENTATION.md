# clawPDF – IT-Dokumentation

| | |
|---|---|
| Stand | 18.12.2026 |
| Dokumentierte Version | 0.9.18 |
| Zielgruppe | IT-Administration, Support |
| Anwendungsverantwortlich | *(eintragen)* |
| Vertretung | *(eintragen)* |

> Felder mit *(eintragen)* und Beispielnamen wie `\\fileserver\clawPDF$` bitte an die eigene
> Umgebung anpassen.

## 1. Überblick

clawPDF ist ein virtueller Drucker für Windows. Jedes Programm, das drucken kann, erzeugt damit
PDF-Dateien (und andere Formate). Bei uns wird es vor allem dafür eingesetzt, aus dem ERP zu
drucken und dabei

* direkt eine befüllte Outlook-Mail mit dem PDF im Anhang zu öffnen,
* automatisch Briefpapier oder andere Papiervorlagen unter das Dokument zu legen,
* Profile, Drucker und Vorlagen zentral für alle Rechner vorzugeben.

Eingesetzt wird ein **eigener Fork** des Open-Source-Projekts clawPDF 0.9.3 (clawSoft). Der Fork
behebt Sicherheitslücken des Originals und ergänzt die oben genannten Funktionen.

| | |
|---|---|
| Quellcode und Releases | https://github.com/jessehaemmerle/clawPDF |
| Download | https://github.com/jessehaemmerle/clawPDF/releases/latest |
| Lizenz | AGPL-3.0 (Port-Monitor: GPL-2.0), kostenlos |
| Herstellersupport | keiner. Fehler als GitHub-Issue melden oder intern beheben |
| Original | https://github.com/clawsoftware/clawPDF |

## 2. Aufbau und Ablauf eines Druckauftrags

| Komponente | Datei | Läuft als | Aufgabe |
|---|---|---|---|
| Druckertreiber | Microsoft PostScript-Treiber (`PSCRIPT5.DLL`), Treibername `clawPDF Virtual Printer` | Druckwarteschlange | erzeugt PostScript |
| Port-Monitor | `clawmon.dll`, Monitor `CLAWMON`, Anschluss `CLAWMON:` | Dienst „Druckwarteschlange“ (SYSTEM) | schreibt den Auftrag als Datei und startet die Bridge |
| Bridge | `clawPDF.Bridge.exe` | SYSTEM, kurzlebig | startet clawPDF in der Sitzung des druckenden Benutzers |
| Anwendung | `clawPDF.exe` (32 Bit, .NET Framework) | angemeldeter Benutzer | wandelt um, zeigt das Druckfenster, führt Aktionen aus |
| Umwandlung | Ghostscript 10.08.1 (`gsdll32.dll`), iText 7, Tesseract (OCR) | im Prozess von clawPDF | PDF, Bilder, Texterkennung |
| Einrichtung | `SetupHelper.exe` | Administrator / SYSTEM | Treiber, Drucker, geplante Aufgabe |

Ablauf:

1. Ein Programm druckt auf einen clawPDF-Drucker.
2. Der Port-Monitor legt die Auftragsdateien mit den Rechten des Benutzers in dessen Profil ab
   (`%LOCALAPPDATA%\Temp\clawPDF\Spool`).
3. Die Bridge startet `clawPDF.exe` in der Sitzung des Benutzers. **Für jeden Druckauftrag
   startet ein eigener Prozess**, der sich danach wieder beendet.
4. clawPDF lädt die Einstellungen des Benutzers, dazu die zentrale Konfiguration, und wählt das
   Profil des Druckers.
5. Je nach Profil erscheint das Druckfenster oder es wird ohne Rückfrage gespeichert
   („Automatisches Speichern“).
6. Aktionen des Profils laufen ab, z. B. Papier unterlegen, Outlook-Mail öffnen.
7. Die temporären Dateien werden gelöscht.

Es gibt **keinen eigenen Windows-Dienst** und kein Programm, das dauerhaft im Hintergrund läuft.

## 3. Systemvoraussetzungen

| | |
|---|---|
| Betriebssystem | Windows 10/11, Windows Server 2016 und neuer (x86, x64, ARM64) |
| Laufzeit | .NET Framework 4.6.2 oder neuer (das Setup prüft das und bricht sonst ab) |
| Rechte | Installation: Administrator. Nutzung: normaler Benutzer |
| Platz | Installer ca. 71 MB |
| Weitere Abhängigkeiten | keine (kein Visual C++ Redistributable, Ghostscript ist enthalten) |
| Für die Mail-Funktion | klassisches oder neues Outlook; ohne Outlook das Standard-Mailprogramm (MAPI) |

Terminalserver- und Mehrbenutzerbetrieb sowie der Betrieb als Netzwerkdrucker auf einem
Druckserver sind laut Projekt unterstützt, bei uns aber *(eintragen: getestet / nicht getestet)*.

## 4. Installation

### 4.1 Paket

| | |
|---|---|
| Datei | `clawPDF_<Version>_setup.msi` (aktuell `clawPDF_0.9.18_setup.msi`) |
| Prüfsumme | `SHA256SUMS.txt` beim Release. 0.9.18: `c584cd02494b9d6904d3dfcb25257cca34f1ac20694d4f39993b8cf69197751e` |
| Installationsumfang | pro Computer (`ALLUSERS=1`) |
| Installationspfad | `C:\Program Files (x86)\clawPDF` |
| UpgradeCode (bleibt gleich) | `{7D6DE248-9C3E-416C-8141-8178A480E45A}` |
| ProductCode 0.9.18 (ändert sich je Version) | `{CCF58B6E-EB7C-496E-B571-A3305BDAD89F}` |
| Signatur | **nicht signiert** (siehe Abschnitt 11) |

Prüfsumme kontrollieren:

```powershell
Get-FileHash .\clawPDF_0.9.18_setup.msi -Algorithm SHA256
```

### 4.2 Befehle

Still installieren:

```bat
msiexec /i clawPDF_0.9.18_setup.msi /qn /norestart /l*v C:\Windows\Temp\clawPDF-install.log
```

Mit zusätzlichen Druckern:

```bat
msiexec /i clawPDF_0.9.18_setup.msi PRINTERS="clawPDF Rechnung,clawPDF Briefpapier" /qn /norestart
```

Deinstallieren:

```bat
msiexec /x clawPDF_0.9.18_setup.msi /qn /norestart
```

| MSI-Eigenschaft | Bedeutung |
|---|---|
| `PRINTERS` | weitere Drucker, durch Komma getrennt. Vorhandene bleiben unverändert |

### 4.3 Was das Setup tut

* kopiert die Dateien nach `C:\Program Files (x86)\clawPDF` und legt einen Startmenü-Eintrag an,
* installiert Port-Monitor und Druckertreiber und legt den Drucker **„clawPDF“** an,
* legt die Drucker aus `PRINTERS` an,
* registriert die COM-Schnittstelle (`clawPDF.JobQueue`),
* richtet die geplante Aufgabe **„clawPDF central printers“** ein (SYSTEM) und lässt sie einmal
  laufen,
* schreibt ein Protokoll nach `C:\Program Files (x86)\clawPDF\SetupHelper.log`.

Die Druckwarteschlange wird dabei kurz neu gestartet. Laufende Druckaufträge anderer Drucker
können in diesem Moment unterbrochen werden. Ein Neustart des Rechners ist nicht nötig. In den
automatischen Tests dauert die Installation rund 10 Sekunden.

### 4.4 Update

Die neue MSI einfach darüber installieren (gleiche Befehle). Das Setup ersetzt die alte Version
selbst. **Einstellungen und zusätzliche Drucker bleiben erhalten.** Auch ein installiertes
Original 0.9.3 wird ersetzt. Ein Downgrade lehnt das Setup ab.

clawPDF hat **keine automatische Aktualisierung** und prüft nicht auf neue Versionen. Updates
verteilt die IT.

### 4.5 Deinstallation

Entfernt Programm, Treiber, Port-Monitor, **alle clawPDF-Drucker**, die COM-Registrierung und die
geplante Aufgabe. Die Einstellungen der Benutzer (`HKCU`) und ihre Protokolldateien bleiben
liegen.

## 5. Wo liegt was

### 5.1 Registry

| Ort | Inhalt |
|---|---|
| `HKCU\Software\clawSoft\clawPDF\Settings` | alle Einstellungen des Benutzers: Profile, Drucker-Zuordnungen, Programmeinstellungen |
| `HKCU\Software\clawSoft\clawPDF\NetworkLocations` | Merker für nicht erreichbare Netzwerkpfade (gilt je 60 Sekunden) |
| `HKLM\SOFTWARE\Policies\clawSoft\clawPDF` → `CentralConfigFile` | Pfad der zentralen Konfigurationsdatei (hat Vorrang) |
| `HKLM\SOFTWARE\clawSoft\clawPDF` → `CentralConfigFile` | gleichwertig, falls der Policies-Schlüssel nicht gesetzt ist |
| im selben Schlüssel → `CentralPrinters` = `0` | schaltet das automatische Anlegen der Drucker ab |
| `HKLM\SOFTWARE\clawSoft\clawPDF` → `StationeryFolder` | Ordner der Papiervorlagen für alle Benutzer |

Die `HKLM`-Werte werden in der 64- und in der 32-Bit-Ansicht gelesen. In `HKCU` speichert clawPDF
Backslashes doppelt (`\\\\server\\freigabe`).

### 5.2 Dateien

| Ort | Inhalt |
|---|---|
| `C:\Program Files (x86)\clawPDF` | Programm |
| `C:\Program Files (x86)\clawPDF\SetupHelper.log` | Protokoll von Installation, Druckern und geplanter Aufgabe |
| `%LOCALAPPDATA%\clawPDF\clawPDF.log` | Protokoll des Benutzers (wird ab 10 MB archiviert, 2 Archive) |
| `%LOCALAPPDATA%\clawPDF\PaperAddresses.cache` | gemerkte Mailadressen aus den Papiervorlagen |
| `%LOCALAPPDATA%\Temp\clawPDF` | Auftragsdateien und Zwischendateien, werden nach dem Auftrag gelöscht |
| `%LOCALAPPDATA%\Temp\clawPDF-MailAttachments` | Anhänge und Entwürfe für die Mail-Funktion |
| zentrale INI | Ort frei wählbar, z. B. `\\fileserver\clawPDF$\clawPDF-zentral.ini` |
| Papiervorlagen | Ordner frei wählbar, z. B. `\\fileserver\clawPDF$\Papier` (PDFs und `Regeln.txt`) |

## 6. Zentrale Verwaltung

Profile und die Zuordnung „Drucker → Profil/Papier“ kommen aus einer **zentralen INI-Datei**.
clawPDF liest sie bei jedem Start (also bei jedem Druckauftrag) und übernimmt ihre Profile
zusätzlich zu den eigenen des Benutzers.

Die vollständige Schritt-für-Schritt-Anleitung mit Skripten für Gruppenrichtlinie und Intune:
https://github.com/jessehaemmerle/clawPDF/blob/main/docs/ZENTRALE-VERWALTUNG.md

### 6.1 Welcher Pfad gilt

| Rang | Quelle | Feld in den Einstellungen |
|---|---|---|
| 1 | `HKLM\SOFTWARE\Policies\clawSoft\clawPDF`, Wert `CentralConfigFile` | zeigt den Pfad, gesperrt |
| 2 | `HKLM\SOFTWARE\clawSoft\clawPDF`, Wert `CentralConfigFile` | zeigt den Pfad, gesperrt |
| 3 | Anwendungseinstellungen → Allgemein → „Zentrale Konfiguration“ (je Benutzer, ab 0.9.18) | frei änderbar |

### 6.2 Verhalten

* Zentrale Profile sind im Profilfenster gekennzeichnet. Änderungen der Benutzer daran werden
  beim nächsten Start überschrieben.
* Ein zentrales Profil ersetzt ein Benutzerprofil mit derselben Kennung, z. B. das Standardprofil.
* Ist die Datei nicht erreichbar (Laptop unterwegs), gilt der zuletzt übernommene Stand. clawPDF
  wartet höchstens 5 Sekunden auf eine Freigabe und fragt sie dann 60 Sekunden nicht mehr.
* Wird der Pfad entfernt, verschwinden die zentralen Profile wieder.
* Programmeinstellungen wie Sprache oder Design werden nicht zentral übernommen.
* Die Datei wird mit den Rechten des Benutzers gelesen: Alle Benutzer brauchen Lesezugriff.

### 6.3 Drucker aus der zentralen INI

Die geplante Aufgabe **„clawPDF central printers“** läuft als SYSTEM bei Rechnerstart, bei jeder
Anmeldung und täglich um 12 Uhr. Sie legt jeden Drucker an, den die INI zuordnet und den es noch
nicht gibt. Sie entfernt nie Drucker.

* Sie verwendet **nur den Pfad aus der Registry** (Rang 1 und 2), nicht den aus den Einstellungen.
* Das **Computerkonto** braucht Lesezugriff auf die Datei („Domänencomputer“).
* Höchstens 50 Drucker je Datei, ungültige Namen werden übersprungen.
* Abschalten: `CentralPrinters` = `0`.

Sofort auslösen:

```bat
schtasks /Run /TN "clawPDF central printers"
```

### 6.4 Zentrale INI erstellen oder ändern

1. An einem Referenz-PC Profile anlegen und unter **Anwendungseinstellungen → Drucker** jedem
   Drucker Profil und Papier zuordnen.
2. **Anwendungseinstellungen → Debug → „Einstellungen in Datei speichern“**.
3. Datei an den zentralen Ort legen. Sie gilt ab dem nächsten Druckauftrag.

Die INI enthält alle clawPDF-Drucker des Referenz-PCs, auch Testdrucker. Vorher aufräumen.
**Keine Passwörter** (SMTP, FTP) in zentralen Profilen speichern, die Datei ist für alle lesbar.

| Unsere Werte | |
|---|---|
| Pfad der zentralen INI | *(eintragen)* |
| Ordner der Papiervorlagen | *(eintragen)* |
| Verteilung über | *(GPO / Intune, Name des Objekts eintragen)* |
| Referenz-PC | *(eintragen)* |

## 7. Drucker verwalten

In clawPDF unter **Anwendungseinstellungen → Drucker** (fragt nach Administratorrechten) oder per
Befehl als Administrator im Installationsordner:

```bat
SetupHelper.exe /Printer=Add /Name="clawPDF Rechnung,clawPDF Briefpapier"
```

```bat
SetupHelper.exe /Printer=Remove /Name="clawPDF Alt"
```

Treiber und Port-Monitor neu einrichten, wenn ein Drucker nicht mehr reagiert (die Drucker bleiben
erhalten):

```bat
SetupHelper.exe /Driver=Add
```

Alle Schalter:
`/Driver=Add|Remove [/AllPrinters]`, `/Printer=Add|Remove /Name=…`, `/Printer=Central`,
`/CentralPrinterTask=Add|Remove`, `/FileExtensions=Add|Remove`, `/ComInterface=Register|Unregister`.

Beim Anlegen eines Druckers startet die Druckwarteschlange kurz neu.

| Unsere Drucker | Profil | Papier | Zweck |
|---|---|---|---|
| clawPDF | *(eintragen)* | *(eintragen)* | allgemeiner PDF-Druck |
| *(z. B. clawPDF Rechnung)* | | | |
| *(z. B. clawPDF Outlook)* | | | |

## 8. Funktionen einrichten

### 8.1 Drucken direkt nach Outlook

Profil mit **Automatischem Speichern** und der Aktion **„E-Mail Client öffnen“**. Die Mail wird
befüllt geöffnet und **nie automatisch gesendet**.

* Empfänger fest, per **automatischer Erkennung** (alle Mailadressen aus dem Dokumenttext, ohne
  die Adressen der Papiervorlage und ohne den eigenen Absender) oder aus Werten des Dokuments
  (`<Doc.Name>`, per regulärem Ausdruck).
* CC, BCC, Absender, Betreff, Text und Name des Anhangs sind einstellbar.
* **Klassisches Outlook:** über die Outlook-Schnittstelle (COM), mit Signatur.
  **Neues Outlook:** über eine Entwurfsdatei (`.eml`). clawPDF erkennt je Benutzer automatisch,
  welches Outlook genutzt wird; im Profil lässt es sich unter „E-Mail-Programm“ fest einstellen.
* Die Erkennung braucht echten Text im Dokument, keine Bilder.

### 8.2 Papiervorlagen (Briefpapier)

* Jede PDF im Vorlagenordner ist ein Papier, der Dateiname ist der Name.
  Seite 1 kommt unter die erste Seite, Seite 2 unter alle weiteren.
* Zuweisung je Drucker (Spalte **Papier**), je Profil (Aktion **Hintergrund**) oder im Druckfenster.
* **„Automatisch (nach Regeln)“**: Die Datei `Regeln.txt` im Vorlagenordner entscheidet anhand von
  Titel und Text. Format je Zeile `Papiername = Suchmuster`, die erste passende Regel gewinnt.
* Papier wird nur bei PDF-Ausgabe unterlegt.

Details und Beispiele: https://github.com/jessehaemmerle/clawPDF#funktionen

### 8.3 Netzwerkdrucker auf einem Druckserver

Auf dem Druckserver als Administrator im Installationsordner:

```bat
clawPDF.Bridge.exe /Networkprinter=Enable /Username=<Dienstkonto> /Domain=<Domäne>
```

Ein Konto mit möglichst wenigen Rechten verwenden. Rückgängig mit `/Networkprinter=Disable`.

### 8.4 Automatisierung

* COM-Schnittstelle `clawPDF.JobQueue` für PowerShell, Python, VBScript. Beispiele:
  https://github.com/jessehaemmerle/clawPDF/tree/main/docs/com_examples
* Kommandozeile von `clawPDF.exe`, u. a. `/PrintFile=<Datei>`, `/PrinterName=`, `/Profile=`,
  `/OutputPath=`, `/ManagePrintJobs`, `/InitializeSettings`.

## 9. Betrieb und Diagnose

### 9.1 Protokolle

| Protokoll | Inhalt |
|---|---|
| `%LOCALAPPDATA%\clawPDF\clawPDF.log` | Verarbeitung der Druckaufträge, Mail, Papier, zentrale Konfiguration |
| `C:\Program Files (x86)\clawPDF\SetupHelper.log` | Installation, Treiber, Drucker, geplante Aufgabe |
| MSI-Protokoll | nur wenn mit `/l*v` installiert |
| Ereignisanzeige → Anwendung, Quelle „Application Error“ / Dienst „Spooler“ | Abstürze der Druckwarteschlange |

Das Protokollniveau steht im Auslieferungszustand auf „Error“. Für die Fehlersuche unter
**Anwendungseinstellungen → Debug → Protokollieren** auf **Info** oder **Debug** stellen. Dort
gibt es auch „Protokolldatei anzeigen“, „Protokolldatei leeren“ und Testseiten.

### 9.2 Nützliche Befehle

Letzte Protokollzeilen des Benutzers:

```powershell
Get-Content "$env:LOCALAPPDATA\clawPDF\clawPDF.log" -Tail 40
```

Installierte clawPDF-Drucker:

```powershell
Get-Printer | Where-Object DriverName -eq 'clawPDF Virtual Printer' | Format-Table Name, PortName
```

Verteilter Pfad der zentralen INI:

```bat
reg query "HKLM\SOFTWARE\Policies\clawSoft\clawPDF" /v CentralConfigFile
```

Installierte Version:

```powershell
(Get-Item "${env:ProgramFiles(x86)}\clawPDF\clawPDF.exe").VersionInfo.FileVersion
```

Zustand der geplanten Aufgabe:

```powershell
Get-ScheduledTaskInfo -TaskName 'clawPDF central printers'
```

## 10. Fehlersuche

| Beobachtung | Ursache und Lösung |
|---|---|
| Windows warnt beim Start des Installers (SmartScreen) | Der Installer ist nicht signiert und kommt aus dem Internet. Prüfsumme kontrollieren, dann „Weitere Informationen“ → „Trotzdem ausführen“. Bei Verteilung per Intune/GPO erscheint die Warnung nicht. |
| Setup bricht ab: .NET fehlt | .NET Framework 4.6.2 oder neuer installieren. |
| Drucken aus dem ERP: es passiert nichts | `clawPDF.log` des Benutzers prüfen. Testseite über Anwendungseinstellungen → Debug drucken. Funktioniert auch die nicht: `SetupHelper.exe /Driver=Add` als Administrator, danach `SetupHelper.log` lesen. |
| Drucker fehlt nach Installation oder Update | `SetupHelper.log` lesen. Drucker mit `SetupHelper.exe /Printer=Add /Name="…"` anlegen. |
| Keine zentralen Profile | Registry-Wert fehlt oder Pfad falsch; Benutzer hat keinen Lesezugriff. Im Protokoll (Niveau Warn): `The central configuration … is not reachable` oder `… does not answer`. |
| Feld „Zentrale Konfiguration“ ist ausgegraut | Der Pfad ist per Registry (`HKLM`) vorgegeben und hat Vorrang. |
| Neuer Drucker aus der INI erscheint nicht | Aufgabe von Hand auslösen und `SetupHelper.log` lesen. Häufigste Ursache: Das Computerkonto darf die Freigabe nicht lesen. Bei einem Pfad aus den Einstellungen legt die Aufgabe nichts an. |
| Drucker hat nicht sein Profil/Papier | Der Drucker ist auf dem Rechner nicht installiert; die Zuordnung wirkt erst, wenn es ihn gibt. |
| Erster Druck dauert etwa 5 Sekunden länger | Zentrale INI oder Vorlagenordner nicht erreichbar (z. B. ohne VPN). Danach wird 60 Sekunden nicht mehr gewartet. |
| Mail öffnet sich nicht | `clawPDF.log` prüfen. Im Profil unter „E-Mail-Programm“ fest „Klassisches Outlook“ oder „Neues Outlook“ wählen. |
| Mail ohne Outlook-Signatur (klassisches Outlook) | Outlook verbietet Programmzugriff (Trust Center → „Programmgesteuerter Zugriff“), z. B. ohne erkannten Virenschutz. Im Protokoll: `Outlook does not allow reading the e-mail body`. |
| Empfänger werden nicht erkannt | Das Dokument enthält keinen echten Text (Bild/Scan), oder die Adresse steht auch in der Papiervorlage und wird deshalb ignoriert. Im Protokoll (Niveau Info): `Detected e-mail addresses: …`. |
| Kein Papier unterlegt | PDF zum Papiernamen fehlt, `Regeln.txt` fehlerhaft oder keine Regel passt. Der Grund steht im Protokoll. Papier gibt es nur bei PDF-Ausgabe. |
| Änderungen am Referenz-PC sind nach Neustart weg | Dort ist die zentrale Verwaltung aktiv und überschreibt zentrale Profile. Direkt nach dem Ändern speichern oder den Pfad vorübergehend entfernen. |
| Umlaute in Profil- oder Druckernamen falsch | INI als UTF-8 speichern. |

Hilft das nicht: Version, Uhrzeit, Druckername, die letzten 40 Zeilen von `clawPDF.log` (Niveau
Debug) und `SetupHelper.log` sammeln.

## 11. Sicherheit und Datenschutz

### 11.1 Netzwerk und Daten

* **Keine Telemetrie, keine Update-Prüfung, kein Konto.** clawPDF baut von sich aus keine
  Verbindung ins Internet auf. Es sind keine Firewall-Freigaben nötig.
* Dokumente werden lokal umgewandelt. Zugriffe im Netz gibt es nur auf die zentrale INI und den
  Vorlagenordner (Dateifreigabe) sowie durch eingerichtete Aktionen: SMTP-Versand, FTP-Upload,
  Zeitstempel-Server bei digitaler Signatur, Skript, Weiterdruck.
* Die Mail-Funktion übergibt das Dokument an Outlook. Gesendet wird erst durch den Benutzer.
* Datenschutzerklärung: https://github.com/jessehaemmerle/clawPDF/blob/main/PRIVACY.md

### 11.2 Gegenüber dem Original behoben

Mehrere Wege, über einen Druckauftrag Rechte bis SYSTEM zu erlangen (Port-Monitor, Bridge),
Abstürze der Druckwarteschlange, veraltetes Ghostscript (jetzt 10.08.1, `-dSAFER` nicht
abschaltbar), offene Named Pipe, Einschleusen von Befehlen über den Dokumenttitel. Vollständige
Liste: https://github.com/jessehaemmerle/clawPDF/blob/main/docs/SECURITY-AUDIT.md

### 11.3 Bekannte offene Punkte

| Punkt | Empfehlung |
|---|---|
| Gespeicherte Passwörter (SMTP, FTP, PDF, Signatur) sind nur verschleiert, nicht sicher verschlüsselt | keine Passwörter in Profilen speichern, schon gar nicht in zentralen |
| FTP überträgt unverschlüsselt | FTP-Aktion nicht verwenden |
| Platzhalter im Dokumenttitel werden ein zweites Mal aufgelöst | bekannt, geringes Risiko |
| Netzwerkdrucker: Die Bridge gibt dem Dienstkonto Zugriff auf den Desktop von SYSTEM | Dienstkonto mit minimalen Rechten |
| iText 7.2.5 und NLog 5.1.4 sind nicht aktuell | bei Gelegenheit im Fork aktualisieren |
| Zwei mitgelieferte DLLs von pdfforge (`DataStorage.dll`, `DynamicTranslator.dll`) sind Closed Source | bekannt, unverändert aus dem Original |

### 11.4 Wer darf was

* **Zentrale INI:** Wer sie ändern darf, bestimmt die Profile aller Benutzer (einschließlich der
  Aktion „Skript ausführen“) und legt auf allen Rechnern Drucker an. Schreibrechte nur für die IT.
* **Vorlagenordner:** Schreibrechte nur für die Personen, die Vorlagen pflegen.
* Benutzer können eigene Profile anlegen. Diese laufen mit ihren eigenen Rechten.

### 11.5 Code-Signatur

Die Releases sind derzeit **nicht signiert**. Die Echtheit wird über die SHA-256-Prüfsumme
geprüft. Jedes Release wird automatisch von GitHub Actions aus dem öffentlichen Quellcode gebaut
und vor der Veröffentlichung auf einem frischen Windows installiert und getestet.
Stand der Signatur bei uns: *(eintragen, z. B. internes Zertifikat / SignPath beantragt)*.

## 12. Sicherung und Wiederherstellung

* **Zentral:** die zentrale INI und den Vorlagenordner in die normale Datensicherung aufnehmen.
  Mit diesen beiden und der MSI lässt sich alles neu aufbauen.
* **Je Benutzer:** Anwendungseinstellungen → Debug → „Einstellungen in Datei speichern“ bzw.
  „Einstellungen von Datei laden“. Beim Laden werden alle Einstellungen und Profile des Benutzers
  überschrieben; fehlende Drucker bietet clawPDF zum Anlegen an (Administratorrechte nötig). Der
  eingetragene Pfad zur zentralen Konfiguration bleibt dabei unverändert.
* **Zurücksetzen eines Benutzers:** clawPDF beenden, `HKCU\Software\clawSoft\clawPDF` löschen. Beim
  nächsten Start entstehen Standardeinstellungen, die zentralen Profile kommen wieder dazu.

## 13. Einschränkungen

* Nur Windows.
* Empfängererkennung, Werte aus dem Dokument und Regeln brauchen echten Text im Druck.
* Neues Outlook: Ob Absender und Signatur übernommen werden, hängt von der Outlook-Version ab.
* Automatisches Anlegen der Drucker nur mit dem Pfad aus der Registry und nur, wenn das
  Computerkonto die Datei lesen kann. Reine Cloud-Geräte brauchen die INI lokal.
* Drucker werden nie automatisch entfernt.

## 14. Versionen

| Version | Datum | Wichtigste Änderung |
|---|---|---|
| 0.9.18 | 18.12.2026 | Pfad der zentralen INI in den Einstellungen einstellbar; Registry-Pfad hat Vorrang |
| 0.9.17 | 17.12.2026 | Drucker aus der zentralen INI werden automatisch angelegt (geplante Aufgabe) |
| 0.9.16.1 | 17.12.2026 | schneller; zufälliger Absturz der Druckwarteschlange behoben; Update robuster; `SetupHelper.log` |
| 0.9.16 | 17.12.2026 | Drucker verschwinden nach dem Laden einer INI nicht mehr |
| 0.9.4 – 0.9.15 | 16.–17.12.2026 | Sicherheitskorrekturen, Outlook-Mail, Papiervorlagen und Regeln, zentrale Profile |

Alle Versionen mit Beschreibung: https://github.com/jessehaemmerle/clawPDF/releases

| Bei uns installiert | |
|---|---|
| Version | *(eintragen)* |
| Verteilt am | *(eintragen)* |
| Verteilt an | *(Gerätegruppe eintragen)* |

## 15. Verweise

* Anleitung zentrale Verwaltung: https://github.com/jessehaemmerle/clawPDF/blob/main/docs/ZENTRALE-VERWALTUNG.md
* Funktionsbeschreibung: https://github.com/jessehaemmerle/clawPDF#readme
* Sicherheitsprüfung: https://github.com/jessehaemmerle/clawPDF/blob/main/docs/SECURITY-AUDIT.md
* Fremdkomponenten und Lizenzen: https://github.com/jessehaemmerle/clawPDF/blob/main/docs/THIRD-PARTY.md
* Dokumentation des Originals: https://github.com/clawsoftware/clawPDF/wiki
* Benutzerhandbuch: *(Link im Wiki eintragen)*
* App-Datenblatt: *(Link im Wiki eintragen)*
