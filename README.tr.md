# ücretsiz epic oyunlarını almayı unutma 🎮

[English](README.md) | **Türkçe**

epic her hafta bedava oyun veriyor, ben de sürekli almayı unutuyordum. artık bilgisayarım benim yerime hatırlıyor

## ne yapıyor

saatin yanındaki tepside duran minicik bir uygulama (100 kb'tan küçük). epic mağazasına yeni bedava oyun gelince oyunun sayfasını tarayıcında açıyor ve bildirim gösteriyor. sen **al**'a, sonra **sipariş ver**'e basıyorsun. bitti

19:01'de bakıyor (yeni oyunlar 19:00'da çıkıyor), epic yoğunsa diye 19:31'de bir daha, arada 6 saatte bir, bir de bilgisayarı her açtığında. her oyunu sadece bir kere açıyor

hesap yok, şifre yok, docker yok, ayar yok. sadece epic'in herkese açık bedava oyun listesini okuyor, oyunu almak da senin tarayıcında kendi hesabınla oluyor

## kurulum

1. **[DontForgetFreeEpicGames.exe](https://github.com/Brensvenka/dont-forget-to-take-free-epic-games/releases/latest/download/DontForgetFreeEpicGames.exe)**'yi indir
2. çift tıkla

bu kadar. kendini `%LOCALAPPDATA%` içine kopyalıyor, windows'la birlikte açılıyor, indirdiğin dosyayı silebilirsin

> windows "bilgisayarınız korundu" diyebilir, çünkü exe imzalı değil (imza sertifikası para tutuyor). **ek bilgi → yine de çalıştır**'a bas

## tepsideki simge

🎁 simgesine sağ tıkla:

- **check now**: şimdi kontrol et
- **open free games page**: bedava oyunlar sayfasını aç
- **pause / resume**: duraklat / devam
- **exit**: kapat (sonraki açılışta yine başlar)
- **uninstall**: kaldır (açılıştan çıkarır, dosyalarını siler)

simgeye çift tıklayınca son oyunu tekrar açıyor

## eski docker sürümü sende var mıydı?

**[remove-old-docker-version.cmd](https://github.com/Brensvenka/dont-forget-to-take-free-epic-games/releases/latest/download/remove-old-docker-version.cmd)**'yi indir, çift tıkla. eski izleyiciyi, konteyneri, docker desktop'ı, onun wsl verisini, wsl'i (başka bir şey kullanmıyorsa) ve indirilen klasörleri siliyor

## kendin derle

uygulama tek bir c# dosyası. derleyici windows'la zaten geliyor:

```
app\build.cmd
```

<sub>kişisel kullanım içindir · epic games, epic games, inc. şirketinin ticari markasıdır · MIT</sub>
