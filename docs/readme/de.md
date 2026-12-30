<p align="center">
  <img src="../banner.jpg" alt="TslGameTrim" width="100%">
</p>

<p align="center">
  <a href="../../README.md">English</a> ·
  <a href="../../README.ru.md">Русский</a> ·
  <a href="uk.md">Українська</a> ·
  <a href="es.md">Español</a> ·
  <a href="pt.md">Português (Brasil)</a> ·
  <b>Deutsch</b> ·
  <a href="fr.md">Français</a> ·
  <a href="pl.md">Polski</a> ·
  <a href="tr.md">Türkçe</a> ·
  <a href="ko.md">한국어</a> ·
  <a href="zh.md">简体中文</a> ·
  <a href="ja.md">日本語</a> ·
  <a href="vi.md">Tiếng Việt</a>
</p>

# TslGameTrim: PUBG-Optimierung

Kostenloses Open-Source-Programm für Windows 10 und 11. Ein überflüssiger TslGame-Prozess bleibt im Speicher und kann selbst auf starken PCs Ruckler verursachen. Das Programm schließt ihn für dich.

<p align="center">
  <img src="de.png" width="820" alt="TslGameTrim">
</p>

Was es bringen kann:

- **Weniger Input Lag.** Die Maus reagiert direkter.
- **Weniger Ruckler.** Das Spiel hängt seltener, weniger FPS-Einbrüche.

Das hängt vom PC ab. Vergleiche das Spiel mit aktivem und mit pausiertem Programm.

## Installation

**[TslGameTrim.exe herunterladen](https://github.com/Artyom1337/TslGameTrim/releases/latest/download/TslGameTrim.exe)**

Öffne die Datei und klicke auf **Ja**, wenn Windows nach Administratorrechten fragt. Es ist nur eine Datei, nichts muss entpackt werden.

1. Der Browser meldet vielleicht, dass die Datei selten heruntergeladen wird: Wähle **Behalten**.
2. Blaues Fenster „Der Computer wurde durch Windows geschützt“: Klicke auf **Weitere Informationen**, dann auf **Trotzdem ausführen**. Es erscheint, weil das Programm keine bezahlte digitale Signatur hat.
3. Frage nach Administratorrechten: Klicke auf **Ja**.
4. Klicke im Programm auf **Fertig** und spiel einfach.

Du kannst das Fenster schließen. Das Programm startet von selbst mit dem Spiel und beendet sich, wenn es fertig ist.

## So funktioniert es

1. **Findet das Spiel.** Das ist der größte Prozess TslGame.exe. Von sich aus schließt ihn das Programm nie.
2. **Erkennt den überflüssigen Prozess.** Er ist klein, hat kein Fenster, stammt aus derselben Datei und ändert seine Größe nicht.
3. **Wartet die Pause ab und schließt ihn.** Das Programm bittet Windows, den Prozess zu beenden, wie es der Task-Manager tut.
4. **Prüft, ob das Spiel noch läuft.** Endet das Spiel innerhalb einer Minute, wird die nächste Pause länger.

## Fragen und Antworten

**Was tun, wenn das Spiel abstürzt oder nicht startet?**<br>
Öffne die Einstellungen und wähle den Modus „Vorsichtig“: Das Programm wartet 2 Minuten, bis das Spiel geladen ist. Hilft das nicht? Drücke „Pausieren“ und starte das Spiel: Bleibt der Fehler, liegt es nicht am Programm.

**Kann ich dafür gebannt werden?**<br>
Uns sind keine Banns wegen des Schließens dieses Prozesses bekannt. Darüber entscheidet aber der Entwickler des Spiels, deshalb gibt es keine Garantie.

**Sieht das Spiel, wer den Prozess geschlossen hat?**<br>
Windows selbst beendet den Prozess, genau wie beim Task-Manager. Anti-Cheat kann aber sehen, welche Programme laufen und was sie tun, auch TslGameTrim. Das Programm versteckt sich nicht und rührt weder den Speicher noch die Dateien des Spiels an.

## Projekt unterstützen

<a href="https://app.lava.top/products/9632184a-2d1f-4216-9f99-16419bec3c95/51a44e8b-2345-4471-9d82-011fc63f6ef1?currency=EUR"><img src="../cat.gif" width="90" alt="Füttere meine Katze"></a>

[Füttere meine Katze](https://app.lava.top/products/9632184a-2d1f-4216-9f99-16419bec3c95/51a44e8b-2345-4471-9d82-011fc63f6ef1?currency=EUR)

---

Einstellungen, Bauen aus dem Quellcode und weitere Details gibt es [auf Englisch](../../README.md). Fehler in der Übersetzung? [Schreib uns](https://github.com/Artyom1337/TslGameTrim/issues).

Dies ist ein inoffizielles Programm. Es steht in keiner Verbindung zu KRAFTON oder PUBG Studios und ist nicht von ihnen genehmigt. PUBG: BATTLEGROUNDS ist eine Marke von KRAFTON, Inc. Lizenz des Programms: MIT.
