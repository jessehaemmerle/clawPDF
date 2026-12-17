**Korrektur: E-Mail an Outlook (klassisch) bricht mit „Vorgang abgebrochen“ (0x80004004) ab.**

Outlooks Schutz gegen Programmzugriffe (Trust Center → „Programmgesteuerter Zugriff“) kann
fremden Programmen das *Lesen* des Mailtextes verbieten. clawPDF brauchte das, um den Text
vor die Outlook-Signatur zu setzen. Blockierte Outlook das, öffnete sich das Mailfenster
ohne Text und **ohne PDF-Anhang**; seit 0.9.6 kam zusätzlich ein zweites Fenster mit einem
Entwurf.

- Empfänger, CC/BCC, Betreff, Absender und **Anhang werden gesetzt, bevor das Fenster
  erscheint**.
- Blockiert Outlook das Lesen, wird der Text trotzdem eingefügt, dann ohne die automatische
  Outlook-Signatur. Der Grund steht im Log.
- Sobald das Mailfenster offen ist, gilt der Vorgang als erfolgreich. Es öffnet sich kein
  zweites Fenster mehr.

**Installation:** `clawPDF_0.9.9_setup.msi` ausführen (Administratorrechte, .NET Framework
4.6.2 oder neuer). Ältere Versionen werden automatisch ersetzt, die Einstellungen bleiben
erhalten. Die Prüfsumme steht in `SHA256SUMS.txt`.
