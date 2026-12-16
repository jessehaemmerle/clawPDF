# Privacy policy / Datenschutzerklärung

*Deutsche Fassung unten.*

## English

clawPDF is a virtual printer that runs entirely on your computer.

* **No telemetry, no update checks, no accounts.** clawPDF does not collect usage data and
  does not contact any server on its own.
* **Your documents stay local.** Print jobs are converted on your computer (Ghostscript,
  iText, Tesseract OCR). Temporary files are kept in your user profile
  (`%LOCALAPPDATA%\Temp\clawPDF`) or, for network print jobs, in the protected Windows temp
  folder, and are deleted after processing.
* **Data is only transferred by actions you configure yourself** in a clawPDF profile:
  * *Send e-mail (SMTP):* the document and the e-mail are sent to the SMTP server you enter.
  * *Open e-mail client:* the document is handed to Outlook or your default e-mail program;
    nothing is sent until you click "Send".
  * *FTP upload:* the document is uploaded to the FTP server you enter.
  * *Digital signature with time stamp:* a hash of the document is sent to the time stamp
    server you enter.
  * *Run script / print:* the document is passed to the program or printer you choose.
  Each of these actions can be switched off in the profile settings at any time.
* **Network printer mode:** if an administrator shares clawPDF as a network printer, print
  jobs are transferred from the client computer to that print server.
* Settings (including passwords for SMTP/FTP) are stored in the Windows registry of your
  user account.
* Links in the program (website, wiki, OCR language files) only open your web browser
  when you click them.

Questions: [GitHub issues](https://github.com/jessehaemmerle/clawPDF/issues).

## Deutsch

clawPDF ist ein virtueller Drucker, der vollständig auf deinem Computer läuft.

* **Keine Telemetrie, keine Update-Prüfung, kein Konto.** clawPDF erhebt keine
  Nutzungsdaten und kontaktiert von sich aus keinen Server.
* **Deine Dokumente bleiben lokal.** Druckaufträge werden auf deinem Computer umgewandelt
  (Ghostscript, iText, Tesseract-OCR). Temporäre Dateien liegen in deinem Benutzerprofil
  (`%LOCALAPPDATA%\Temp\clawPDF`), bei Netzwerk-Druckaufträgen im geschützten
  Windows-Temp-Ordner, und werden nach der Verarbeitung gelöscht.
* **Daten werden nur durch Aktionen übertragen, die du selbst einrichtest:**
  * *E-Mail senden (SMTP):* Dokument und Nachricht gehen an den angegebenen SMTP-Server.
  * *E-Mail-Client öffnen:* Das Dokument wird an Outlook bzw. dein E-Mail-Programm
    übergeben. Gesendet wird erst, wenn du auf „Senden“ klickst.
  * *FTP-Upload:* Das Dokument wird auf den angegebenen FTP-Server hochgeladen.
  * *Digitale Signatur mit Zeitstempel:* Ein Hashwert des Dokuments geht an den
    angegebenen Zeitstempel-Server.
  * *Script ausführen / Drucken:* Das Dokument wird an das gewählte Programm bzw. den
    gewählten Drucker übergeben.

  Jede dieser Aktionen lässt sich in den Profileinstellungen jederzeit abschalten.
* **Netzwerkdrucker:** Gibt ein Administrator clawPDF als Netzwerkdrucker frei, werden
  Druckaufträge vom Client-Computer an diesen Druckserver übertragen.
* Einstellungen (auch Passwörter für SMTP und FTP) werden in der Windows-Registry deines
  Benutzerkontos gespeichert.
* Links im Programm (Website, Wiki, OCR-Sprachdateien) öffnen nur dann deinen Browser,
  wenn du sie anklickst.

Fragen: [GitHub-Issues](https://github.com/jessehaemmerle/clawPDF/issues).
