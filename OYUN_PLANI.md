# Zombi Kamp Savunması: Oyun ve Teknik Plan

Sürüm 0.7, 25 Aralık 2026. Oyunun adı henüz geçici.

`[VARSAYIM]` yazan yerleri ben seçtim. İstemediğini değiştir. Bekleyen kararlar Bölüm 14'te.

**0.6'ya göre değişenler**
- Başta **sur ve kule yok**. Oyuncu ilerledikçe ikisini de **istediği yere kendisi** kurar (Bölüm 2.6).
- Oyun **1 karakterle** başlar. Geniş haritada **3 mahsur insan** bulunur; başkaları sonradan satın alınır (Bölüm 2.4 ve 2.16).
- **Oyuncu seviyesi** geldi. XP yalnız zombi öldürünce kazanılır; karakter, kule-taret ve tuzak sınırını belirler (Bölüm 2.14).
- **Aletler ve depo:** 1 kötü balta ve 1 kötü kazma ile başlanır, iyileri üretilir (Bölüm 2.15).
- Odun hızlı, altın çok daha yavaş toplanır (Bölüm 2.5).

---

## 1. Kısa özet

| Konu | Karar |
|---|---|
| Platform | **Yalnızca mobil.** Önce Android, sonra iOS `[VARSAYIM]` |
| Motor | **Unity 6.7 LTS**, URP, IL2CPP, ARM64 |
| Dil | C#, ağır hesaplar Burst ile |
| Görünüm | Low-poly 3D, eğik sabit kamera, **yatay ekran** `[VARSAYIM]` |
| Gelir | Ödüllü reklam (AdMob). Zorunlu reklam yok `[VARSAYIM]` |
| Para birimleri | Altın (zombi + maden + reklam), elmas (görev + reklam) |
| Zombi çizimi | GPU'da oynatılan animasyon (VAT) + toplu çizim |
| Hedef | Orta seviye telefonda 500 zombi, 60 FPS |
| İnternet | Oyun internetsiz oynanır; yalnız reklam için gerekir |

**Oyunun tek cümlesi:** Gündüz adamlarını odun, maden, av ve meyve toplamaya yolla, tezgâhta yeni silahlar araştır, hava kararmadan kampa çek, gece dört yandan gelen zombileri öldürüp altın kazan, altınla kampı, silahları ve adamlarını güçlendir; istersen reklam izleyip hızlan.

**Başlangıç:** Tel örgüyle çevrili küçük bir çadır kampı, bir tabancalı, bir kötü balta, bir kötü kazma. Etrafta sur, kule ve başka insan yok.

**Temel gerilim:** Altın kamptan en uzakta. Oyuncu her akşam "bir sefer daha yapsın mı, geri mi çağırayım?" diye düşünmeli.

---

## 2. Oynanış

### 2.1 Harita

```
 ░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░
 ░░ (2) gizli ░░   orman    geyik     ░░░░  demir  ░░░░░░
 ░░  70 m   ░░                          ░░░░░░░░░░░░░░░░░
 ░░░░     ağaç   çalı    ağaç     kaya      ░░░░░░░░░░░░░
 ░░    meyve                                     ░░░░░░░░
 ░░         ağaç   [KAMP]   çalı    kaya    ALTIN  ░░░░░░  ← 1. gece
 ░░    tavşan                                    ░░░░░░░░
 ░░░░     çalı    ağaç     (1) yakın       ░░░░░░░░░░░░░░
 ░░░░░░      meyve           35 m       demir  ░░░░░░░░░░
 ░░░░░░░░   yaban domuzu    ░░░░░░░░░░░░░░  (3) gizli ░░░
 ░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░    95 m    ░░░
          ░ sis: gidilmemiş yer     ( ) mahsur insan
```

- Harita **160 x 120 metre**. Kamp sol tarafa yakındır, sağda daha geniş alan vardır.
- Başta kampın çevresinde 30 metre açıktır, gerisi sisle örtülüdür. Kahraman gittikçe sis kalıcı olarak açılır.
- Yakında (10–15 m) ağaç, çalı, meyve; ortada (20–35 m) kaya, demir, hayvan; uzakta (45 m) altın bulunur.
- Zombiler harita kenarından değil, kamptan 45–50 metre uzaktaki ormandan çıkar. Harita büyüdü diye geceler uzamaz.

| Gece | Sağ | Kuzey | Güney | Sol (arka) |
|---|---|---|---|---|
| 1–5 | %100 | | | |
| 6–10 | %70 | %30 | | |
| 11–15 | %55 | %25 | %20 | |
| 16+ | %45 | %20 | %20 | %15 |

Yeni bir yön açılmadan bir gün önce oyuncu uyarılır, böylece o tarafı güçlendirmeye vakti olur. Gece ekran kenarındaki oklar, görünmeyen taraftan kaç zombi geldiğini gösterir.

### 2.2 Bir günün akışı

Telefonda kısa oturum gerekir: bir gün-gece turu 1x hızda **10 dakikadır** ve hız tuşuyla kısalır. Ekranın üstünde 24 saatlik oyun saati vardır: gündüz 06:00-20:24 (6 dakika, son 20 saniyesi alacakaranlık), gece 20:24-06:00 (4 dakika).

| Evre | Süre | Ne olur |
|---|---|---|
| Gündüz | 340 sn (hız tuşu: 1x, 2x, 5x, 10x) | Etrafı keşfet, kaynak topla, avlan, alet üret, araştır, kampı ve silahları geliştir |
| Alacakaranlık | 20 sn | Işık turuncuya döner, herkes kendiliğinden kampa döner; dönenler ateş başında yer ve ısınır |
| Gece | 240 sn | Zombiler üç saldırıda gelir (%20, %30, %50), nöbet yerindekiler ateş eder. Hepsi ölünce "Sabaha geç" düğmesi çıkar; zombi kaldıysa sabah olmaz |
| Şafak | oyuncu geçer | Özet ve isteğe bağlı "2x altın" reklamı |

Oyun her şafakta kaydedilir. Telefon çalarsa veya uygulama arka plana geçerse oyun durur.

**Açılış menüsü:** Devam et, Yeni oyun, Çıkış (yalnız bilgisayarda). Yeni oyunda zorluk seçilir: Kolay (zombi canı ve hasarı 0,75; 40 odun, 20 taş, 10 yiyecekle başlar), Normal, Zor (can ve hasar 1,3). Zorluk kayda yazılır, sonradan değişmez.

**Görünüm:** Elde tutulmuş bir hayatta kalma defteri. Haritanın üstünde kutu yok, yalnız yazı ve simge; pencereler yırtık kâğıt, yazılar mürekkep, önemli düğmenin arkasında fırça izi. Farklı bilgi grupları (kamp, depo, aletler gibi) ince kalem çizgisiyle ayrılır. Hız düğmesinde yalnız çarpan yazar. Yeni ekranlar `Hud.Style.cs` içindeki parçalarla kurulur. Kaynaklar `Assets/Art/ARAYUZ_KAYNAKLARI.md`.

**Sesler:** CC0 kayıtlar: silahlar, zombiler, ağaç ve kaya, tel örgü ve sur darbeleri, altın, düğme, gece gongu; gündüz kuş, gece cırcır böceği, yanan ateş. Kaynaklar `Assets/Art/SES_KAYNAKLARI.md`.

**Ayarlar:** Ana menüde ses, ekran sarsıntısı, vuruş parlaması ve titreşim (telefonda) kapatılabilir. Tel örgü saniyede en çok 3 kez parlar. Düğmeler en az 86 birim (360 dp yükseklikte 48 dp).

**Güçlenen zombiler:** 6. geceden itibaren zombilerin canı her gece %15 artar (10. gece 1,75 kat).

### 2.3 Dokunmatik kontroller

| Hareket | Sonuç |
|---|---|
| Kahramana veya alttaki portresine dokun | Seç |
| Seçiliyken ağaca, madene, çalıya, hayvana dokun | Oraya yolla, kendi başına topla-taşı döngüsüne girer |
| Seçiliyken tezgâha dokun | O gün araştırma yapar |
| Seçiliyken sisli yere dokun | Keşfe yolla |
| İnşa düğmesi | Sağda inşa paneli açılır (Bölüm 2.6) |
| Adam seçiliyken açık yere dokun | Nöbet yeri orası olur: kampın içi ya da dışı (Bölüm 2.6) |
| Çalışan adam seçiliyken kampın içine dokun | O adamı geri çağır (hava kararınca herkes kendiliğinden döner) |
| Çadıra, ya da kimse seçili değilken kampa dokun | Kamp penceresi: tel örgünün canı, depo, ana menü |
| Atölye ya da depo yapısına dokun | O yapının penceresi |
| Gece bir zombiye dokun | Öncelikli hedef yap |
| Tek parmak sürükle / iki parmak | Kaydır / yakınlaştır |

- Gece kahramanlar kendileri ateş eder; oyuncu nöbet yerlerini ve öncelikli hedefi seçer.
- Butonlar en az 48 dp, çentik ve kenar boşluklarına uyumlu.

