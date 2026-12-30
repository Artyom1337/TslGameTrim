<p align="center">
  <img src="docs/banner.jpg" alt="TslGameTrim: PUBG optimization" width="100%">
</p>

<p align="center">
  <b>English</b> ·
  <a href="README.ru.md">Русский</a> ·
  <a href="docs/readme/uk.md">Українська</a> ·
  <a href="docs/readme/es.md">Español</a> ·
  <a href="docs/readme/pt.md">Português (Brasil)</a> ·
  <a href="docs/readme/de.md">Deutsch</a> ·
  <a href="docs/readme/fr.md">Français</a> ·
  <a href="docs/readme/pl.md">Polski</a> ·
  <a href="docs/readme/tr.md">Türkçe</a> ·
  <a href="docs/readme/ko.md">한국어</a> ·
  <a href="docs/readme/zh.md">简体中文</a> ·
  <a href="docs/readme/ja.md">日本語</a> ·
  <a href="docs/readme/vi.md">Tiếng Việt</a>
</p>

<p align="center">
  <a href="../../releases/latest"><img src="https://img.shields.io/github/v/release/Artyom1337/TslGameTrim?label=download&color=23863A" alt="Download"></a>
  <a href="../../actions/workflows/build.yml"><img src="https://img.shields.io/github/actions/workflow/status/Artyom1337/TslGameTrim/build.yml?branch=main" alt="Build"></a>
  <a href="LICENSE"><img src="https://img.shields.io/github/license/Artyom1337/TslGameTrim" alt="License"></a>
</p>

# TslGameTrim: PUBG optimization

A small free Windows program for PUBG: BATTLEGROUNDS. After the game starts, a second, tiny `TslGame.exe` process stays in memory. For some players, closing it means fewer freezes and a more responsive mouse, even on powerful PCs. TslGameTrim closes it for you every time you play.

<p align="center">
  <img src="docs/home-en.png" width="820" alt="Home: the extra process is found and will be closed in 7 seconds">
</p>

## Features

- **Works by itself.** Finds the extra process and closes it about 10 seconds after launch. No more Task Manager.
- **Careful.** Never closes the game by itself, and closes nothing if there is any doubt.
- **Launch and close buttons** for the game. Works with Steam and Epic Games.
- **Ready-made modes** for the case when the usual settings do not suit your PC.
- **Not in the background.** Windows starts the program together with PUBG. It closes the extra process, makes sure the game keeps running and exits a minute later. One file of about 0.7 MB, nothing else to install.
- **Updates** with one click, only when you agree.
- **13 languages:** English, Русский, Українська, Español, Português (Brasil), Deutsch, Français, Polski, Türkçe, 한국어, 简体中文, 日本語, Tiếng Việt.
- **Open source.** Read the code or build the program yourself.

## Before you use it

This is an **unofficial** program. It is not affiliated with or approved by KRAFTON or PUBG Studios.

It does not read or change the game's memory or files; it only asks Windows to end the extra process, as Task Manager does. Still, PUBG [warns](https://pubg.com/news/10338) that any third-party program it has not permitted may lead to penalties, so no one can promise you that there is no risk. Use it at your own discretion.

The effect depends on the PC: the program may help you, or it may change nothing. Compare the game with it and without it.

## Install

**[Download TslGameTrim.exe](../../releases/latest/download/TslGameTrim.exe)** and open it. The program needs administrator rights and asks for them itself: press **Yes**. It is one file, nothing to unpack.

Windows may ask you three questions on the way:

1. **The browser** says the file is rarely downloaded. Choose **Keep**.
2. **A blue window "Windows protected your PC"**. Press **More info**, then **Run anyway**. It appears because the program has no paid digital signature.
3. **"Do you want to allow this app to make changes?"** This is the request for administrator rights. Press **Yes**. If you started the file with "Run as administrator", that is fine too.

Then the program greets you. Leave both switches on and press **Done**:

<p align="center">
  <img src="docs/welcome-en.png" width="820" alt="First start: start together with PUBG and create a desktop shortcut">
</p>

Now just play. You can close the window: the program starts by itself with the game and exits when it is done. The downloaded file is no longer needed. Requires Windows 10 or 11.

### If something goes wrong

| What happens | What to do |
| --- | --- |
| The game crashes or does not start | Settings → Mode → **Careful**. The program will wait 2 minutes for the game to load |
| The extra process is not found | Settings → Mode → **Wide search** |
| Still no luck | Press **Pause** and start the game. If the error remains, the cause is not this program |
| Nothing helps | [Tell us](../../issues) and attach the log: About → Log |

### Do not trust a stranger's exe?

Build the program yourself: download the source code, unpack it and run `build.bat`. It uses the C# compiler that is already part of Windows, and the result appears in the `build` folder.

