# Rolling Sky — Unity

3D sonsuz koşucu top oyunu. Unity 6.6 (URP) ile geliştirildi; oyun dosyaları
`Assets/RollingSky/` klasöründedir. Ana sahne `Assets/RollingSky/Scenes/RollingSkyMain.unity`.

## Hızlı Başlangıç (Windows — Unity Editor)

1. Projeyi Unity Hub'dan açın (Unity **6000.6.3f1** veya üzeri; URP ve Input System paketleri kurulu).
2. `Assets/RollingSky/Scenes/RollingSkyMain.unity` sahnesini açın.
3. Üstteki **▶ Play** düğmesine basın. Splash → Ana Menü → Oyna akışı başlar.

> Alternatif: Boş bir sahneye `RollingSkyBootstrap` bileşeni eklenmiş bir GameObject koyup
> Play'e basmak da aynı şekilde çalışır (dünya kodla kurulur). Sahne ayrıca
> **Rolling Sky > Sahneyi Kur** menüsünden de oluşturulabilir; `RollingSkyBuildFixer`
> sahneyi otomatik olarak Build Settings'te ilk sıraya alır.

## Windows'ta Oynanış

| Girdi | İş |
|---|---|
| `A` / `←` | Sol şerit |
| `D` / `→` | Sağ şerit |
| `SPACE` / `W` / `↑` veya **ekrana tıklama** | Zıplama |
| Fareyle **sürükleme** (sağ-sol) | Şerit değiştirme |
| Fareyle **yukarı sürükleme** | Zıplama |
| `ESC` / `P` veya sağ üstteki **❚❚ düğmesi** | Duraklat / devam |
| `R` | Yeniden başlat |

- Hızlı sağ-sol yapmak topu savurur; savrulan top **yoldan düşebilir**. Normal sürüşte düşme olmaz.
- Oyun yatay (landscape) penceredir; Game görünümündeki ölçek ayarı görüntü netliğini etkiler.

## Android (APK) Kurulumu ve Oynanış

### APK derleme

1. **File > Build Settings > Android** seçin, **Switch Platform** ile Android'e geçin.
2. **Player Settings**'te paket adını (`com.` ile başlayan ad), sürümü ve imzayı ayarlayın
   (test için varsayılan debug keystore kullanılabilir).
3. **Build** (veya **Build And Run**) ile `.apk` üretin. (Önceki derleme: `RollingSky2.apk`)
4. APK'yı telefona kurun; eski sürüm varsa önce kaldırıp yenisini kurun.

### Telefonda oynanış

| Dokunma | İş |
|---|---|
| Ekranı kaydırma (sağ/sol) | Şerit değiştirme |
| Ekranı yukarı kaydırma | Zıplama |
| `<` / `>` / `^` düğmeleri | Şerit / zıplama |
| Sağ üstteki **❚❚** düğmesi | Duraklat |
| Menü düğmeleri | Oyna, Zorluk, Top, Ayarlar, Çıkış |

- Titreşim, Ayarlar'dan açılıp kapatılabilir; ses/müzik seviyeleri de Ayarlar'dan yönetilir.
- Hızlı sağ-sol kaydırma topu savurur; savrulan top yoldan düşebilir.

## Oyun Sistemleri

- **Hareket:** 3 şerit, kademeli hız (zorluğa göre 7→18 / 8→24 / 9.5→30 m/s); zıplama ~2,7 m.
- **Pist:** 20 m modüler segmentler, sürekli eğrilikli (sinüzoidal) oval virajlar; 8 oyun deseni
  (tam bariyer, tek şerit blok, boşluk, boş şeritli duvar, hareketli blok, çift blok, zigzag elmas).
  1000 m'de ZAFER kapısı → isterseniz Sonsuz Mod'da devam.
- **Zorluk:** Kolay / Normal / Zor — ana menüdeki düğmeden popup ile seçilir (hız, engel sıklığı ve skor çarpanı ×1 / ×1,5 / ×2).
- **Top kaplamaları:** Gökkuşağı, Ateş, Galaksi, Altın — ana menüdeki düğmeden popup ile seçilir.
- **Kayıtlar:** Ayarlar, zorluk, top kaplaması, oyuncu adı, en iyi skor/mesafe/zafer sayısı `PlayerPrefs` ile saklanır.
- **Ses:** `Resources/Audio/` altındaki WAV'lar (7 SFX + döngülü müzik); Ayarlar'dan aç/kapa ve seviye.
- **Görsel geri bildirim:** İz/parıltı/çarpışma parçacıkları, kamera shake + hıza bağlı FOV, biyom renk geçişleri.

## Klasör Yapısı

```text
Assets/RollingSky/
  Scripts/                 RollingSkyBootstrap, PlayerBall, TrackGenerator,
                           CameraFollow, Coin, ObstacleBlock, MenuUI, UiFactory,
                           GameManager, RollingSkySettings, RollingSkySave, RollingSkyAudio
  Scripts/Editor/          RollingSkySceneBuilder, RollingSkyBuildFixer
  Resources/Audio/         click/jump/coin/crash/land/victory/gameover/music_loop (WAV)
  Resources/Textures/      ball/floor/hazard + fire/galaxy/gold kaplama dokuları (PNG)
  Resources/Fonts/         Arial.ttf (gömülü)
  Scenes/                  RollingSkyMain.unity
  RollingSky-Kurulum.md    ayrıntılı kurulum notu
```

## Notlar

- Bu proje Godot sürümünden Unity'ye taşındı; Godot sürümü ve kanıt arşivi
  `Varsayılan Proje\rolling-sky-godot\` ve `kanit_arsivi\` altındadır.
- Editörde **Çıkış** düğmesi gerçek çıkış yapmaz (Unity kısıtı); gerçek oyunda/APK'da çalışır.
  Editörde onay panelinden sonra Play'i durdurmanız gerekir.
