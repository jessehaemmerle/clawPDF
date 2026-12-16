**Neu: Briefpapier und andere Papiervorlagen vom Netzwerkshare.**

- **Papier-Bibliothek:** Ein Ordner, z. B. `\\server\Vorlagen\Papier`; jede PDF darin ist ein
  Papier (Briefpapier, Rechnung, Lieferschein …). Neue Vorlagen erscheinen automatisch.
  - Einzurichten pro Benutzer unter Einstellungen → Allgemein.
  - Oder zentral per Registry/Gruppenrichtlinie (`HKLM\SOFTWARE\clawSoft\clawPDF`, Wert
    `StationeryFolder`).
- **Erst- und Folgeseite:**
  - Bei zweiseitigen Vorlagen kommt Seite 1 unter die erste Seite, Seite 2 unter alle
    weiteren Seiten.
  - Einseitige Vorlagen kommen unter alle Seiten.
  - Abweichende Seitengrößen werden proportional angepasst.
- **Eigener Drucker je Papier:** Im Profil (Aktion „Hintergrund“) ein Papier wählen und das
  Profil einem eigenen Drucker zuweisen, z. B. „clawPDF Rechnung“.
- **Auswahl im Druckfenster:** neue Liste „Papier“. Vorausgewählt ist das Papier des Profils;
  die Auswahl gilt nur für den jeweiligen Druckauftrag.

**Korrekturen an der Hintergrund-Funktion:**

- Mehrseitige Hintergrund-PDFs: Bisher wurde immer nur deren erste Seite verwendet, jetzt die
  richtige Seite.
- Doppelte Seiteninhalte: Bisher wurde der Seiteninhalt zusätzlich ein zweites Mal
  gezeichnet. Dadurch war der Text doppelt vorhanden, was beim Kopieren und in der Suche
  auffiel, und die Dateien wurden größer.

Anleitung: [README → Briefpapier und andere Papiervorlagen](https://github.com/jessehaemmerle/clawPDF#briefpapier-und-andere-papiervorlagen)

**Installation:** `clawPDF_0.9.7_setup.msi` ausführen (Administratorrechte, .NET Framework
4.6.2 oder neuer). Ältere Versionen werden automatisch ersetzt, die Einstellungen bleiben
erhalten. Die Prüfsumme steht in `SHA256SUMS.txt`.
