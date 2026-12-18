# App-Datenblatt: clawPDF

Stand: 18.12.2026 · Felder mit *(eintragen)* bitte ergänzen.

## Allgemein

| Eigenschaft | Wert |
|---|---|
| Name | clawPDF (Security-Fork) |
| Kurzbeschreibung | Virtueller Drucker: erzeugt aus jedem Programm PDF-Dateien, öffnet befüllte Outlook-Mails, unterlegt Briefpapier |
| Kategorie | Druck / PDF-Erzeugung |
| Aktuelle Version | 0.9.18 (18.12.2026) |
| Bei uns im Einsatz | Version *(eintragen)*, seit *(eintragen)* |
| Herkunft | eigener Fork von clawPDF 0.9.3 (clawSoft, Andrew Hess), Open Source |
| Hersteller laut Installer | „clawPDF (security fork)“ |
| Quellcode | https://github.com/jessehaemmerle/clawPDF |
| Download | https://github.com/jessehaemmerle/clawPDF/releases/latest |
| Lizenz | AGPL-3.0 (Port-Monitor GPL-2.0) |
| Kosten | keine Lizenzkosten |
| Herstellersupport / SLA | keiner |
| Anwendungsverantwortlich | *(eintragen)* |
| Technischer Ansprechpartner | *(eintragen)* |
| Nutzerkreis | *(eintragen, z. B. alle ERP-Arbeitsplätze)* |
| Kritikalität | *(eintragen)* |

## Technik

| Eigenschaft | Wert |
|---|---|
| Plattform | Windows 10/11, Windows Server 2016 und neuer (x86, x64, ARM64) |
| Art | Desktop-Anwendung mit Druckertreiber, kein Server, keine Datenbank |
| Architektur | `clawPDF.exe` 32 Bit (.NET Framework), Port-Monitor nativ für x86/x64/ARM64 |
| Voraussetzung | .NET Framework 4.6.2 oder neuer |
| Weitere Abhängigkeiten | keine; Ghostscript 10.08.1, iText 7 und Tesseract-OCR sind enthalten |
| Windows-Dienst | keiner. Der Port-Monitor `clawmon.dll` läuft im Dienst „Druckwarteschlange“ |
| Hintergrundprozesse | keine dauerhaften. Je Druckauftrag startet `clawPDF.exe` und beendet sich wieder |
| Geplante Aufgabe | „clawPDF central printers“ (SYSTEM; Rechnerstart, Anmeldung, täglich 12 Uhr) |
| Druckertreiber | „clawPDF Virtual Printer“ (Microsoft PostScript-Treiber), Anschluss `CLAWMON:` |
| Standarddrucker | „clawPDF“, weitere frei benennbar |
| Schnittstellen | COM (`clawPDF.JobQueue`), Kommandozeile, Outlook (COM bzw. `.eml`-Entwurf), MAPI, SMTP, FTP |
| Ausgabeformate | PDF, PDF/A-1b/2b/3b, PDF/X, PDF/Image, SVG, PNG, JPEG, TIF, TXT |
| Texterkennung (OCR) | Deutsch, Englisch, Französisch, Spanisch |
| Sprachen der Oberfläche | 24, darunter Deutsch und Englisch |

## Installation und Verteilung

| Eigenschaft | Wert |
|---|---|
| Paket | `clawPDF_<Version>_setup.msi`, ca. 71 MB |
| SHA-256 (0.9.18) | `c584cd02494b9d6904d3dfcb25257cca34f1ac20694d4f39993b8cf69197751e` |
| Installationskontext | pro Computer (System) |
| Installationspfad | `C:\Program Files (x86)\clawPDF` |
| Benötigte Rechte | Installation: Administrator · Nutzung: Benutzer |
| Stille Installation | `msiexec /i clawPDF_0.9.18_setup.msi /qn /norestart` |
| Zusätzliche Drucker | MSI-Eigenschaft `PRINTERS="Name1,Name2"` |
| Stille Deinstallation | `msiexec /x clawPDF_0.9.18_setup.msi /qn /norestart` |
| UpgradeCode | `{7D6DE248-9C3E-416C-8141-8178A480E45A}` |
| ProductCode 0.9.18 | `{CCF58B6E-EB7C-496E-B571-A3305BDAD89F}` (je Version neu) |
| Erkennung (Intune) | MSI-Produktcode oder Dateiversion von `clawPDF.exe` |
| Neustart nötig | nein. Die Druckwarteschlange startet kurz neu |
| Update | neue MSI darüber installieren; Einstellungen und Drucker bleiben |
| Automatische Updates | keine, keine Update-Prüfung |
| Verteilung bei uns | *(eintragen: Intune / GPO, Name der App bzw. des Objekts)* |
| Code-Signatur | derzeit nicht signiert; Prüfung über SHA-256 |

