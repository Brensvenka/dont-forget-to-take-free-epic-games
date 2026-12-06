# ücretsiz epic oyunlarını almayı unutma 🎮

[English](README.md) | **Türkçe**

epic her hafta bedava oyun veriyor, ben de sürekli almayı unutuyordum. artık bilgisayarım benim yerime hatırlıyor

## ne yapıyor

günde iki kere (18:05 ve 23:05) epic mağazasına bakıyor. haftanın yeni bedava oyunu varsa ödeme sayfasını hazırlayıp tarayıcımda açıyor. ben "sipariş ver"e basıyorum, bitti

son tık hep benim. epic siparişleri bot korumasıyla koruyor, bu da onu aşmaya çalışmıyor

asıl işi [claabs/epicgames-freegames-node](https://github.com/claabs/epicgames-freegames-node) yapıyor, bu repo onun etrafındaki kendi kurulumum

## kurulum

1. bu repoyu indir (yeşil **code** butonu → **download zip**) ve klasöre çıkar
2. telegram'da [@BotFather](https://t.me/BotFather)'a `/newbot` yaz, verdiği token'ı kopyala
3. `setup.cmd`'ye çift tıkla. epic e-postanı ve bot token'ını soruyor, **başlat**'a basman için botu açıyor, sonra eksik ne varsa (wsl, docker desktop) kurup her şeyi başlatıyor. windows yeniden başlatma isterse, tekrar giriş yapınca kaldığı yerden devam ediyor
4. epic giriş sayfası açılıyor. bir kere giriş yap

bu kadar. kurulum sırasında windows yönetici izni soruyor, docker da ilk açılışta lisansını gösteriyor. o tıklar senin

link izleyici çalışırken sistem tepsisinde küçük bir ⓘ simgesi duruyor. sağ tıklayıp logları görebilir, duraklatabilir ya da kapatabilirsin (istersen açılıştan da kaldırabilirsin)

token'ın ve epic oturumun `config/` içinde kalıyor, repoya hiç girmiyor

<sub>kişisel kullanım içindir · epic games, epic games, inc. şirketinin ticari markasıdır · MIT</sub>
