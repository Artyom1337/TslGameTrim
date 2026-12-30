# TslGameTrim

**English** | [Русский](README.ru.md)

A small free Windows tool for PUBG: BATTLEGROUNDS players. It closes the leftover small `TslGame.exe` process that stays in memory after the game has started.

<img src="docs/settings-en.png" width="480" alt="TslGameTrim settings window">

## Why

Some time after launch, Task Manager may show two or three `TslGame.exe` processes: the game itself, which uses gigabytes of memory, and one or two tiny ones of about 30 MB. For some players, closing the tiny one reduces stutter and makes the mouse more responsive. TslGameTrim does it for you, so you don't have to open Task Manager every time.

It may help you, or it may change nothing: this depends on the PC. Compare the game with and without it.

## Before you use it

TslGameTrim is not affiliated with or approved by KRAFTON. It does not read or change the game's memory or files; it only asks Windows to end the extra process, as Task Manager does. Still, PUBG [warns](https://pubg.com/news/10338) that any third-party program it has not permitted may lead to penalties. No one can promise you that there is no risk. Use it at your own discretion.

## Install

1. Download `TslGameTrim.exe` from the [latest release](../../releases/latest).
2. Run it and allow administrator rights. They are used to close the process and to set up autostart.
3. Tick **Start with Windows** if you like and press **Save**.

The program lives in the notification area next to the clock. Right-click its icon for "Close now", pause, settings and the log. The game folder does not matter: the process is found by name.

Requires Windows 10 or 11. Nothing else needs to be installed.

### Windows shows a SmartScreen warning

The exe has no paid digital signature, so Windows may warn you. You can:

- press **More info**, then **Run anyway**;
- or build the program yourself: download the source code, unpack it and run `build.bat`. It uses the C# compiler that is already part of Windows, and the result appears in the `build` folder.

Release files are built by GitHub from this source code. Their SHA-256 checksum is in `SHA256SUMS.txt`.

## How it decides

1. **The game** is the largest `TslGame.exe` once it uses at least 300 MB of memory. It is never closed.
2. **The extra process** is smaller than 50 MB, has no window, comes from the same exe file as the game and keeps the same size for at least 5 seconds. A small process that grows is left alone: it may be the game starting up.
3. When both are found, the program waits for a pause, 10 seconds by default, and closes the extra process.
4. If the game exits within a minute after that, the next pause becomes longer.

If there is only one `TslGame.exe`, nothing is closed.

## Settings

| Setting | Default | When to change |
| --- | --- | --- |
| Pause before closing | 10 s | Increase it if the game crashes at start |
| The game is larger than | 300 MB | Increase it if the wrong process is taken for the game |
| Extra process is smaller than | 50 MB | Increase it if the extra process is larger on your PC |

Settings and the log are stored in `%LOCALAPPDATA%\TslGameTrim`. The program does not use the network.

## Questions and answers

**Can I get banned for this?**
We know of no bans for closing this process. TslGameTrim does what you can do by hand in Task Manager: it ends the extra `TslGame.exe`. It does not touch anti-cheat processes, the game's files or its memory. But only the developer of the game decides about bans, so we cannot give a guarantee.

**What is this extra process?**
A second, small copy of `TslGame.exe`. We don't know why it stays in memory. In the author's experience, the game keeps working normally without it.

**Can the program close the game itself?**
The rules are written to prevent that: the largest process is never closed. If the game still exits after the cleanup, the program makes the pause longer. You can also set a longer pause yourself.

**Why does Task Manager show a different size?**
Task Manager shows only the memory that belongs to the process alone, for example 11.5 MB. The program also counts memory shared with other processes, so the same process is about 31 MB in its log. Compare the settings with the log.

**There is only one `TslGame.exe`. Is something wrong?**
No. The extra process may appear later, or not at all. A single process is never closed.

**Does it work with Steam and Epic Games, and with any game folder?**
The process is found by name, so the launcher and the folder should not matter. If it does not work for you, please open an issue.

**How do I know that it worked?**
A notification appears, and the log gets a line that starts with "Closed".

**Why does it need administrator rights?**
To close the process reliably and to start with Windows without asking you every time.

**Does it slow the PC down?**
It checks the process list every few seconds, uses almost no CPU and takes about 30 MB of memory.

## Remove

Open the settings and press **Remove program...**. This deletes autostart, settings, the log and the copy in Program Files. The exe you downloaded stays where it is, delete it yourself.

## Development

```bat
build.bat         :: build\TslGameTrim.exe
build.bat test    :: unit tests
build.bat dev     :: test build without admin rights and a stand-in for the game
```

The rules are in [src/Engine.cs](src/Engine.cs), their tests in [tests/EngineTests.cs](tests/EngineTests.cs). Bug reports are welcome; please attach the log.

## Support

The program is free. If it helped you, you can support the author: [USD](https://app.lava.top/products/9632184a-2d1f-4216-9f99-16419bec3c95/51a44e8b-2345-4471-9d82-011fc63f6ef1?currency=USD) · [EUR](https://app.lava.top/products/9632184a-2d1f-4216-9f99-16419bec3c95/51a44e8b-2345-4471-9d82-011fc63f6ef1?currency=EUR) · [RUB](https://app.lava.top/products/9632184a-2d1f-4216-9f99-16419bec3c95/51a44e8b-2345-4471-9d82-011fc63f6ef1?currency=RUB)

## License

[MIT](LICENSE). PUBG: BATTLEGROUNDS is a trademark of KRAFTON, Inc.
