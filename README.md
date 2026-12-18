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
* **Code-Signing:** Die Aufnahme in das kostenlose Open-Source-Programm von
  [SignPath](https://about.signpath.io/) wird beantragt. Bis dahin sind die Installer
  **nicht signiert**, und Windows SmartScreen zeigt beim ersten Start eine Warnung
  („Weitere Informationen“ → „Trotzdem ausführen“). Ob ein Release signiert ist, steht in
  den Release-Notes. Details: [Code signing policy](CODE_SIGNING_POLICY.md). Die
  SHA-256-Prüfsumme steht immer in `SHA256SUMS.txt` beim Release.
* [Datenschutzerklärung](PRIVACY.md): clawPDF sendet von sich aus keine Daten.
* Jedes Release wird automatisch von [GitHub Actions](.github/workflows/build.yml) aus dem
  Quellcode dieses Repositorys gebaut.

## Unterschiede zum Original 0.9.3

Die vollständige Liste mit Details steht in **[docs/SECURITY-AUDIT.md](docs/SECURITY-AUDIT.md)**.
Die wichtigsten Punkte:

* **Port-Monitor (läuft als SYSTEM):**
  * Der Benutzername aus dem Druckauftrag wird geprüft (Pfad-Traversal).
  * Spool-Dateien werden mit den Rechten des druckenden Benutzers geschrieben
    (keine Umleitung über Junctions/Symlinks mehr).
  * Abstürze des Druckwarteschlangen-Dienstes sind behoben, darunter ein zufälliger Absturz
    beim Laden des Druckmonitors, also bei jedem Start der Druckwarteschlange (seit 0.9.16.1).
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

Neu in diesem Fork: **Drucken direkt nach Outlook** mit CC/BCC, Absender, Werten aus dem
Dokument und frei wählbarem Anhangsnamen (siehe [unten](#drucken-direkt-nach-outlook)).

Noch **offen** (siehe Audit-Bericht):

* Gespeicherte Passwörter sind nur verschleiert, nicht verschlüsselt.
* FTP überträgt unverschlüsselt.
* Platzhalter im Dokumenttitel werden ein zweites Mal aufgelöst.

## Funktionen

* Drucken als PDF, PDF/A-1b/2b/3b, PDF/X, PDF/Image, SVG, PNG, JPEG, TIF und TXT
* Texterkennung (OCR) für Deutsch, Englisch, Französisch und Spanisch
* **Drucken direkt nach Outlook:** E-Mail mit PDF-Anhang öffnet sich befüllt (Empfänger,
  CC/BCC, Absender, Betreff, Text, Anhangsname), auch mit Werten aus dem Dokument, siehe unten
* **Briefpapier / Papiervorlagen** vom Netzwerkshare, mit Erst- und Folgeseite; Auswahl
  per eigenem Drucker oder im Druckfenster, siehe unten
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

### Drucken direkt nach Outlook

Aus jedem Programm drucken, und Outlook öffnet sofort eine neue, fertig befüllte E-Mail mit
dem PDF im Anhang. Gesendet wird nicht automatisch: Du prüfst die Mail und klickst selbst auf
„Senden“.

**Klassisches und neues Outlook** werden beide unterstützt. clawPDF erkennt pro Benutzer
automatisch, welches Outlook verwendet wird (Einstellung „E-Mail-Programm: Automatisch“):

| | Klassisches Outlook | Neues Outlook |
|---|---|---|
| Weg | direkt über die Outlook-Schnittstelle (COM) | über eine Entwurfsdatei (`.eml`), die Outlook als neue Mail öffnet |
| Empfänger, CC, BCC, Betreff, Text, Anhang | ✔ | ✔ |
| Absender / freigegebenes Postfach | ✔ | wird übergeben; ob Outlook es übernimmt, bitte testen |
| Outlook-Signatur | ✔ automatisch | je nach Outlook-Version, notfalls „Signatur einfügen“ |

Das neue Outlook hat keine Schnittstelle mehr, über die andere Programme eine Mail
öffnen können (laut Microsoft werden weder COM noch MAPI unterstützt). Der Weg über die
Entwurfsdatei ist der einzige, der Anhang und Felder mitnimmt. Er hängt davon ab, dass
die installierte Outlook-Version solche Entwürfe korrekt öffnet, was bei Microsoft
zwischenzeitlich fehlerhaft war.

* Klappt die automatische Erkennung bei jemandem nicht, kann im Profil unter
  **E-Mail-Programm** fest „Klassisches Outlook“ oder „Neues Outlook“ gewählt werden.
* Schlägt das klassische Outlook fehl, versucht clawPDF automatisch die Entwurfsdatei.
* Ohne Outlook wird das Standard-Mailprogramm per MAPI verwendet; dabei werden CC und BCC
  übernommen, der Absender nicht.
* **Outlook-Signatur fehlt (klassisches Outlook):** Outlooks Schutz gegen Programmzugriffe
  (Trust Center → „Programmgesteuerter Zugriff“) kann fremden Programmen das Lesen des
  Mailtextes verbieten. Das passiert z. B., wenn Outlook keinen aktuellen Virenschutz erkennt.
  clawPDF füllt die Mail dann trotzdem, aber ohne die automatische Outlook-Signatur. Im Log
  steht „Outlook does not allow reading the e-mail body“. Abhilfe: den Virenschutz-Status in
  Outlook prüfen, oder den programmgesteuerten Zugriff per Gruppenrichtlinie für
  Adressinformationen erlauben. Den genauen Richtliniennamen bitte in den Office-ADMX
  nachsehen.
* Bei Problemen steht die genaue Ursache im Log:
  `Get-Content "$env:LOCALAPPDATA\clawPDF\clawPDF.log" -Tail 40`

**Einmalig einrichten** (clawPDF starten → Einstellungen):

1. **Profil anlegen**, z. B. „Outlook“.
2. Im Profil unter **Automatisches Speichern** die Option **Automatisches Speichern
   aktivieren** einschalten und einen **Zielordner** wählen (z. B. `<MyDocuments>\clawPDF`).
   Damit erscheint beim Drucken kein clawPDF-Fenster.
3. Im Profil unter **Aktionen** die Aktion **E-Mail Client öffnen** hinzufügen und befüllen:

   | Feld | Beispiel |
   |------|----------|
   | Empfänger | `buchhaltung@kunde.at` oder `<Doc.Mail>`, alternativ „Automatische Erkennung“ |
   | CC / BCC | `ablage@firma.at` |
   | Absender | `office@firma.at` (Outlook-Konto oder freigegebenes Postfach) |
   | Nachricht bearbeiten → Betreff | `Rechnung <Doc.Rechnung>` |
   | Nachricht bearbeiten → Text | `Sehr geehrte Damen und Herren, anbei Rechnung <Doc.Rechnung> …` |
   | Dateiname des Anhangs | `Rechnung_<Doc.Rechnung>` (wird zu `Rechnung_RE-2026-0042.pdf`) |
   | Werte aus dem Dokument | siehe unten |

4. In den Programmeinstellungen unter **Drucker** mit **Drucker hinzufügen** einen weiteren
   Drucker anlegen, z. B. „clawPDF Outlook“, und ihm in der Spalte **Profil** das Profil
   „Outlook“ zuweisen.

Ab dann genügt es, in Word, ERP oder Warenwirtschaft auf **„clawPDF Outlook“** zu drucken.

**Automatische Erkennung der Empfänger:** clawPDF übernimmt alle Mailadressen aus dem Text
des Dokuments. Adressen aus den Papiervorlagen (Briefkopf, Fußzeile) und die eigene
Absenderadresse werden dabei ignoriert. Findet die Erkennung keine Adresse, werden die im
Profil eingetragenen Empfänger verwendet.

**Werte aus dem Dokument:** Jede Zeile hat die Form `Name=regulärer Ausdruck`. clawPDF sucht
den Ausdruck im Text des erzeugten PDFs. Der Wert steht dann als Platzhalter `<Doc.Name>` in
Empfängern, CC/BCC, Absender, Betreff, Text und Anhangsname zur Verfügung. Verwendet wird
die Gruppe `(?<value>…)`, sonst die erste Klammergruppe, sonst der ganze Treffer. Groß- und
Kleinschreibung wird mit `(?i)` am Anfang ignoriert.

```text
Rechnung=Rechnungsnummer:\s*(\S+)
Kunde=(?m)^Kunde:\s*(?<value>[^,]+)
Kundennummer=(?i)kunden-?nr\.?\s*(K-\d+)
Mail=[\w.+-]+@[\w.-]+\.\w+
```

Wird ein Wert nicht gefunden, bleibt der Platzhalter leer. Das funktioniert nur, wenn das
Dokument echten Text enthält (keine eingescannten Bilder) und als PDF ausgegeben wird.

### Briefpapier und andere Papiervorlagen

clawPDF legt beim Drucken automatisch eine Papiervorlage unter das Dokument, z. B.
Briefpapier, Rechnungs- oder Lieferscheinpapier. Die Vorlagen liegen zentral als PDFs auf
einem Netzwerkshare.

**Vorlagen anlegen:** Jede PDF-Datei im Vorlagenordner ist ein Papier; der Dateiname ist der
Name, z. B. `Briefpapier.pdf`, `Rechnung.pdf`.

* **Zwei Seiten:** Seite 1 kommt unter die erste Seite des Dokuments (z. B. mit Briefkopf),
  Seite 2 unter alle weiteren Seiten.
* **Eine Seite:** Sie kommt unter alle Seiten.
* Die Vorlage sollte die Seitengröße des Dokuments haben (meist A4). Weicht sie ab, wird sie
  proportional skaliert und oben links ausgerichtet.

**Vorlagenordner festlegen**, eine der beiden Möglichkeiten:

* **pro Benutzer:** clawPDF → Einstellungen → Allgemein → **Papier-Bibliothek**, z. B.
  `\\server\Vorlagen\Papier`
* **zentral für alle Rechner** (Gruppenrichtlinie / Registry), wirkt, solange der Benutzer
  keinen eigenen Ordner einträgt:

  ```bat
  reg add "HKLM\SOFTWARE\clawSoft\clawPDF" /v StationeryFolder /t REG_SZ /d "\\server\Vorlagen\Papier" /f
  ```

**Papier auswählen:**

* **Eigener Drucker je Papier:** Ein Profil anlegen, z. B. „Rechnung“. Darin die Aktion
  **Hintergrund** hinzufügen und unter **Papier aus der Papier-Bibliothek** „Rechnung“
  wählen. Dann unter **Drucker** → **Drucker hinzufügen** z. B. „clawPDF Rechnung“ anlegen und
  ihm dieses Profil zuweisen. Im ERP wird dann einfach der passende Drucker gewählt.
* **Papier je Drucker (ohne eigenes Profil):** Unter **Einstellungen → Drucker** hat jede
  Zeile die Spalte **Papier**. Dort erhält z. B. „clawPDF Briefpapier“ das Briefpapier und
  „clawPDF Rechnung“ das Rechnungspapier, auch wenn beide dasselbe Profil nutzen. Mögliche
  Werte: „wie im Profil festgelegt“, „Automatisch (nach Regeln)“, „Kein Papier“ oder ein Papier
  aus der Bibliothek. Das Papier des Druckers hat Vorrang vor dem Papier im Profil.
* **Im Druckfenster:** Sobald eine Papier-Bibliothek eingerichtet ist, zeigt das
  clawPDF-Fenster die Liste **Papier**. Vorausgewählt ist das Papier des Druckers, sonst das
  des Profils. Die Auswahl gilt nur für diesen Druckauftrag:
  * ein bestimmtes Papier aus der Bibliothek,
  * „Kein Papier“,
  * „wie im Profil festgelegt“.

**Automatisch nach Regeln:** Statt eines festen Papiers kann im Profil oder im Druckfenster
**„Automatisch (nach Regeln)“** gewählt werden. clawPDF entscheidet dann anhand der Datei
**`Regeln.txt` im Vorlagenordner**, welches Papier unterlegt wird. Die Regeln liegen damit
zentral auf dem Share und gelten sofort für alle. Vorlage:
[docs/Regeln-Beispiel.txt](docs/Regeln-Beispiel.txt)

```text
# Papiername = Suchmuster (erste passende Regel gewinnt)
# Gutschrift: Dokumenttitel beginnt mit "GS"
Gutschrift   = Titel: ^GS
# Rechnung: "Rechnung" im Titel oder Text
Rechnung     = \bRechnung\b
# Lieferschein: nur im Text der ersten 3 Seiten
Lieferschein = Text: Lieferschein
# Rückfall für alle anderen Dokumente
Briefpapier  = .*
```

Kommentare stehen in eigenen Zeilen, die mit `#` beginnen. Ein `#` hinter einem Suchmuster
würde als Teil des Musters gelesen.

* Das Suchmuster ist ein regulärer Ausdruck; Groß- und Kleinschreibung wird ignoriert.
* `Titel:` prüft nur den Dokumenttitel, also den Namen des Druckauftrags im ERP. `Text:`
  prüft nur den Dokumenttext (die ersten 3 Seiten). Ohne Angabe wird beides geprüft.
* Passt keine Regel, wird kein Papier unterlegt.
* Fehlt die PDF zu einem Papier oder enthält `Regeln.txt` Fehler, wird das Dokument ohne
  Papier erzeugt und der Grund ins Log geschrieben:
  `Get-Content "$env:LOCALAPPDATA\clawPDF\clawPDF.log" -Tail 40`
* Die Datei darf als UTF-8 oder im alten ANSI-Format gespeichert sein, Umlaute funktionieren
  in beiden.
* Der Dokumenttext lässt sich nur erkennen, wenn das ERP echten Text druckt, also keine
  Bilder.

Das Papier wird nur bei PDF-Ausgabe unterlegt. Kombiniert mit der Outlook-Funktion (siehe
oben) entsteht z. B. aus einem ERP-Ausdruck direkt eine Mail mit der Rechnung auf
Rechnungspapier.

### Zentrale Verwaltung (Gruppenrichtlinie / Intune)

clawPDF lässt sich vollständig zentral verteilen. Das Programm, die Drucker und die Profile
liegen an unterschiedlichen Stellen. Die Schritt-für-Schritt-Anleitung mit fertigen Skripten
für Intune und Gruppenrichtlinien steht in
[docs/ZENTRALE-VERWALTUNG.md](docs/ZENTRALE-VERWALTUNG.md).

| Was | Wie |
|---|---|
| Programm | MSI per Intune (Branchenspezifische App) oder GPO-Softwareinstallation |
| Zusätzliche Drucker, z. B. „clawPDF Rechnung“ | automatisch aus der zentralen Konfigurationsdatei, oder von Hand: MSI-Eigenschaft `PRINTERS="clawPDF Rechnung,clawPDF Briefpapier"` oder Skript als SYSTEM: `SetupHelper.exe /Printer=Add /Name="clawPDF Rechnung,clawPDF Briefpapier"` |
| Profile und Papier je Drucker | **zentrale Konfigurationsdatei**, siehe unten |
| Papier-Bibliothek | Registry `HKLM\SOFTWARE\clawSoft\clawPDF`, Wert `StationeryFolder` |

**Zentrale Profile einrichten:**

1. An einem Rechner die gewünschten Profile anlegen und unter **Einstellungen → Drucker** die
   Drucker samt Profil und **Papier** zuordnen. Dafür müssen die Drucker dort angelegt sein.
2. **Einstellungen → Debug → „Einstellungen in Datei speichern“**, z. B. als
   `\\server\clawPDF\clawPDF-zentral.ini`. Alle Benutzer brauchen Lesezugriff darauf.
3. Den Pfad per Gruppenrichtlinie oder Intune maschinenweit setzen. Er wird beim nächsten
   Start von clawPDF wirksam:

   ```bat
   reg add "HKLM\SOFTWARE\Policies\clawSoft\clawPDF" /v CentralConfigFile /t REG_SZ /d "\\server\clawPDF\clawPDF-zentral.ini" /f
   ```

   Gleichwertig ist `HKLM\SOFTWARE\clawSoft\clawPDF`. Umgebungsvariablen wie `%LOGONSERVER%` sind erlaubt.

   **Ohne Registry (ab 0.9.18):** Der Pfad lässt sich auch in clawPDF eintragen, unter
   **Anwendungseinstellungen → Allgemein → „Zentrale Konfiguration“**. Das gilt für den
   angemeldeten Benutzer und wirkt sofort nach dem Speichern. Ein per Registry verteilter Pfad
   hat Vorrang und sperrt das Feld.

**So verhält sich clawPDF:**

* Bei jedem Start übernimmt es **alle Profile und Drucker-Zuordnungen** aus der zentralen
  Datei, **zusätzlich** zu den eigenen Profilen der Benutzer.
* Zentrale Einträge ersetzen ein Benutzerprofil mit derselben Kennung (z. B. das
  Standardprofil) bzw. die Zuordnung desselben Druckers.
* **Änderungen an der Datei gelten beim nächsten Start überall.** Entfernte Profile
  verschwinden auch bei den Benutzern.
* Zentrale Profile sind im Profilfenster gekennzeichnet. Lokale Änderungen daran werden beim
  nächsten Start überschrieben.
* Ist die Datei nicht erreichbar (z. B. Laptop unterwegs), bleibt der zuletzt übernommene
  Stand erhalten. Auf eine Netzwerkfreigabe wartet clawPDF höchstens 5 Sekunden.
* Wird der Registry-Wert entfernt, verschwinden die zentralen Profile wieder.
* Nur Profile und Drucker-Zuordnungen werden übernommen, keine Programmeinstellungen wie
  Sprache oder Design.
* Keine Passwörter (SMTP/FTP) in zentralen Profilen speichern: Die Datei ist für alle lesbar.
* **Die Drucker der Datei werden automatisch angelegt:** Eine geplante Aufgabe des Setups
  („clawPDF central printers“, läuft als SYSTEM bei Rechnerstart, Anmeldung und einmal täglich)
  legt jeden in der Datei zugeordneten Drucker an, den es auf dem Rechner noch nicht gibt. Sie
  entfernt nie Drucker. Der Rechner (das Computerkonto) braucht dafür Lesezugriff auf die Datei.
  Die Aufgabe verwendet nur den Pfad aus der Registry. Bei einem Pfad aus den Einstellungen
  bietet clawPDF nach dem Speichern an, fehlende Drucker anzulegen (Administratorrechte nötig).
  Abschalten: Registry-Wert `CentralPrinters` = `0` neben `CentralConfigFile`.
* Drucker lassen sich auch ohne zentrale Datei mit dem MSI verteilen, z. B.:

  ```bat
  msiexec /i clawPDF_setup.msi PRINTERS="clawPDF Rechnung,clawPDF Briefpapier" /qn
  ```

  Mehrere Namen werden durch Kommas getrennt. Bereits vorhandene Drucker bleiben unverändert.
  Bei Updates bleiben die Drucker erhalten, beim Deinstallieren werden alle clawPDF-Drucker
  entfernt.
* Wer eine Einstellungsdatei von Hand lädt (**Einstellungen → Debug → „Einstellungen von Datei
  laden“**), bekommt fehlende Drucker angezeigt und kann sie direkt anlegen. Dafür sind
  Administratorrechte nötig. Ohne Drucker werden ihre Einstellungen beim nächsten Start
  verworfen; in der Druckerliste sind sie bis dahin mit „(nicht installiert)“ markiert.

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

## Code-Signing

Free code signing provided by [SignPath.io](https://about.signpath.io/), certificate by
[SignPath Foundation](https://signpath.org/) (sobald die Aufnahme bestätigt ist). Regeln,
Rollen und Prüfanleitung: [CODE_SIGNING_POLICY.md](CODE_SIGNING_POLICY.md) ·
[Datenschutzerklärung](PRIVACY.md) · [Fremdkomponenten](docs/THIRD-PARTY.md)

## Lizenz

clawPDF steht unter der [GNU Affero General Public License v3.0](LICENSE). Der Port-Monitor
in `src/clawmon` basiert auf MFILEMON und steht unter der
[GNU GPL v2](src/clawmon/LICENSE). Lizenzen der verwendeten Komponenten (Ghostscript,
iText, Tesseract-Sprachdaten u. a.) liegen in [`docs/licenses`](docs/licenses).

Ursprüngliches Projekt: © Andrew Hess // clawSoft. Das Original basiert auf
PDFCreator (pdfforge) und MFILEMON.
