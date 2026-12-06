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

**1. Docker Desktop'ı kur**
[docker.com/products/docker-desktop](https://www.docker.com/products/docker-desktop/) → indir → kur → bilgisayarı yeniden başlat.
Kurulum "Virtual Machine Platform" hatası verirse: yönetici PowerShell'de `wsl --install` → yeniden başlat → tekrar kur.

**2. Bu repoyu indir**
Yeşil **Code** butonu → **Download ZIP** → bir klasöre çıkar.

**3. Telegram botu oluştur**
Telegram'da [@BotFather](https://t.me/BotFather)'a `/newbot` yaz, bir isim ver. Verdiği **token**'ı kopyala.

**4. `setup.cmd`'ye çift tıkla**
Sırayla sorar:
- Epic e-postan
- Bot token'ı
- Bota mesaj atmanı (bot sayfası kendiliğinden açılır, **BAŞLAT**'a bas)

Gerisini kendisi yapar: ayarları kaydeder, Docker'ı başlatır, izleyiciyi kurar.

**5. Epic'e bir kez giriş yap**
Tarayıcıda Epic giriş sayfası açılır. Giriş yap.

Bitti. Yeni ücretsiz oyun çıkınca ödeme sayfası tarayıcıda açılır, **Sipariş ver**'e basarsın.

> İpucu: Docker Desktop → Settings → General → **Start Docker Desktop when you sign in** açık olsun.

---

## Dosyalar

```
setup.cmd                    kurulum (çift tıkla)
docker-compose.yml           konteyner
config/config.example.json   ayar şablonu
scripts/setup.ps1            kurulum adımları
scripts/install-watcher.ps1  link izleyici (açılışta başlar)
scripts/watch.ps1            link izleyici
scripts/status.ps1           durum ve loglar
```

## Notlar

- Token ve oturum bilgileri `config/` içinde kalır, repoya girmez.
- Epic siparişi bot korumasıyla korur; son tık her zaman elle yapılır.
- Kişisel kullanım içindir.

MIT
