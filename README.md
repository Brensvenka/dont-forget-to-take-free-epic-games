# Don't Forget to Take Free Epic Games

Epic Games Store'un haftalık ücretsiz oyununu kaçırmamak için kişisel, yerel otomasyon.

```
NE          Haftanın ücretsiz Epic oyunu
NEREDE      Kendi bilgisayarım, Docker içinde
NE ZAMAN    Her gün 18:05 ve 23:05
NASIL       Oyunu bulur, ödeme sayfasını hazırlar, tarayıcıda açar
BANA KALAN  "Sipariş ver" butonuna basmak
```

Motor: [claabs/epicgames-freegames-node](https://github.com/claabs/epicgames-freegames-node)

---

## Kurulum

Gerekenler: Windows, [Docker Desktop](https://www.docker.com/products/docker-desktop/), Telegram.

**1. Telegram botu oluştur**
[@BotFather](https://t.me/BotFather) → `/newbot` → token'ı al.
Bota bir mesaj at, sonra `https://api.telegram.org/bot<TOKEN>/getUpdates` adresinden `chat.id` değerini al.

**2. Ayarları gir**
```powershell
.\scripts\setup.ps1
```
Açılan dosyaya Epic e-postanı, bot token'ını ve chat id'ni yaz, kaydet.

**3. Başlat**
```powershell
.\scripts\setup.ps1
```
Telegram'a gelen linkten bir kez Epic'e giriş yap.

**4. Link izleyiciyi kur**
```powershell
.\scripts\install-watcher.ps1
```
Yeni oyun çıkınca ödeme sayfası tarayıcıda kendiliğinden açılır.

Bitti.

---

## Dosyalar

```
docker-compose.yml           konteyner
config/config.example.json   ayar şablonu
scripts/setup.ps1            kurulum
scripts/install-watcher.ps1  link izleyici (açılışta başlar)
scripts/watch.ps1            link izleyici
scripts/status.ps1           durum ve loglar
```

## Notlar

- Token ve oturum bilgileri `config/` içinde kalır, repoya girmez.
- Epic siparişi bot korumasıyla korur; son tık her zaman elle yapılır.
- Kişisel kullanım içindir.

MIT
