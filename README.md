# don't forget to take free epic games 🎮

**English** | [Türkçe](README.tr.md)

epic gives away a free game every week and i kept forgetting to grab it. so now my computer remembers for me

<p align="center"><img src="docs/card.png" width="320" alt="the card that pops up when a new free game is out"></p>

## what it does

it's a tiny app (under 100 kb) that sits in the tray next to the clock. when a new free game shows up on the epic store:

1. it opens the game's page, in the epic games launcher if you have it, otherwise in your browser
2. it shows the card above in the bottom-right corner: cover, title and how long it stays free
3. you press **get**, then **place order** on epic. done

then press **i got it** on the card. if you don't, it shows the card once more 24 hours before the game stops being free, so you don't miss it

when it checks:

- 19:01 every day (new games drop at 19:00 istanbul time)
- 19:31 again, in case epic is overloaded right at release
- 01:01, 07:01 and 13:01
- whenever you turn the pc on or wake it up

no account, no password, no docker, nothing to configure. it only reads epic's public free games list, and the claiming happens in your own launcher or browser with your own login

it also updates itself: once a day it looks at this repo's latest release, checks the file's sha-256 against the one github publishes, and swaps itself in. menus are in turkish if windows or your location (settings → time & language → region) is turkish, english otherwise. you can switch it from the menu

## install

1. download **[DontForgetFreeEpicGames.exe](https://github.com/Brensvenka/dont-forget-to-take-free-epic-games/releases/latest/download/DontForgetFreeEpicGames.exe)**
2. double-click it

that's it. it copies itself to `%LOCALAPPDATA%\DontForgetFreeEpicGames`, starts with windows, and you can delete the download

> windows may say "windows protected your pc" because the exe isn't code-signed (that costs money). click **more info → run anyway**

## the tray icon

double-click the gift icon to see the current free game. right-click it for:

- **show current free game**
- **i got it**: stops the reminder for a game
- **check now**
- **open in epic games launcher**: on by default if the launcher is installed
- **türkçe / english**: switches the language
- **pause / resume**
- **exit**: starts again at next sign-in
- **uninstall**: removes it from startup and deletes its folder

the menu also shows when it last checked and which game is coming next

## had the old docker version?

download **[remove-old-docker-version.cmd](https://github.com/Brensvenka/dont-forget-to-take-free-epic-games/releases/latest/download/remove-old-docker-version.cmd)**, double-click it, accept the admin prompt and type `y`. it removes:

- the old link watcher and its startup shortcut
- the container and its image
- docker desktop and all its data
- wsl, unless you have another linux (like ubuntu) installed
- the downloaded or unzipped project folders and zips, also on a onedrive desktop

at the end it lists anything it could not remove. restart when it asks, wsl is fully gone only after that

## build it yourself

the app is one c# file. windows already comes with the compiler, so:

```
app\build.cmd
```

`app\dist\DontForgetFreeEpicGames-cli.exe --dry-run` prints the current and next free games without installing anything

<sub>personal use only · epic games is a trademark of epic games, inc. · MIT</sub>
