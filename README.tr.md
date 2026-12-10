# ücretsiz epic oyunlarını almayı unutma 🎮

[English](README.md) | **Türkçe**

epic her hafta bedava oyun veriyor, ben de sürekli almayı unutuyordum. artık bilgisayarım benim yerime hatırlıyor

<p align="center"><img src="docs/card.tr.png" width="320" alt="yeni bedava oyun çıkınca açılan kart"></p>

## ne yapıyor

saatin yanındaki tepside duran minicik bir uygulama (100 kb'tan küçük). epic mağazasına yeni bedava oyun gelince:

1. oyunun sayfasını açıyor, epic games launcher kuruluysa orada, değilse tarayıcında
2. sağ alt köşede yukarıdaki kartı gösteriyor: kapak, oyunun adı, ne kadar süre bedava kalacağı
3. sen epic'te **al**'a, sonra **sipariş ver**'e basıyorsun. bitti

sonra karttaki **aldım**'a bas. basmazsan, oyunun bedavalığı bitmeden 24 saat önce kartı bir kez daha gösteriyor, kaçırmıyorsun

ne zaman bakıyor:

- her gün 19:01 (yeni oyunlar 19:00'da çıkıyor)
- 19:31'de bir daha, epic çıkış anında yoğunsa diye
- 01:01, 07:01 ve 13:01
- bilgisayarı her açtığında ya da uykudan uyandırdığında

hesap yok, şifre yok, docker yok, ayar yok. sadece epic'in herkese açık bedava oyun listesini okuyor, oyunu almak da kendi launcher'ında ya da tarayıcında kendi hesabınla oluyor

kendini de güncelliyor: günde bir kez bu reponun son sürümüne bakıyor, dosyanın sha-256 özetini github'ın yayınladığıyla karşılaştırıyor ve kendini değiştiriyor. windows'un dili ya da konumun (ayarlar → saat ve dil → bölge) türkiye ise menüler türkçe, değilse ingilizce. menüden de değiştirebilirsin

## kurulum

1. **[DontForgetFreeEpicGames.exe](https://github.com/Brensvenka/dont-forget-to-take-free-epic-games/releases/latest/download/DontForgetFreeEpicGames.exe)**'yi indir
2. çift tıkla

bu kadar. kendini `%LOCALAPPDATA%\DontForgetFreeEpicGames` içine kopyalıyor, windows'la birlikte açılıyor, indirdiğin dosyayı silebilirsin

> windows "bilgisayarınız korundu" diyebilir, çünkü exe imzalı değil (imza sertifikası para tutuyor). **ek bilgi → yine de çalıştır**'a bas

## tepsideki simge

şu anki bedava oyunu görmek için hediye simgesine çift tıkla. sağ tıklayınca:

- **şu anki bedava oyunu göster**
- **aldım**: o oyunun hatırlatmasını durdurur
- **şimdi kontrol et**
- **epic games launcher'da aç**: launcher kuruluysa varsayılan olarak açık
- **english / türkçe**: dili değiştirir
- **duraklat / devam et**
- **kapat**: sonraki açılışta yine başlar
- **kaldır**: açılıştan çıkarır, klasörünü siler

menüde en son ne zaman baktığı ve sıradaki oyun da yazıyor

## eski docker sürümü sende var mıydı?

**[remove-old-docker-version.cmd](https://github.com/Brensvenka/dont-forget-to-take-free-epic-games/releases/latest/download/remove-old-docker-version.cmd)**'yi indir, çift tıkla, yönetici iznini onayla ve `y` yaz. şunları siliyor:

- eski link izleyiciyi ve başlangıç kısayolunu
- konteyneri ve image'ını
- docker desktop'ı ve bütün verisini
- wsl'i, başka bir linux (ubuntu gibi) kurulu değilse
- indirilen ya da zipten çıkarılan proje klasörlerini ve zip'leri, onedrive masaüstündekiler dahil

sonunda silemediği bir şey kaldıysa listeliyor. sorduğunda yeniden başlat, wsl ancak ondan sonra tamamen gidiyor

## kendin derle

uygulama tek bir c# dosyası. derleyici windows'la zaten geliyor:

```
app\build.cmd
```

`app\dist\DontForgetFreeEpicGames-cli.exe --dry-run` hiçbir şey kurmadan şu anki ve sıradaki bedava oyunları yazdırıyor

<sub>kişisel kullanım içindir · epic games, epic games, inc. şirketinin ticari markasıdır · MIT</sub>
