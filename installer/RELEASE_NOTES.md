Sicherheits-Release des clawPDF-Forks, basierend auf clawPDF 0.9.3.

**Installation:** `clawPDF_0.9.4_setup.msi` herunterladen und ausführen (Administratorrechte,
.NET Framework 4.6.2 oder neuer). Eine installierte Version 0.9.3 wird automatisch ersetzt.
Das Paket ist nicht code-signiert, daher zeigt Windows SmartScreen beim ersten Start eine
Warnung. Die Prüfsumme steht in `SHA256SUMS.txt`.

### Behobene Sicherheitslücken

- **Port-Monitor (läuft als SYSTEM):**
  - Pfad-Traversal über den Benutzernamen des Druckauftrags ist behoben.
  - Schreibzugriffe als SYSTEM in benutzerbeschreibbaren Ordnern sind behoben
    (lokale Rechteausweitung).
  - Abstürze des Spoolers sind behoben.
- **Bridge:** Die Auswahl der Benutzersitzung lässt sich nicht mehr über den Dokumenttitel
  manipulieren (INI-Injection).
- **Ghostscript** ist von 10.01.1 auf 10.08.1 aktualisiert (bekannte RCE-Lücken).
  `-dSAFER` wird immer gesetzt.
- **Named Pipe** ist nur noch für den eigenen Benutzer zugänglich.
- **Spool-Dateipfade** sind auf den Spool-Ordner beschränkt.
- **Script-Aktion:** Command-Injection ist behoben.
- **Druck-Aktion:** PostScript-Injection ist behoben.
- **Zielordner aus Platzhaltern:** `..`-Pfade sind blockiert.
- **Neue Profile:** SMTP standardmäßig mit STARTTLS, PDF-Verschlüsselung standardmäßig
  AES-256.

Details: [docs/SECURITY-AUDIT.md](https://github.com/jessehaemmerle/clawPDF/blob/main/docs/SECURITY-AUDIT.md)

### Build

- Gebaut mit GitHub Actions und WiX Toolset 5.
- Eigener Strong-Name-Schlüssel, daher ist die COM-Schnittstelle nach der Installation
  neu registriert.
- Die C-Runtime ist statisch gelinkt, das Visual C++ Redistributable wird nicht mehr
  benötigt.

**Hinweis:** Bitte vor dem produktiven Einsatz testen und Probleme als Issue melden.
