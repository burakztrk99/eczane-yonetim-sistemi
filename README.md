<div align="center">

# 💊 Eczane Yönetim Sistemi

**İlaç stoğu, satışlar ve personel yönetimi için SQL Server tabanlı masaüstü uygulaması**

*Veri Tabanı Yönetim Sistemleri dersi projesi*

![SQL Server](https://img.shields.io/badge/SQL%20Server-LocalDB%20%7C%20Express-CC2927?style=for-the-badge&logo=microsoftsqlserver&logoColor=white)
![C#](https://img.shields.io/badge/C%23-12-512BD4?style=for-the-badge&logo=csharp&logoColor=white)
![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![WinForms](https://img.shields.io/badge/Windows%20Forms-Masa%C3%BCst%C3%BC-0078D4?style=for-the-badge&logo=windows&logoColor=white)

![Tablolar](https://img.shields.io/badge/tablo-13-2ea44f?style=flat-square)
![Triggerlar](https://img.shields.io/badge/trigger-6-2ea44f?style=flat-square)
![Stored Procedure](https://img.shields.io/badge/stored%20procedure-9-2ea44f?style=flat-square)
![Raporlar](https://img.shields.io/badge/rapor-5%20(PDF%20%2B%20Excel)-2ea44f?style=flat-square)
![Normalizasyon](https://img.shields.io/badge/normalizasyon-BCNF-2ea44f?style=flat-square)

<img src="docs/ekran-goruntuleri/01-ana-sayfa.png" alt="Ana sayfa" width="90%">

</div>

---

## 📑 İçindekiler

- [Özellikler](#-özellikler)
- [Ekran Görüntüleri](#-ekran-görüntüleri)
- [Mimari](#-mimari)
- [Veritabanı Tasarımı](#-veritabanı-tasarımı)
- [Trigger'lar ve Stored Procedure'ler](#-triggerlar-ve-stored-procedureler)
- [Kurulum](#-kurulum)
- [Proje Yapısı](#-proje-yapısı)
- [Ödev Gereksinimleri](#-ödev-gereksinimleri)
- [Sunum Senaryoları](#-sunum-senaryoları)

---

## ✨ Özellikler

<table>
<tr>
<td width="50%" valign="top">

### 💊 Stok Yönetimi
- Barkod, kategori, üretici, alış/satış fiyatı, son kullanma tarihi
- Kritik stok ve **son kullanma tarihi uyarıları**
- Reçete türleri: Normal, Kırmızı, Yeşil, Mor, Turuncu
- Fiyat değişikliklerinin otomatik geçmişi

### 🛒 Satış
- Barkod okutarak veya listeden seçerek **sepetli satış**
- Tek **transaction** içinde kayıt: ya hepsi kaydedilir ya hiçbiri
- Stok yetersizse veya ilacın tarihi geçmişse satış engellenir
- Özel reçeteli ilaçlarda reçete numarası zorunlu
- Satış iptalinde ilaçlar **otomatik stoğa döner**

### 👥 Personel ve Müşteri
- Çalışan, görev ve müşteri kayıtları
- Silinen çalışanlar arşive taşınır, satış geçmişi korunur

</td>
<td width="50%" valign="top">

### 📊 Raporlar
- **5 farklı rapor**, hepsi stored procedure ile çalışır
- Ad, soyad, barkod, tarih aralığı gibi filtrelerle arama
- Ekrandaki rapor tek tıkla **PDF** veya **Excel** olarak kaydedilir

### 🔐 Güvenlik
- Kullanıcı adı ve şifre ile giriş; şifreler **SHA-256** özetiyle saklanır
- Modül bazlı **Okuma / Ekleme / Güncelleme / Silme** yetkileri
- Admin paneli: kullanıcı tanımlama ve yetkilendirme
- Silinen kayıtların kimin tarafından silindiği tutulur

### ⚙️ Sistem
- **CSV / Excel içe aktarma**: depodan gelen mal girişi stoğa işlenir
- CSV / Excel dışa aktarma
- Tek tıkla **Yedekle** ve **Yedekten Dön**
- Veritabanı hataları Türkçe ve anlaşılır mesajlarla gösterilir

</td>
</tr>
</table>

---

## 📸 Ekran Görüntüleri

| Stok Yönetimi | Satış Ekranı |
|:---:|:---:|
| <img src="docs/ekran-goruntuleri/02-ilaclar.png" alt="İlaçlar"> | <img src="docs/ekran-goruntuleri/03-satis.png" alt="Satış"> |
| Arama, kayıt ekleme / güncelleme / silme | Sepet, reçete kontrolü, otomatik toplam |

| Satış Raporu | En Çok Satan İlaçlar |
|:---:|:---:|
| <img src="docs/ekran-goruntuleri/04-satis-raporu.png" alt="Satış raporu"> | <img src="docs/ekran-goruntuleri/05-en-cok-satanlar.png" alt="En çok satanlar"> |
| Tarih, personel ve ödeme türüne göre filtre | Satılan adet, ciro ve tahmini kâr |

| İçe Aktarma (Mal Girişi) | Kullanıcı Yetkileri |
|:---:|:---:|
| <img src="docs/ekran-goruntuleri/06-ice-aktarma.png" alt="İçe aktarma"> | <img src="docs/ekran-goruntuleri/07-kullanici-yetkileri.png" alt="Kullanıcı yetkileri"> |
| Hatalı satırlar nedeniyle birlikte gösterilir | Modül bazlı yetki tablosu |

| Kısıtlı Kullanıcı | Yedekleme |
|:---:|:---:|
| <img src="docs/ekran-goruntuleri/08-kisitli-kullanici.png" alt="Kısıtlı kullanıcı"> | <img src="docs/ekran-goruntuleri/09-yedekleme.png" alt="Yedekleme"> |
| Yetkisiz menüler kilitli, kayıtlar sadece görüntülenir | `BACKUP` / `RESTORE DATABASE` |

📄 **Örnek çıktılar:** [İlaç Stok Raporu (PDF)](docs/ornek-ciktilar/Ilac_Stok_Raporu.pdf) · [En Çok Satan İlaçlar (PDF)](docs/ornek-ciktilar/En_Cok_Satan_Ilaclar.pdf) · [Satış Raporu (Excel)](docs/ornek-ciktilar/Satis_Raporu.xlsx)

---

## 🏗 Mimari

```mermaid
flowchart LR
    subgraph UI["🖥️ C# Windows Forms"]
        G[Giriş Ekranı] --> A[Ana Menü]
        A --> K[Kayıt Ekranları<br/>TabloForm]
        A --> S[Satış]
        A --> R[Raporlar]
        A --> Y[Kullanıcı · Aktarım · Yedek]
    end

    subgraph Yardimci["🧰 Yardımcı Katman"]
        DB[Db.cs<br/>parametreli sorgular]
        OT[Oturum.cs<br/>yetki kontrolü]
        DS[Dosya.cs<br/>PDF · Excel · CSV]
    end

    subgraph SQL["🗄️ SQL Server · EczaneDB"]
        T[(13 Tablo)]
        TR[6 Trigger]
        SP[9 Stored Procedure]
    end

    UI --> Yardimci
    DB --> SQL
    SP --> T
    TR --> T
```

Formlar veritabanına doğrudan bağlanmaz; tüm SQL işlemleri `Db` sınıfından **parametreli sorgularla** geçer. Bu yapı SQL Injection'ı önler. Stok düşme, fiş toplamı ve arşivleme gibi iş kuralları **veritabanındaki trigger'larda** tutulur, böylece veri hangi yoldan değişirse değişsin tutarlı kalır.

---

## 🗄 Veritabanı Tasarımı

### ER Diyagramı (Chen Gösterimi)

<img src="Diyagramlar/ER_Diyagrami.png" alt="ER Diyagramı">

### Veritabanı Şeması

<img src="Diyagramlar/Veritabani_Semasi.png" alt="Veritabanı Şeması">

### İlişkiler

```mermaid
erDiagram
    Kategoriler ||--o{ Ilaclar : "ait olur"
    Ureticiler ||--o{ Ilaclar : "üretir"
    Ilaclar ||--o{ SatisDetaylari : "satılır"
    Satislar ||--|{ SatisDetaylari : "içerir"
    Ilaclar ||--o{ IlacFiyatGecmisi : "fiyatı değişir"
    Calisanlar |o--o{ Satislar : "yapar"
    Musteriler |o--o{ Satislar : "alışveriş yapar"
    Gorevler ||--o{ Calisanlar : "üstlenir"
    Calisanlar |o--o| Kullanicilar : "hesabı vardır"
    Kullanicilar ||--o{ KullaniciYetkileri : "yetkilendirilir"
```

### Normalizasyon

Tasarım, elle tutulan bir satış fişi defterinden başlanarak adım adım normalize edilmiştir:

```
UNF  → tekrarlayan grup: bir hücrede birden çok ilaç
1NF  → her ilaç ayrı satır, bileşik anahtar (SatisNo, Barkod)
2NF  → kısmi bağımlılıklar ayrıldı: SATIS · ILAC · SATIS_DETAY
3NF  → geçişli bağımlılıklar ayrıldı: Kategori, Üretici, Çalışan, Görev, Müşteri
BCNF → tüm belirleyenler aday anahtar ✔
```

📘 Ayrıntılı anlatım: [Normalizasyon.md](Diyagramlar/Normalizasyon.md) · [ER ve Şema Açıklaması](Diyagramlar/ER_ve_Sema_Aciklamasi.md) · [Hepsi tek PDF'te](Diyagramlar/Eczane_ER_Sema_Normalizasyon.pdf)

### Kısıtlar

| Tür | Örnekler |
|---|---|
| 🔑 **PRIMARY KEY** | Tüm tablolarda `IDENTITY(1,1)`; `KullaniciYetkileri`nde bileşik PK |
| 🔗 **FOREIGN KEY** | `CASCADE`, `SET NULL` ve `NO ACTION` davranışları bilinçli seçildi |
| ⭐ **UNIQUE** | Barkod, TC Kimlik No, kullanıcı adı; boş olabilen müşteri TC'si için **filtreli** UNIQUE index |
| ✅ **CHECK** | Barkod 13 hane · TC 11 hane · stok ≥ 0 · satış fiyatı ≥ alış fiyatı · reçete ve ödeme türleri |
| 📌 **DEFAULT** | Stok = 0, kritik stok = 10, tarihler = `GETDATE()` |
| ⚡ **INDEX** | İlaç adı, son kullanma tarihi, (Ad, Soyad), satış tarihi ve diğerleri |

---

## ⚡ Trigger'lar ve Stored Procedure'ler

### Trigger'lar

| Trigger | Tür | Olay | Görevi |
|---|:---:|:---:|---|
| `trg_SatisDetaylari_Insert` | FOR | INSERT | Stok ve son kullanma tarihi kontrolü, **stok düşme**, fiş toplamını hesaplama |
| `trg_SatisDetaylari_Delete` | FOR | DELETE | Satış iptalinde **stoğu geri ekleme** |
| `trg_Ilaclar_Update` | FOR | UPDATE | Fiyat değişikliğini **geçmişe yazma** |
| `trg_Ilaclar_InsteadOfDelete` | INSTEAD OF | DELETE | Satışı olan ilacın silinmesini engelleme, silineni **arşive taşıma** |
| `trg_Calisanlar_Delete` | FOR | DELETE | Silinen çalışanı **arşive yazma** |
| `trg_Kullanicilar_InsteadOfDelete` | INSTEAD OF | DELETE | `admin` hesabının silinmesini engelleme |

### Stored Procedure'ler

| Prosedür | Kullanım |
|---|---|
| `sp_IlacAra` | 📊 Rapor 1: İlaç adı, barkod, kategori, kritik stok |
| `sp_CalisanAra` | 📊 Rapor 2: Ad, soyad, ad + soyad, görev |
| `sp_SatisRaporu` | 📊 Rapor 3: Tarih aralığı, personel, ödeme türü |
| `sp_SKTYaklasanIlaclar` | 📊 Rapor 4: Son kullanma tarihi geçen / yaklaşan ilaçlar |
| `sp_EnCokSatanIlaclar` | 📊 Rapor 5: En çok satan ilaçlar, ciro ve kâr |
| `sp_SatisDetayGetir` | Bir satışın kalemleri |
| `sp_KullaniciGiris` | Şifre kontrolü (SHA-256) ve yetkilerin yüklenmesi |
| `sp_KullaniciKaydet` | Kullanıcı ekleme / güncelleme |
| `sp_YetkiKaydet` | Modül yetkisi ekleme / güncelleme |

---

## 🚀 Kurulum

### Gereksinimler
- Windows 10 / 11
- [Visual Studio 2022](https://visualstudio.microsoft.com/) (.NET masaüstü geliştirme iş yükü)
- SQL Server LocalDB (Visual Studio ile gelir) veya SQL Server Express
- İsteğe bağlı: SQL Server Management Studio (SSMS)

### Adımlar

**1. Veritabanını oluşturun.** [`Veritabani/EczaneDB.sql`](Veritabani/EczaneDB.sql) dosyasını SSMS'te açıp **F5** ile çalıştırın ya da komut satırından:

```bash
sqlcmd -S "(localdb)\MSSQLLocalDB" -i Veritabani\EczaneDB.sql -f 65001 -I
```

**2. Uygulamayı çalıştırın.** `EczaneProjesi.sln` dosyasını Visual Studio ile açıp **F5**'e basın. NuGet paketleri ilk derlemede kendiliğinden iner.

**3. SQL Server Express kullanıyorsanız** [`EczaneUygulama/Veri/Db.cs`](EczaneUygulama/Veri/Db.cs) içindeki `Sunucu` değerini `.\SQLEXPRESS` yapın.

### 🔑 Deneme Kullanıcıları

| Kullanıcı | Şifre | Rol | Yetkiler |
|---|---|---|---|
| `admin` | `admin123` | 👑 Yönetici | Her şey (kullanıcı yönetimi ve yedekleme dahil) |
| `ayse` | `1234` | 💼 Eczacı | Çalışanları sadece görür, silme yetkisi sınırlı |
| `mehmet` | `1234` | 🧑‍🔧 Teknisyen | İlaçları görür, satış yapar, müşteri ekler |

> ⚠️ Bunlar örnek veriyle gelen deneme hesaplarıdır. Gerçek kullanımda şifreleri değiştirin.

### 📦 Kullanılan Kütüphaneler

| Paket | Amaç |
|---|---|
| [Microsoft.Data.SqlClient](https://www.nuget.org/packages/Microsoft.Data.SqlClient) | SQL Server bağlantısı |
| [QuestPDF](https://www.questpdf.com/) | Raporları PDF'e aktarma (Community lisansı) |
| [ClosedXML](https://github.com/ClosedXML/ClosedXML) | Excel (.xlsx) okuma ve yazma |

---

## 📁 Proje Yapısı

```
EczaneProjesi/
├── 🗄️ Veritabani/
│   └── EczaneDB.sql              Tablolar, kısıtlar, index'ler, trigger'lar, SP'ler, örnek veri
├── 📐 Diyagramlar/
│   ├── ER_Diyagrami.png / .svg   Chen gösterimli ER diyagramı
│   ├── Veritabani_Semasi.png/.svg PK/FK'li şema
│   ├── ER_ve_Sema_Aciklamasi.md  Analiz, dönüşüm kuralları, FK davranışları
│   ├── Normalizasyon.md          UNF → 1NF → 2NF → 3NF → BCNF
│   └── Eczane_ER_Sema_Normalizasyon.pdf
├── 📂 OrnekDosyalar/
│   └── Depo_Mal_Girisi.csv       İçe aktarma için örnek irsaliye
├── 📖 docs/
│   ├── ekran-goruntuleri/
│   └── ornek-ciktilar/           Örnek PDF ve Excel raporları
└── 💻 EczaneUygulama/
    ├── Program.cs                Giriş → ana form döngüsü
    ├── Veri/
    │   ├── Db.cs                 Tüm SQL işlemleri
    │   └── Oturum.cs             Giriş yapan kullanıcı ve yetkileri
    ├── Yardimci/
    │   ├── Arayuz.cs             Ortak görünüm, Türkçe hata mesajları
    │   ├── Dosya.cs              PDF / Excel / CSV
    │   └── Basliklar.cs          Sütunların Türkçe başlıkları
    └── Formlar/
        ├── GirisForm.cs          AnaForm.cs        AnaSayfaForm.cs
        ├── TabloForm.cs          TabloTanimlari.cs
        ├── SatisForm.cs          SatisListesiForm.cs
        ├── RaporForm.cs          KullaniciForm.cs
        └── AktarimForm.cs        YedekForm.cs      SilinmisKayitlarForm.cs
```

---

## ✅ Ödev Gereksinimleri

| # | Gereksinim | Karşılığı |
|:---:|---|---|
| 1–2 | ER diyagramı ve veritabanı şeması | [`Diyagramlar/`](Diyagramlar) |
| 4a | ≥ 4 tablo; PK/FK, IDENTITY, index, DEFAULT, CHECK | **13 tablo**, `EczaneDB.sql` Bölüm 1 |
| 4b | ≥ 3 trigger; FOR ve INSTEAD OF, en az 2 olay türü | **6 trigger**; INSERT, UPDATE, DELETE |
| 4c | 5 rapor; en az 2'si SP ile, metin kutusuna göre arama | **5 rapor, hepsi SP** · [`RaporForm.cs`](EczaneUygulama/Formlar/RaporForm.cs) |
| 4d | Raporu PDF / DOC / XLS olarak kaydetme | **PDF + Excel** · [`Dosya.cs`](EczaneUygulama/Yardimci/Dosya.cs) |
| 5 | Kullanıcı adı / şifre ile giriş | [`GirisForm.cs`](EczaneUygulama/Formlar/GirisForm.cs) + `sp_KullaniciGiris` |
| 6 | Admin ile kullanıcı tanımlama ve yetkilendirme | [`KullaniciForm.cs`](EczaneUygulama/Formlar/KullaniciForm.cs) |
| 7 | Silinen kayıtları "Silinmiş X Kayıtları" tablosuna yazma | `SilinmisIlacKayitlari`, `SilinmisCalisanKayitlari` |
| 8 | Veri import / export (tabloya yazar) | [`AktarimForm.cs`](EczaneUygulama/Formlar/AktarimForm.cs) |
| 9 | Yedekle / Yedekten Dön | [`YedekForm.cs`](EczaneUygulama/Formlar/YedekForm.cs) |

---

## 🎬 Sunum Senaryoları

<details>
<summary><b>Senaryoları görmek için tıklayın</b></summary>

| # | Senaryo | Gösterilen özellik |
|:---:|---|---|
| 1 | "Satış Yap" ekranında Parol satın, İlaçlar ekranında stoğun düştüğünü gösterin | `trg_SatisDetaylari_Insert` |
| 2 | "Satışlar" ekranında bir satışı iptal edin, stok geri artar | `trg_SatisDetaylari_Delete` + CASCADE |
| 3 | Stoktan fazla satmaya çalışın | Stok kontrolü |
| 4 | Ritalin (kırmızı reçete) satarken reçete numarası istenir | İş kuralı |
| 5 | Parol'ü silmeye çalışın | `INSTEAD OF DELETE` engeli |
| 6 | Yeni bir ilaç ekleyip silin, "Silinmiş Kayıtlar"da görünür | Arşiv tablosu (madde 7) |
| 7 | Bir ilacın satış fiyatını değiştirin | `trg_Ilaclar_Update`, fiyat geçmişi |
| 8 | Satış fiyatını alış fiyatından düşük girin | `CHECK` kısıtı, Türkçe hata mesajı |
| 9 | `Depo_Mal_Girisi.csv` dosyasını içe aktarın: 3 stok güncellenir, 4 ilaç eklenir, 3 satır hatalı | Import (madde 8) |
| 10 | `mehmet` ile girin: menüler kilitli, ilaçlar salt okunur | Yetkilendirme (madde 6) |
| 11 | Yedek alın, bir kayıt ekleyin, yedekten dönün: kayıt kaybolur | Yedekleme (madde 9) |

</details>

---

<div align="center">

**Veri Tabanı Yönetim Sistemleri** · Bilgisayar Mühendisliği

⭐ SQL Server · C# · Windows Forms ⭐

</div>
