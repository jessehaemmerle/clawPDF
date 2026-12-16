**Neues Outlook wird jetzt unterstützt.** Bisher brach „Per E-Mail senden“ bei Benutzern mit
dem *neuen Outlook für Windows* mit **Fehler 11100 („E-Mail-Client konnte nicht gestartet
werden“)** ab, weil das neue Outlook keine Schnittstelle für andere Programme mehr anbietet
(weder COM noch MAPI).

- **Automatische Erkennung pro Benutzer:**
  - Beim **klassischen Outlook** läuft alles wie bisher.
  - Beim **neuen Outlook** erzeugt clawPDF einen E-Mail-Entwurf (`.eml`) mit Empfängern,
    CC/BCC, Betreff, Text und Anhang und öffnet ihn im neuen Outlook.
- **Neue Profil-Einstellung „E-Mail-Programm“:** Automatisch, Klassisches Outlook, Neues
  Outlook oder Standard-Mailprogramm (MAPI).
- **Automatischer Fallback:** Scheitert das klassische Outlook, wird der Entwurf geöffnet.
- **Korrektur:** Enthält der E-Mail-Text ein `<` (z. B. durch einen Wert wie
  `<RE-2026-0042>`), wurde er bisher als HTML behandelt; Zeilenumbrüche und der Wert gingen
  verloren. Jetzt wird nur echtes HTML als HTML behandelt.

Bitte mit beiden Outlook-Varianten testen. Details: [README → Drucken direkt nach Outlook](https://github.com/jessehaemmerle/clawPDF#drucken-direkt-nach-outlook)

**Installation:** `clawPDF_0.9.6_setup.msi` ausführen (Administratorrechte, .NET Framework
4.6.2 oder neuer). Ältere Versionen werden automatisch ersetzt, die Einstellungen bleiben
erhalten. Die Prüfsumme steht in `SHA256SUMS.txt`.
