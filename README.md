# don't forget to take free epic games 🎮

**English** | [Türkçe](README.tr.md)

epic gives away a free game every week and i kept forgetting to grab it. so now my computer remembers for me

## what it does

it's a tiny app (under 100 kb) that sits in the tray next to the clock. when a new free game shows up on the epic store, it opens the game's page in your browser and pops a notification. you press **get**, then **place order**. done

it checks at 19:01 (new games drop at 19:00 istanbul time), again at 19:31 in case epic is overloaded, every 6 hours in between, and whenever you turn the pc on. each game opens only once

no account, no password, no docker, nothing to configure. it only reads epic's public free games list, and the claiming happens in your own browser with your own login

## install

1. download **[DontForgetFreeEpicGames.exe](https://github.com/Brensvenka/dont-forget-to-take-free-epic-games/releases/latest/download/DontForgetFreeEpicGames.exe)**
2. double-click it

that's it. it copies itself to `%LOCALAPPDATA%`, starts with windows, and you can delete the download

> windows may say "windows protected your pc" because the exe isn't code-signed (that costs money). click **more info → run anyway**

## the tray icon

right-click the 🎁 icon:

- **check now**
- **open free games page**
- **pause / resume**
- **exit** (starts again at next sign-in)
- **uninstall** (removes it from startup and deletes its files)

double-click the icon to reopen the last game

## had the old docker version?

download **[remove-old-docker-version.cmd](https://github.com/Brensvenka/dont-forget-to-take-free-epic-games/releases/latest/download/remove-old-docker-version.cmd)** and double-click it. it removes the old watcher, the container, docker desktop, its wsl data, wsl itself (only if nothing else uses it) and the downloaded folders

## build it yourself

the app is one c# file. windows already comes with the compiler, so:

```
app\build.cmd
```

<sub>personal use only · epic games is a trademark of epic games, inc. · MIT</sub>
