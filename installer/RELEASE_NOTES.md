**Neu: Drucker aus der zentralen Konfigurationsdatei werden automatisch angelegt.**

Bisher übernahm clawPDF aus der zentralen INI nur die Profile und die Zuordnung „Drucker →
Profil/Papier“. Einen neuen Drucker musste man zusätzlich auf jedem Rechner anlegen (MSI-Eigenschaft
`PRINTERS`, Skript). Jetzt genügt die INI:

- Das Setup richtet die geplante Aufgabe **„clawPDF central printers“** ein. Sie läuft als SYSTEM
  beim Rechnerstart, bei jeder Anmeldung, einmal täglich und einmal direkt bei der Installation.
- Die Aufgabe liest die zentrale INI (Registry-Wert `CentralConfigFile`) und legt jeden dort
  zugeordneten Drucker an, den es auf dem Rechner noch nicht gibt. Ohne zentrale INI tut sie
  nichts.
- Es wird nur angelegt, nie entfernt oder geändert. Ein Drucker, der aus der INI verschwindet,
  bleibt auf den Rechnern.
- Abschalten: Registry-Wert `CentralPrinters` = `0` im selben Schlüssel wie `CentralConfigFile`.

**Zu beachten**

- **Lesezugriff für den Rechner:** SYSTEM greift mit dem Computerkonto auf eine Freigabe zu. Die
  Freigabe muss „Domänencomputer“ lesen lassen. Reine Cloud-Geräte erreichen eine Freigabe so
  nicht; für sie die INI lokal verteilen (siehe Anleitung, Intune Variante B).
- **Alle Drucker der Datei:** Eine mit „Einstellungen in Datei speichern“ erzeugte INI enthält
  jeden clawPDF-Drucker des Referenz-PCs. Nach dem Update werden alle diese Drucker auf den
  Rechnern angelegt, auch Testdrucker. Vorher die INI prüfen oder die Funktion abschalten.
- **Kurze Druckunterbrechung:** Wird ein Drucker angelegt, startet die Druckwarteschlange
  einmal neu.
- Die Aufgabe schreibt nach `C:\Program Files (x86)\clawPDF\SetupHelper.log` (Zeilen mit
  `Central printers:`). Sofort auslösen: `schtasks /Run /TN "clawPDF central printers"`.

Die Schritt-für-Schritt-Anleitung steht in
[docs/ZENTRALE-VERWALTUNG.md](https://github.com/jessehaemmerle/clawPDF/blob/main/docs/ZENTRALE-VERWALTUNG.md).

**Installation:** `clawPDF_0.9.17_setup.msi` ausführen (Administratorrechte, .NET Framework
4.6.2 oder neuer). Ältere Versionen werden automatisch ersetzt, die Einstellungen und weitere
Drucker bleiben erhalten. Die Prüfsumme steht in `SHA256SUMS.txt`.