Release files are built by GitHub from this source code. Their SHA-256 checksum is in `SHA256SUMS.txt`.

## How it decides

1. **The game** is the largest `TslGame.exe` once it uses at least 300 MB of memory. The program never closes it by itself, only when you press **Close game** and confirm.
2. **The extra process** is smaller than 50 MB, has no window, comes from the same exe file as the game and keeps the same size for at least 5 seconds. A small process that grows is left alone: it may be the game starting up.
3. When both are found, the program waits for a pause, 10 seconds by default, and closes the extra process.
4. If the game exits within a minute after that, the next pause becomes longer.

If there is only one `TslGame.exe`, nothing is closed.

## Settings

<p align="center">
  <img src="docs/settings-en.png" width="820" alt="Settings">
</p>

| Setting | Default | When to change |
| --- | --- | --- |
| Mode | Normal | See the table above. A mode sets the three numbers below |
| Pause before closing | 10 s | Increase it if the game crashes at start |
| The game is larger than | 300 MB | Increase it if the wrong process is taken for the game |
| The extra process is smaller than | 50 MB | Increase it if the extra process is larger on your PC |
| Check for new versions | At startup | Once a week, once a month or never |

There are also autostart, a desktop shortcut, notifications, the language and the window scale. Settings and the log are stored in `%LOCALAPPDATA%\TslGameTrim\`.

**Network.** The program connects only to GitHub: to find out the latest version and to download it when you press **Update**. It collects nothing about you. You can turn the check off.

## Questions and answers

**Can I get banned for this?**
We know of no bans for closing this process. TslGameTrim does what you can do by hand in Task Manager: it ends the extra `TslGame.exe`. It does not touch anti-cheat processes, the game's files or its memory. But only the developer of the game decides about bans, so we cannot give a guarantee.

**Can the game see it?**
Windows itself ends the process, just as it does for Task Manager. But anti-cheat can see which programs are running and what they do, and that includes TslGameTrim. The program does not hide.

**What is this extra process?**
A second, small copy of `TslGame.exe`. We don't know why it stays in memory. In the author's experience, the game keeps working normally without it.

**Can the program close the game itself?**
The rules are written to prevent that: the largest process is closed only by your own click. If the game still exits after the cleanup, the program makes the pause longer. You can also set a longer pause yourself.

**Why does Task Manager show a different size?**
Task Manager shows only the memory that belongs to the process alone, for example 11.5 MB. The program also counts memory shared with other processes, so the same process is about 31 MB in its log. Compare the settings with the log.

**There is only one `TslGame.exe`. Is something wrong?**
No. The extra process may exit by itself or not appear at all. A single process is never closed.

**Does the game folder matter?**
No. The process is found by name, on any drive.

**How does it start with the game if it is not running?**
When PUBG starts, its anti-cheat registers its drivers, and Windows writes that to the System log. A task in Task Scheduler reacts to this record and starts TslGameTrim. The BattlEye driver is also used by some other games: with them the program starts, does not find PUBG and exits after 3 minutes. If you turn autostart off, the program stays next to the clock instead.

**Why does it need administrator rights?**
To close the process reliably and to start with the game without asking you every time. The game itself is launched without them.

## Remove

Open the settings, scroll down and press **Remove...**. This deletes autostart, the shortcut, settings, the log and the copy in Program Files. The exe you downloaded stays where it is, delete it yourself.

## Development

```bat
build.bat         :: build\TslGameTrim.exe
build.bat test    :: unit tests
build.bat dev     :: test build without admin rights and a stand-in for the game
```

The rules are in [src/Engine.cs](src/Engine.cs), their tests in [tests/EngineTests.cs](tests/EngineTests.cs).

**Translations and corrections are welcome.** Only the Russian text was checked by a native speaker, so if something sounds wrong in your language, please fix it in [src/lang](src/lang). To add a language, copy [src/lang/en.txt](src/lang/en.txt) to a file named after the two-letter code of your language and translate the text after `=`. Put a 72x48 flag with the same name into [assets/flags](assets/flags). The build picks both up, and `build.bat test` checks that nothing is missing.

Found a problem? [Open an issue](../../issues) and attach the log.

## Support

<a href="https://app.lava.top/products/9632184a-2d1f-4216-9f99-16419bec3c95/51a44e8b-2345-4471-9d82-011fc63f6ef1"><img src="docs/cat.gif" width="90" align="left" alt="A ginger cat licks its lips, sleeps, plays and washes"></a>

The program is free and will stay free. If it helped you, you can [feed my cat](https://app.lava.top/products/9632184a-2d1f-4216-9f99-16419bec3c95/51a44e8b-2345-4471-9d82-011fc63f6ef1) or put a star on this page.
<br clear="left">

## License

[MIT](LICENSE). PUBG: BATTLEGROUNDS is a trademark of KRAFTON, Inc.
