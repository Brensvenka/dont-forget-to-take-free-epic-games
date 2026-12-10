# ücretsiz epic oyunlarını almayı unutma 🎮

[English](README.md) | **Türkçe**

epic her hafta bedava oyun veriyor, ben de sürekli almayı unutuyordum. artık bilgisayarım benim yerime hatırlıyor

## ne yapıyor

6 saatte bir (01:01, 07:01, 13:01 ve 19:01; yeni oyunlar 19:00'da çıkıyor), epic yavaşsa diye her birinden 30 dakika sonra bir deneme daha epic mağazasına bakıyor. haftanın yeni bedava oyunu varsa ödeme sayfasını hazırlayıp tarayıcımda açıyor. ben "sipariş ver"e basıyorum, bitti

son tık hep benim. epic siparişleri bot korumasıyla koruyor, bu da onu aşmaya çalışmıyor

asıl işi [claabs/epicgames-freegames-node](https://github.com/claabs/epicgames-freegames-node) yapıyor, bu repo onun etrafındaki kendi kurulumum

## kurulum

1. bu repoyu indir (yeşil **code** butonu → **download zip**) ve klasöre çıkar
2. telegram'da [@BotFather](https://t.me/BotFather)'a `/newbot` yaz, verdiği token'ı kopyala
3. `setup.cmd`'ye çift tıkla. epic e-postanı ve bot token'ını soruyor, **başlat**'a basman için botu açıyor, sonra eksik ne varsa (wsl, docker desktop) kurup her şeyi başlatıyor. windows yeniden başlatma isterse, tekrar giriş yapınca kaldığı yerden devam ediyor
4. epic giriş sayfası açılıyor. bir kere giriş yap

bu kadar. kurulum sırasında windows yönetici izni soruyor, docker da ilk açılışta lisansını gösteriyor. o tıklar senin

## bilmen gerekenler

- **docker desktop açık olmalı.** docker yoksa kontrol de yok. setup onu açılışta pencere açmadan, tepside sessizce başlatacak şekilde ayarlıyor. sen sadece kapatma
- **bilgisayarın günde bir kere açılmalı.** planlı saatlerde kapalıysa docker açılır açılmaz kontrol ediyor. yılbaşı döneminde oyunlar sadece 24 saat bedava, bilgisayarın hiç açılmadığı bir gün oyun kaçabilir
- **tepsideki ⓘ simgesi** link izleyici. sağ tıklayıp logları görebilir, duraklatabilir ya da kapatabilirsin
- **birkaç ayda bir epic'e tekrar giriş** yapman gerekiyor, kayıtlı oturumun süresi dolunca. giriş sayfası kendisi açılıyor

## güncelleme

yeni zip'i indir, bir yere çıkar, `setup.cmd`'ye çift tıkla. eski kurulumu buluyor, ayarlarını ve epic oturumunu taşımak için soruyor, eski konteyneri yenisiyle değiştiriyor. sonra eski klasörü silebilirsin

## kaldırma

`uninstall.cmd`'ye çift tıkla. izleyiciyi durduruyor, açılıştan kaldırıyor, konteyneri ve image'ı siliyor, ayarlarını ve epic oturumunu da silmek isteyip istemediğini soruyor. docker desktop ve wsl kurulu kalıyor (başka uygulamalar kullanıyor olabilir), istersen windows ayarlar → uygulamalar'dan kaldır

token'ın ve epic oturumun `config/` içinde kalıyor, repoya hiç girmiyor

<sub>kişisel kullanım içindir · epic games, epic games, inc. şirketinin ticari markasıdır · MIT</sub>
