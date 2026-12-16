# clawPDF – Security-Fork

Virtueller PDF-/OCR-/Bild-Drucker für Windows, basierend auf
[clawPDF 0.9.3](https://github.com/clawsoftware/clawPDF) von Andrew Hess (clawSoft).

Dieser Fork konzentriert sich auf **Sicherheit**: Er behebt eine Reihe von Schwachstellen
der Version 0.9.3, darunter mehrere Möglichkeiten, über einen Druckauftrag Rechte bis
SYSTEM zu erlangen, und liefert eine aktuelle Ghostscript-Version mit. Funktionsumfang und
Bedienung entsprechen dem Original.

> Dies ist **kein offizielles Release** von clawSoft. Fehler in diesem Fork bitte hier
> melden: [Issues](https://github.com/jessehaemmerle/clawPDF/issues).

## Download

**[Neueste Version herunterladen](https://github.com/jessehaemmerle/clawPDF/releases/latest)**:
`clawPDF_<Version>_setup.msi`

* Voraussetzungen: Windows 10/11 oder Windows Server 2016 und neuer (x86, x64, ARM64),
  [.NET Framework 4.6.2](https://dotnet.microsoft.com/download/dotnet-framework) oder neuer,
  Administratorrechte für die Installation.
* Eine installierte Original-Version 0.9.3 wird beim Installieren automatisch ersetzt.
* Das Installationspaket ist nicht mit einem Code-Signing-Zertifikat signiert. Windows
  SmartScreen zeigt deshalb beim ersten Start eine Warnung („Weitere Informationen“ →
  „Trotzdem ausführen“). Die SHA-256-Prüfsumme steht in `SHA256SUMS.txt` beim Release.
* Jedes Release wird automatisch von [GitHub Actions](.github/workflows/build.yml) aus dem
  Quellcode dieses Repositorys gebaut.

## Unterschiede zum Original 0.9.3

Die vollständige Liste mit Details steht in **[docs/SECURITY-AUDIT.md](docs/SECURITY-AUDIT.md)**.
Die wichtigsten Punkte:

* **Port-Monitor (läuft als SYSTEM):**
  * Der Benutzername aus dem Druckauftrag wird geprüft (Pfad-Traversal).
  * Spool-Dateien werden mit den Rechten des druckenden Benutzers geschrieben
    (keine Umleitung über Junctions/Symlinks mehr).
  * Abstürze des Druckwarteschlangen-Dienstes sind behoben.
* **Bridge:** Der Zielbenutzer wird nicht mehr aus einer vom Benutzer veränderbaren Datei
  gelesen. Das verhindert Injection über den Dokumenttitel.
* **Ghostscript** ist von 10.01.1 auf **10.08.1** aktualisiert (bekannte
  Remote-Code-Execution-Lücken). Die `-dSAFER`-Sandbox lässt sich nicht mehr abschalten.
* **Named Pipe** ist nur noch für den eigenen Benutzer zugänglich, keine Netzwerk-Clients.
* **Spool-Dateipfade** sind auf den Spool-Ordner beschränkt.
* **Script- und Druck-Aktion:** Command-Injection bzw. PostScript-Injection über den
  Dokumenttitel ist verhindert.
* **Sichere Standardwerte** für neue Profile: SMTP mit STARTTLS, PDF-Verschlüsselung mit
  AES-256.
* **Build:**
  * eigener Strong-Name-Schlüssel (`src/clawPDF.snk`)
  * WiX-Installer statt Visual-Studio-Setup-Projekt
  * C-Runtime statisch gelinkt, kein Visual C++ Redistributable mehr nötig

Noch **offen** (siehe Audit-Bericht):

* Gespeicherte Passwörter sind nur verschleiert, nicht verschlüsselt.
* FTP überträgt unverschlüsselt.
* Platzhalter im Dokumenttitel werden ein zweites Mal aufgelöst.

## Funktionen

* Drucken als PDF, PDF/A-1b/2b/3b, PDF/X, PDF/Image, SVG, PNG, JPEG, TIF und TXT
* Texterkennung (OCR) für Deutsch, Englisch, Französisch und Spanisch
* Passwortschutz und Verschlüsselung (AES-256), Metadaten bearbeiten oder entfernen
* Dokumente zusammenführen, Drag & Drop, Kommandozeile, stilles Drucken
* Mehrere Profile, zusätzliche Drucker mit eigenem Profil, Aktionen nach dem Druck
  (Speichern, E-Mail, FTP, Script, Drucken …)
* Scripting-Schnittstelle (COM) für PowerShell, Python, VBScript, siehe
  [docs/com_examples](docs/com_examples)
* Netzwerkdrucker auf einem Druckserver, Terminalserver- und Mehrbenutzer-Betrieb
* 24 Sprachen, helles und dunkles Design

Die ausführliche Dokumentation des Originalprojekts gilt weiterhin:
[clawPDF-Wiki](https://github.com/clawsoftware/clawPDF/wiki).

### Netzwerkdrucker einrichten

Auf dem Druckserver (als Administrator, im Installationsordner
`C:\Program Files (x86)\clawPDF`):

```bat
clawPDF.Bridge.exe /Networkprinter=Enable /Username=<Dienstkonto> [/Domain=<Domäne>]
```

Verwende ein Konto mit möglichst wenigen Rechten. Mit `/Networkprinter=Disable` wird die
Einrichtung wieder entfernt.

## Selbst bauen

Voraussetzungen: Visual Studio 2022 mit den Workloads „.NET-Desktopentwicklung“ und
„Desktopentwicklung mit C++“ (inklusive ARM64-Buildtools), dazu das
[WiX Toolset 5](https://wixtoolset.org) (`dotnet tool install --global wix --version 5.0.2`).

```bat
msbuild clawPDF.sln /restore /p:Configuration=Release "/p:Platform=Any CPU"
msbuild src\clawmon\monitor\clawmon.vcxproj /p:Configuration=Release /p:Platform=x64 /p:SolutionDir=%CD%\
```

Wie die Dateien für den Installer zusammengestellt werden und wie das MSI gebaut wird,
zeigt der Workflow [`.github/workflows/build.yml`](.github/workflows/build.yml). Er läuft
bei jedem Push und jedem Pull Request und stellt das MSI als Artefakt bereit.

**Neues Release veröffentlichen:** Die Versionsnummer in [`VERSION`](VERSION) erhöhen,
[`installer/RELEASE_NOTES.md`](installer/RELEASE_NOTES.md) anpassen und auf `main` pushen.
Der Workflow erstellt dann automatisch das Release `v<Version>` mit dem Installer.

## Lizenz

clawPDF steht unter der [GNU Affero General Public License v3.0](LICENSE). Der Port-Monitor
in `src/clawmon` basiert auf MFILEMON und steht unter der
[GNU GPL v2](src/clawmon/LICENSE). Lizenzen der verwendeten Komponenten (Ghostscript,
iText, Tesseract-Sprachdaten u. a.) liegen in [`docs/licenses`](docs/licenses).

Ursprüngliches Projekt: © Andrew Hess // clawSoft. Das Original basiert auf
PDFCreator (pdfforge) und MFILEMON.
