**Neu: Der Pfad zur zentralen Konfigurationsdatei lässt sich in den Einstellungen festlegen.**

Bisher kam der Pfad zur zentralen INI nur aus der Registry (`CentralConfigFile` unter `HKLM`,
verteilt per Gruppenrichtlinie oder Intune). Das funktioniert unverändert weiter. Zusätzlich gibt
es jetzt ein Feld in clawPDF:

- **Anwendungseinstellungen → Allgemein → „Zentrale Konfiguration“**: Pfad eintippen oder mit
  „Durchsuchen“ wählen und speichern. Das geht ohne Administratorrechte und gilt für den
  angemeldeten Benutzer.
- **Der verteilte Pfad hat Vorrang.** Ist `CentralConfigFile` in der Registry gesetzt, zeigt das
  Feld diesen Pfad und ist gesperrt. Der eigene Eintrag des Benutzers bleibt gespeichert und gilt
  wieder, sobald der Registry-Wert entfernt wird.
- **Sofort wirksam:** Nach dem Speichern übernimmt clawPDF die Profile und Drucker-Zuordnungen
  der Datei gleich, nicht erst beim nächsten Start. Feld leeren und speichern entfernt sie wieder.
- **Fehlende Drucker:** Nennt die Datei Drucker, die es auf dem Rechner nicht gibt, bietet
  clawPDF an, sie anzulegen. Windows fragt dafür nach Administratorrechten.
- Umgebungsvariablen wie `%USERPROFILE%` sind im Pfad erlaubt.

**Zu beachten**

- Die geplante Aufgabe „clawPDF central printers“ (legt Drucker aus der INI automatisch an) läuft
  als SYSTEM und verwendet **nur den Pfad aus der Registry**. Bei einem Pfad aus den
  Einstellungen legt sie keine Drucker an; das geschieht dort nur über die Nachfrage nach dem
  Speichern oder von Hand durch einen Administrator.
- Soll der Pfad verbindlich sein und sollen neue Drucker ohne Zutun erscheinen, gehört er
  weiterhin in die Registry.
- „Einstellungen aus Datei laden“ (Debug) ändert den eingetragenen Pfad nicht. Eine fremde
  Einstellungsdatei kann clawPDF also nicht auf eine andere zentrale Datei umlenken.

Außerdem: Die Seite „Allgemein“ der Anwendungseinstellungen lässt sich jetzt scrollen, wenn das
Fenster für alle Bereiche zu klein ist.

Die Anleitung steht in
[docs/ZENTRALE-VERWALTUNG.md](https://github.com/jessehaemmerle/clawPDF/blob/main/docs/ZENTRALE-VERWALTUNG.md),
Abschnitt „Pfad in den Einstellungen“.

**Installation:** `clawPDF_0.9.18_setup.msi` ausführen (Administratorrechte, .NET Framework
4.6.2 oder neuer). Ältere Versionen werden automatisch ersetzt, die Einstellungen und weitere
Drucker bleiben erhalten. Die Prüfsumme steht in `SHA256SUMS.txt`.
