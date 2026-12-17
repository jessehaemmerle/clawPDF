**Schneller und robuster: Druckaufträge, Netzwerkfreigaben, Installation.**

clawPDF startet für jeden Druckauftrag neu. Alles, was beim Start und beim Beenden passiert,
zählt deshalb bei jedem Dokument. Gemessen wurde auf demselben Windows-Rechner gegen 0.9.16,
jeweils 10 Aufträge (Zeit vom fertigen Ausdruck bis zum PDF bzw. bis clawPDF fertig ist):

| Auftrag | 0.9.16 | 0.9.16.1 |
|---|---|---|
| ohne Papier | 0,65 s / 0,77 s | 0,59 s / 0,67 s |
| mit Papier und zentraler INI | 1,05 s / 1,15 s | 0,97 s / 1,03 s |
| mit Mail-Empfängererkennung | 1,05 s / 1,37 s | 0,84 s / 1,09 s |
| zentrale INI auf nicht erreichbarem Server | 22,8 s | 5,5 s |

Die PDFs und die erkannten Mail-Empfänger sind dabei identisch mit 0.9.16.

**Druckaufträge**

- Schnellerer Programmstart: .NET merkt sich, welchen Code ein Start braucht, und übersetzt ihn
  beim nächsten Start parallel vor. Sprachdateien und zentrale INI werden pro Start nur noch
  einmal gelesen.
- Mail: Die Adressen auf den Papiervorlagen (die bei der Empfängererkennung ignoriert werden)
  merkt sich clawPDF je Papierdatei, statt bei jeder Mail alle Papier-PDFs neu zu lesen.
- Beenden: Die Einstellungen werden nur noch in die Registry geschrieben, wenn sich etwas
  geändert hat. Bisher wurde nach jedem Auftrag der ganze Schlüssel gelöscht und neu geschrieben.
- Papier und zentrale INI werden in einem Zug von der Freigabe gelesen statt in vielen kleinen
  Zugriffen. Eine Papierdatei ist dadurch auch nicht mehr während der Verarbeitung gesperrt.

**Netzwerkfreigaben, die nicht antworten** (Laptop unterwegs, VPN getrennt)

- clawPDF wartet höchstens 5 Sekunden auf die zentrale INI und den Papierordner. Danach gilt die
  Freigabe eine Minute lang als nicht erreichbar, auch für die folgenden Druckaufträge. Bisher
  hing ein Auftrag so lange, bis Windows aufgab (über 20 Sekunden).
- Es gilt weiter der zuletzt übernommene Stand der zentralen Profile. Das gilt jetzt auch, wenn
  die Datei zwar da ist, aber gerade nicht gelesen werden kann.

**Druckwarteschlange (Spooler)**

- **Wichtige Korrektur:** Der Druckmonitor von clawPDF konnte die Windows-Druckwarteschlange
  beim Laden zum Absturz bringen. Er kopierte ein Feld, das nie mit einem Wert belegt wurde;
  je nach zufälligem Speicherinhalt beendete das die Druckwarteschlange. Der Fehler stammt aus
  dem Original (seit 0.9.0.3) und trat bei jedem Start der Druckwarteschlange mit einer gewissen
  Wahrscheinlichkeit auf, also auch beim Windows-Start und bei der Installation. Im Test
  stürzte sie bei 3 von 8 Ladevorgängen ab. Windows startet die Druckwarteschlange danach selbst
  neu, bis dahin fehlen aber alle Drucker.
- Der Druckmonitor blockiert das Beenden der Druckwarteschlange nicht mehr (vorher etwa eine
  Minute, sobald einmal gedruckt wurde).

**Installation und Update**

- **Wichtige Korrektur:** Ein Update konnte mit Fehler 1603 abbrechen, wenn es weitere
  clawPDF-Drucker gab und seit dem letzten Neustart der Druckwarteschlange gedruckt wurde. Das
  Setup wartete nicht lange genug auf die blockierte Druckwarteschlange und arbeitete weiter,
  während sie nicht verfügbar war. Es wartet jetzt, bis sie wirklich beendet bzw. wieder
  gestartet ist.
- Die Druckwarteschlange wird nur noch angehalten, wenn der Druckmonitor wirklich ersetzt
  werden muss. Eine Neuinstallation braucht dafür keinen Neustart der Druckwarteschlange mehr.
  Gemessen: Neuinstallation 21 s → 9 s, Treiber neu einrichten bei mehreren Druckern
  126 s → unter 1 s.
- Das Update von 0.9.16 selbst dauert noch etwa zwei Minuten, weil dabei das alte Setup den
  alten Druckmonitor entfernt. Spätere Updates sind schnell.
- Was das Setup an Druckern und Treiber tut, steht jetzt in
  `C:\Program Files (x86)\clawPDF\SetupHelper.log`.

**Protokoll**

- Korrektur: Meldungen aus der Startphase (z. B. „Drucker ist nicht installiert“, zentrale
  Konfiguration) wurden bei den Stufen Warn/Info/Debug nie geschrieben, weil die geänderte
  Protokollstufe bei bereits angelegten Protokollgebern nicht ankam. Der Hinweis in den
  Versionshinweisen zu 0.9.16, im Protokoll nach verworfenen Druckern zu suchen, funktioniert
  erst ab dieser Version.

**Installation:** `clawPDF_0.9.16.1_setup.msi` ausführen (Administratorrechte, .NET Framework
4.6.2 oder neuer). Ältere Versionen werden automatisch ersetzt, die Einstellungen und weitere
Drucker bleiben erhalten. Die Prüfsumme steht in `SHA256SUMS.txt`.