### 2.4 Kahramanlar

Süper güç yok, farkı silah yaratır. Oyun yalnız **tabancalı** ile başlar.

| Kahraman | Hasar | Atış/sn | Menzil | Özelliği | Nasıl açılır |
|---|---|---|---|---|---|
| Tabancalı | 12 | 2,5 | 16 m | Dengeli, 12 mermilik şarjör | Başlangıç |
| Sapancı | 8 | 1,8 | 14 m | Vurduğunu sersemletir | **Mahsur 1**, yakında |
| Okçu | 30 | 0,8 | 22 m | Ok 3 zombiyi deler | **Mahsur 3**, gizli ve en uzakta |
| Taşçı | 25 | 0,6 | 10 m | Alan hasarı, geri itme | Satın al: 90 altın, seviye 7 |
| Mucit | 5 | 3 | 12 m | Çivi tabancası; **bilimi yüksek**, savaşta zayıf | **Mahsur 2**, gizli ve uzakta |
| Pompalı | 5 x 14 | 0,9 | 9 m | Yakında çok güçlü | Satın al: 150 elmas |

Haritada yalnız **3 mahsur insan** vardır. Diğer karakterler satın alınır ve yayından sonra yenileri eklenebilir.

Her kahramanın üç iş özelliği vardır (5 en iyisi). Doğru adamı doğru işe yollamak oyuncunun günlük kararıdır.

| Kahraman | Kesme ve kazma | Avcılık | Bilim |
|---|---|---|---|
| Tabancalı | 3 | 3 | 1 |
| Sapancı | 2 | 4 | 2 |
| Taşçı | 5 | 1 | 1 |
| Okçu | 2 | 5 | 2 |
| Mucit | 1 | 1 | **5** |
| Pompalı | 4 | 2 | 1 |

3 puan aşağıdaki tablolardaki hızdır; her puan farkı %15 hızlandırır veya yavaşlatır.

**Yakalanma kuralı** `[VARSAYIM]`
1. Dışarıda yakalanan kahraman önce savunur, canı bitince yere düşer.
2. Taşıdığı kaynağı kaybeder ve **ertesi gün yaralı** kalır, çalışamaz. Oyuncunun tek kahramanıysa çalışır ama yarı hızda; oyun hiçbir zaman kilitlenmez.
3. İstenirse 5 elmas veya bir reklamla hemen iyileşir.
4. Kampın canı biterse o gece kaybedilir ve **aynı gece tekrar denenir**. Yükseltmeler silinmez.

Kalıcı ölümü çıkardım: telefonda uzun süre emek verilen kahramanı kaybeden oyuncu genelde oyunu siler.

**Adlar:** Tabancalı Kemal, Sapancı Elif, Okçu Deniz, Taşçı Hasan, Mucit Ada, Pompalı Murat. Alttaki düğmelerde yalnız ad yazar.

**Karakter paneli:** "Karakterler" düğmesi sahip olunan karakterleri listeler. Her karakterin dört geliştirmesi vardır: hasar, atış hızı, can (+%8) ve çanta (+2, en çok 5 kez). Panelden mağazadan alınan silahlar da verilir ve geri alınır; her silah her karaktere uyar. Geliştirmeler karakterde kalır. Eşya yalnız gündüz veya şafakta, karakter evdeyken değişir.

**Mağaza:** "Mağaza" düğmesi sekiz silahı listeler. Altıpatlar baştan satıştadır; ötekiler görevi bitince açılır ve açık kalır. Kapalı silahta görev ve ilerleme çubuğu, açık olanda fiyat görünür. Alışveriş gündüz veya şafakta yapılır. Sayılar `balance.json` içindeki `Items` bölümündedir.

| Silah | Görev | Fiyat | Farkı |
|---|---|---|---|
| Altıpatlar | baştan açık | 25 altın | Ucuz, sert vurur |
| Arbalet | 250 odun topla | 60 odun, 30 altın | Sersemletir |
| Tüfek | 4 gece hayatta kal | 25 demir, 40 altın | 24 m menzil |
| Pompalı tüfek | 25 zombi öldür | 20 odun, 45 altın | Yakındaki kümeyi vurur |
| Hafif makineli | 100 zombi öldür | 20 demir, 90 altın | Çok hızlı atar |
| Bombaatar | Kan ayını atlat | 30 demir, 130 altın | 3 m alanı patlatır |
| Keskin nişancı | 8 gece hayatta kal | 40 demir, 150 altın | 36 m menzil, 150 hasar |
| Ağır makineli | 300 zombi öldür | 80 demir, 320 altın | Sürüyü biçer |

Kaybedilen gece sayılmaz. Robot ölçümü (12 oyun): mağazasız 13. gecede tıkanan oyuncu, mağazayla 16. geceyi geçiyor.

**Çanta ve can barı:** Her karakterin çanta kapasitesi vardır (çoğu 10, Taşçı 14, Pompalı 12, Mucit 8). Demir çantada 1,25, altın 2 yer kaplar; aşağıdaki "Yük" sütunu 10'luk çanta içindir. Çantada yük varken baş üstünde yeşil bar görünür, boşalınca kaybolur. Can barı (kırmızı) yalnız can eksikken, yeşil barın üstünde görünür.

### 2.5 Kaynaklar

Toplama süresi kaynağa ve **alete** göre değişir. Altın, odundan 3 kat yavaş kazılır.

| Kaynak | Uzaklık | Alet | Kötü aletle 1 adet | Yük |
|---|---|---|---|---|
| Odun | 15 m | Balta | 2 sn | 10 |
| Taş | 28 m | Kazma | 3,5 sn | 10 |
| Demir | 35 m | En az taş kazma | 4 sn (taş kazmayla 2,9) | 8 |
| Altın | 45 m | Kazma | 6 sn | 5 |

Bir kahramanın bir günde topladığı (yol dahil):

| Alet | Odun | Taş | Demir | Altın |
|---|---|---|---|---|
| Kötü | 43 | 24 | yapamaz | 11 |
| Taş | 52 | 30 | 25 | 13 |
| Demir | 61 | 35 | 29 | 15 |
| Çelik | 69 | 40 | 33 | 17 |

**Tükenme:** Bir ağaçta 20 odun, kayada 30 taş, demir madeninde 24 demir, altın madeninde 30 altın vardır. Ağaç bitince devrilip kaybolur; maden, çalı ve meyve ağacı tüketildikçe küçülerek kaybolur. Madenler her sabah, ağaç ve çalı 2, meyve ağacı 3 günde yenilenir.

| Kaynak | Nereden | Kullanımı |
|---|---|---|
| Odun | Ağaç kesme | İnşaat, onarım, **ateş** |
| Taş | Kaya | Kamp, alet, atölye, depo, kule, sur |
| Demir | Demir madeni | Demir ve çelik alet, araştırma, demir sur, üst seviye kamp |
| Altın | Altın madeni, zombiler | Silah, karakter, taret |
| Yiyecek | Çalı, meyve ağacı, hayvan | Akşam yemeği |

| Yiyecek | Miktar | Yenilenme | Not |
|---|---|---|---|
| Çalı (4 adet) | 8 | 2 günde | Yakın, güvenli |
| Meyve ağacı (3 adet) | 12 | 3 günde | Soğuk günlerde meyve vermez |
| Tavşan | 3 | Her gün | Hızlı kaçar, sapanla kolay |
| Geyik | 10 | 2 günde bir | Ürkünce uzaklaşır; okçuyla kolay |
| Yaban domuzu | 15 | 3 günde bir | **Karşı saldırır**, riskli |

**Zengin damar:** Maden her 5 gecede bir 2,2 kat değerli altın verir. Yoksa ilerleyen gecelerde zombi altını madeni gereksiz kılar ve "uzağa gitme riski" kaybolur.

### 2.6 Kamp ve serbest inşa

**Kamp:** Ortada ev yoktur. 8 x 8 metrelik toprak bir alan demir direkli tel örgüyle ve üstünden dönen dikenli telle çevrilidir. İçinde yalnız dört çadır vardır. Doğudaki kapı biri geçerken kendiliğinden açılır; telden başka yerden geçilmez. Ateş kapının hemen dışında yanar.

**Nöbet yeri:** Her karakterin bir nöbet yeri vardır. Oyuncu karakteri seçip yere dokunur; bayrak oraya saplanır ve silahın menzili halka olarak görünür.

- **Kampın içi:** Zombiler tele vurur, karaktere ulaşamaz.
- **Dışarısı:** Sisin açık olduğu, yol bulunan her yer seçilebilir. Orada zombiler karaktere saldırır; düşerse sabah kampta yaralı uyanır.
- Çalışan karakter işini bırakmaz, akşam yerine geçer. Gece de yer değiştirilebilir. İki karakter aynı noktada durmaz. Yer kayda yazılır.

