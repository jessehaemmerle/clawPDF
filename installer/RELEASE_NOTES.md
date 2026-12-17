**Wichtige Korrektur: Druckaufträge bleiben mit „Fehler – Zugriff verweigert“ in der
Warteschlange hängen.**

Betroffen sind Versionen 0.9.4 bis 0.9.10, und zwar zufällig, je nachdem, welche Programme
gerade laufen. Der Auftrag kam nicht bei clawPDF an und blockierte alle weiteren Aufträge.
In der Ereignisanzeige (PrintService/Admin, Ereignis 372) steht „Win32-Fehlercode: 5“.

Ursache: Seit der Sicherheitskorrektur in 0.9.4 schreibt der Port-Monitor die Spool-Dateien
mit den Rechten des druckenden Benutzers. Dafür hat er sich die Zugangsdaten eines beliebigen
Prozesses dieses Benutzers geliehen. War das zufällig ein Prozess in einer Sandbox (z. B.
ein Tab von Edge, Chrome oder Teams), durfte er im Benutzerprofil nichts anlegen.

- Der Port-Monitor verwendet jetzt das Anmelde-Token der Windows-Sitzung des Benutzers.
- Nur als Rückfall werden Prozesse durchsucht, dann ausschließlich solche mit normalen
  Rechten (keine Sandbox, kein eingeschränktes Token), und alle statt nur der ersten 128.

**Nach dem Update:** Hängende Aufträge in der Warteschlange des Druckers „clawPDF“ löschen
(Einstellungen → Drucker → clawPDF → Druckwarteschlange öffnen) oder in PowerShell als
Administrator:

```powershell
Get-PrintJob -PrinterName clawPDF | Remove-PrintJob
```

**Installation:** `clawPDF_0.9.11_setup.msi` ausführen (Administratorrechte, .NET Framework
4.6.2 oder neuer). Ältere Versionen werden automatisch ersetzt, die Einstellungen bleiben
erhalten. Die Prüfsumme steht in `SHA256SUMS.txt`.
