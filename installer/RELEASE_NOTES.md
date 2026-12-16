**Neu: Drucken direkt nach Outlook.** Aus jedem Programm drucken, und Outlook öffnet eine
fertig befüllte E-Mail mit dem PDF im Anhang. Gesendet wird nicht automatisch.

- **CC, BCC und Absender:** Der Absender kann ein Outlook-Konto oder ein freigegebenes
  Postfach sein; dann wird „im Auftrag von“ gesendet.
- **Werte aus dem Dokument:** Je Zeile `Name=regulärer Ausdruck`, z. B.
  `Rechnung=Rechnungsnummer:\s*(\S+)`. Der Wert ist dann als Platzhalter `<Doc.Rechnung>` in
  Empfängern, Betreff, Text und Anhangsname verwendbar.
- **Frei wählbarer Dateiname des Anhangs**, z. B. `Rechnung_<Doc.Rechnung>`.
- **Platzhalter auch im Empfängerfeld**, z. B. `<Doc.Mail>`.
- **Ganz ohne clawPDF-Fenster:** einen eigenen Drucker mit einem Profil mit
  „Automatisches Speichern“ anlegen.

Anleitung: [README → Drucken direkt nach Outlook](https://github.com/jessehaemmerle/clawPDF#drucken-direkt-nach-outlook)

Enthält alle Sicherheitskorrekturen aus 0.9.4, Details in
[docs/SECURITY-AUDIT.md](https://github.com/jessehaemmerle/clawPDF/blob/main/docs/SECURITY-AUDIT.md).

**Installation:** `clawPDF_0.9.5_setup.msi` ausführen (Administratorrechte, .NET Framework
4.6.2 oder neuer). Ältere Versionen, auch das Original 0.9.3, werden automatisch ersetzt.
Das Paket ist nicht code-signiert, daher zeigt Windows SmartScreen eine Warnung. Die
Prüfsumme steht in `SHA256SUMS.txt`.