| Kamp seviyesi | Can | Depo (her kaynaktan) | Bedel | En erken gece |
|---|---|---|---|---|
| 1 | 500 | 120 | başlangıç | 1 |
| 2 | 900 | 250 | 100 odun, 20 altın | 3 |
| 3 | 1.300 | 600 | 150 odun, 100 taş, 80 altın | 8 |
| 4 | 1.700 | 1.500 | 200 odun, 100 taş, 60 demir, 450 altın | 16 |

Depo yapıları bu yere eklenir. Altın ve elmas depo sınırına girmez.

**Can puanı:** 0 olursa gece kaybedilir. Tel örgünün canıdır, çubuğu ekranın tepesindedir. Hasar ertesi güne kalır: 5 odun 50 can onarır, her şafakta %20 kendiliğinden düzelir.

**Başlangıçta kampın çevresi boştur.** Sur, kule ve tuzak yoktur, hazır yerleri de yoktur. İlk geceler yalnız telin ardındaki tabancayla geçer. Sur 3., kule 4., tuzak 5. oyuncu seviyesinde açılır; oyuncu hepsini kendi tasarımına göre yerleştirir.

**İnşa modu** (gündüz ve şafakta; oyun bu sırada durur)

1. İnşa düğmesine dokun. Zeminde 1 metrelik kareler belirir, kamera hafifçe yukarı kalkar, sağda **inşa paneli** açılır.
2. Panelde üç açılır başlık vardır: **Duvar, Atölye, Depo**. Aynı anda biri açıktır; altında yapıların simgesi, adı ve bedeli durur. Kapalı olan açılacağı seviyeyi yazar.
3. Yapıya **dokununca bilgi kartı** çıkar: ne işe yaradığı, canı, etkisi, bedeli, kaç tane kurulduğu.
4. Yapıyı **tutup haritaya sürükle**: yapının kendisi parmağı izler, altındaki zemin uygunsa yeşil, değilse kırmızıdır. **Bırakınca kurulur.** Panelin üstüne geri bırakmak vazgeçmektir.
5. **Sur** tek tek sürüklenebilir ya da panelde seçiliyken haritada parmakla yol çizilir; parçalar dizilir, köşeler birleşir, bedel üstte yazar, parmak kalkınca kurulur.
6. **Kapı** boş yere ya da kurulu bir surun üstüne bırakılır; ikincisinde o parça kapı olur.
7. Kurulu yapı tutulup sürüklenerek taşınır. **Geri al** her zaman sol alttadır.

| Başlık | Yapı | Seviye | Bedel | Can | Etkisi | En çok |
|---|---|---|---|---|---|---|
| Atölye | Alet tezgâhı | 1 | 10 odun | 200 | Balta ve kazma üretilir | 1 |
| | Bileme taşı | 2 | 15 odun, 20 taş | 200 | Herkes %10 hızlı toplar | 1 |
| | Silah tezgâhı | 3 | 30 odun, 20 taş, 25 altın | 200 | Herkes %10 sert vurur | 1 |
| Depo | Odunluk | 1 | 25 odun | 150 | +150 odun yeri | 3 |
| | Taş ambarı | 1 | 15 odun, 15 taş | 150 | +150 taş yeri | 3 |
| | Demir deposu | 2 | 15 odun, 20 taş | 150 | +150 demir yeri | 3 |
| | Kiler | 1 | 25 odun | 150 | +150 yiyecek yeri | 3 |

Atölye ve depo yapıları kampın dışına kurulur, kapının ve ateşin önüne kurulmaz. Zombiler yollarına çıkanı kırar: yıkılan deponun yeri gider ama içindeki malzeme kaybolmaz. Depolar gerçekten doldukça dolu görünür.

**Kurulmuş yapıya dokununca** küçük bir menü açılır:

| Yapı | Seçenekler |
|---|---|
| Sur parçası | Yükselt, onar, kapıya çevir, taşı, yık |
| Atölye, depo | Onar, taşı, yık (alet tezgâhında ayrıca üretim) |
| Kule | Taret tak veya değiştir, tareti yükselt, onar, taşı, yık |
| Tuzak | Onar, taşı, yık |

- Taşıma gündüz ücretsizdir; yıkınca malzemenin yarısı geri gelir. Oyuncu denemekten korkmaz.
- "Hepsini onar" ve "bütün parçaları yükselt" düğmeleri var; tek tek dokunmak gerekmez.
- Gece kuleye dokunmak menzilini gösterir ve öncelikli hedef verdirir.

**Sur parçası** 2 metredir. Kampı 24 x 24 metre çevirmek 48 parça tutar.

| Sur | Can | Bir parça | 48 parça |
|---|---|---|---|
| Ahşap | 120 | 3 odun | 144 odun |
| Taş | 300 | 1 odun, 4 taş | 48 odun, 192 taş |
| Demir | 750 | 2 taş, 4 demir | 96 taş, 192 demir |

**Kule** 2 x 2 metre yer kaplar, yaklaşık 3,5 metredir, üstüne bir taret konur.

| Kaçıncı kule | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 |
|---|---|---|---|---|---|---|---|---|
| Altın | 15 | 27 | 49 | 87 | 157 | 283 | 510 | 918 |

- Ayrıca 20 odun ve 15 taş ister. 300 canı vardır, taret seviyesi başına +100.
- Yıkılan kule o gece susar. Taret kaybolmaz; ertesi gün 10 odunla onarılır.

**Serbest yerleşimin kuralları**

| Olası sorun | Çözüm |
|---|---|
| Oyuncu kampı tamamen kapatır | Serbest. Zombiler en zayıf parçaya saldırır. Kapı yoksa oyun uyarır, çünkü kahramanlar çıkamaz |
| Uzun labirentle zombiyi sonsuza dek dolaştırır | Yol çok uzarsa zombi dolaşmaz, suru kırar |
| Kule arkadaki şeyi gizler | Kuleler arasında en az 1 metre boşluk, gizlenen zombiye kırmızı siluet |
| Çok uzağa inşa edilir | İnşa alanı kamptan 18 metreyle başlar, oyuncu seviyesiyle 30 metreye çıkar |
| Telefon zorlanır | En çok 150 sur parçası; hepsi toplu çizilir |

Kapılar gündüz kahramana kendiliğinden açılır, alacakaranlıkta kapanır.

### 2.7 Taretler ve tuzaklar

**Otomatik taretler** yalnız oyuncunun kurduğu kulelere konur ve kendileri ateş eder. Oyuncu her kuleye, **tezgâhta araştırdığı** türlerden istediğini seçer (Makineli araştırma istemez), gündüz taretlerin yerini ücretsiz değiştirir. Her taret 5 seviyedir: seviye başına +%30 hasar, bedel 1,7 kat artar.

| Taret | İlk gece | Altın | Hasar/sn | Özelliği |
|---|---|---|---|---|
| Makineli | 5 | 20 | 24 | Tek hedef, hızlı |
| Arbalet | 10 | 60 | 36 | Sıradaki zombileri deler |
| Alev | 16 | 200 | 60 | Kısa menzil, kalabalığa karşı |
| Ağır top | 22 | 600 | 100 | Yavaş, alan hasarı, bosslara karşı |

**Tuzaklar** istenen yere konur, karelere kendiliğinden oturur. Sayısı oyuncu seviyesiyle sınırlıdır.

| Tuzak | Bedel | Etki |
|---|---|---|
| Dikenli zemin | 15 odun | Üstünden geçene hasar, 40 geçişte kırılır |
| Ayı kapanı | 10 taş | Bir zombiyi 5 sn tutar, bossu 2 sn |
| Katran çukuru | 20 odun | Geçenleri %50 yavaşlatır, bir gece dayanır |
| Patlayıcı varil | 15 taş, 3 altın | Vurulunca patlar, tek kullanımlık |

Kahramanlar tuzaklardan etkilenmez.

### 2.8 Zombiler ve bosslar

İlk geceler yalnız zırhsız yürüyenler gelir. Yeni tür tek tek tanıtılır.

| Tür | İlk gece | Pay | Can | Hız | Altın | Davranış | En iyi çözüm |
|---|---|---|---|---|---|---|---|
| Yürüyen | 1 | kalan | 40 | 1,5 m/sn | 1 | Kampa yürür, sur varsa yığılır | Her şey |
| Koşan | 4 | %15 | 25 | 4,2 m/sn | 2 | Dışarıda kalanı yakalar | Sapan, ayı kapanı |
| Zıplayan | 7 | %10 | 30 | 2,5 m/sn | 2 | **Surun üstünden atlar**, tele saldırır | Tabanca, makineli |
| Tüküren | 11 | %8 | 35 | 1,3 m/sn | 3 | 12 m'den **sura, kulelere ve nöbettekilere** asit atar | Yay, ağır top |
| Zırhlı | 14 | %10 | 160 | 1,2 m/sn | 4 | Zayıf vuruşlardan az etkilenir | Taş, pompalı, alev |

- Zıplayan atlamadan önce yarım saniye çömelir; oyuncu tehlikeyi okuyabilir.
- Tükürük havada kavis çizer, düşeceği yer işaretlenir.
- Her türün silueti ve rengi farklıdır, küçük ekranda bile ayırt edilir.

