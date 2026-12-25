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
   - **6 Bina ScriptableObject'i:** Beylik Konağı / Ocak, Nehir Balıkhanesi & İskele, Kereste Atölyesi, Taş Ocağı, Gözetleme Kulesi, Demirci Ocağı
   - **6 Kahraman ScriptableObject'i:** Rowan, Lina, Bram, Sera, Alparslan, Elara *(gerçek portrelerinle bağlı)*
   - **9 İmparatorluk Araştırması:** Ekonomi, Savaş, İnşa & Bilim dalları (erken saniyeler, geç 24–48 saat)
   - **4 Açılış 3D Ara Sahnesi** + canlı vadi açılış sinematiği (`Atla` ile geçilebilir)
   - **RiverLord/Water** URP su shader'ı, sanat kataloğu (`Assets/_Project/Art/` gelince otomatik override)
   - **Oynanabilir `Boot.unity` ve `Village.unity`:** Play Mode vadide heykelli nehir, çok parçalı binalar, silahlı karakterler, atlar, yaşayan köy ve boss karşılaşması kurar
   - **Build Settings** otomatik olarak `Boot → Village` sırasıyla ayarlanır.

---

## 4. Hemen Test Et (Play)

Ender için 2 adım:

1. Terminalde: `git pull`
2. Unity 6.7 LTS (`6000.7.1f1`) ile projeyi aç, derleme bitsin, **River Lord → Setup Project (One-Click)** çalıştır, sonra **▶ Play**.

İlk açılışta canlı vadide akın sinematiği başlar. **Atla** ile geçebilir, HUD'daki **Sinematik** ile yeniden izleyebilirsin. Görev şeridi 1. dakikadan itibaren yolu gösterir; şeride dokununca kamera hedefe gider. Binalara, kahramanlara ve **Güç** tuşuna dokun — boss aşamalarında çok evreli savaş açılır.

### Yeni stüdyo sistemlerini Play Mode'da dene

1. **Boot** sahnesinden Play: Addressables kataloğu yoksa yerel varlık fallback'i çalışır, MB çubuğu dolar, köye geçilir. **Duraklat / Sürdür / Yeniden Dene** ölü tuş değildir.
2. Açılış yağmasından sonra görev şeridi **Beylik Konağı'nı yükselt** der. Erken inşaat 3–15 sn sürer.
3. İskele, değirmen, demirci, kule yükseldikçe Çağ II sinematikleri ve Bram / Sera / Alparslan / Elara katılım görevleri açılır.
4. **Mağaza** yerel deneme kasasıyla SKU'ları verir (`com.unity.purchasing` açılınca Google Play Billing'e geçer). **Nehir Pass** paneli ücretsiz/premium ödül alır.
5. `axe_raider.glb` şu an çift başlı balta olduğu için akıncı olarak yüzen balta doğmaz; savaşçı/prosedürel insan yedeklenir.
6. `Assets/_Project/Art/` klasörüne dokunulmadı. One-Click Setup hâlâ **River Lord → Setup Project (One-Click)**.

### Köy HUD, kahraman ve canlı etkinlikler

1. Play Mode dikey HUD açılır: enerji, savaş gücü, tahıl/kereste/taş, **Mağaza**, VIP, inşaat sırası, Kahraman, Posta, Çanta, Yıldızlar.
2. Görev şeridine dokun: bitmediyse kamera hedefe gider; bittiyse ödül alınır ve sonraki görev gelir. Kısa süre bekleyince işaret eden el ve nabız halkası şeridi gösterir.
3. 3D binaya dokun: **Ayrıntılar / Yükselt / Köylüler**. Yükseltme bitince Lord EXP ve savaş gücü gelir.
4. Sol alttaki çekiç inşa çekmecesini açar. Kart seçince yeşil elmas zemin ve **✕ İptal / ✓ Tamam** çıkar.
5. Sağ ray: **İlk Yükleme**, **Değerli Etkinlik**, **Özel Etkinlik (Nehir Şafağı)**, **Nehir Yolu**.
6. Kahraman kartına dokun: Özellikler / Yıldızlar / Beceri. **Kahraman Edin** bilet veya elmas harcar.

### Yokluk, günlük giriş, ayarlar ve dünya haritası

1. Sol üst Lord çerçevesine dokun: **Ayarlar**. Lord seviyesi / EXP çubuğu, ad değiştirme, Müzik / Efekt / Titreşim, grafik Düşük-Orta-Yüksek, **Sinematikleri Yeniden İzle**.
2. Ayarlar içindeki **Yokluğu Dene (10 dk)** **Yokluğunda Kazanılanlar** penceresini açar. Kalem kalem Tahıl / Kereste / Taş / Altın ve biten işler görünür; yeşil **Topla** kasaya yazar.
3. Sağ raydaki **Günlük Giriş** 7 günlük seriyi ve 7/14/21/30 mühürlerini açar. Alınmamışsa günde bir kez kendiliğinden gelir.
4. Sağ alttaki **Dünya** vadi haritasını açar. Sisli bölgeler vadi genişledikçe açılır. Düğüme dokun, birlik gücünü önerilen güçle karşılaştır, **Birliği Gönder**. Yürüyüş ve savaş UTC sayacıyla işler; **Savaş Raporu** Posta'ya düşer.
5. Haritadaki **Fermanlar**: İmar (+%20 inşaat), Bereket (+%25 üretim), Sefer (+%15 saldırı). 30 dk sürer, ardından soğuma başlar.
6. `Assets/_Project/Art/` klasörüne dokunulmadı. One-Click Setup hâlâ **River Lord → Setup Project (One-Click)**.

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
