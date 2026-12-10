# don't forget to take free epic games 🎮

**English** | [Türkçe](README.tr.md)

epic gives away a free game every week and i kept forgetting to grab it. so now my computer remembers for me

## what it does

every 6 hours (01:01, 07:01, 13:01 and 19:01, istanbul time; new games drop at 19:00), each with a retry 30 minutes later in case epic is slow it checks the epic store. if there's a new weekly free game, it prepares the checkout page and opens it in my browser. i press "place order", done

the last click is always mine. epic protects orders with bot detection and this thing doesn't try to get around it

the heavy lifting is done by [claabs/epicgames-freegames-node](https://github.com/claabs/epicgames-freegames-node), this repo is just my setup around it

## setup

1. download this repo (green **code** button → **download zip**) and unzip it
2. on telegram, message [@BotFather](https://t.me/BotFather) → `/newbot` → copy the token
3. double-click `setup.cmd`. it asks for your epic e-mail and the bot token, opens the bot so you can press **start**, then installs whatever is missing (wsl, docker desktop) and starts everything. if windows needs a restart, it picks up where it left off after you sign back in
4. an epic login page opens. log in once

that's it. windows will ask for admin permission while installing, and docker shows its license on first start. those clicks are yours

## good to know

- **docker desktop has to be running.** no docker, no checks. setup makes it start quietly in the tray when you sign in (no window pops up), so just don't quit it
- **your computer has to be on** at some point each day. if it was off at the scheduled times, it checks as soon as docker starts. during the christmas giveaways a game is only free for 24 hours, so a fully skipped day can mean a missed game
- **the ⓘ icon in the tray** is the link watcher. right-click it to show logs, pause it, or stop it
- **you'll log in to epic again every few months**, when the saved session expires. the login page opens by itself

## update

download the new zip, unzip it somewhere, double-click `setup.cmd`. it finds the old install, asks to copy your settings and epic session over, and replaces the old container. then delete the old folder

## uninstall

double-click `uninstall.cmd`. it stops the watcher, removes it and the setup from startup, deletes the container and image, and asks whether to delete your settings and epic session too. docker desktop and wsl stay installed (other apps may use them), remove them from windows settings → apps if you want

## files

```
setup.cmd                    setup / update (double-click)
uninstall.cmd                remove everything (double-click)
docker-compose.yml           the container
config/config.example.json   settings template
scripts/setup.ps1            setup steps
scripts/install-watcher.ps1  link watcher (starts with windows)
scripts/watch.ps1            link watcher
scripts/status.ps1           status and logs
scripts/uninstall.ps1        uninstall steps
```

your token and epic session stay in `config/`, they never go into the repo

<sub>personal use only · epic games is a trademark of epic games, inc. · MIT</sub>