Gecedeki zombi sayısı: `8 x 1,22^(gece - 1)`

| Gece | 1 | 5 | 10 | 15 | 20 | 25 | 30 |
|---|---|---|---|---|---|---|---|
| Zombi | 8 | 35 (Kan Ayı) | 48 + boss | 259 (Kan Ayı) | 350 + boss | ~1.890 (Kan Ayı) | ~2.550 + boss |

**Kan Ayı (5, 15, 25):** Sayı iki kat, canlar yarı. Her zombi tam altın verir; bereketli geceler.

**Boss (10, 20, 30):** Hepsi zırhlı, her biri farklı davranır. Tasarımları birlikte seçeceğiz; aşağıdakiler **öneri**:

| Aday | Fikir | Oyuncudan istediği |
|---|---|---|
| **Koçbaşı** | Kalın zırhlı dev; koşup suru tek vuruşta deler, sonra 4 sn sersemler | Koşusunu tuzakla kesmek |
| **Kalkanlı** | Önden gelen hasarı çok azaltır, yavaş döner | İki ayrı yönden vurmak |
| **Zırhlı Tüküren** | Surun uzağında durup kuleleri asitle tarar | Uzun menzil: yay, ağır top |
| **Çağıran** | Zırhı parça parça dökülür, her parçada koşanlar çağırır | Kalabalık ile boss arasında seçim |
| **Tamirci** | Çevresindeki zombilere zırh takar | Onu öncelikli hedef yapmak |

| Boss gecesi | Can | Altın | Elmas |
|---|---|---|---|
| 10 | 1.500 | 50 | 20 |
| 20 | 8.000 | 400 | 20 |
| 30 | 25.000 | 2.000 | 20 |

Boss gelmeden bir gün önce siluetiyle tanıtılır. Ekranda ayrı can çubuğu olur, zırhı hasar aldıkça parça parça düşer.

Sahnedeki zombi sınırı telefona göre değişir (Bölüm 5.4). Fazlası öldükçe sırayla girer.

### 2.9 Zombilerden düşen altın

Miktarlar Bölüm 2.8'deki tablolarda.

- Zombi ölünce para fırlar, yerde bir kez seker, yaklaşık yarım saniye sonra **kendiliğinden** üstteki altın sayacına uçar `[VARSAYIM]`. Oyuncu elle toplamaz: kahramanlar gece nöbette ve telefonda yüzlerce paraya dokunmak yorucu olur.
- Sayaç zıplar, kısa bir şıngırtı çalar. Art arda gelen paralarda ses hafifçe incelir.
- Altın, zombi öldüğü anda cüzdana yazılır. Uçan para yalnızca görüntüdür; uygulama kapansa da kaybolmaz.
- Boss ölünce altın büyük bir saçılmayla patlar.
- Gece kaybedilirse kazanılan altının yarısı kalır. Böylece takılan oyuncu yine güçlenir.

### 2.10 Silah geliştirme

Her silahın iki kolu var, her kol 10 seviye. Yalnız gündüz ve şafakta alınır.

| Kol | Seviye başına |
|---|---|
| Hasar | +%15 |
| Atış hızı | +%6 |

| Seviye | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 |
|---|---|---|---|---|---|---|---|---|---|---|
| Altın | 8 | 14 | 23 | 39 | 67 | 114 | 193 | 328 | 558 | 949 |

Hasar kolunun 5. ve 10. seviyesinde silahın **görünüşü ve davranışı** değişir:

| Silah | Seviye 5 | Seviye 10 |
|---|---|---|
| Tabanca | Uzun şarjör (20 mermi) | Çift tabanca |
| Sapan | Demir bilye: 1 zombi deler | Üçlü atış |
| Taş | Daha geniş alan | Molotof |
| Yay | Ok 5 zombi deler | Ateşli ok |
| Çivi tabancası | Çiviler zombiyi yavaşlatır | Elektrikli çivi: yakındaki 2 zombiye sıçrar |
| Pompalı | Daha dar saçılma | Yarı otomatik |

### 2.11 Karakter seviyesi ve özellikleri

Her kahramanın 10 seviyesi var.

- **Her seviye:** +%5 hasar, +%8 can, +%10 toplama hızı.
- **3., 6. ve 10. seviyede** bir özellik ücretsiz açılır. Bunlar süper güç değil, ustalık.

| Seviye | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 |
|---|---|---|---|---|---|---|---|---|---|---|
| Altın | 10 | 17 | 29 | 49 | 84 | 142 | 241 | 410 | 698 | 1.186 |

| Kahraman | Seviye 3 | Seviye 6 | Seviye 10 |
|---|---|---|---|
| Tabancalı | Hızlı şarjör | Kafadan vuruş (%15 şansla 2x hasar) | Koşarken isabetli atış |
| Sapancı | Uzun sersemletme | Hafif adım (+%20 hız) | Koşan zombiye 2x hasar |
| Taşçı | Güçlü kol (+%25 menzil) | Usta madenci (+%50 taş) | Vurduğunu yere serer |
| Okçu | Keskin göz (+%15 menzil) | Okun yarısı geri kazanılır | İlk atış 3x hasar |
| Mucit | Hızlı öğrenen (araştırma puanı +%15) | Taret ustası (yanındaki kule +%20 hasar) | Tamirci (yıkılan kuleyi gece onarır) |
| Pompalı | Sağlam yapı (+%30 can) | Güçlü geri itme | Düşünce bir kez kendi kalkar |

**Yükseltme ekranı:** Kahramana dokununca açılır; solda dönen 3D karakter, sağda silah ve karakter kolları. Parası yeten butonlar parlar. Alınca karakter silahını kaldırıp kısa bir hareket yapar ve yeni hasar değeri "34 → 38" biçiminde görünür.

### 2.12 Teknoloji tezgâhı

Araştırma tezgâhı atölye yapılarından biri olacak (Aşama 5). Taretler ve aletler burada açılır; silahlar mağazaya taşındı (2.4), aşağıdaki silah satırları geçersizdir. Bilimi yüksek kahraman çalışınca iş hızlanır.

**Nasıl işler?**
1. 3. gün 30 odun ve 20 taşla tezgâh kurulur.
2. Oyuncu bir araştırma seçer ve bir kahramanı tezgâha yollar. O kahraman o gün kaynak toplamaz; asıl bedel budur.
3. Kahraman günde `2 x Bilim` puan üretir, karakter seviyesi başına +%10. Tabancalı 2, Mucit 10 puanla başlar.
4. Puan dolunca araştırma açılır; yarım kalan araştırma kaybolmaz.

Mucit tezgâhın başında çalışırken görünür.

| Aşama | Araştırma | Puan | Ne açar |
|---|---|---|---|
| **1. Atölye** (3. gece) | Demir aletler | 10 | Demir balta ve kazma üretimi |
| | Ayı kapanı | 8 | Tuzak |
| | El arabası | 14 | Taşıma +%50 |
| **2. Demirhane** (8. gece) | Kürk giysi | 16 | Ateş yarı odun yakar |
| | Arbalet tareti | 18 | Taret |
| | Hafif makineli | 18 | Tabancalı için yeni silah |
| | Patlayıcı varil | 18 | Tuzak |
| | Kurmalı arbalet | 24 | Okçu için yeni silah |
| **3. Laboratuvar** (15. gece) | El bombası | 28 | Taşçı için yeni silah |
| | Alev tareti | 30 | Taret |
| | Çelik aletler | 24 | Çelik balta ve kazma üretimi |
| | Demir takviye | 30 | Tel örgü ve sur canı +%25 |
| **4. İleri teknoloji** (20. gece) | Ağır top | 40 | Taret |
| | Keskin nişancı tüfeği | 44 | Sapancı için yeni silah |
| | Kamyonet | 50 | Günde bir kez uzaktan toplu yük getirir |

- Her araştırma ayrıca biraz odun, taş veya demir ister (puanın yaklaşık yarısı kadar).
- Aşama yükseltmek tezgâhın görünüşünü değiştirir: tahta masa, örs ve ocak, mikroskop ve tüpler, elektrikli makineler.
- Yeni silah eskisinin geliştirme seviyesini **devralır**; oyuncunun harcadığı altın boşa gitmez.
- "Araç" deyince hem aletleri hem taşıtları anladım: el arabası erken, kamyonet geç açılır `[VARSAYIM]`.

**Hız denetimi:** Simülasyonda reklamsız oyuncu bütün ağacı 30. gecede, reklamlı oyuncu 22. gecede bitiriyor. İkisine de oyun boyunca araştıracak bir şey kalıyor.

### 2.13 Ateş, ısınma ve yemek

Ateş, kamp kapısının hemen dışındadır. Bu sistem oyunu zorlaştırmak için değil, **akşamları sıcak bir an** yaratmak için var. Bu yüzden kimse açlıktan veya soğuktan ölmez.

