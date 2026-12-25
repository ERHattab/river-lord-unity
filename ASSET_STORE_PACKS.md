# River Lord — Seçilmiş Unity Asset Store Paket Listesi

*Last Asylum*, *Whiteout Survival* ve *Kingshot* çizgisindeki sıcak, parlak, okunaklı mobil strateji-RPG görünümünü sıfırdan 3D modelci tutmadan yakalamak için tüm köyün, kahramanların ve efektlerin **tek bir stilize sanat dilinde** olması şarttır. Aşağıdaki paketler birbiriyle görsel olarak uyumlu seçilmiştir.

---

## A. Ücretsiz Başlangıç Paketleri (0 $ — İlk Gün Kurulabilir)

| Paket Adı | Neyi Değiştirir? | Maliyet | Neden Bu Paket? |
| :--- | :--- | :---: | :--- |
| **Mixamo (Adobe)** | Tüm kahraman ve düşman yürüme, koşma, kılıç sallama, ok atma, sevinme animasyonları | **Ücretsiz** | Humanoid rig ile Unity'ye 2 dakikada aktarılır; ara sahnelerdeki koşma/dönme animasyonlarını anında pürüzsüzleştirir. |
| **KayKit — Medieval Hexagon & Adventurers** | İlk stilize köy binaları, karakter prototipleri ve prop'lar | **Ücretsiz** | Sıcak, temiz, düşük poligonlu mobil dostu stilize geometri; 60 FPS garantisi. |
| **Cartoon FX Remaster Free (Jean Moreno)** | İnşaat bitiş ışık sütunu, kılıç darbesi, su sıçraması, altın toplama efektleri | **Ücretsiz** | Mobil URP ile tam uyumlu, göze çok şık gelen stilize parçacık efektleri. |
| **Stylized Water (URP Free / Shader Graph)** | Büyük Nehir'in dalgalı, kıyı köpüklü, güneş parıltılı akışı | **Ücretsiz** | Nehir kuruyken çamur, baraj yıkılınca turkuaz akan suya geçişte büyük görsel sıçrama sağlar. |

---

## B. Stüdyo Seviyesi Ücretli Paketler (Tek Seferlik — İndirimde ~100–220 $)

> **Not:** Unity Asset Store sık sık %50 indirim yapar. Hiçbirini acil alma; önce ücretsiz paketlerle sahneyi oturtup indirimde seçerek almak en verimli yoldur.

| Paket Adı | Neyi Değiştirir? | Yaklaşık Fiyat | Neden River Lord'a Tam Uyar? |
| :--- | :--- | :---: | :--- |
| **Synty — POLYGON Fantasy Kingdom** | Tüm köy binaları (Kuyu, Değirmen, Taş Bendi, Gözcü Kulesi, Kale, Köprüler, Pazar, Çitler) + 5 görsel kademe | ~50–70 $ *(indirimde ~30 $)* | Piyasadaki en tutarlı sıcak fantastik köy seti. Binaların Sv.1 → Sv.100 evrimini tek sanat diliyle kurmamızı sağlar. |
| **Synty — POLYGON Fantasy Heroes** | 6 ana kahraman (Rowan, Lina, Bram, Sera, Alparslan, Elara), köylüler ve Kara Baraj askerleri | ~40–60 $ *(indirimde ~25 $)* | Fantasy Kingdom ile birebir aynı renk paleti ve oranlara sahip; Mixamo animasyonlarıyla doğrudan çalışır. |
| **Epic Toon FX (Archanor VFX)** | Dev Boss kırmızı AoE halkaları, seviye atlama altın sütunları, demirhane kıvılcımları, büyü ve iyileştirme efektleri | ~35 $ *(indirimde ~18 $)* | Mobil strateji oyunlarında en çok kullanılan yüksek kaliteli VFX kütüphanesi; URP uyumlu. |
| **GUI PRO Kit — Fantasy RPG (Layer Lab)** | En ufak butondan kahraman kartına, bina yükseltme kartından diyalog çerçevesine, Nehir Yolu pasına kadar tüm 2D arayüz | ~30–40 $ *(indirimde ~20 $)* | *Last Asylum* / *Whiteout Survival* seviyesinde altın çerçeveli, cilalı mobil RPG arayüz kalitesi verir. |
| **Stylized Water 2 (Staggart Creations)** | Büyük Nehir ve Yukarı Baraj şelalesi için üst düzey mobil URP su shader'ı | ~30 $ *(indirimde ~15 $)* | Oyunun imzası olan Büyük Nehir'i tek başına AAA mobil kalitesine çıkarır. |

---

## C. Özel İkonik 3D Modeller (Opsiyonel — Sadece 1 Aylık ~20 $)

Hazır paketlerde bulunmayan, sadece **River Lord**'a özgü:
- **Büyük Nehir Ocağı Anıtı**
- **Kaynak Bekçisi (Dev Baraj Boss'u)**
- **Kara Baraj Lordu ve Kıyı Sancakları**

için **Meshy Pro** veya **Tripo3D**'yi sadece bu 4–5 özel modeli üretip Blender'da temizleyeceğimiz **tek bir ay** açıp iş bitince kapatmak yeterlidir.

---

## Projeye Nasıl Bağlanır?

Paketleri projeye eklediğinde tek yapman gereken, `Assets/_Project/Data/Buildings/` altındaki 5 bina dosyasının **Tier Prefabs (0..4)** alanlarına ilgili 3D prefab'ları sürükleyip bırakmak — `BuildingManager.cs` bina seviye atladıkça (Sv.10 / Sv.25 / Sv.50 / Sv.80) prefab'ları otomatik değiştirir!
