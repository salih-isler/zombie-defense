# Geliştirme Planı

25 Aralık 2026. `OYUN_PLANI.md` (sürüm 0.7) **ne** yapılacağını söyler; bu dosya **nasıl ve hangi sırayla** kodlanacağını söyler. `§` işareti OYUN_PLANI bölümünü gösterir.

- [0. Şu anki durum](#0-şu-anki-durum)
- [1. Önce düzeltilmesi gerekenler](#1-önce-düzeltilmesi-gerekenler)
- [2. Planda eksik olan sayılar](#2-planda-eksik-olan-sayılar)
- [3. Teknik temel](#3-teknik-temel)
- [4. Aşamalar ve görevler](#4-aşamalar-ve-görevler)
- [5. Bölüm → kod → aşama haritası](#5-bölüm--kod--aşama-haritası)
- [6. Kurulum durumu](#6-kurulum-durumu)
- [7. Çalışma biçimi](#7-çalışma-biçimi)

---

## 0. Şu anki durum

25 Aralık 2026. Bölüm 1'deki D1-D8 düzeltmeleri **onaylandı**.

| Aşama | Kurallar (testli) | Unity tarafı |
|---|---|---|
| 0 İskelet | ✅ | Yazıldı, derleniyor; **editörde ve telefonda hiç çalıştırılmadı** |
| 1 Sürü | ✅ | Yazıldı; model ve VAT yerine geçici, kodla sallanan kutu zombi var. 15 dk ölçüm modu hazır |
| 2 Kahraman ve ateş | ✅ | Yazıldı; kodla canlanan geçici model. Ses yok |
| 3 Kaynak | ✅ | Yazıldı; geçici görünüş |
| 4 Gece-gündüz | ✅ | Yazıldı; nöbet yeri, karakter seçilip yere dokunularak değişiyor |
| 5 ve sonrası | Başlanmadı (Aşama 4 karar noktası bekleniyor) | |

Unity lisansı açılmadığı için Unity kodu yalnız editörün gerçek kütüphanelerine karşı **derlenerek** denetlendi. Gölgelendiriciler, sahne kurulumu ve APK henüz sınanmadı.

**27 Aralık:** Toplama süreleri oyuncunun isteğiyle yarıya indi, madenler artık tükenir ve her sabah yenilenir. Güncel günlük miktarlar OYUN_PLANI §2.5 tablosundadır.

**Gün uzunluğu:** Gündüz 6 dakika (340 sn + 20 sn alacakaranlık), gece 4 dakika; oyun saati bunu 24 saat gösterir. Toplama süreleri de yarıya indiği için günlük kazanç ilk plandaki düzeydedir. Gece üç saldırıya bölününce kolaylaşan oyun, 6. geceden sonra gece başına %15 artan zombi canıyla dengelendi (`ToughPerNight`). Önceki 10 dakikalık gündüzde: Günlük kazanç aynı kalsın diye `balance.json`'daki toplama süreleri uzatıldı, alet hızları 1 / 1,25 / 1,5 / 1,75 oldu; OYUN_PLANI §2.5'teki saniyeler eskidir, günlük miktarlar geçerlidir. Oyuncu 1x, 2x, 5x, 10x hız seçer; gece 1x başlar.

**Ev yerine kamp (27 Aralık, oyuncunun isteği):** Ev kalktı; ortada tel örgülü, içinde yalnız çadırlar olan bir kamp var. Belgenin aşağısında "ev" ve "çatı" geçen yerler kamp ve nöbet yeri diye okunur. Kahraman `Hero.Post` noktasında nöbet tutar, `World.SetPost` ile içeride ya da dışarıda seçilir; telin dışındaki kahraman saldırıya açıktır (`World.Exposed`). Alet üretimi alet tezgâhı ister, depo yeri kurulan depolarla artar (`balance.json` içindeki `Buildings`). İnşa paneli sağdadır, yapı sürüklenip bırakılır (`Hud.Build.cs`, `BuildController`). Evli sürümün kayıtları açılır.

**Tek kapı:** Tel örgünün doğu yanının ortasında (`World.Door`). Herkes oradan girip çıkar, önüne yapı kurulamaz.

**Lisans açılınca ilk iş:** `ProjectSetup.Run` ile sahneyi kurmak, `ApkBuilder.Build` ile APK üretmek.

**Denge robotunun bulduğu** (`Tests/Balance`; 12 gece, 12 oyun, kule yok)

- İlk ayarla ilk 10 gece sursuz bile hasarsız geçiliyordu. Zombilerin sahneye giriş süresi kısaltıldı (8 sn + gece başına 0,4 sn). Ev artık 9. geceden sonra hasar alıyor, 11-12. gecelerde bazen kaybediliyor.
- **Açık sorun: 8. geceye kadar oyun hâlâ kolay ve ahşap sur belirgin fark yaratmıyor.** Robot surlu ve sursuz benzer sonuç alıyor. Robot suru yükseltmiyor ve hedef seçmiyor, bu yüzden son karar oynayarak verilmeli. Denenecek ilk ayarlar: zombi hasarı, ahşap sur canı, tabanca menzili.

**Yorumladığım yerler:** Zengin damar birikir (her 5 gecede 2,2 kat, sonra 4,8 kat). Ağaçta 20 odun vardır ve 2 günde büyür. Yaralı tek kahraman hem yarı hızda yürür hem yarı hızda çalışır.

---

## 1. Önce düzeltilmesi gerekenler

Plandaki tabloları hesapla sınadım. Tablolar genel olarak tutuyor: gece sayıları, seviye eğrisi, elmas dengesi ve toplama hızları birbiriyle uyumlu. Aşağıdakiler ise olduğu gibi kodlanırsa sorun çıkarır.

| # | Sorun | Neden sorun | Önerim |
|---|---|---|---|
| **D1** | **Çevrimdışı kazanç ekonomiyi bozar** (§4.3) | 4 saat x %10 = 1.440 sn, yani **12 günlük toplama**. Altındaki bir kahraman ~134 altın getirir; oysa reklamsız oyuncunun 5. geceye kadarki *toplam* altını 108 | Üst sınır: 4 saatte en çok **1 oyun günlük** toplama. Reklamla 2 gün |
| **D2** | **Zayıf telefonda son geceler çok uzar** (§5.4) | 30. gecede ~2.550 zombi var. Zombinin menzile yürümesi ~21 sn sürdüğü için 250 sınırıyla gece en az ~210 sn, 500 ile ~105 sn, 1.000 ile ~53 sn sürer. Zorluk telefona göre değişir | Sınır aşılacaksa zombiler birleşir: 1 zombi = 2 kat can, altın ve XP, biraz daha iri. Toplam aynı kalır |
| **D3** | **Pompalı zırhlıya karşı işe yaramaz** (§2.4, §2.8) | Zırh her vuruştan sabit miktar düşerse 5 hasarlık saçmalar sıfırlanır; plan ise pompalıyı zırhlıya çözüm gösteriyor | Zırh, bir atışın aynı hedefe **toplam** hasarından düşülür. Alev zırhı yok sayar |
| **D4** | **Oyuncu seviyesi 8 tabloda yok** (§2.14) | 7'den 9'a atlıyor | 8. seviye: **386 XP**, 5 karakter, 3 kule, 8 tuzak. Eğriye tam oturuyor (artış her seviyede 1,5 kat) |
| **D5** | **Kaybedilen geceden sonra ne olacağı belirsiz** (§2.4) | "Aynı gece tekrar" gündüzsüz olursa malzemesi biten oyuncu kilitlenir | Yeni bir gündüz oynanır, gece numarası artmaz, ev %50 canla başlar |
| **D6** | **Günlük görevler tanımsız** (§4.2) | Ücretsiz elmasın ana kaynağı ama hiçbir görev yazılmamış | Her gerçek gün havuzdan 3 görev, her biri 5 elmas ("60 zombi öldür", "50 odun topla", "1 araştırma bitir"...) |
| **D7** | **Tezgâh aşama bedelleri yok** (§2.12) | Aşama yükseltmenin fiyatı yazmıyor | 2: 60 odun, 40 taş, 15 demir. 3: 120 odun, 80 taş, 50 demir. 4: 200 odun, 150 taş, 120 demir |
| **D8** | **İlk gece ~21 saniye boş geçer** | Zombi 47 m'de çıkıyor, tabanca 16 m'den vuruyor | 1-3. geceler çıkış uzaklığı 30 m |

Bilerek dokunmadıklarım:

- "Her şey ~73.000 altın" hesabı 5 kahraman ve her taretten 2 adet için doğru. 6 kahraman ve 8 ağır top yaklaşık 138.000 tutar; ikisi de olabilir, yalnız bilinsin.
- 48 parça ahşap sur (144 odun) 1. seviye depoya (120) sığmaz. Bu iyi: oyuncu önce sağ tarafı kapatır.
- Ev (50, 60) noktasında olmalı. Harita ancak böyle hem batıda 45-50 m zombi çıkışına hem 70 m kuzeybatıdaki Mucit'e hem 95 m güneydoğudaki Okçu'ya yetiyor.

---

## 2. Planda eksik olan sayılar

Bunlar **ilk değerlerdir**. Hepsi JSON'da duracak; Aşama 4 ve 5'te oynayarak ve simülasyonla ayarlanacak.

**Kahraman**

| Değer | İlk ayar |
|---|---|
| Can | 100 (Pompalı 130, Mucit 80) |
| Hız | 4 m/sn (95 m = 24 sn ile uyumlu). Yüklüyken de aynı; adımın kısalması yalnız görüntü |
| Tur başına indirme/yön değiştirme | 1,5 sn (§2.5 tablosunu en çok ~%8 sapmayla veriyor) |
| Şarjör değiştirme | Tabancalı 1,5 sn |
| Sersemletme / alan | Sapan 0,6 sn; Taş 1,8 m yarıçap, 1 m itme |

**Zombi**

| Tür | Vuruş hasarı | Aralık | Not |
|---|---|---|---|
| Yürüyen | 5 | 1,0 sn | |
| Koşan | 4 | 0,8 sn | |
| Zıplayan | 6 | 1,0 sn | Atlama 0,5 sn çömelme + 0,8 sn uçuş |
| Tüküren | 10 | 3,0 sn | 1,5 m leke, düşeceği yer 1 sn önce işaretli |
| Zırhlı | 12 | 1,5 sn | Her atıştan 6 hasar düşer, en az %25'i geçer |
| Boss | 60 | 2,0 sn | Hız 1,0 m/sn; ayrıntı boss tasarımında |

**Taret ve tuzak**

| Taret | Menzil | | Tuzak | Etki |
|---|---|---|---|---|
| Makineli | 14 m | | Dikenli zemin | Geçişte 15 hasar |
| Arbalet | 18 m, 4 zombi deler | | Patlayıcı varil | 3 m içinde 120 hasar |
| Alev | 6 m, 60° koni | | Ayı kapanı | 5 sn (boss 2 sn) |
| Ağır top | 20 m, 2,5 m alan | | Katran çukuru | 2 m yarıçap, %50 yavaşlatma |

**Öncelik kuralı:** Bir şey birden çok koşula bağlıysa (ilk gece, oyuncu seviyesi, araştırma) **hepsi** sağlanmalı.

---

## 3. Teknik temel

### 3.1 Değişen varsayım

§3 "Unity'yi buradaki ortamda çalıştıramıyorum" diyordu. Artık senin bilgisayarında çalışıyorum. Unity kurulup lisans açılınca projeyi **komut satırından derleyebilir, testleri çalıştırabilir, APK üretebilirim**. Sana kalan: telefonda his, FPS ve ısınma denemesi. Kuralları saf C#'ta tutma kararı yine geçerli; testler Unity'yi beklemeden saniyeler içinde koşar.

### 3.2 Sürümler

| Parça | Seçim | Not |
|---|---|---|
| Unity | **6000.7.1f1 LTS** | 17 Aralık 2026 yaması |
| Dil | C# 9, .NET Standard 2.1 | `Sim` testte de aynı dil sürümüne kilitlenir |
| Android | En az **API 26**, hedef **API 36**, ARM64, IL2CPP | Unity 6.7 en az 26 ister; Google Play 31 Ağustos 2026'dan beri 36 istiyor |
| Giriş | Input System | 6.7'de çekirdek paket |
| Arayüz | UI Toolkit | Can çubuğu gibi dünyaya bağlı şeyler ayrı çizilir |
| JSON | Newtonsoft (`com.unity.nuget.newtonsoft-json`) | Testte aynı kütüphanenin NuGet sürümü |
| Isınma | Adaptive Performance | Desteklemeyen telefonda kare süresine bakılır |
| Reklam | `com.google.ads.mobile` 11.8.0 | Aşama 6'da, o günkü sürümle |

### 3.3 Klasör ve derleme birimleri

```
Zombie defense/              ← Unity projesinin kökü
├─ Assets/Game/
│  ├─ Sim/       Game.Sim       UnityEngine yok (noEngineReferences)
│  ├─ SimJobs/   Game.SimJobs   Sim çekirdeklerini Burst işine saran ince katman
│  ├─ View/      Game.View      çizim, kamera, efekt, kahraman görüntüsü
│  ├─ UI/        Game.UI
│  ├─ Ads/       Game.Ads
│  ├─ Platform/  Game.Platform  kayıt, kalite, ısınma, titreşim
│  ├─ App/       Game.App       açılış, bağlama, oyun döngüsü
│  └─ Editor/    Game.Editor    sahne kurucu, VAT pişirici, APK üretici
├─ Assets/Data/  *.json
├─ Assets/Art/
├─ Packages/  ProjectSettings/
├─ Tests/
│  ├─ Sim.Tests/      xUnit; Sim kaynaklarını doğrudan derler
│  └─ Balance/        30 geceyi oynatan konsol programı
└─ OYUN_PLANI.md, GELISTIRME_PLANI.md
```

Bağımlılık tek yönlü: `App → UI/View/Ads/Platform → Sim`. `Sim` hiçbirini tanımaz.

### 3.4 Temel kurallar

1. **Komut girer, olay çıkar.** Arayüz `Sim`'i doğrudan değiştirmez, komut yollar (`AssignJob`, `PlaceWall`, `BuyUpgrade`, `RecallAll`...). `Sim` olay yayınlar (`ZombieDied`, `CoinDropped`, `LevelUp`...). Test, kayıt ve denge robotu aynı kapıyı kullanır.
2. **30 adım/sn sabit.** Görüntü son iki adım arasını yumuşatır.
3. **Aynı tohum, aynı sonuç.** Tek ve kendi yazdığımız rastgele üreteç; `Sim` içinde saat veya `UnityEngine.Random` yok.
4. **Oyun sırasında bellek ayrılmaz.** Zombi, mermi, para ve asit sabit boy dizilerde; silme "sonuncuyla yer değiştir" yöntemiyle.
5. **Sayılar kodda değil JSON'da.** Açılışta doğrulanır; hatalı değer anlaşılır mesajla durdurur.
6. **Ağır döngüler** (ızgara, akış alanı, itişme, hareket) ham bellek alan statik fonksiyonlardır; testte düz, telefonda Burst ile çalışır.
7. **Kayıt sürümlüdür:** geçici dosyaya yaz, yer değiştir, önceki kaydı yedek tut.

---

## 4. Aşamalar ve görevler

Her aşama, kendi "Bitti" satırı sağlanmadan kapanmaz. 👤 = senin yapman gereken iş.

### Aşama 0: İskelet

| # | Görev | Kontrol |
|---|---|---|
| 0.1 | 👤 Unity hesabıyla giriş, ücretsiz Personal lisans | Editör komut satırından açılıyor |
| 0.2 | Git deposu, `.gitignore`, büyük dosyalar için LFS | İlk kayıt temiz |
| 0.3 | URP projesi, §3.3'teki klasör ve derleme birimleri | Unity hatasız derliyor |
| 0.4 | `Sim.Tests` projesi, rastgele üreteç, sabit adım döngüsü | `dotnet test` geçiyor |
| 0.5 | JSON yükleyici ve doğrulayıcı | Bozuk dosya anlaşılır hata veriyor |
| 0.6 | Sahne kurucu: 160 x 120 m zemin, (50, 60)'ta kutu ev, ışık | Boş sahneden tek komutla kuruluyor |
| 0.7 | Kamera: eğik sabit açı, kaydırma, yakınlaştırma, harita sınırı | Telefonda akıcı |
| 0.8 | `BuildGrid`, `PlacementRules`, `UndoStack` ve deneme kulesi: hayalet, yeşil/kırmızı, onay, geri al | Kural testleri + parmak denemesi |
| 0.9 | FPS göstergesi (ortalama ve en kötü %1), çentik uyumu | |
| 0.10 | Tek komutla APK üretimi | |
| 0.11 | 👤 Telefonda aç, 10 kule yerleştir | **Bitti: rahat yerleşiyor** |

### Aşama 1: Sürü

| # | Görev | Kontrol |
|---|---|---|
| 1.1 | `ZombieStore`: konum, hız, can, tür, animasyon zamanı dizileri | Ekle/sil testleri, sıfır bellek ayırma |
| 1.2 | `SpatialGrid` | Kaba kuvvet aramasıyla aynı sonuç |
| 1.3 | `FlowField`: sur = canına göre pahalı yol, hesap karelere bölünür | Açık kapı, kapalı halka ve labirent testleri |
| 1.4 | İtişme ve surda yığılma | 500 zombi iç içe geçmiyor |
| 1.5 | Burst sarmalayıcıları | Düz ve Burst sonucu uyumlu |
| 1.6 | 👤 Mixamo'dan 1 zombi ve yürüyüş, koşu, saldırı, ölüm klipleri | |
| 1.7 | VAT pişirici ve URP shader'ı (gölge lekesi, renk/boy farkı, vuruş parlaması) | |
| 1.8 | `ZombieRenderer`: `RenderMeshInstanced`, yakın/uzak model, en çok 150 ceset | |
| 1.9 | Kalite seviyeleri, ısınma izleme, D2 birleştirme kuralı | Toplam can, altın, XP değişmiyor testi |
| 1.10 | 15 dakikalık ölçüm modu, sonucu dosyaya yazar | |
| 1.11 | 👤 Telefonda ölçüm | **Bitti: 500 zombi, 15 dk sonra 60 FPS** |

Hedef tutmazsa sıra: üçgen sayısı → çözünürlük → simülasyon 20 adım/sn → zombi sınırı.

### Aşama 2: Kahraman ve ateş

| # | Görev | Kontrol |
|---|---|---|
| 2.1 | `Hero`, `HeroStateMachine` (§7'deki durumlar) | Geçiş testleri |
| 2.2 | Dokunma: seçim, hedef, sürüklemeyi dokunmadan ayırma | |
| 2.3 | `Weapon`, `HitQuery` (anında isabet), `ProjectileStore` (kavisli) | Hasar, delme, menzil, D3 zırh testleri |
| 2.4 | Otomatik hedef seçimi ve öncelikli hedef | |
| 2.5 | Kahraman modeli: alt/üst gövde ayrı, nişan IK'sı, eklemeli geri tepme | |
| 2.6 | §6.2 zaman çizelgesi: alev, iz, kovan, sarsıntı, parlama, titreşim | |
| 2.7 | `EffectsPool`, geçici sesler (Kenney) | Bellek ayırmıyor |
| 2.8 | 👤 5 dakika ateş et | **Bitti: tek kahramanla ateş etmek tatmin ediyor** |

### Aşama 3: Kaynak

| # | Görev | Kontrol |
|---|---|---|
| 3.1 | `Gathering`: git, topla, dön, boşalt döngüsü | §2.5 tablosu ±%10 testi |
| 3.2 | `Tools`: alet bir kişinin, en iyi boş aleti alma, üretim, dönüştürme | İki kişi bir balta testi |
| 3.3 | `Storage` ve depo sınırları | |
| 3.4 | Harita yerleşimi: ağaç, kaya, çalı, meyve, demir, altın, zengin damar | |
| 3.5 | Yiyecek yenilenmesi | |
| 3.6 | İş animasyonları: kesme, kazma, toplama, taşıma; el IK'sı; ritim farkı | §6.1'deki 8 yumuşaklık kuralı listesi |
| 3.7 | Dünya tepkisi: ağaç devrilme, yonga, kıvılcım, rüzgâr shader'ı | |
| 3.8 | Depo ekranı, çoğalan raflar | |
| 3.9 | 👤 İzle | **Bitti: kendi çalışıyor, izlemesi keyifli** |

### Aşama 4: Gece-gündüz (ilk oynanabilir sürüm)

| # | Görev | Kontrol |
|---|---|---|
| 4.1 | `DayCycle`: 120 / 20 / gece / şafak; inşada ve arka planda durma | |
| 4.2 | `WaveSpawner`: sayı formülü, yön payları, tür payları, Kan Ayı, D8 | 30 gecenin tablosu birebir |
| 4.3 | Yürüyen ve koşan, vuruş, ev canı, onarım, kayıp (D5) | |
| 4.4 | `Wallet`, `CoinDrops`: altın ölüm anında yazılır, para yalnız görüntü | Kapanma testi |
| 4.5 | `PlayerLevel`, `Xp`, `UnitLimits` (D4 dahil) | |
| 4.6 | Sur: sürükleyerek dizme, köşe, kapı, yükselt/onar/taşı/yık | Kapalı ev uyarısı |
| 4.7 | `FogOfWar`, keşif, Sapancı'nın bulunması | |
| 4.8 | Alacakaranlık: kendiliğinden eve dönüş, ateş başı, nöbet platformları | |
| 4.9 | Yakalanma, düşme, yaralılık | Tek kahraman hiç kilitlenmiyor |
| 4.10 | Ana ekran, kenar okları, şafak özeti, seviye kutlaması | |
| 4.11 | `SaveSystem` (temel) | Yazarken kapatma testi |
| 4.12 | 👤 10 gece oyna, birkaç kişiye oynat | **Bitti: baştan sona oynanıyor** |

> **Karar noktası.** "Reklam olmadan da eğlenceli mi?" Cevap hayırsa Aşama 5'e geçilmez; döngü düzeltilir.

### Aşama 5: Ekonomi

| # | Görev | Kontrol |
|---|---|---|
| 5.1 | `WeaponUpgrades`, `HeroLevels`, özellikler, 5. ve 10. seviye görünüşleri | Fiyat tabloları testi |
| 5.2 | Ev seviyeleri, kule, `Turret`, makineli | Kule yıkılınca taret kaybolmuyor |
| 5.3 | `Research`, tezgâh, 1. aşama, saydamlaşan çatı | Puan testi |
| 5.4 | `Campfire`, `Food` | Kimse açlıktan ölmüyor |
| 5.5 | Yükseltme ekranı (3D karakter, "34 → 38") | |
| 5.6 | Elmas, D6 günlük görevler, Pompalı ve Taşçı satın alma | |
| 5.7 | `IRewardedAds`, `FakeAds`, `RewardLimits`, 8 reklam yerinin hepsi | Ödül tam bir kez |
| 5.8 | `OfflineIncome` (D1 sınırıyla) | |
| 5.9 | `Balance`: 30 geceyi gerçek kurallarla oynayan robot; reklamlı/reklamsız, farklı oyun biçimleri | **Bitti: altın farkı 1,6-2 kat, reklamsız robot 30. geceyi geçebiliyor** |

### Aşama 6: Gerçek reklam

| # | Görev | Kontrol |
|---|---|---|
| 6.1 | 👤 AdMob hesabı ve uygulama kaydı | |
| 6.2 | `AdMobAds`: önceden yükleme, duraklatma, hata, ödül sonrası hemen kayıt | |
| 6.3 | `Consent` (UMP), gizlilik politikası (KVKK) | |
| 6.4 | Geliştirme sürümünde gerçek reklam kimliğini derlemede engelle | Yanlış kimlikle derleme duruyor |
| 6.5 | 👤 Telefonda bütün yerler; yarıda kapatma ve uçak modu | **Bitti: test reklamları doğru ödül veriyor** |

### Aşama 7: İçerik

Sıra, oyuncunun karşılaşma sırasıdır (§2.17); her satır tek başına oynanabilir bir sürüm bırakır.

| # | Görev |
|---|---|
| 7.1 | Zıplayan; tuzaklar (dikenli, katran, ayı kapanı) |
| 7.2 | Avcılık: tavşan, geyik, domuz; hayvan davranışı ve animasyonu |
| 7.3 | Mucit ve Okçu keşfi, ipuçları, sandıklar |
| 7.4 | **10. gece bossu: Koçbaşı**; tanıtım, can çubuğu, dökülen zırh |
| 7.5 | Tüküren, asit; arbalet tareti; 2. aşama tezgâh |
| 7.6 | Soğuk geceler, kar |
| 7.7 | Zırhlı; alev tareti; 3. aşama; Taşçı ve Pompalı içeriği |
| 7.8 | **20. gece bossu: Kalkanlı**; ağır top; 4. aşama, kamyonet |
| 7.9 | **30. gece bossu: Çağıran** |
| 7.10 | Denge robotuyla yeniden ölçüm, yeniden 15 dk FPS testi |
| | **Bitti: 30. gece oynanabiliyor** |

### Aşama 8: Yayın

| # | Görev |
|---|---|
| 8.1 | Son sesler ve müzik, lisans listesi |
| 8.2 | Günde bir iki yenilik öğreten eğitim |
| 8.3 | Ayarlar: titreşim, sarsıntı, ses, kalite, dil (Türkçe, İngilizce) |
| 8.4 | Ölçüm (§11) ve çökme takibi; onay ekranına bağlı |
| 8.5 | AAB, 16 KB sayfa denetimi, indirme < 150 MB, açılış < 5 sn, RAM < 600 MB |
| 8.6 | 👤 Google Play hesabı, mağaza sayfası, **12+ kişiyle kesintisiz 14 gün** kapalı test |
| | **Bitti: Google Play'de yayında** |

12 test kişisini Aşama 4 biterken aramaya başla.

---

## 5. Bölüm → kod → aşama haritası

OYUN_PLANI'ndaki her oyun bölümünün kodda karşılığı:

| § | Konu | Sim | Görüntü / arayüz | Aşama |
|---|---|---|---|---|
| 2.1 | Harita, sis, yönler | `FogOfWar`, `WaveSpawner` | `CameraRig`, kenar okları | 0, 4 |
| 2.2 | Gün akışı | `DayCycle` | ışık, şafak özeti | 4 |
| 2.3 | Dokunmatik | komutlar | `TouchInput`, `Hud` | 2, 3 |
| 2.4 | Kahramanlar, yakalanma | `Hero`, `HeroStateMachine` | `HeroView` | 2, 4, 7 |
| 2.5 | Kaynaklar, yiyecek, damar | `Gathering`, `Food`, `Animals` | doğa ve hayvan görüntüsü | 3, 7 |
| 2.6 | Ev, serbest inşa | `House`, `RoofSlot`, `WallSegment`, `Tower`, `BuildGrid`, `PlacementRules`, `UndoStack` | `BuildModeView` | 0, 4, 5 |
| 2.7 | Taret, tuzak | `Turret`, `Trap` | `TurretView` | 5, 7 |
| 2.8 | Zombi, boss | `ZombieStore`, `Behaviors`, `Boss` | `ZombieRenderer`, `BossView` | 1, 4, 7 |
| 2.9 | Düşen altın | `CoinDrops`, `Wallet` | `CoinRenderer` | 4 |
| 2.10 | Silah geliştirme | `Weapon`, `WeaponUpgrades` | yükseltme ekranı | 5, 7 |
| 2.11 | Karakter seviyesi | `HeroLevels` | yükseltme ekranı | 5 |
| 2.12 | Tezgâh | `Research` | araştırma ekranı, saydam çatı | 5, 7 |
| 2.13 | Ateş, yemek, soğuk | `Campfire`, `Food`, `ColdNights` | ateş başı, kar | 4, 5, 7 |
| 2.14 | Oyuncu seviyesi | `PlayerLevel`, `Xp`, `UnitLimits` | kutlama | 4 |
| 2.15 | Depo, aletler | `Storage`, `Tools` | depo ekranı | 3 |
| 2.16 | Keşif, mahsurlar | `Survivors` | ipuçları, buluşma sahnesi | 4, 7 |
| 2.17 | Yenilik sırası | `UnitLimits` + veri | eğitim | 7, 8 |
| 4 | Reklam, elmas | `RewardLimits`, `OfflineIncome` | `IRewardedAds`, `AdMobAds`, `Consent` | 5, 6 |
| 5 | Performans | `SpatialGrid`, `FlowField` | VAT, `QualityScaler` | 1 |
| 6 | Animasyon, his | yalnız olaylar | `HeroView`, `EffectsPool` | 2, 3, 7 |

---

## 6. Kurulum durumu

| Araç | Durum |
|---|---|
| Git 2.51, Git LFS 3.7 | ✅ vardı |
| .NET SDK 9.0.305 | ✅ vardı (test ve denge simülasyonu için yeterli) |
| VS Code, Visual Studio 2022 | ✅ vardı |
| Unity Hub 4.0.4 | ✅ kuruldu |
| Unity CLI 1.4.0 | ✅ kuruldu (Hub 4'te komut satırı işleri buna geçti) |
| Unity 6000.7.1f1 + Android (SDK, NDK, OpenJDK) | `unity editors -i` ile bakılır |
| Unity girişi ve lisansı | 👤 bekliyor |
| USB hata ayıklaması açık Android telefon | 👤 bekliyor |

Şimdi gerekmeyenler: Mixamo/Adobe hesabı (Aşama 1), model ve ses paketleri (Aşama 1-3, lisansı o zaman kontrol edilerek), AdMob (Aşama 6), Google Play (Aşama 8), Blender (yalnız eksik animasyon çıkarsa).

---

## 7. Çalışma biçimi

1. Aşama içindeki görevler sırayla yapılır; önce kural ve testi, sonra görüntüsü.
2. Her görev sonunda `dotnet test` ve Unity derlemesi temiz olmalı, sonra git kaydı.
3. Aşama sonunda APK üretilir, sen telefonda denersin; notların bir sonraki aşamadan önce işlenir.
4. Denge değişikliği JSON'da yapılır ve `Balance` çıktısıyla karşılaştırılır.
5. Kapsam dışı (§9): çok oyunculu, sıralama, uygulama içi satın alma, ikinci harita, eve kat çıkma.

§14'teki kararlarda varsayılanlarla ilerlenir. Yalnız **telefon modeli** Aşama 1'den önce gerekli, çünkü ölçüm hedefini belirler.