| | Yapılırsa | Yapılmazsa |
|---|---|---|
| **Ateş** (gecede 6 odun) | Normal atış hızı, bahçe aydınlık | Atış hızı −%15 |
| **Yemek** (kahraman başına 2 yiyecek) | Can tam dolar | Can yalnız yarıya kadar dolar |
| **Pişmiş et** (ateş yanıyorsa) | O gece +%10 hasar | Bonus yok |

- **Soğuk geceler (12–14 ve 22–24):** Kar yağar, ateş 18 odun ister, meyve biter. Av ve odun stoku önem kazanır. Oyuncu iki gün önceden uyarılır.
- Odun yetiyorsa ateş kendiliğinden yanar; oyuncu her akşam buton aramaz.
- Alacakaranlıkta kampa dönenler ateşin çevresine oturur, elini ısıtır, yemek yer, sonra nöbet yerine geçer.

### 2.14 Oyuncu seviyesi

**XP yalnız zombi öldürünce kazanılır.** Maden, odun, av veya reklam XP vermez. Kahramanın, taretin veya tuzağın öldürmesi fark etmez.

Bir zombinin XP'si altınıyla aynıdır: yürüyen 1, koşan 2, zıplayan 2, tüküren 3, zırhlı 4; bosslar 50, 400, 2.000.

| Seviye | Toplam XP | Yaklaşık gece | Karakter | Kule ve taret | Tuzak | Açılan |
|---|---|---|---|---|---|---|
| 1 | 0 | 1 | 1 | 0 | 0 | |
| 2 | 8 | 2 | 2 | 0 | 0 | Taş aletler |
| 3 | 28 | 4 | 2 | 0 | 0 | **Sur** |
| 4 | 57 | 6 | 3 | 1 | 0 | **Kule** |
| 5 | 98 | 7 | 4 | 2 | 2 | **Tuzak** |
| 6 | 158 | 9 | 4 | 2 | 4 | |
| 7 | 249 | 11 | 5 | 3 | 6 | Karakter satın alma |
| 9 | 591 | 14 | 5 | 4 | 10 | |
| 10 | 899 | 16 | 6 | 4 | 12 | |
| 11 | 1.360 | 17 | 6 | 5 | 14 | |
| 12 | 2.052 | 19 | 6 | 6 | 16 | |
| 13 | 3.090 | 21 | 6 | 7 | 18 | |
| 14 | 4.647 | 23 | 6 | 8 | 20 | |

- Reklam XP vermediği için reklam izleyen, sınırları izlemeyenden önce açamaz. Altınla hızlanır ama oyunu atlayamaz.
- Kaybedilen gecede öldürülen zombilerin XP'si kalır.
- Karakter sınırı doluyken mahsur biri bulunursa kaybolmaz: haritada işaretlenir ve yer açılınca kampa gelir.
- Seviye atlayınca ekranda kısa bir kutlama ve açılan şey gösterilir.

Oyuncu seviyesi ile **karakter seviyesi** (Bölüm 2.11, altınla alınır) farklı şeylerdir. Ekranda biri yıldız, diğeri ok simgesiyle gösterilir.

### 2.15 Depo ve aletler

Kampın kendi depo yeri vardır; daha fazlası için kampın dışına odunluk, taş ambarı, demir deposu ve kiler kurulur (Bölüm 2.6). Miktarlar ekranda ve kamp penceresinde yazar, kurulan depolar doldukça dolu görünür. Boştaki aletler alet tezgâhının tahtasında asılıdır.

**Alet kuralı:** Bir alet aynı anda bir kişinindir. Başlangıçta 1 kötü balta ve 1 kötü kazma vardır, yani iki kişi birlikte odun kesecekse ikinci balta üretilmelidir. İşe yollanan kahraman uygun en iyi boş aleti depodan kendisi alır, dönünce geri bırakır.

| Alet (balta veya kazma) | Hız | Bedel | Şart |
|---|---|---|---|
| Kötü | 1x | 6 odun, 3 taş | Başta birer tane var |
| Taş | 1,4x | 10 odun, 8 taş | Oyuncu seviyesi 2 |
| Demir | 1,9x | 10 odun, 12 demir | Araştırma: Demir aletler |
| Çelik | 2,5x | 15 odun, 25 demir | Araştırma: Çelik aletler |

- Üretim için alet tezgâhı kurulmalıdır; tezgâha dokununca yapılır, 10 saniye sürer. Eski alet yenisine dönüştürülebilir, malzemesinin yarısı düşülür.
- Aletler kırılmaz `[VARSAYIM]`. Telefonda sürekli alet onarmak keyifsiz bir iştir.
- Aleti olmayan kahraman boş kalmaz: meyve toplar, avlanır, keşfeder veya araştırır.
- Aletin seviyesi elde görünür: taş uçlu, demir, parlak çelik.

### 2.16 Keşif ve mahsur kalanlar

Sabahları kahraman sisli bölgelere yollanır. Haritada yalnız **3** insan vardır.

| | Kim | Yer | Nasıl bulunur | Neden değerli |
|---|---|---|---|---|
| 1 | **Sapancı** | 35 m, yakında | 2. sabah duman ve yardım sesi | Avcı; ikinci bir çift el |
| 2 | **Mucit** | 70 m, gizli | Yıkık atölye; yerdeki kablolar ve kısa telsiz cızırtısı ipucu verir | Bilim 5, tezgâhı hızlandırır |
| 3 | **Okçu** | 95 m, gizli | Ağaçlara saplı oklar izlenir, sonunda mağara vardır | En uzun menzil, en iyi avcı |

- İpuçları sırayla çıkar: Mucit'inki 5. sabahtan, Okçu'nunki 8. sabahtan sonra. Dikkatli oyuncu ipucu olmadan da daha erken bulabilir.
- Bulununca küçük bir an yaşanır: kahraman elini uzatır, kişi ayağa kalkar, birlikte kampa koşarlar. Gizli ikisinin başında birkaç gündüz zombisi olur.
- 95 metre gidiş yaklaşık 24 saniye sürer; dönüşü hesaba katmayan oyuncu akşama yakalanır.
- Keşifte ayrıca küçük sandıklar (odun, demir, biraz altın) bulunur; insan bitince de keşfin anlamı kalır.
- Yerler her yeni oyunda birkaç hazır noktadan seçilir `[VARSAYIM]`.

### 2.17 Yeniliklerin sırası

Hepsi birden verilirse telefonda ezici olur. Oyuncu her gün en çok bir iki yeni şey öğrenir:

| Gün | Yeni |
|---|---|
| 1 | Balta, kazma, odun, altın; ilk gece |
| 2 | Keşif, Sapancı; taş aletler |
| 3 | Tezgâh, meyve ve yemek |
| 4 | Sur ve inşa modu; ateş; koşan zombi |
| 5 | Mucit'in ipucu; demir |
| 6 | İlk kule; kuzey yönü |
| 7 | Tuzak; avcılık; zıplayan zombi |
| 8 | Okçu'nun ipucu; 2. aşama tezgâh |
| 11 | Karakter satın alma; güney yönü; tüküren zombi |
| 12 | İlk soğuk gece |

---

## 3. Motor: neden artık Unity?

PC düşünürken Godot önermiştim. Mobil ve reklam gelirinde denge değişiyor:

| Ölçüt | Unity 6.7 LTS | Godot 4.8 |
|---|---|---|
| Reklam SDK'sı | **Google'ın kendi resmî eklentisi** | Topluluk eklentileri (iyi olanlar var, ama bakımı gönüllülere bağlı) |
| Mobilde C# | Olgun (IL2CPP) | Belgelerde uzun süre "deneysel" olarak geçti |
| ARM işlemcide hız | Burst derleyicisi | Karşılığı için C++ gerekir |
| Kahraman animasyonu | Çok iyi, hazır insan iskeleti aktarımı | Yeterli |
| Kodu benim yazmam | Orta: bazı işleri editörde sen yapacaksın | Daha kolay |
| Maliyet | 200.000 dolar gelir/fona kadar ücretsiz | Tamamen ücretsiz |

**Belirleyici neden:** Oyunun geliri reklamdan gelecek. Reklam SDK'sı bozulursa gelir durur. Bu parçanın resmî destekli olması, Godot'un kolaylıklarından daha önemli.

**Bunun bedeli:** Unity'yi buradaki ortamda çalıştıramıyorum. Önlem olarak oyun kurallarını Unity'den bağımsız saf C# yazacağız; onları burada derleyip test edebilirim. Görüntü, reklam ve arayüz kodunu ise senin Unity'de denemen gerekecek.

### 3.1 Önceki ölçüm hâlâ işe yarıyor mu?

Evet, yönteme dair sonucu geçerli. Godot'ta 2.000 zombide "her zombi ayrı nesne" 44,7 ms, C# dizileri 0,27 ms sürmüştü. Unity'de de zombileri ayrı GameObject yapmayacağız.

