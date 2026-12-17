**Neu: zentral verwaltete Profile und Papier je Drucker.**

**Zentrale Profile (Gruppenrichtlinie / Intune):**
- Die IT exportiert die gewünschten Profile und Drucker-Zuordnungen (Einstellungen → Debug →
  „Einstellungen in Datei speichern“) und legt die Datei auf einen Share.
- Den Pfad setzt sie maschinenweit:
  `HKLM\SOFTWARE\Policies\clawSoft\clawPDF`, Wert `CentralConfigFile`.
- clawPDF übernimmt diese Profile bei jedem Start *zusätzlich* zu den eigenen Profilen der
  Benutzer. Änderungen und gelöschte Profile wirken beim nächsten Start überall.
- Ohne Verbindung zum Share bleibt der letzte Stand erhalten.
- Zentrale Profile sind im Profilfenster gekennzeichnet.

**Papier je Drucker:**
- Unter Einstellungen → Drucker gibt es die neue Spalte **Papier**. So legt z. B. „clawPDF
  Briefpapier“ Briefpapier und „clawPDF Rechnung“ Rechnungspapier unter, auch mit demselben
  Profil.
- Das Papier des Druckers hat Vorrang vor dem Profil, eine Auswahl im Druckfenster wiederum
  vor beidem.
- Die Zuordnung lässt sich über die zentrale Konfiguration mitverteilen.

Anleitung: [README → Zentrale Verwaltung](https://github.com/jessehaemmerle/clawPDF#zentrale-verwaltung-gruppenrichtlinie--intune)

**Installation:** `clawPDF_0.9.14_setup.msi` ausführen (Administratorrechte, .NET Framework
4.6.2 oder neuer). Ältere Versionen werden automatisch ersetzt, die Einstellungen bleiben
erhalten. Die Prüfsumme steht in `SHA256SUMS.txt`.
