# Normalizasyon – Adım Adım

Veritabanı tasarımına, eczanede elle tutulan bir **satış fişi defterinden** başlanmıştır. Bu defter adım adım 1NF, 2NF ve 3NF'ye getirilmiş ve sonuçta projedeki tablolar elde edilmiştir.

## 0. Normalize Edilmemiş Hali (UNF)

Defterdeki her fiş tek bir satırdır. Satılan ilaçlar aynı hücreye yan yana yazılır:

| SatisNo | Tarih | Personel | Gorev | Musteri | Ilaclar |
|---|---|---|---|---|---|
| 1 | 03.09.2026 | Ayşe Demir | Eczacı | Hasan Öztürk | Augmentin ×1 (152,40), Parol ×2 (29,90) |
| 2 | 10.09.2026 | Mehmet Kaya | Eczane Teknisyeni | – | Aspirin ×1 (35,90), Tylol Hot ×2 (89,90) |
| 3 | 18.09.2026 | Ahmet Yılmaz | Mesul Eczacı | Fatma Koç | Beloc ZOK ×1 (104,20), Coraspin ×2 (41,50) |

**Sorun:** `Ilaclar` sütunu **tekrarlayan grup** içeriyor, değerler atomik değil. Bu hâliyle "Parol kaç adet satıldı?" sorusu SQL ile cevaplanamaz.

## 1. Birinci Normal Form (1NF)

**Kural:** Her hücrede tek (atomik) değer bulunur ve tekrarlayan grup olmaz.

Her ilaç ayrı bir satıra yazılır. Bir satırı tek başına tanımlayan anahtar artık **(SatisNo, Barkod)** bileşik anahtarıdır.

| <u>SatisNo</u> | <u>Barkod</u> | Tarih | CalisanTC | PersonelAd | GorevAdi | MusteriTC | MusteriAd | IlacAdi | KategoriAdi | FirmaAdi | Adet | BirimFiyat |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 8699514010050 | 03.09.2026 | 34567890124 | Ayşe Demir | Eczacı | 11223344556 | Hasan Öztürk | Augmentin BID | Antibiyotik | GSK | 1 | 152,40 |
| 1 | 8699514010012 | 03.09.2026 | 34567890124 | Ayşe Demir | Eczacı | 11223344556 | Hasan Öztürk | Parol 500 mg | Ağrı Kesici | Deva Holding | 2 | 29,90 |
| 2 | 8699514010043 | 10.09.2026 | 45678901236 | Mehmet Kaya | Eczane Teknisyeni | – | – | Aspirin 500 mg | Ağrı Kesici | Bayer Türk | 1 | 35,90 |
| 2 | 8699514010111 | 10.09.2026 | 45678901236 | Mehmet Kaya | Eczane Teknisyeni | – | – | Tylol Hot | Soğuk Algınlığı | Nobel İlaç | 2 | 89,90 |

Tablo 1NF'dedir, ama aynı bilgi tekrar tekrar yazıldığı için üç tür **anomali** vardır:

| Anomali | Örnek |
|---|---|
| **Ekleme** | Yeni gelen bir ilaç, satılana kadar sisteme kaydedilemez, çünkü anahtarın bir parçası olan SatisNo boş olamaz. Satış yapmamış yeni bir çalışan da kaydedilemez. |
| **Güncelleme** | Ayşe Demir'in görevi değişirse, yaptığı tüm satış satırlarının güncellenmesi gerekir. Biri unutulursa veri tutarsızlaşır. |
| **Silme** | Augmentin'in tek satışı silinirse, ilacın kategorisi ve üreticisi bilgisi de kaybolur. |

## 2. İkinci Normal Form (2NF)

**Kural:** 1NF olmalı ve anahtar olmayan her sütun anahtarın **tamamına** bağlı olmalıdır. Bileşik anahtarın yalnızca bir parçasına bağlı sütun olmamalıdır (**kısmi bağımlılık**).

1NF tablosundaki fonksiyonel bağımlılıklar şunlardır:

```
SatisNo           → Tarih, CalisanTC, PersonelAd, GorevAdi, MusteriTC, MusteriAd     (kısmi bağımlılık)
Barkod            → IlacAdi, KategoriAdi, FirmaAdi                                  (kısmi bağımlılık)
(SatisNo, Barkod) → Adet, BirimFiyat                                                 (tam bağımlılık)
```

Kısmi bağımlılıklar ayrı tablolara alınır:

- **SATIS** (<u>SatisNo</u>, Tarih, CalisanTC, PersonelAd, GorevAdi, MusteriTC, MusteriAd)
- **ILAC** (<u>Barkod</u>, IlacAdi, KategoriAdi, FirmaAdi)
- **SATIS_DETAY** (<u>SatisNo</u>\*, <u>Barkod</u>\*, Adet, BirimFiyat)

Bu ayrımla ilaç artık satılmadan da kaydedilebilir ve satışı silinse de ilaç bilgisi kaybolmaz.

> `BirimFiyat`, SATIS_DETAY'da kalır çünkü ilacın **o satıştaki** fiyatıdır, yani (SatisNo, Barkod) çiftine bağlıdır. İlacın güncel fiyatı değişse bile eski fişin tutarı değişmemelidir.

## 3. Üçüncü Normal Form (3NF)

**Kural:** 2NF olmalı ve anahtar olmayan bir sütun, anahtar olmayan **başka bir sütun üzerinden** anahtara bağlı olmamalıdır (**geçişli bağımlılık**).

2NF tablolarında kalan geçişli bağımlılıklar:

```
SATIS:  SatisNo → CalisanTC → PersonelAd, GorevAdi
                  GorevAdi personele bağlıdır (CalisanTC → GorevID → GorevAdi)
        SatisNo → MusteriTC → MusteriAd
ILAC:   Barkod  → KategoriAdi   (aynı kategori adı birçok ilaçta tekrar ediyor)
        Barkod  → FirmaAdi → firmanın telefonu, adresi...
```

Her geçişli bağımlılık kendi tablosuna taşınır ve yerine yabancı anahtar (FK) bırakılır:

| 2NF tablosu | 3NF'de ayrılan tablolar |
|---|---|
| SATIS | **Satislar** (<u>SatisID</u>, SatisTarihi, CalisanID\*, MusteriID\*, ReceteNo, OdemeTuru)<br>**Calisanlar** (<u>CalisanID</u>, TCKimlikNo, Ad, Soyad, GorevID\*, ...)<br>**Gorevler** (<u>GorevID</u>, GorevAdi, Aciklama)<br>**Musteriler** (<u>MusteriID</u>, TCKimlikNo, Ad, Soyad, ...) |
| ILAC | **Ilaclar** (<u>IlacID</u>, Barkod, IlacAdi, KategoriID\*, UreticiID\*, ...)<br>**Kategoriler** (<u>KategoriID</u>, KategoriAdi, Aciklama)<br>**Ureticiler** (<u>UreticiID</u>, FirmaAdi, Telefon, Email, Adres) |
| SATIS_DETAY | **SatisDetaylari** (<u>SatisDetayID</u>, SatisID\*, IlacID\*, Adet, BirimFiyat) |

Ayrıca `PersonelAd` ve `MusteriAd` sütunları **Ad** ve **Soyad** olarak ikiye bölünmüştür. Bu hem 1NF'nin atomiklik kuralına daha sıkı uyar, hem de "Soyad'a göre arama" raporunu mümkün kılar.

### Yapay (surrogate) anahtar tercihi

Barkod ve TC Kimlik No doğal anahtarlardır. Bunun yerine birincil anahtar olarak otomatik artan `IlacID`, `CalisanID` vb. kullanılmıştır, çünkü:

- Barkod veya TC yanlış girilip düzeltildiğinde, ona bağlı tüm FK'lerin güncellenmesi gerekmez.
- INT anahtarlar CHAR(13) anahtarlardan daha küçük ve hızlıdır.
- Müşterinin TC'si boş olabilir. NULL olabilen bir sütun birincil anahtar olamaz.

Doğal anahtarlar yine de **UNIQUE** kısıtıyla korunur, bu yüzden aynı barkod iki kez girilemez.

## 4. BCNF Kontrolü

**Kural:** Her fonksiyonel bağımlılıkta sol taraf (belirleyen) bir **aday anahtar** olmalıdır.

| Tablo | Belirleyenler | Aday anahtar mı? |
|---|---|---|
| Ilaclar | IlacID, Barkod | İkisi de aday anahtar (Barkod UNIQUE) ✔ |
| Calisanlar | CalisanID, TCKimlikNo | İkisi de aday anahtar ✔ |
| Kullanicilar | KullaniciID, KullaniciAdi | İkisi de aday anahtar ✔ |
| SatisDetaylari | SatisDetayID, (SatisID, IlacID) | İkisi de aday anahtar (UNIQUE kısıtı var) ✔ |
| KullaniciYetkileri | (KullaniciID, Modul) | Birincil anahtar ✔ |
| Diğerleri | Sadece birincil anahtar | ✔ |

Bu nedenle şema **BCNF**'yi de sağlar.

## 5. Bilinçli Olarak Tutulan Hesaplanabilir Değerler

| Sütun | Neden tutuluyor? | Tutarlılık nasıl korunuyor? |
|---|---|---|
| `Satislar.ToplamTutar` | Raporlarda her seferinde SUM hesaplanmasın diye | `trg_SatisDetaylari_Insert` / `_Delete` trigger'ları her değişiklikte yeniden hesaplar |
| `SatisDetaylari.AraToplam` | Adet × BirimFiyat | Hesaplanan sütun (`AS (Adet * BirimFiyat) PERSISTED`), elle değiştirilemez |
| `Ilaclar.StokMiktari` | Anlık stoğu hızlı göstermek için | Satış ve iptal trigger'ları otomatik günceller |

Bu sütunlar teknik olarak türetilmiş veridir, ancak tutarlılıkları veritabanı tarafından garanti edildiği için güncelleme anomalisine yol açmaz.

> **Silinmiş kayıt tabloları** (`SilinmisIlacKayitlari`, `SilinmisCalisanKayitlari`) normalizasyon dışında tutulan **denetim (audit)** tablolarıdır. Silinme anındaki verinin bir kopyasını saklarlar. Asıl kayıt artık olmadığı için FK içermezler.

## Özet

```
UNF  : 1 tablo (tekrarlayan grup)
 ↓ tekrarlayan grubu satırlara böl
1NF  : 1 tablo, bileşik anahtar (SatisNo, Barkod)
 ↓ kısmi bağımlılıkları ayır
2NF  : SATIS, ILAC, SATIS_DETAY
 ↓ geçişli bağımlılıkları ayır
3NF  : Satislar, SatisDetaylari, Ilaclar, Kategoriler, Ureticiler, Calisanlar, Gorevler, Musteriler
 ↓ belirleyenler aday anahtar mı?
BCNF : sağlanıyor
```

Güvenlik ve izleme için eklenen tablolar: Kullanicilar, KullaniciYetkileri, IlacFiyatGecmisi, SilinmisIlacKayitlari, SilinmisCalisanKayitlari.