**Sayılar telefona taşınmaz.** Ölçüm sunucu işlemcisinde, görüntüsüz yapıldı. Telefonda asıl sınır büyük olasılıkla ekran kartı ve ısınma olacak. Gerçek değerleri Aşama 1'de telefonda alacağız.

---

## 4. Reklam ve ekonomi

### 4.1 İlkeler

1. **Reklam destek verir, kapı kapatmaz.** Hiç reklam izlemeyen de oyunu bitirebilir.
2. Reklam izleyen kabaca **2 kat hızlı** ilerler (altında 1,6–2, elmasta 2). Daha fazlası oyunu anlamsızlaştırır, daha azı izletmez.
3. Reklamı her zaman **oyuncu başlatır**. Savaş ortasında reklam çıkmaz.
4. Ödül butonda açıkça yazar: "Reklam izle: +3 elmas".
5. Reklam yüklenmediyse buton görünmez veya pasif olur. Hata mesajı ile uğraştırmayız.

### 4.2 Para birimleri

| | Altın | Elmas |
|---|---|---|
| Ücretsiz kaynak | Öldürülen zombi, maden | Günlük görev (15/gün), her boss (20) |
| Reklamla | O gece düşen altın 2x, tüccar | Elmas sandığı |
| Harcanır | Silah ve karakter seviyesi, yeni kahraman, kamp, kule, taret, sur | Özel kahraman, anında iyileşme, kostüm |

### 4.3 Reklam yerleri

| Yer | Ödül | Sınır | Neden izlenir |
|---|---|---|---|
| **Şafak: altını ikiye katla** | O gece zombilerden düşen altın 2x | Gecede 1 | Oyuncu yeni kazanmış, en doğal an |
| **Elmas sandığı** | 3 elmas | Günde 5 | Düzenli alışkanlık |
| **Gezgin tüccar** | Son günkü altın kazancının yarısı (en az 5) | 2 oyun gününde 1 | Eksik kalan yükseltme tamamlanır |
| **Çalışkan gün** | O gün toplama hızı 2x | Günde 3 | Plan yapan oyuncuya |
| **İlham** | O gün araştırma puanı 1,5x | Oyun gününde 1 | Yeni silahı bekleyen oyuncuya |
| **Yaralıyı iyileştir** | Kahraman hemen döner | Yaralı başına 1 | Hatanın telafisi |
| **Son direniş** | Yıkılan kamp %50 canla kalkar | Gecede 1 | En güçlü istek anı |
| **Çevrimdışı kazanç 2x** | Yokken toplananın iki katı | Girişte 1 | Geri dönüşü ödüllendirir |

Çevrimdışı kazanç: kahramanlar oyuncu yokken normal hızın %10'uyla çalışır, en çok 4 saat birikir.

### 4.4 Denge kontrolü

| Oyuncu | Günlük elmas | 150 elmaslık Pompalı |
|---|---|---|
| Reklam izlemeyen | 15 | 10 gün |
| Günde 5 sandık açan | 30 | 5 gün |

Elmasta hız farkı 2 kat. (Boss elması ikisinde de aynı, tabloya katılmadı.)

**Altın, 30 gecelik simülasyon.** Varsayım: bir kahraman hep altın kazar, oyuncu her gün en ucuz yükseltmeyi alır, silah, karakter, kamp, kule ve taret satın alır.

| Geceye kadar toplam altın | 5 | 10 | 15 | 20 | 25 | 30 |
|---|---|---|---|---|---|---|
| Reklamsız | 108 | 465 | 1.511 | 4.623 | 12.630 | 34.038 |
| Şafak ve tüccar reklamıyla | 179 | 851 | 2.717 | 8.857 | 23.666 | 66.607 |

| Dalgayı temizleme süresi | 10 | 20 | 25 | 30 |
|---|---|---|---|---|
| Reklamsız | 15 sn | 41 sn | 50 sn | 107 sn |
| Reklamlı | 12 sn | 31 sn | 42 sn | 87 sn |

- Reklam izleyen altında **1,6–2 kat** hızlı. Karakter, kule ve tuzak sınırları XP'ye bağlı olduğu için ikisinde aynı gecede açılır.
- Bu listedeki her şey toplam ~73.000 altın. Reklamsız oyuncu 30. geceye 8 kulesi dolu, gelişimin yaklaşık yarısını almış girer. Reklamlı oyuncu neredeyse hepsini alır.
- 30. gece reklamsız oyuncuda 90 saniyeyi biraz aşıyor; son boss gecesi için uygun.

**Simülasyonun bilmedikleri:** Ateş gücü dört yöne bölünmüyor, zombilerin kampa verdiği hasar hesaplanmıyor, oyuncunun kurduğu düzen, sur, tuzak, Pompalı, özellikler, yemek, ateş ve araştırmayla açılan silahlar yok. Yani "reklamsız bitirilebilir" henüz **hedef**, kanıt değil. Aşama 4 ve 5'te gerçek oyun kurallarıyla ölçeceğiz.

### 4.5 Teknik kurulum

- **AdMob** ile başlarız. Yeterli oyuncu gelince mediation ile başka reklam ağları (örneğin Unity Ads) eklenir; ağlar yarışınca gelir artabilir.
- Bütün reklam kodu tek bir arayüzün arkasında durur. Ağ değişirse oyun kodu değişmez.

```csharp
public interface IRewardedAds {
    bool IsReady(AdPlacement place);
    void Show(AdPlacement place, Action<AdResult> onDone);  // Rewarded, Closed, Failed
}
```

- Üç uygulaması olur: gerçek AdMob, editör için sahte reklam, testler için otomatik cevap.
- Ödül yalnız SDK "ödül kazanıldı" dediğinde ve **bir kez** verilir. Reklamı erken kapatan ödül almaz, ceza da almaz.
- Ödül verilir verilmez kayıt yapılır. Uygulama kapanırsa elmas kaybolmaz.
- Reklam sırasında oyun ve ses durur. Sonraki reklam önceden yüklenir.
- Sınırlar ve ödüller veri dosyasında durur; ileride uzaktan ayarlanabilir.
- Sunucu taraflı doğrulama (SSV) ilk sürümde yok, çünkü sunucu gerektirir. Oyun tek kişilik olduğu için risk düşük. Sıralama veya çevrimiçi özellik gelirse eklenir.

### 4.6 Uyulması gereken kurallar

- Her ödüllü reklamdan önce yapılacak iş ve ödül **açıkça** yazılmalı, kullanıcı açıkça kabul etmeli.
- Birden fazla reklam gerekiyorsa sayı baştan söylenmeli.
- Rastgele ödül verilecekse şans olduğu ve olası ödüller belirtilmeli. Bu yüzden sandığı **sabit ödüllü** yaptım.
- **Geliştirirken yalnız test reklamı kullan. Kendi gerçek reklamlarına tıklama;** AdMob hesabı kapatılabilir.
- Avrupa için onay ekranı (Google UMP), iOS için izleme izni (ATT), KVKK için gizlilik politikası gerekir.
- Hedef yaş 13+ `[VARSAYIM]`. Çocukları hedeflemek reklam kurallarını çok ağırlaştırır. Kan efektleri sade tutulur.

---

## 5. Çok zombi, yüksek FPS

### 5.1 Temel kural

> Zombi bir nesne değildir. Zombi, dizilerdeki bir satırdır.

Konum, hız, can ve animasyon zamanı ayrı dizilerde durur. Oyun sırasında bellek ayrılmaz; telefonda çöp toplayıcı takılması çok belli olur.

### 5.2 Her simülasyon adımı

Saniyede 30 adım; çizim iki adım arasını yumuşatır.

1. **Uzamsal ızgara:** Her zombi yalnız yakınındaki hücrelere bakar.
2. **Akış alanı:** Kampa giden yol bütün zombiler için bir kez hesaplanır. Sur parçaları geçilmez değil, **canına göre pahalı** yoldur; sürü böylece açıklığı arar, yol çok uzarsa en zayıf parçayı kırar. Yapı kurulunca veya yıkılınca hesap birkaç kareye bölünerek yenilenir.
3. **Hedef:** 8 metre içinde dışarıda kahraman varsa ona, yoksa kampa yürür. Sur parçası yıkılınca yol yenilenir ve sürü gediğe akar. Zıplayan suru yok sayar, tüküren menzile girince durur.
4. **İtişme:** Kalabalık iç içe geçmez, surda yığılır.
5. **Saldırı, hasar, ölüm.**

Ağır döngüler ham bellek üzerinde çalışan sade fonksiyonlar olarak yazılır. Unity'de Burst işi (job) olarak, burada ise normal .NET testiyle çalışır.

### 5.3 Çizim

