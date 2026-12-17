Kleine Korrekturen:

- **Outlook-Signatur:** Verbietet Outlook das Auslesen der Mail (Trust Center →
  „Programmgesteuerter Zugriff“), öffnet clawPDF die Mail wie bisher vollständig mit Text und
  Anhang, nur ohne die Outlook-Signatur. Das wird jetzt nur noch als Hinweis protokolliert,
  nicht mehr als Fehler.
- **„Log leeren“** (Einstellungen → Debug) schlug mit „Datei wird von einem anderen Prozess
  verwendet“ fehl und funktioniert jetzt.

Enthält die wichtige Korrektur aus 0.9.11: Druckaufträge blieben mit „Zugriff verweigert“ in
der Warteschlange hängen.

**Installation:** `clawPDF_0.9.12_setup.msi` ausführen (Administratorrechte, .NET Framework
4.6.2 oder neuer). Ältere Versionen werden automatisch ersetzt, die Einstellungen bleiben
erhalten. Die Prüfsumme steht in `SHA256SUMS.txt`.
