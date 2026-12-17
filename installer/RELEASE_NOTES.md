**Korrektur: Automatische Empfänger-Erkennung bei Briefpapier.**

Seit es Papiervorlagen gibt (0.9.7, Papier je Drucker seit 0.9.14), hat die automatische
Erkennung der Mailadressen auch die Adressen aus dem unterlegten Briefpapier gefunden. Die
eigene Firmenadresse aus dem Briefkopf landete dadurch als Empfänger in der Mail.

- Adressen aus den Papiervorlagen der Papier-Bibliothek und aus der Hintergrund-Datei des
  Profils werden bei der Erkennung ignoriert, ebenso die eigene Absenderadresse.
- Findet die Erkennung keine Adresse im Dokument, werden die im Profil eingetragenen
  Empfänger verwendet, statt die Mail ohne Empfänger zu öffnen.
- Im Log (Protokollstufe „Info“) steht, welche Adressen gefunden, ignoriert und eingetragen
  wurden.

**Installation:** `clawPDF_0.9.15_setup.msi` ausführen (Administratorrechte, .NET Framework
4.6.2 oder neuer). Ältere Versionen werden automatisch ersetzt, die Einstellungen bleiben
erhalten. Die Prüfsumme steht in `SHA256SUMS.txt`.
