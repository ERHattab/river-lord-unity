# River Lord — Unity 6 (URP) Kurulum ve Başlangıç Kılavuzu

Bu klasör (`river-lord-unity`), akşam bilgisayarına **Unity 6 Personal** kurduğunda tek tıkla açıp oynayabileceğin stüdyo seviyesi **River Lord** başlangıç projesidir. Tüm çekirdek C# sistemleri, 1 yıllık 24–48 saatlik ekonomi eğrisi, kademeli açılan harita, 3D ara sahne yönetmeni, *Last Asylum* tarzı açılış paket yükleme ekranı, gerçek kahraman portrelerin ve remaster ses dosyaların projeye hazır olarak yerleştirildi.

---

## 1. Unity Hub ve Unity 6 LTS Kurulumu (Ücretsiz)

1. [unity.com/download](https://unity.com/download) adresinden **Unity Hub**'ı indirip kur.
2. Unity Hub'da ücretsiz bir Unity hesabı aç (yıllık 200.000 $ gelire kadar **Unity 6 Personal** tamamen ücretsizdir).
3. Sol menüden **Installs → Install Editor** yoluna gir ve **Unity 6 (6000.0.x LTS)** sürümünü seç.
4. Modül seçim ekranında şunları mutlaka işaretle:
   - **Android Build Support**
     - **OpenJDK**
     - **Android SDK & NDK Tools**
   - *(Mac kullanıyorsan ileride iOS için)* **iOS Build Support**
5. Kurulumun bitmesini bekle.

---

## 2. Projeyi Açma

1. Bu klasörü (`/workspace/river-lord-unity` veya ortak GitHub repomuzdan çektiğin klasörü) bilgisayarına al.
2. **Unity Hub → Projects → Add → Add project from disk** seçeneğine tıkla ve `river-lord-unity` klasörünü seç.
3. Projeyi **Unity 6 (6000.0.x LTS)** ile aç.
   - İlk açılışta Unity, `Packages/manifest.json` içindeki URP, Cinemachine, Input System, AI Navigation ve Addressables paketlerini otomatik indirecektir (yaklaşık 2–4 dakika sürer).

---

## 3. Tek Tıkla Sahne ve Veri Kurulumu

Proje açılıp derleme bittiğinde:

1. Üst menüden **River Lord → Setup Project (One-Click)** seçeneğine tıkla.
2. Bu araç saniyeler içinde şunları otomatik oluşturur:
   - **5 Bina ScriptableObject'i:** Temiz Su Kuyusu, Ateş & Balıkçı Kampı, Su Değirmeni & Ocak, Taş Nehir Bendi, Gözcü Kulesi
   - **6 Kahraman ScriptableObject'i:** Rowan, Lina, Bram, Sera, Alparslan, Elara *(gerçek portrelerinle bağlı)*
   - **9 İmparatorluk Araştırması:** Ekonomi, Savaş, İnşa & Bilim dalları (48 saate kadar ölçeklenen sayaçlarla)
   - **4 Açılış 3D Ara Sahnesi:** Nehrin Andı, İlk Pınar, Vadi Pusu Çekiliyor, Kaynak Bekçisi
   - **Oynanabilir `Boot.unity` Sahnesi:** *Last Asylum* tarzı açılış paket yükleyici, MB ilerleme çubuğu ve dönen Türkçe ipuçları
   - **Oynanabilir `Village.unity` Sahnesi:** Sıcak güneş ışığı, nehir, 5 bina ve 3D inşaat iskeleleri, 4 kademeli açılan bölge pusu, 3D ara sahne aktörleri, parlayan zemin rehber izi, 12 gerçek ses dosyası ve kraliyet HUD'u
   - **Build Settings** otomatik olarak `Boot → Village` sırasıyla ayarlanır.

---

## 4. Hemen Test Et (Play)

1. Üst ortadaki **▶ Play** tuşuna bas.
2. `Village` sahnesinde anında çalışan kaynak üretimini, HUD'u ve sistemleri görebilirsin.
3. Açılış yükleme ekranından başlamak için `Assets/_Project/Scenes/Boot.unity` sahnesini açıp **▶ Play** tuşuna bas — paket indirme barı dolduktan sonra köye otomatik geçer.

---

## 5. Android APK / Play Store AAB Çıktısı Alma (`targetSdk 36`, `minSdk 24`)

1. **File → Build Profiles** (Unity 6) penceresini aç ve **Android** platformunu seçip **Switch Platform** de.
2. **Player Settings → Other Settings** altında:
   - **Package Name:** `com.vaddo.riverlord` (veya Play Console'daki mevcut paket adın)
   - **Minimum API Level:** **Android 7.0 (API level 24)**
   - **Target API Level:** **API level 36** (veya yüklü en yüksek kararlı SDK)
   - **Scripting Backend:** **IL2CPP**
   - **Target Architectures:** **ARM64** (Play Store zorunlu)
3. **Publishing Settings** altında kendi `.keystore` dosyanı ve parolanı seç.
4. Telefon testi için **Build** (APK), Google Play yüklemesi için **Build App Bundle (Google Play)** kutusunu işaretleyip **Build** (.aab) al.

---

## 6. Ortak GitHub Akışı

Bu klasör `.gitignore` ile hazır geliyor (`Library/`, `Temp/`, `Builds/` repoya gitmez). Projeyi GitHub'a bağladığımızda tüm yeni C# sistemlerini, 3D sahneleri, senaryoyu ve UI güncellemelerini ben doğrudan repoya işlerim; sen PC'nde `git pull` yapıp Unity'de tek tıkla derlersin.


---

## 7. Stüdyo Sanat Paketi

Sağlık Kuşu'nun hazırladığı paket projeye kopyalandı:

- `Assets/RiverLordArt/` — 98 dosya (3D modeller, portreler, HUD ikonları, 9:16 açılış görseli, uygulama ikonu, sesler)
- `Assets/RiverLordArt/MANIFEST.json`

**River Lord → Setup Project (One-Click)** çalışınca:

- `Boot.unity` tam ekran arka plan olarak `Assets/RiverLordArt/UI/Splash/keyart_splash_9x16.jpg` görselini, ilerleme çubuğunun arkasında gösterir.
- `Village.unity` HUD'u 9 şeffaf ikonu bağlar: altın, su, elmas, güç, demirhane, hızlandırma, çağrı, Nehir Yolu ve sancak.
- Kaynak Bekçisi portresi `Assets/RiverLordArt/Portraits/NPCs/boss.jpg` olarak ara sahneye ve HUD'a bağlanır.
- `Assets/RiverLordArt/Store/app_icon_1024.png` varsayılan uygulama ikonu olur.
- GLB modellerinin Unity'de açılması için `com.unity.cloud.gltfast` paketi manifest'e eklendi; ilk açılışta otomatik iner.

---

## 8. M1 MacBook 8 GB için Hafif URP Ayarı

8 GB RAM'de Unity 6 + URP rahat çalışsın diye kurulum, düşük bellek kalite ayarını kendisi uygular. İstersen üst menüden ayrıca **River Lord → Apply Low-RAM Mobile Quality (M1 8 GB)** seçeneğine de tıklayabilirsin.

Bu ayar şunları yapar:

- Render Scale **0.75** (ekran biraz daha hafif çizilir, bellek ve GPU yükü düşer)
- MSAA kapalı
- HDR kapalı
- Gölgeler sert ve kısa (mesafe 28)
- Dokular yarım çözünürlükte (`globalTextureMipmapLimit = 1`)
- LOD bias 0.7, gerçek zamanlı yansıma probları kapalı

Elle kontrol etmek istersen:

1. **Edit → Project Settings → Quality** içinde aktif seviyeyi düşük tut.
2. URP Asset üzerinde **Render Scale** değerini 0.7–0.8 yap, **Anti Aliasing (MSAA)** değerini Disabled bırak.
3. Chrome, video ve diğer ağır uygulamaları Unity açıkken kapat. İlk içe aktarma bitene kadar Play'e basma.
4. Sahne görünümünde gereksiz yüksek çözünürlüklü önizleme kullanma; Game görünümünü 9:16 telefon oranında tut.
