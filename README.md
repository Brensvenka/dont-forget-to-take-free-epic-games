# don't forget to take free epic games 🎮

epic gives away a free game every week and i kept forgetting to grab it. so now my computer remembers for me

## what it does

twice a day (18:05 and 23:05, istanbul time) it checks the epic store. if there's a new weekly free game, it prepares the checkout page and opens it in my browser. i press "place order", done

the last click is always mine. epic protects orders with bot detection and this thing doesn't try to get around it

the heavy lifting is done by [claabs/epicgames-freegames-node](https://github.com/claabs/epicgames-freegames-node), this repo is just my setup around it

## setup

1. install [docker desktop](https://www.docker.com/products/docker-desktop/) and restart. if it complains about "virtual machine platform", run `wsl --install` in an admin powershell, restart, try again
2. download this repo (green **code** button → **download zip**) and unzip it
3. on telegram, message [@BotFather](https://t.me/BotFather) → `/newbot` → copy the token
4. double-click `setup.cmd`. it asks for your epic e-mail and the bot token, opens the bot so you can press **start**, and does the rest
5. an epic login page opens. log in once

that's it. tip: turn on docker desktop → settings → general → **start docker desktop when you sign in**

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

your token and epic session stay in `config/`, they never go into the repo

---

# ücretsiz epic oyunlarını almayı unutma 🎮

epic her hafta bedava oyun veriyor, ben de sürekli almayı unutuyordum. artık bilgisayarım benim yerime hatırlıyor

## ne yapıyor

günde iki kere (18:05 ve 23:05) epic mağazasına bakıyor. haftanın yeni bedava oyunu varsa ödeme sayfasını hazırlayıp tarayıcımda açıyor. ben "sipariş ver"e basıyorum, bitti

son tık hep benim. epic siparişleri bot korumasıyla koruyor, bu da onu aşmaya çalışmıyor

asıl işi [claabs/epicgames-freegames-node](https://github.com/claabs/epicgames-freegames-node) yapıyor, bu repo onun etrafındaki kendi kurulumum

## kurulum

1. [docker desktop](https://www.docker.com/products/docker-desktop/)'ı kur, bilgisayarı yeniden başlat. "virtual machine platform" hatası verirse yönetici powershell'de `wsl --install` yaz, yeniden başlat, tekrar dene
2. bu repoyu indir (yeşil **code** butonu → **download zip**) ve klasöre çıkar
3. telegram'da [@BotFather](https://t.me/BotFather)'a `/newbot` yaz, verdiği token'ı kopyala
4. `setup.cmd`'ye çift tıkla. epic e-postanı ve bot token'ını soruyor, **başlat**'a basman için botu açıyor, gerisini kendisi hallediyor
5. epic giriş sayfası açılıyor. bir kere giriş yap

bu kadar. ipucu: docker desktop → settings → general → **start docker desktop when you sign in** açık olsun

token'ın ve epic oturumun `config/` içinde kalıyor, repoya hiç girmiyor

<sub>personal use only · epic games is a trademark of epic games, inc. · MIT</sub>
