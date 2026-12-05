# Eczane Yönetim Sistemi – Analiz, ER Diyagramı ve Veritabanı Şeması

## 1. Senaryo Analizi

Bir eczanede tutulması gereken bilgiler üç ana başlıkta toplanmıştır:

1. **İlaç stoğu:** Eczanedeki her ilacın barkodu, adı, kategorisi, üreticisi, alış/satış fiyatı, stok miktarı, kritik stok seviyesi, son kullanma tarihi ve reçete türü (Normal, Kırmızı, Yeşil, Mor, Turuncu) tutulur. Satış fiyatındaki her değişiklik geçmişe kaydedilir.
2. **Satışlar:** Her satış bir fiş olarak tutulur. Fişte satış tarihi, satışı yapan çalışan, müşteri (isteğe bağlı), reçete numarası, ödeme türü ve toplam tutar bulunur. Bir fişte birden fazla ilaç, bir ilaç da birçok fişte olabilir.
3. **Çalışanlar:** Personelin kimlik, iletişim, görev, işe giriş tarihi ve maaş bilgileri tutulur.

Bunlara ek olarak uygulamanın güvenliği için **kullanıcı hesapları ve modül bazlı yetkiler**, silinen kayıtların izlenebilmesi için de **silinmiş kayıt arşivleri** tasarlanmıştır.

### İş kuralları

- Her ilaç tek bir kategoriye ve tek bir üreticiye aittir. Bir kategoride veya bir üreticide birçok ilaç olabilir.
- Bir satışta birden çok ilaç bulunabilir, bir ilaç birçok satışta yer alabilir (**çoka-çok**).
- Her satışı bir çalışan yapar. Bir çalışan birçok satış yapabilir.
- Satış kayıtlı bir müşteriye yapılabilir ya da müşteri kaydedilmeden yapılabilir.
- Her çalışanın tek bir görevi vardır. Bir görevde birden çok çalışan olabilir.
- Bir çalışanın en fazla bir kullanıcı hesabı olur. Bir hesap da en fazla bir çalışana bağlıdır.
- Her kullanıcının her modül (İlaçlar, Satışlar, Çalışanlar, Müşteriler, Tanımlar, Raporlar) için ayrı okuma, ekleme, güncelleme ve silme yetkisi vardır.
- Stoktan fazla ilaç satılamaz. Son kullanma tarihi geçmiş ilaç satılamaz. Satış fiyatı alış fiyatından düşük olamaz.

## 2. ER Diyagramı

![ER Diyagramı](ER_Diyagrami.png)

### Varlıklar

| Varlık | Türü | Anahtar | Açıklama |
|---|---|---|---|
| KATEGORİ | Güçlü | KategoriID | İlaç grupları |
| ÜRETİCİ | Güçlü | UreticiID | İlaç firmaları |
| İLAÇ | Güçlü | IlacID | Stoktaki ilaçlar |
| SATIŞ | Güçlü | SatisID | Satış fişleri |
| MÜŞTERİ | Güçlü | MusteriID | Hastalar |
| ÇALIŞAN | Güçlü | CalisanID | Personel |
| GÖREV | Güçlü | GorevID | Pozisyonlar |
| KULLANICI | Güçlü | KullaniciID | Program hesapları |
| FİYAT GEÇMİŞİ | Zayıf | (IlacID) + DegisimTarihi | İlaç olmadan anlamı yoktur |
| YETKİ | Zayıf | (KullaniciID) + Modul | Kullanıcı olmadan anlamı yoktur |

**ToplamTutar** *türetilmiş* (derived) bir niteliktir. Fişteki kalemlerin toplamından hesaplanır ve trigger ile güncel tutulur.

### İlişkiler ve kardinaliteler

| İlişki | Varlıklar | Kardinalite | Tabloya dönüşümü |
|---|---|---|---|
| AİT OLUR | KATEGORİ – İLAÇ | 1 : N | `Ilaclar.KategoriID` (FK) |
| ÜRETİR | ÜRETİCİ – İLAÇ | 1 : N | `Ilaclar.UreticiID` (FK) |
| İÇERİR (Adet, BirimFiyat) | İLAÇ – SATIŞ | N : M | Ayrı tablo: `SatisDetaylari` |
| DEĞİŞİR (tanımlayıcı) | İLAÇ – FİYAT GEÇMİŞİ | 1 : N | `IlacFiyatGecmisi.IlacID` (FK) |
| YAPAR | ÇALIŞAN – SATIŞ | 1 : N | `Satislar.CalisanID` (FK) |
| ALIŞVERİŞ YAPAR | MÜŞTERİ – SATIŞ | 1 : N | `Satislar.MusteriID` (FK, boş olabilir) |
| ÜSTLENİR | GÖREV – ÇALIŞAN | 1 : N | `Calisanlar.GorevID` (FK) |
| HESABI VARDIR | ÇALIŞAN – KULLANICI | 1 : 1 | `Kullanicilar.CalisanID` (FK, boş olabilir) |
| TANIMLANIR (tanımlayıcı) | KULLANICI – YETKİ | 1 : N | `KullaniciYetkileri.KullaniciID` (PK + FK) |

