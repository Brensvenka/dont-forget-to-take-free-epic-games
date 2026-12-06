# 🎮 Epic Free Games Auto

![validate](https://github.com/brensvenka/epic-free-games-auto/actions/workflows/validate.yml/badge.svg)
![docker](https://img.shields.io/badge/runtime-Docker-2496ED?logo=docker&logoColor=white)
![license](https://img.shields.io/badge/license-MIT-green)

Epic Games Store'a her hafta gelen ücretsiz oyunları **otomatik olarak kütüphaneme ekleyen** kişisel, yerel otomasyonum.

Ağır işi [claabs/epicgames-freegames-node](https://github.com/claabs/epicgames-freegames-node) yapıyor. Bu repo onun etrafındaki **orkestrasyon katmanı**: sürümü sabitlenmiş Docker Compose, Telegram bildirimi, kurulum scriptleri, CI ve sır taraması.

## Nasıl çalışır?

```mermaid
flowchart LR
  A[Cron: her gün 18:05 & 23:05] --> B[Epic promosyon JSON'u]
  B --> C{Yeni bedava oyun?}
  C -- Hayır --> Z[Bekle]
  C -- Evet --> D[Headless Chromium ile 0 TL checkout]
  D --> E{Captcha / giriş gerekli?}
  D --> G[Telegram bildirimi 📱]
  D --> W[watch.ps1 linki tarayıcıda açar 🖥️]
  W --> H[Tek tık: Siparişi onayla] --> F[Kütüphaneye eklendi ✅]
```

1. **Keşif:** Epic'in herkese açık `freeGamesPromotions` uç noktasından aktif ücretsiz oyunlar okunur.
2. **Kimlik:** İlk çalışmada tarayıcıdan bir kez giriş yapılır. Oturum, konteynerin tarayıcı profilinde saklanır; şifre hiçbir yerde tutulmaz.
3. **Checkout:** Tüm bedava oyunlar tek bir 0 TL'lik ödeme sayfasında toplanır.
4. **İnsan döngüde:** Epic bot korumasıyla (captcha) siparişi korur. Otomasyon bunu **aşmaya çalışmaz**: `watch.ps1` konteyner logunu izler, linki tarayıcıda açar ve bildirim gösterir. Bana sadece "Sipariş ver" tıklaması kalır.

> Yeni ücretsiz oyunlar genelde perşembe 18:00'de (TR) çıkar. Cron bu yüzden 18:05'e ayarlı.

## Kurulum

**Gereksinimler:** Windows + [Docker Desktop](https://www.docker.com/products/docker-desktop/) (WSL2), bir Telegram hesabı.

1. **Telegram botu:** [@BotFather](https://t.me/BotFather) → `/newbot` → token'ı al. Bota bir mesaj at, sonra `https://api.telegram.org/bot<TOKEN>/getUpdates` adresinden `chat.id`'ni bul.
2. **Yapılandırma:**
   ```powershell
   .\scripts\setup.ps1
   ```
   İlk çalıştırmada `config/config.json` oluşur ve Notepad'de açılır. E-posta, `token` ve `chatId` alanlarını doldur.
3. **Başlat:** Scripti tekrar çalıştır. Konteyner ayağa kalkar ve Telegram'a giriş linki gelir.
4. **İzleyici (önerilir):** Telegram `localhost` linklerini sildiği için giriş/ödeme linklerini otomatik açan izleyiciyi oturum açılışına ekle:
   ```powershell
   .\scripts\install-watcher.ps1          # kaldırmak için: -Uninstall
   ```
5. **Durum:**
   ```powershell
   .\scripts\status.ps1
   ```

## Güvenlik

- `config/` klasörü (token, oturum, tarayıcı profili) `.gitignore` ile **tamamen dışarıda**. Repoda sadece şablon var.
- **Derinlemesine savunma:** commit öncesi yerelde [gitleaks](https://github.com/gitleaks/gitleaks) (`pre-commit install`), push sonrası CI'da yine gitleaks.
- Web portalı yalnızca `127.0.0.1:3000`'e bağlı, ağa açık değil.
- Upstream sürüm etiketi yayınlamadığı için image `latest@sha256:...` digest'i ile sabit. Güncellemeler Dependabot PR'ı olarak gelir ve gözden geçirilerek alınır.

## Proje yapısı

```
├── docker-compose.yml          # sabit sürümlü konteyner tanımı
├── config/config.example.json  # yapılandırma şablonu
├── scripts/setup.ps1           # ilk kurulum + başlatma
├── scripts/status.ps1          # durum ve loglar
├── scripts/watch.ps1           # log izleyici: linkleri tarayıcıda açar
├── scripts/install-watcher.ps1 # izleyiciyi Windows açılışına ekler
├── .github/workflows/          # JSON/YAML/compose doğrulama + gitleaks
├── .github/dependabot.yml      # image & action güncellemeleri
└── .pre-commit-config.yaml     # yerel sır taraması
```

## Not

Epic'in kullanım koşulları otomasyonu açıkça desteklemiyor. Bu repo kişisel kullanım içindir, risk kullanıcıya aittir.

## Lisans

[MIT](LICENSE)
