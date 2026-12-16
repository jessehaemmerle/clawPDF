**Neu: automatische Papierwahl nach Regeln.**

Statt eines festen Papiers kann im Profil (Aktion „Hintergrund“) oder im Druckfenster
**„Automatisch (nach Regeln)“** gewählt werden. clawPDF wählt das Papier dann anhand der Datei
`Regeln.txt` im Vorlagenordner auf dem Share. Die Regeln werden zentral gepflegt und gelten
sofort für alle Benutzer.

```text
Gutschrift   = Titel: ^GS
Rechnung     = \bRechnung\b
Lieferschein = Text: Lieferschein
Briefpapier  = .*
```

- Je Zeile `Papiername = Suchmuster` (regulärer Ausdruck, Groß-/Kleinschreibung egal).
  Die erste passende Regel gewinnt.
- Geprüft werden Dokumenttitel und der Text der ersten 3 Seiten. `Titel:` bzw. `Text:`
  schränkt die Prüfung auf eines von beiden ein.
- Passt keine Regel oder fehlt eine Vorlage, wird ohne Papier erzeugt, und der Grund steht
  im Log.
- `Regeln.txt` darf als UTF-8 oder ANSI gespeichert sein.

Vorlage: [docs/Regeln-Beispiel.txt](https://github.com/jessehaemmerle/clawPDF/blob/main/docs/Regeln-Beispiel.txt) ·
Anleitung: [README → Briefpapier und andere Papiervorlagen](https://github.com/jessehaemmerle/clawPDF#briefpapier-und-andere-papiervorlagen)

**Installation:** `clawPDF_0.9.8_setup.msi` ausführen (Administratorrechte, .NET Framework
4.6.2 oder neuer). Ältere Versionen werden automatisch ersetzt, die Einstellungen bleiben
erhalten. Die Prüfsumme steht in `SHA256SUMS.txt`.