## Konfiguration und Daten

| Eigenschaft | Wert |
|---|---|
| Benutzereinstellungen | Registry `HKCU\Software\clawSoft\clawPDF\Settings` |
| Zentrale Vorgaben | INI-Datei; Pfad in `HKLM\SOFTWARE\Policies\clawSoft\clawPDF` → `CentralConfigFile` (alternativ `HKLM\SOFTWARE\clawSoft\clawPDF`) oder in den Einstellungen des Benutzers |
| Papiervorlagen | Ordner mit PDFs; `HKLM\SOFTWARE\clawSoft\clawPDF` → `StationeryFolder` oder in den Einstellungen |
| Zentrale INI bei uns | *(Pfad eintragen)* |
| Vorlagenordner bei uns | *(Pfad eintragen)* |
| Protokoll Benutzer | `%LOCALAPPDATA%\clawPDF\clawPDF.log` |
| Protokoll Installation | `C:\Program Files (x86)\clawPDF\SetupHelper.log` |
| Temporäre Dateien | `%LOCALAPPDATA%\Temp\clawPDF`, werden nach dem Auftrag gelöscht |
| Dauerhaft gespeicherte Dokumente | nur dort, wo das Profil speichert (Zielordner) |
| Sicherung | zentrale INI und Vorlagenordner; je Benutzer Export als INI möglich |

## Sicherheit und Datenschutz

| Eigenschaft | Wert |
|---|---|
| Anmeldung / Benutzerverwaltung | keine eigene; läuft mit den Rechten des Windows-Benutzers |
| Ausgehende Verbindungen | von sich aus keine. Nur durch eingerichtete Aktionen (SMTP, FTP, Zeitstempel-Server) und Dateifreigaben für INI und Vorlagen |
| Eingehende Verbindungen / Ports | keine |
| Firewall-Freigaben | nicht nötig |
| Telemetrie | keine |
| Cloud-Anbindung | keine |
| Verarbeitete Daten | Inhalte der gedruckten Dokumente, lokal auf dem Rechner |
| Personenbezogene Daten | je nach Dokument (z. B. Rechnungen, Mailadressen der Empfänger) |
| Datenklassifikation | *(eintragen)* |
| Mailversand | öffnet nur eine befüllte Mail; gesendet wird durch den Benutzer |
| Sicherheitsprüfung | Audit des Originals, kritische Lücken im Fork behoben: https://github.com/jessehaemmerle/clawPDF/blob/main/docs/SECURITY-AUDIT.md |
| Bekannte Schwächen | gespeicherte Passwörter nur verschleiert; FTP unverschlüsselt; zwei Closed-Source-DLLs (pdfforge) |
| Auflagen bei uns | keine Passwörter in Profilen; Schreibrechte auf zentrale INI nur für die IT |
| Datenschutzerklärung | https://github.com/jessehaemmerle/clawPDF/blob/main/PRIVACY.md |

## Betrieb

| Eigenschaft | Wert |
|---|---|
| Dokumentation | IT-Dokumentation und Benutzerhandbuch im Wiki *(Links eintragen)* |
| Fehler melden | intern an *(eintragen)*; im Projekt als GitHub-Issue |
| Überwachung | keine nötig; bei Problemen Protokolle prüfen |
| Wartung | Updates nach Bedarf verteilen; zentrale INI und Vorlagen pflegen |
| Abhängig von | Druckwarteschlange, Outlook (für die Mail-Funktion), Dateifreigabe (für INI und Vorlagen) |
| Risiko bei Ausfall | kein PDF-Druck und keine Mail aus dem ERP über diesen Weg; andere Drucker sind nicht betroffen |
| Ersatz / Ausweichlösung | *(eintragen, z. B. „Microsoft Print to PDF“ und Mail von Hand)* |
| Ablösung / Lebensende | kein festes Datum; hängt an der Pflege des Forks |
