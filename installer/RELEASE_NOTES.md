**Korrektur: Installation bleibt bei „Validierung“ hängen.**

Lief clawPDF während eines Updates noch, bei mehreren Instanzen oder mit einem im Hintergrund
wartenden Fenster, konnte der Windows Installer im Schritt „Validierung“ stehen bleiben. Er
wartete dort darauf, dass sich die Programme mit geöffneten Dateien beenden.

- Der Installer beendet laufende clawPDF-Instanzen jetzt selbst, bevor er die Dateien
  prüft: zuerst normal, nach 5 Sekunden notfalls hart.
- Die Abfrage über den Windows-Neustart-Manager, die hängen konnte, ist abgeschaltet.
- Der automatische Build prüft jetzt bei jedem Release, dass sich die neue Version über
  eine laufende clawPDF-Instanz installieren lässt.

Enthält außerdem die Korrekturen aus 0.9.11 und 0.9.12: Druckaufträge mit „Zugriff
verweigert“, Signatur-Hinweis im Log, „Log leeren“.

**Hängt die Installation einer älteren Version gerade?** Abbrechen, dann in PowerShell als
Administrator:

```powershell
Get-Process clawPDF -ErrorAction SilentlyContinue | Stop-Process -Force
msiexec /i clawPDF_0.9.13_setup.msi MSIRESTARTMANAGERCONTROL=Disable
```

**Installation:** `clawPDF_0.9.13_setup.msi` ausführen (Administratorrechte, .NET Framework
4.6.2 oder neuer). Ältere Versionen werden automatisch ersetzt, die Einstellungen bleiben
erhalten. Die Prüfsumme steht in `SHA256SUMS.txt`.
