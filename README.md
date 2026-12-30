# Heldenbuch

**An old book that starts your Sacred Gold and takes care of mods, graphics, heroes and saves.**

[Deutsche Fassung](README.de.md)

![The first page of the book](bild/home.jpg)

"Heldenbuch" is German for "book of heroes". It is a free fan project for **Sacred Gold**. You need your own copy of the game, there are no game files in here. The program is in English and German, and everything works with the mouse.

This is a very early version. Please make a copy of your `save` folder before you try it.

## Install

1. Download `Heldenbuch-Setup-….exe` from the [releases page](https://github.com/Mirokrodolio/Heldenbuch/releases/latest) and start it. Windows may warn you, because it is not signed: "More info", then "Run anyway".
2. Click through the setup. It needs no admin rights and changes nothing in your game.
3. The first start takes about a minute. The book takes its pictures from your own Sacred. If it does not find your game, it asks for the folder.

If you don't want to install anything, take the ZIP instead, unpack the whole folder (not into "Program Files") and start `Ancaria-Zentrale.exe`.

You need Sacred Gold 2.28 and Windows 11 or an up-to-date Windows 10 (64 bit). So far it is only tested with the GOG version plus the German patch on Windows 11.

When there is a new version, the book tells you on the first page and can update itself.

## What it can do

![The mods page](bild/mods.jpg)

- **Mods:** get them, switch them on and off, update them. The book tells you when two mods clash. 16 small mods are included, for example an arena, a pack of quest fixes, a randomizer and a short new quest line.
- **Graphics:** SacredBild, Sacra Ancaria or the original look. You can switch any time.
- **Sacred ReBorn HD:** get it as a mod, or start your standalone ReBorn from the same folder. The book asks which game you want to play.
- **Heroes and saves:** see your hero in 3D, put on whole sets, change stats, quests and portals. The book makes a backup before it changes a save.
- **Your own mods:** build quests, merchants, bosses or weapons without writing code, and send them to friends as a text.
- **Armalion:** the predecessor of Sacred, set up with one click. See below.
- **Small things:** a live map on your phone, help with crashes and stuck quests, a reference for items, enemies and sets.

![A hero with a full set](bild/hero.jpg)

## Armalion

Armalion is the game that came before Sacred. It was in the works until 2001 and never got finished. You can only play it today because the people behind **Sacred Tribute** and **The Dusted Archive** found it, saved it and got it running again. Their blog series "Saving Armalion" tells the whole story: <https://thedustedarchives.com>

The book downloads Armalion from their archive (about 1 GB) and sets it up. It only repairs what crashes or does not work, nothing is added. No Armalion files are in this repository.

## Questions and answers

**Can I undo everything?**
Yes. Everything can be switched off again in the book. To remove it, switch the mods off first. Then uninstall it in Windows, or delete the folder if you used the ZIP.

**Where are my mods and saves?**
The mods are in the folder `mods` of your Sacred, because that is where the game looks for them. Your saves stay in `save`. Backups of your saves are in `Documents\Ancaria-Zentrale`, mods you built yourself in `Documents\Ancaria-Werkstatt`. All of that stays when you remove the book.

**Does it connect to the internet?**
It looks for new versions when it starts (you can switch that off in the settings) and downloads what you click. It has no server of its own and there is no account.

**Which mods come with it?**
Only my own. SacredBild, Sacred Gear, Sacra Ancaria and Armalion are not included, the book gets them from their own pages.

**Something is broken. What now?**
Please open an issue. A screenshot helps a lot, and the book can pack a report for you under "Help".

## How this was made

AI helped me a lot with this, but it did not do the job alone. I checked the results with my own programming knowledge and tested in the game on my own PC. Two friends helped me with the design.

## Build it yourself

You need Windows and the .NET SDK (tested with version 10).

```
dotnet build app/Zentrale -c Release
```

The result is `app/Zentrale/bin/Release/net48/Ancaria-Zentrale.exe`.

| Folder | What is in it |
|---|---|
| `app/Kern` | the part without a window: saves, heroes, mods, downloads, mod builder |
| `app/Zentrale` | the window |
| `app/Buch/paket` | the pages of the book, `en` is the English version |
| `app/Kommando` | the same functions for the command line |
| `app/Lader` | a small `ddraw.dll` that loads mods with the original graphics (C, needs the Visual Studio 2022 Build Tools) |
| `mods` | the included mods for Sacred Gear (Lua) |
| `web` | the reference, the cookbook for modders and a planning map |
| `uebersetzung` | German texts for mods by others |

The names in the code are German.

## Thank you

- **Nex, Zerisius and everyone behind Sacred Tribute and The Dusted Archive** for Armalion and ArmaFIX
- **kirides** for SacredBild, Sacred Gear and its mods, with **DominikBuchner** and **PyGuy2**. Without Sacred Gear none of my mods would exist.
- the **Sacred ReBorn Overlookers Group** for Sacred ReBorn HD, and **kirides** for the version for Sacred Gear.
- **Bardur** for Sacra Ancaria
- **Dege** for dgVoodoo2, **nickname** for the map editor W77, **karolak6612** for open-grn-converter
- two friends for their help with the design

Licences of the parts by others are in [app/Beilage/licenses](app/Beilage/licenses).

## License

[MIT](LICENSE). You may use, change and share it.

---

Unofficial fan project, free of charge. Not affiliated with the owners of Sacred or Armalion.
