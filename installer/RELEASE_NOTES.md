**Korrektur: Beim Drucken aus anderen Programmen erscheint das Outlook-Mailfenster nicht.**

Über den Test-Button in den Einstellungen öffnete sich Outlook normal, beim Drucken aus dem
ERP passierte scheinbar nichts. Ursache: Beim Drucken erzeugt clawPDF die Mail im
Hintergrund, und Windows lässt Hintergrundprozesse keine Fenster in den Vordergrund holen.
Das Mailfenster öffnete sich dadurch **hinter** dem druckenden Programm.

- clawPDF holt das neue Mailfenster jetzt gezielt in den Vordergrund. Gelingt die
  Aktivierung nicht, blinkt es zusätzlich in der Taskleiste.

Enthält auch die Korrektur aus 0.9.9: Blockiert Outlook das Lesen des Mailtextes, wird der
Text trotzdem eingefügt, dann ohne die automatische Outlook-Signatur.

**Installation:** `clawPDF_0.9.10_setup.msi` ausführen (Administratorrechte, .NET Framework
4.6.2 oder neuer). Ältere Versionen werden automatisch ersetzt, die Einstellungen bleiben
erhalten. Die Prüfsumme steht in `SHA256SUMS.txt`.
