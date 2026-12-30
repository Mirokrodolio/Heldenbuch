# Heldenbuch

**Ein altes Buch, das dein Sacred Gold startet und sich um Mods, Grafik, Helden und Spielstände kümmert.**

[English version](README.md)

![Die erste Seite des Buchs](bild/home.jpg)

Das Heldenbuch ist ein kostenloses Fan-Projekt für **Sacred Gold**. Du brauchst dein eigenes Spiel, Spieldateien sind hier nicht dabei. Das Programm gibt es auf Deutsch und Englisch, und alles geht mit der Maus.

Das hier ist eine sehr frühe Fassung. Mach dir bitte vorher eine Kopie von deinem Ordner `save`.

## Einrichten

1. Lade `Heldenbuch-Setup-….exe` von der [Seite mit den Ausgaben](https://github.com/Mirokrodolio/Heldenbuch/releases/latest) und starte sie. Windows warnt vielleicht, weil sie nicht signiert ist: „Weitere Informationen“, dann „Trotzdem ausführen“.
2. Klick dich durch. Adminrechte braucht es nicht, und an deinem Spiel ändert sich nichts.
3. Der erste Start dauert ungefähr eine Minute. Das Buch holt sich die Bilder aus deinem eigenen Sacred. Findet es dein Spiel nicht, fragt es nach dem Ordner.

Willst du nichts installieren, nimm die ZIP-Datei, entpack den ganzen Ordner (nicht nach „Programme“) und starte `Ancaria-Zentrale.exe`.

Du brauchst Sacred Gold 2.28 und Windows 11 oder ein aktuelles Windows 10 (64 Bit). Getestet ist bisher nur die GOG-Fassung mit Deutsch-Patch unter Windows 11.

Gibt es eine neue Fassung, sagt dir das Buch auf der ersten Seite Bescheid und kann sich selbst erneuern.

## Was es kann

![Die Mod-Seite](bild/mods.jpg)

- **Mods:** holen, ein- und ausschalten, erneuern. Das Buch sagt dir, wenn sich zwei Mods streiten. 16 kleine Mods sind dabei, zum Beispiel eine Arena, ein Paket mit Quest-Reparaturen, ein Zufallsmodus und eine kurze neue Questreihe.
- **Grafik:** SacredBild, Sacra Ancaria oder das Original. Du kannst jederzeit wechseln.
- **Sacred ReBorn HD:** als Mod holen oder dein eigenständiges ReBorn aus demselben Ordner starten. Das Buch fragt, was du spielen willst.
- **Helden und Spielstände:** deinen Helden in 3D ansehen, ganze Sets anziehen, Werte, Quests und Portale ändern. Bevor das Buch einen Spielstand ändert, sichert es ihn.
- **Eigene Mods:** Quests, Händler, Bosse oder Waffen bauen, ohne zu programmieren, und als Text an Freunde schicken.
- **Armalion:** der Vorgänger von Sacred, mit einem Klick eingerichtet. Mehr dazu unten.
- **Kleinigkeiten:** eine Karte auf dem Handy, Hilfe bei Abstürzen und hängenden Quests, ein Nachschlagewerk für Gegenstände, Gegner und Sets.

![Ein Held mit ganzem Set](bild/hero.jpg)

## Armalion

Armalion ist das Spiel vor Sacred. Daran wurde bis 2001 gearbeitet, fertig wurde es nie. Dass man es heute spielen kann, verdanken wir den Leuten hinter **Sacred Tribute** und **The Dusted Archive**: Sie haben es gefunden, gerettet und wieder zum Laufen gebracht. Die ganze Geschichte steht in ihrer Blogreihe „Saving Armalion“: <https://thedustedarchives.com>

Das Buch lädt Armalion aus ihrem Archiv (ungefähr 1 GB) und richtet es ein. Repariert wird nur, was abstürzt oder nicht geht, dazu kommt nichts. In diesem Projekt liegen keine Dateien von Armalion.

## Fragen und Antworten

**Kann ich alles rückgängig machen?**
Ja. Im Buch lässt sich alles wieder ausschalten. Zum Entfernen schaltest du zuerst die Mods aus. Dann deinstallierst du das Buch in Windows oder löschst, bei der ZIP, den Ordner.

**Wo liegen meine Mods und Spielstände?**
Die Mods liegen im Ordner `mods` in deinem Sacred, denn dort sucht das Spiel danach. Deine Spielstände bleiben in `save`. Sicherungen davon liegen in `Dokumente\Ancaria-Zentrale`, selbst gebaute Mods in `Dokumente\Ancaria-Werkstatt`. Das alles bleibt, wenn du das Buch entfernst.

**Geht es ins Internet?**
Beim Start sieht es nach neuen Fassungen (das kannst du in den Einstellungen ausschalten), und es lädt, was du anklickst. Einen eigenen Server oder ein Konto gibt es nicht.

**Welche Mods sind dabei?**
Nur meine eigenen. SacredBild, Sacred Gear, Sacra Ancaria und Armalion sind nicht dabei, das Buch holt sie von ihren eigenen Seiten.

**Etwas ist kaputt. Was jetzt?**
Mach bitte ein Issue auf. Ein Screenshot hilft sehr, und unter „Hilfe“ kann das Buch einen Bericht für dich packen.

## Wie das entstanden ist

KI hat mir dabei viel geholfen, aber sie hat es nicht allein gemacht. Ich habe die Ergebnisse mit meinem eigenen Programmierwissen geprüft und im Spiel auf meinem PC getestet. Beim Design haben mir zwei Freunde geholfen.

## Selbst bauen

Du brauchst Windows und das .NET SDK (getestet mit Version 10).

```
dotnet build app/Zentrale -c Release
```

Heraus kommt `app/Zentrale/bin/Release/net48/Ancaria-Zentrale.exe`. Was in welchem Ordner liegt, steht in der [englischen Fassung](README.md#build-it-yourself).

## Danke

- **Nex, Zerisius und alle hinter Sacred Tribute und The Dusted Archive** für Armalion und ArmaFIX
- **kirides** für SacredBild, Sacred Gear und die Mods dazu, mit **DominikBuchner** und **PyGuy2**. Ohne Sacred Gear gäbe es keinen meiner Mods.
- die **Sacred ReBorn Overlookers Group** für Sacred ReBorn HD und **kirides** für die Fassung für Sacred Gear.
- **Bardur** für Sacra Ancaria
- **Dege** für dgVoodoo2, **nickname** für den Karteneditor W77, **karolak6612** für open-grn-converter
- zwei Freunde für ihre Hilfe beim Design

Die Lizenzen der fremden Teile liegen in [app/Beilage/licenses](app/Beilage/licenses).

## Lizenz

[MIT](LICENSE). Du darfst es benutzen, ändern und weitergeben.

---

Inoffizielles Fan-Projekt, kostenlos. Keine Verbindung zu den Inhabern von Sacred oder Armalion.