## 3. ER Diyagramından Veritabanı Şemasına Dönüşüm

Dönüşümde şu kurallar uygulanmıştır:

1. **Her güçlü varlık bir tablo olur.** Anahtar nitelik, otomatik artan (`IDENTITY`) birincil anahtar (PK) olarak tanımlanır.
2. **1:N ilişkilerde** "1" tarafının PK'si, "N" tarafındaki tabloya yabancı anahtar (FK) olarak eklenir.
3. **N:M ilişki (İÇERİR)** ayrı bir ara tabloya (`SatisDetaylari`) dönüştürülür. Bu tablo iki tarafın FK'lerini ve ilişkinin kendi niteliklerini (Adet, BirimFiyat) taşır.
4. **Zayıf varlıklar**, sahip varlığın PK'sini FK olarak alır. `KullaniciYetkileri` tablosunda bu FK, kısmi anahtar `Modul` ile birlikte **bileşik birincil anahtar** oluşturur.
5. **1:1 ilişkide** (Çalışan–Kullanıcı) FK, isteğe bağlı taraf olan `Kullanicilar` tablosuna konmuştur.
6. Silinmiş kayıt tabloları ER diyagramında yer almaz. Bunlar iş kuralı değil, **denetim (audit) amaçlı** tablolardır ve trigger'lar tarafından doldurulur. Asıl kayıt silindiği için bu tabloların FK ilişkisi yoktur.

![Veritabanı Şeması](Veritabani_Semasi.png)

### İlişkisel şema gösterimi

Altı çizili sütunlar birincil anahtar (PK), `*` işaretli sütunlar yabancı anahtardır (FK).

- **Kategoriler** (<u>KategoriID</u>, KategoriAdi, Aciklama)
- **Ureticiler** (<u>UreticiID</u>, FirmaAdi, Telefon, Email, Adres)
- **Ilaclar** (<u>IlacID</u>, Barkod, IlacAdi, KategoriID\*, UreticiID\*, AlisFiyati, SatisFiyati, StokMiktari, KritikStok, SonKullanmaTarihi, ReceteTuru, EklenmeTarihi)
- **IlacFiyatGecmisi** (<u>GecmisID</u>, IlacID\*, EskiFiyat, YeniFiyat, DegisimTarihi, DegistirenKullanici)
- **Gorevler** (<u>GorevID</u>, GorevAdi, Aciklama)
- **Calisanlar** (<u>CalisanID</u>, TCKimlikNo, Ad, Soyad, Cinsiyet, DogumTarihi, GorevID\*, Telefon, Email, Adres, IseGirisTarihi, Maas)
- **Musteriler** (<u>MusteriID</u>, TCKimlikNo, Ad, Soyad, Telefon, SosyalGuvence, KayitTarihi)
- **Satislar** (<u>SatisID</u>, SatisTarihi, CalisanID\*, MusteriID\*, ReceteNo, OdemeTuru, ToplamTutar)
- **SatisDetaylari** (<u>SatisDetayID</u>, SatisID\*, IlacID\*, Adet, BirimFiyat, AraToplam)
- **Kullanicilar** (<u>KullaniciID</u>, KullaniciAdi, SifreHash, CalisanID\*, AdminMi, Aktif, OlusturmaTarihi, SonGirisTarihi)
- **KullaniciYetkileri** (<u>KullaniciID\*</u>, <u>Modul</u>, Okuma, Ekleme, Guncelleme, Silme)
- **SilinmisIlacKayitlari** (<u>SilinmeID</u>, IlacID, Barkod, IlacAdi, KategoriID, UreticiID, AlisFiyati, SatisFiyati, StokMiktari, SonKullanmaTarihi, ReceteTuru, SilinmeTarihi, SilenKullanici)
- **SilinmisCalisanKayitlari** (<u>SilinmeID</u>, CalisanID, TCKimlikNo, Ad, Soyad, GorevID, Telefon, Email, IseGirisTarihi, Maas, SilinmeTarihi, SilenKullanici)