- Animasyonlar önceden dokuya kaydedilir (**VAT**), GPU oynatır. Zombide iskelet hesabı olmaz.
- Zombiler gruplar hâlinde `RenderMeshInstanced` ile çizilir. Daha hızlı olabilecek "indirect" yöntem bazı eski Android ekran kartlarında sorun çıkarabildiği için ilk tercih değil.
- Model: yakın 600, uzak 250 üçgen. Tek materyal, tek doku atlası, saydamlık yok.
- Zombi gölgesi basit lekedir. Gerçek gölge yalnız kamp ve kahramanlarda.
- 3 gövde, renk ve boy farkı, farklı başlangıç karesi ile kopya görüntüsü kırılır.
- En çok 150 ceset kalır, eskiler toprağa gömülür.
- Her zombi türü ayrı toplu çizim grubudur. Zıplama yüksekliği ve tuzakta kalma dizide birer değerdir; asit, mermi sistemiyle aynı yapıyı kullanır.
- Boss tek olduğu için gerçek iskelet, ayrıntılı model ve gerçek gölge alır.
- Kırmızı siluet yalnız çadır ve yapıların arkasındaki zombilere uygulanır; bütün sürüyü iki kez çizmeyiz.
- **Altın paralar** da nesne değil dizi satırıdır, tek seferde toplu çizilir. Ekranda en çok 200 para olur; sınır aşılınca yakın ölümler tek büyük paraya birleşir. Para sesi saniyede en çok 12 kez çalar.

### 5.4 Hedefler (Aşama 1'de telefonda doğrulanacak)

| Telefon | Aynı anda zombi | FPS |
|---|---|---|
| Üst seviye | 1.000 | 60 |
| Orta (son 3–4 yılın orta sınıfı) | 500 | 60 |
| Alt (3–4 GB RAM) | 250 | 30 sabit |

| 60 FPS'te 16,6 ms'lik kare | Pay |
|---|---|
| Zombi simülasyonu | 2 ms |
| Kahraman, mermi, efekt | 2 ms |
| Arayüz, ses | 1,5 ms |
| Çizim hazırlığı | 4 ms |
| Yedek (ısınınca yavaşlama için) | 7 ms |

**Isınma:** İlk dakikadaki FPS yanıltır. Ölçüt, **15 dakika oyundan sonraki** FPS'tir. Oyun ısınmayı izler ve sırayla çözünürlüğü, parçacıkları, zombi sınırını düşürür.

**Diğer sınırlar:** RAM 600 MB altı, ilk indirme 150 MB altı, açılış 5 saniye altı.

---

## 6. Animasyon ve silah hissi

### 6.1 Kahraman

En çok 6 kahraman olduğu için gerçek iskelet ve Animator kullanılır.

- **Alt ve üst gövde ayrı:** Bacaklar koşarken gövde nişan alır ve ateş eder.
- **Yürüyüş-koşu karışımı** hıza göre akar, ayak kaymaz.
- **Nişan IK'sı** gövde, kol ve başı hedefe döndürür.
- **Eklemeli geri tepme** alttaki hareketi kesmez.

**Yumuşaklık kuralları** (bütün animasyonlar için)

1. **Kesme yok.** Her geçiş 0,15–0,25 saniyede karışır. İş yarıda kesilirse önce salınım biter, sonra dönülür.
2. **Hız birden değişmez.** Kahraman hızlanarak başlar, yavaşlayarak durur; dönüş bir yay çizer.
3. **Hazırlık ve devam.** Balta önce geri çekilir, vurduktan sonra gövde ileri taşar.
4. **Vücut hedefe uyar.** El, baltanın ve kazmanın sapını IK ile tutar; vuruş ağacın gerçek yerine denk gelir.
5. **İkincil hareket.** Çanta, saç, atkı ve yay kirişi hareketi yarım adım geriden, yay gibi izler.
6. **Dünya cevap verir.** Ağaç titrer, çalı sallanır, yaprak dökülür, taş kıvılcım çıkarır.
7. **Hiçbir şey tam durmaz.** Beklerken nefes alır, etrafa bakar, ağırlığını değiştirir.
8. **Her şey aynı anda oynamaz.** Yan yana çalışan iki kişinin ritmi biraz farklıdır.

**İş animasyonları**

| İş | Görünen hareket |
|---|---|
| Ağaç kesme | Geri çek, vur, gövde titrer, yonga uçar; son vuruşta ağaç yavaşça başlayıp hızlanarak devrilir, yerde seker, kütüklere ayrılır |
| Maden | Ağır kazma salınımı, vuruşta sekme ve kıvılcım, kaya kademe kademe küçülür |
| Çalı ve meyve | Çömelme, elle toplama, sepete koyma; dal geri yaylanır |
| Av | Eğilerek yaklaşma, yayı yavaş germe, atış; hayvan yumuşakça yere yatar, kan gösterilmez |
| Taşıma | Yük sırtta sallanır, adım kısalır; kamp kapısında indirip doğrulur |
| Tezgâh | Eğilip çalışma, çekiç, aleti kaldırıp inceleme, buluşta sevinme |
| Ateş başı | Odun atma, oturma, el ısıtma, yemek yeme |
| Hayvanlar | Otlama, başını kaldırıp dinleme, ürkme, kaçış |

| Grup | Diğer klipler |
|---|---|
| Hareket | bekleme (3 çeşit), yürüme, koşma, yüklü yürüme, durma, dönme |
| Silah | nişan, ateş, şarjör değiştirme, yay germe-bırakma, sapan germe, taş fırlatma |
| Durum | vurulma, düşme, yerde, kaldırılma, üşüme |

Ağaç, çalı ve ot rüzgârda **shader ile** sallanır; her biri için ayrı işlemci hesabı olmaz.
Zombi: 3 yürüyüş, koşu, çömelme-zıplama-iniş, tükürme, 2 saldırı, 2 vurulma, tuzakta çırpınma, 3 ölüm.
Boss: yürüyüş, 2 özel saldırı, sersemleme, zırh kırılması, ölüm.
Taret: hedefe dönme, geri tepme, namlu ısınması (kodla yapılır, klip gerekmez).

**FPS'e etkisi:** Bu ayrıntılı animasyonlar yalnız en çok 6 kahraman ve 8 hayvanda çalışır. Hayvanlar gece ormana çekilir; yani kalabalık zombi anında ek yük olmaz.

### 6.2 Bir tabanca atışı

| Zaman | Olay |
|---|---|
| 0 ms | Namlu alevi, ses, isabet hesabı |
| 0–30 ms | Mermi izi |
| 0–80 ms | Kol ve omuz teper, çok hafif kamera sarsıntısı |
| 20 ms | Boş kovan fırlar |
| isabet | Zombi parlar, vurulduğu yönde sarsılır, parçacık çıkar |
| ölüm | Son vuruşun yönüne düşer; büyük ölümlerde hafif telefon titreşimi |

Tabanca anında isabet eder; ok, sapan ve taş havada kavis çizer. Efektler havuzdan gelir. Titreşim ve sarsıntı ayarlardan kapatılabilir.

---

## 7. Kod yapısı

```
Assets/
├─ Game/
│  ├─ Sim/        saf C#, UnityEngine yok → burada test edilebilir
│  │  ├─ World, DayCycle
│  │  ├─ Zombies/   ZombieStore, SpatialGrid, FlowField, WaveSpawner, Behaviors, Boss
│  │  ├─ Heroes/    Hero, HeroStateMachine
│  │  ├─ Combat/    Weapon, ProjectileStore, HitQuery
│  │  ├─ Economy/   Wallet, CoinDrops, WeaponUpgrades, HeroLevels, OfflineIncome, RewardLimits
│  │  ├─ Building/  BuildGrid, Builder, PlacementRules, PathFinder
│  │  ├─ Player/    PlayerLevel, Xp, UnitLimits
│  │  └─ World/     FogOfWar, Survivors, Tools, Storage, Gathering, Animals, Research, Campfire, Food, ColdNights
│  ├─ View/       ZombieRenderer, HeroView, CoinRenderer, EffectsPool, CameraRig
│  ├─ Ads/        IRewardedAds, AdMobAds, FakeAds, Consent
│  ├─ UI/         HUD, yükseltme, şafak özeti, sandık
│  ├─ Platform/   kayıt, kalite seviyesi, ısınma, titreşim
│  └─ Editor/     sahne kurucu, VAT pişirici
├─ Data/          silah, zombi, dalga, fiyat, reklam ödülü (JSON)
└─ Art/           model, animasyon, ses, shader
Tests/            .NET testleri ve denge simülasyonu
```

- Kurallar (`Sim`) görüntüyü bilmez. Görüntü kuralları okur, değiştirmez.
- Sahneleri mümkün olduğunca kod kurar; editörde elle yapacağın iş az kalır.
- Cüzdan işlemleri tek yerden geçer. Kayıt önce geçici dosyaya yazılır, sonra yer değiştirir; yarıda kapanan uygulama kaydı bozmaz.
- Çevrimdışı kazanç 4 saatle sınırlı olduğu için telefon saatini değiştirmenin getirisi küçüktür.

**Kahraman durumları**

```
Bekle → KaynağaGit → Topla → EveDön → Boşalt → (başa)
Bekle → HayvanıİzleVur → Taşı → EveDön
Bekle → TezgâhaGit → Araştır
Bekle → Keşfet → (MahsurBul → BirlikteDön)
Akşam: EveDön → AteşBaşı → Çatı
Her durumdan:  "Geri çağır" → KampaDön → NöbetYerineGeç
               zombi yakın → Savun → Düştü → Yaralı → İyileşti
```

