**Korrektur: Zusätzliche Drucker verschwinden (nach Update oder INI-Import).**

clawPDF speichert zu jedem Drucker Profil und Papier, legt die Windows-Drucker selbst aber
nicht aus einer Einstellungsdatei an. Bei jedem Start werden Einstellungen zu Druckern, die
auf dem Computer nicht installiert sind, verworfen. Dadurch gingen Drucker verloren:

- **Update mit zusätzlichen Druckern:** Das Setup entfernt vor jeder Installation den Treiber
  und legt ihn neu an. Gab es neben „clawPDF“ weitere clawPDF-Drucker, brach das Neuanlegen
  ab und der Drucker „clawPDF“ fehlte danach. Das Setup verwendet jetzt den noch vorhandenen
  Anschlussmonitor, Anschluss und Treiber weiter und legt „clawPDF“ zuverlässig wieder an.
  Die weiteren Drucker bleiben bei Updates erhalten; beim Deinstallieren werden alle
  clawPDF-Drucker entfernt.
- **INI-Datei laden (Einstellungen → Debug):** Drucker aus der Datei, die auf dem Computer
  fehlen, werden angezeigt und können direkt angelegt werden (eine Administrator-Abfrage für
  alle). In der Druckerliste sind nicht installierte Drucker mit „(nicht installiert)“
  markiert.
- **Drucker hinzufügen:** Wird die Administrator-Abfrage abgebrochen oder abgelehnt, erscheint
  der Drucker nicht mehr in der Liste (er war bisher nur bis zum nächsten Start sichtbar). Ist
  der Drucker aus einer geladenen Datei schon eingetragen, bleiben seine Einstellungen.
- Druckernamen werden ohne Rücksicht auf Groß-/Kleinschreibung zugeordnet; INI-Dateien im
  Windows-Zeichensatz (ANSI) werden erkannt, damit Umlaute in Drucker- und Profilnamen
  erhalten bleiben. Verworfene Druckereinstellungen stehen mit Grund im Log.

**Neu für Intune/GPO:** Weitere Drucker gleich bei der Installation anlegen:
`msiexec /i clawPDF_0.9.16_setup.msi PRINTERS="clawPDF Rechnung,clawPDF Briefpapier" /qn`
oder nachträglich (als Administrator/SYSTEM):
`"C:\Program Files (x86)\clawPDF\SetupHelper.exe" /Printer=Add /Name="clawPDF Rechnung,clawPDF Briefpapier"`

**Installation:** `clawPDF_0.9.16_setup.msi` ausführen (Administratorrechte, .NET Framework
4.6.2 oder neuer). Ältere Versionen werden automatisch ersetzt, die Einstellungen bleiben
erhalten. Die Prüfsumme steht in `SHA256SUMS.txt`.
