# Rolling Sky — Unity Sürümü (My project (2))

Bu klasör, Godot sürümündeki Rolling Sky oyununun Unity 6 / URP karşılığıdır.
Tüm dosyalar bu proje içindedir: `Assets/RollingSky/`.

## Kurulum (1 adım)

1. Unity üst menüsünden **Rolling Sky > Sahneyi Kur** seçin.
   - `Assets/RollingSky/Scenes/RollingSkyMain.unity` sahnesi oluşur,
     Build Settings'e eklenir ve editörde açılır.
2. **Play** düğmesine basın. Splash → Ana Menü → Oyna akışı başlar.

Alternatif: Boş bir sahneye `RollingSkyBootstrap` bileşeni eklenmiş bir
GameObject koyup Play'e basmak da aynı şekilde çalışır (dünya kodla kurulur).

## Kontroller

| Girdi | İş |
|---|---|
| `A` / `←` | Sol şerit |
| `D` / `→` | Sağ şerit |
| `SPACE` / `W` / `↑` | Zıplama |
| `ESC` / `P` | Duraklat |
| `R` | Yeniden başlat |
| Fare/dokunmatik sürükleme | Şerit / yukarı zıplama |
| Ekran düğmeleri | Mobil kontroller (`<`, `>`, `^`, pause) |

## Yapı

```text
Assets/RollingSky/
  Scripts/                 RollingSkyBootstrap, PlayerBall, TrackGenerator,
                           CameraFollow, Coin, ObstacleBlock, MenuUI, UiFactory,
                           GameManager, RollingSkySettings, RollingSkySave, RollingSkyAudio
  Scripts/Editor/          RollingSkySceneBuilder (Rolling Sky > Sahneyi Kur menüsü)
  Resources/Audio/         click/jump/coin/crash/land/victory/gameover/music_loop (WAV)
  Resources/Textures/      ball/floor/hazard dokuları (PNG)
  Scenes/                  RollingSkyMain.unity (menüden kurulur)
```

## Sistemler

- **Hareket:** 3 şerit, kademeli hız 8→24 m/s; zıplama hızı 10, yerçekimi 27.
- **Pist:** 20 m modüler segmentler; 8 oyun deseni; 1000 m'de ZAFER kapısı → Sonsuz Mod.
- **Kayıtlar:** Ayarlar ve yüksek skor/oyuncu adı `PlayerPrefs` ile saklanır.
- **Ses:** Resources altındaki WAV'lar; Music/SFX ayrı kanallardan, Ayarlar'dan yönetilir.
- **Görsel geri bildirim:** iz/parıltı/çarpışma parçacıkları, kamera shake + FOV,
  biyom renk geçişleri (gök/sis/ışık).

## APK için (sonraki adım)

Build Settings'e sahne eklendikten sonra **File > Build Settings > Android**
ile APK üretilebilir (SDK + export şablonları kuruluysa). Proje Unity 6,
URP ve Input System kullanır; yatay yön ve dokunmatik kontroller hazırdır.