### Yabancı anahtarların silme davranışı

| FK | Referans | ON DELETE | Gerekçe |
|---|---|---|---|
| Ilaclar.KategoriID | Kategoriler | NO ACTION | İlacı olan kategori silinemez |
| Ilaclar.UreticiID | Ureticiler | NO ACTION | İlacı olan üretici silinemez |
| SatisDetaylari.SatisID | Satislar | **CASCADE** | Fiş silinince kalemleri de silinir. Trigger stoğu geri ekler. |
| SatisDetaylari.IlacID | Ilaclar | NO ACTION | Satılmış ilaç silinemez (trigger da kontrol eder) |
| Satislar.CalisanID | Calisanlar | **SET NULL** | Çalışan ayrılsa da satış geçmişi korunur |
| Satislar.MusteriID | Musteriler | **SET NULL** | Müşteri silinse de satış korunur |
| Calisanlar.GorevID | Gorevler | NO ACTION | Çalışanı olan görev silinemez |
| Kullanicilar.CalisanID | Calisanlar | **SET NULL** | Hesap kalır, çalışan bağlantısı kopar |
| KullaniciYetkileri.KullaniciID | Kullanicilar | **CASCADE** | Kullanıcı silinince yetkileri de silinir |
| IlacFiyatGecmisi.IlacID | Ilaclar | NO ACTION | Geçmişi INSTEAD OF trigger siler |

## 4. Normalizasyon

> UNF'den 1NF, 2NF, 3NF ve BCNF'ye örnek tablolarla adım adım geçiş için: [Normalizasyon.md](Normalizasyon.md)

- **1NF:** Tüm sütunlar atomiktir. Örneğin bir satıştaki birden fazla ilaç tek bir sütunda virgülle yazılmaz, `SatisDetaylari` tablosunda ayrı satırlar olarak tutulur.
- **2NF:** Bileşik anahtarlı tek tablo `KullaniciYetkileri`dir. Bu tablodaki yetki sütunları anahtarın tamamına bağlıdır, yani bir kullanıcının belirli bir modüldeki yetkisini ifade eder. Kısmi bağımlılık yoktur.
- **3NF:** Geçişli bağımlılıklar ayrı tablolara alınmıştır. Örneğin kategori adı `Ilaclar` tablosunda tekrar edilmez, `Kategoriler` tablosunda tutulur. Görev adı ve üretici bilgisi için de aynı yöntem uygulanmıştır.

Normalizasyondan bilinçli olarak sapılan noktalar şunlardır:

- `SatisDetaylari.BirimFiyat`: İlacın fiyatı ileride değişse bile geçmiş fişler satış anındaki fiyatla doğru kalmalıdır.
- `Satislar.ToplamTutar`: Raporlarda her seferinde toplam hesaplanmasın diye tutulur. Trigger sayesinde tutarlılığı korunur.
- `SatisDetaylari.AraToplam`: Hesaplanan sütundur (`Adet * BirimFiyat`, PERSISTED).

## 5. Kısıtlar (Constraints) ve Index'ler – Özet

| Tür | Örnekler |
|---|---|
| PRIMARY KEY | Tüm tablolarda `IDENTITY(1,1)` ile otomatik sayı. `KullaniciYetkileri`nde bileşik PK. |
| UNIQUE | Barkod, KategoriAdi, FirmaAdi, GorevAdi, Çalışan TC, KullaniciAdi, (SatisID + IlacID) |
| Filtreli UNIQUE index | Müşteri TC no: boş olabilir, girildiyse tekrar edemez |
| DEFAULT | StokMiktari = 0, KritikStok = 10, ReceteTuru = 'Normal', tarihler = GETDATE(), OdemeTuru = 'Nakit' |
| CHECK | Barkod 13 haneli rakam; TC 11 haneli ve 0 ile başlamaz; Stok ≥ 0; SatisFiyati ≥ AlisFiyati; Maas > 0; ReceteTuru, OdemeTuru, SosyalGuvence ve Modul yalnızca izin verilen değerleri alabilir; e-posta biçimi |
| Index | IlacAdi, SonKullanmaTarihi, KategoriID, UreticiID, (Ad, Soyad), Soyad, SatisTarihi, CalisanID, SatisDetaylari.IlacID |
