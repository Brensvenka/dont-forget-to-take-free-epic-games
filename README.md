# don't forget to take free epic games 🎮

**English** | [Türkçe](README.tr.md)

epic gives away a free game every week and i kept forgetting to grab it. so now my computer remembers for me

## what it does

twice a day (18:05 and 23:05, istanbul time) it checks the epic store. if there's a new weekly free game, it prepares the checkout page and opens it in my browser. i press "place order", done

the last click is always mine. epic protects orders with bot detection and this thing doesn't try to get around it

the heavy lifting is done by [claabs/epicgames-freegames-node](https://github.com/claabs/epicgames-freegames-node), this repo is just my setup around it

## setup

1. download this repo (green **code** button → **download zip**) and unzip it
2. on telegram, message [@BotFather](https://t.me/BotFather) → `/newbot` → copy the token
3. double-click `setup.cmd`. it asks for your epic e-mail and the bot token, opens the bot so you can press **start**, then installs whatever is missing (wsl, docker desktop) and starts everything. if windows needs a restart, it picks up where it left off after you sign back in
4. an epic login page opens. log in once

that's it. windows will ask for admin permission while installing, and docker shows its license on first start. those clicks are yours

## files

```
setup.cmd                    setup (double-click)
docker-compose.yml           the container
config/config.example.json   settings template
scripts/setup.ps1            setup steps
scripts/install-watcher.ps1  link watcher (starts with windows)
scripts/watch.ps1            link watcher
scripts/status.ps1           status and logs
```

there's a small ⓘ icon in the system tray while the link watcher runs. right-click it to show logs, pause it, or stop it (and remove it from startup if you want)

your token and epic session stay in `config/`, they never go into the repo

<sub>personal use only · epic games is a trademark of epic games, inc. · MIT</sub>