---

## 8. Asset kaynakları

| İhtiyaç | Kaynak | Not |
|---|---|---|
| İnsan ve zombi animasyonu | Mixamo | Ücretsiz Adobe hesabı ister; oyunda ticari kullanım serbest, ham dosyaları dağıtmak yasak |
| Low-poly model, doğa, kamp, hayvan | Quaternius, Kenney | Genelde CC0; lisansı indirirken kontrol edeceğiz |
| İş animasyonları | Mixamo + kendi düzenlemelerimiz | Balta, kazma, oturma gibi klipleri Aşama 3'te arayacağız; eksik olanı kodla veya Blender'da tamamlarız |
| Ses | Kenney, Freesound | Freesound'da her sesin lisansı ayrı, reklamlı oyunda ticari izin şart |

Mixamo dosyaları herkese açık GitHub deposuna konmamalı. Asset gelene kadar basit şekillerle ilerleriz.

---

## 9. Geliştirme aşamaları

| Aşama | Yapılacak | Bitti sayılması için |
|---|---|---|
| **0. İskelet** | Unity projesi, klasörler, kamera, zemin, kutulardan kamp, serbestçe konabilen deneme kulesi, FPS göstergesi, Android çıktısı | APK **senin telefonunda** açılıyor, kule parmakla rahat yerleştiriliyor |
| **1. Sürü** | Simülasyon, VAT, toplu çizim | 500 zombi, orta telefonda **15 dakika sonra** 60 FPS |
| **2. Kahraman ve ateş** | Dokunmatik, hareket, nişan, tabanca | Tek kahramanla ateş etmek tatmin edici |
| **3. Kaynak** | Ağaç kesme, maden, çalı ve meyve, taşıma, **balta-kazma, depo**, yumuşaklık kuralları | Kahraman kendi başına çalışıyor ve **izlemesi keyifli** |
| **4. Gece-gündüz** | Evreler, yürüyen ve koşan zombi, kamp canı, altın ve **XP**, **inşa modu ile ahşap sur**, keşif ve Sapancı, ateş başı, kampa çağırma, yaralanma | **Baştan sona oynanan ilk sürüm** |
| **5. Ekonomi** | Silah ve karakter yükseltme, oyuncu seviyesi sınırları, kamp seviyeleri, kule ve makineli taret, tezgâh ve 1. aşama araştırmalar, yemek, özellikler, elmas, kayıt, **sahte reklamlar** | Simülasyonda reklam avantajı 1,6–2 kat arasında |
| **6. Gerçek reklam** | AdMob, onay ekranı, sınırlar | Test reklamları bütün yerlerde doğru ödül veriyor |
| **7. İçerik** | Zıplayan, tüküren, zırhlı, 3 boss, Mucit ve Okçu keşfi, avcılık, soğuk geceler, kalan araştırmalar, bütün taretler, tuzaklar, silahlar, 30 gece | 30. gece oynanabiliyor |
| **8. Yayın** | Ses, eğitim, mağaza sayfası, kapalı test | Google Play'de yayında |

Sahte reklamlar Aşama 5'te geldiği için ekonomiyi AdMob hesabı beklemeden deneyebiliriz. Aşama 4 sonunda durup "Reklam olmadan da eğlenceli mi?" diye bakacağız.

**İlk sürümde yok:** çok oyunculu, sıralama, uygulama içi satın alma, birden fazla harita.

---

## 10. Yayın gereksinimleri

| Konu | Android | iOS |
|---|---|---|
| Hesap | 25 dolar, tek sefer | Yıllık ücretli Apple üyeliği |
| Bilgisayar | Windows yeterli | Mac gerekir |
| Test | Kasım 2023 sonrası kişisel hesapta **en az 12 kişi, kesintisiz 14 gün** kapalı test | TestFlight |
| Teknik | AAB, Android 16 (API 36) hedefi, 16 KB sayfa desteği | İzleme izni metni |

12 test kişisini erken bul ve birkaç yedek ekle; biri ayrılırsa süre aksayabilir. Kuralları yayından önce tekrar kontrol edeceğiz.

---

## 11. Ölçülecekler

Yayından sonra kararları tahminle değil bu sayılarla veririz:

- 1., 7. ve 30. günde geri dönen oyuncu oranı
- Oyuncu başına günlük izlenen ödüllü reklam ve hangi yerde izlendiği
- Hangi gecede oyun bırakılıyor
- Telefon modeline göre FPS ve çökme

---

## 12. Riskler

| Risk | Önlem |
|---|---|
| Telefon ısınır, FPS düşer | 15 dakika ölçütü, otomatik kalite düşürme |
| Reklam ekonomisi oyunu bozar | Günlük sınırlar, simülasyon, reklamsız bitirilebilme şartı |
| Reklam geliri düşük kalır | Önce oyuncuyu elde tutmaya bak, sonra mediation ekle |
| AdMob hesabı kapanır | Yalnız test reklamı, politika metinlerine uyum |
| Unity kodunu burada çalıştıramıyorum | Kurallar saf C# ve testli; görüntüyü küçük adımlarla sana denetirim |
| Dört yön küçük ekranda takip edilemez | Kenar okları, otomatik hedef alma, yönlerin yavaş açılması. Yetmezse arka yön kapatılır |
| Parmakla inşa zor gelir | Kareye oturma, büyütülmüş hayalet, geri al, oyunun durması; Aşama 0'da ilk denenen şey |
| Çok fazla sistem oyuncuyu boğar | Günde bir iki yenilik (Bölüm 2.17), cezasız açlık ve soğuk |
| Proje büyür, bitmez | "İlk sürümde yok" listesi; kule, tuzak ve bosslar Aşama 4 eğlenceli çıkmadan yapılmaz |

---

## 13. Senin kurman gerekenler

1. **Unity Hub** ve **Unity 6.7 LTS**. Kurarken "Android Build Support" ile altındaki SDK/NDK ve OpenJDK seçeneklerini işaretle.
2. USB hata ayıklaması açık bir **Android telefon**.
3. VS Code veya Rider, ayrıca Git.
4. Aşama 1'de ücretsiz Adobe hesabı (Mixamo).
5. Aşama 6'da AdMob, Aşama 8'de Google Play hesabı. Şimdi gerekmez.

---

## 14. Bekleyen kararlar

Cevap gelmezse varsayılanla ilerlerim.

| # | Soru | Varsayılan |
|---|---|---|
| 1 | Test edeceğin telefonun modeli? | Orta seviye Android |
| 2 | iOS da ilk yayında olsun mu, Mac'in var mı? | Hayır, önce Android |
| 3 | Eğik kameralı 3D ve yatay ekran uygun mu? | Evet |
| 4 | Yalnız ödüllü reklam mı, geçiş reklamı da olsun mu? | Yalnız ödüllü |
| 5 | Kahraman yaralansın mı, kalıcı mı ölsün? | Yaralansın |
| 6 | İleride elmas parayla da satılsın mı? | İlk sürümde hayır |
| 7 | Düşen altın kendiliğinden mi toplansın? | Evet |
| 8 | 10, 20 ve 30. gece bossları hangileri olsun? | Koçbaşı, Kalkanlı, Çağıran |
| 9 | "Araçlar" taşıt da olsun mu, yalnız alet mi? | İkisi de: el arabası ve kamyonet |
| 10 | Aletler kırılsın mı? | Hayır |
| 11 | Açlık ve soğuk yalnız zayıflatsın mı, can da götürsün mü? | Yalnız zayıflatsın |

---

## Kaynaklar

- Unity 6.7 LTS: https://gamesbeat.com/unity-6-7-lts-update-completes-unity-6-and-bridges-to-unity-7/
- Unity lisans koşulları: https://unity.com/products/pricing-updates
- Google Mobile Ads Unity eklentisi: https://developers.google.com/admob/unity
- AdMob mediation, Unity Ads: https://developers.google.com/admob/unity/mediation/unity
- Ödüllü reklam politikası: https://support.google.com/admob/answer/7313578
- Sunucu taraflı doğrulama: https://support.google.com/admob/answer/9603226
- Godot AdMob eklentisi (Poing Studios): https://store.godotengine.org/asset/poingstudios/admob/
- Godot C# mobil desteği (4.3 belgesi): https://docs.godotengine.org/en/4.3/tutorials/scripting/c_sharp/index.html
- Google Play 12 kişi / 14 gün kuralı: https://support.google.com/googleplay/android-developer/answer/14151465
- Google Play yayın gereksinimleri: https://www.choicely.com/tutorials/how-to-publish-an-app-on-google-play
- Mixamo kullanım koşulları: https://helpx.adobe.com/gr_en/creative-cloud/faq/mixamo-faq.html
- Bölüm 3.1'deki ölçüm: bu plan için Godot 4.8 .NET ile yapıldı.
