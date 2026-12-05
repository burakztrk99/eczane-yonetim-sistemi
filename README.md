# Eczane Yönetim Sistemi

Veri Tabanı Yönetim Sistemleri dersi projesi. Bir eczanedeki ilaç stoğunu, satışları ve çalışan bilgilerini tutar.

- **Veritabanı:** SQL Server (LocalDB / Express)
- **Arayüz:** C# Windows Forms (.NET 8)

## Kurulum ve Çalıştırma

1. **Veritabanını oluşturun.** `Veritabani/EczaneDB.sql` dosyasını SSMS'te açıp F5 ile çalıştırın. Komut satırından şu şekilde de çalıştırabilirsiniz:
   ```
   sqlcmd -S "(localdb)\MSSQLLocalDB" -i Veritabani\EczaneDB.sql -f 65001 -I
   ```
2. **Uygulamayı açın.** `EczaneProjesi.sln` dosyasını Visual Studio 2022 ile açıp F5'e basın. NuGet paketleri ilk derlemede kendiliğinden iner.
3. **SQL Server Express kullanıyorsanız** `EczaneUygulama/Veri/Db.cs` içindeki `Sunucu` değerini `.\SQLEXPRESS` yapın.

| Kullanıcı | Şifre | Yetki |
|---|---|---|
| admin | admin123 | Yönetici, her şeye yetkili |
| ayse | 1234 | Eczacı (çalışanları sadece görür, silme yetkisi yok) |
| mehmet | 1234 | Teknisyen (ilaçları görür, satış yapar, müşteri ekler) |

## Klasör Yapısı

```
EczaneProjesi/
├── Veritabani/EczaneDB.sql        Tablolar, kısıtlar, index'ler, trigger'lar, SP'ler, örnek veri
├── Diyagramlar/                   ER diyagramı, veritabanı şeması ve açıklama metni
├── OrnekDosyalar/                 İçe aktarma için örnek depo irsaliyesi (CSV)
└── EczaneUygulama/
    ├── Program.cs                 Giriş ekranı → ana form döngüsü
    ├── Veri/Db.cs                 Tüm SQL işlemleri (parametreli sorgular)
    ├── Veri/Oturum.cs             Giriş yapan kullanıcı ve yetkileri
    ├── Yardimci/Arayuz.cs         Ortak renkler, grid biçimi, hata mesajlarının Türkçeleştirilmesi
    ├── Yardimci/Dosya.cs          PDF / Excel / CSV yazma ve okuma
    ├── Yardimci/Basliklar.cs      Sütun adlarının Türkçe başlıkları
    └── Formlar/
        ├── GirisForm.cs           Kullanıcı adı / şifre
        ├── AnaForm.cs             Sol menü, yetkiye göre aktif / pasif butonlar
        ├── AnaSayfaForm.cs        Özet kartlar, kritik stok ve SKT uyarıları
        ├── TabloForm.cs           Genel kayıt formu (listele, ara, ekle, güncelle, sil)
        ├── TabloTanimlari.cs      İlaç, çalışan, müşteri, kategori, üretici, görev ekranlarının alanları
        ├── SatisForm.cs           Sepetli satış ekranı (transaction)
        ├── SatisListesiForm.cs    Satış listesi, detay, satış iptali
        ├── RaporForm.cs           5 rapor ve PDF/Excel kaydetme
        ├── KullaniciForm.cs       Kullanıcı tanımlama ve yetkilendirme (Admin)
        ├── SilinmisKayitlarForm.cs  Silinmiş ilaç ve çalışan kayıtları, fiyat geçmişi
        ├── AktarimForm.cs         CSV/Excel içe ve dışa aktarma
        └── YedekForm.cs           Yedekle / Yedekten Dön (Admin)
```

## Ödev Maddelerinin Karşılığı

| Madde | Nerede |
|---|---|
| 1-2. ER diyagramı, veritabanı şeması | `Diyagramlar/` |
| 4a. Tablolar, PK/FK, IDENTITY, index, DEFAULT, CHECK | `EczaneDB.sql` Bölüm 1 (13 tablo) |
| 4b. Trigger'lar (FOR ve INSTEAD OF; INSERT, UPDATE, DELETE) | `EczaneDB.sql` Bölüm 3 (6 trigger) |
| 4c. 5 rapor, metin kutusuna göre arama, stored procedure | `RaporForm.cs` + `sp_IlacAra`, `sp_CalisanAra`, `sp_SatisRaporu`, `sp_SKTYaklasanIlaclar`, `sp_EnCokSatanIlaclar` |
| 4d. Raporu PDF ve Excel olarak kaydetme | `RaporForm.cs` → `Dosya.PdfKaydet` / `Dosya.ExcelKaydet` |
| 5. Kullanıcı adı / şifre ile giriş | `GirisForm.cs` + `sp_KullaniciGiris` (SHA-256 şifre özeti) |
| 6. Admin ile kullanıcı tanımlama ve yetkilendirme | `KullaniciForm.cs`, `KullaniciYetkileri` tablosu, `Oturum.Yetkili()` |
| 7. Silinen kayıtları "Silinmiş X Kayıtları" tablosuna yazma | `trg_Ilaclar_InsteadOfDelete`, `trg_Calisanlar_Delete`, `SilinmisKayitlarForm.cs` |
| 8. Veri import / export (tabloya yazar) | `AktarimForm.cs`, örnek dosya `OrnekDosyalar/Depo_Mal_Girisi.csv` |
| 9. Yedekle / Yedekten Dön | `YedekForm.cs` (`BACKUP DATABASE` / `RESTORE DATABASE`) |

## Sunumda Gösterilebilecek Senaryolar

- **Satış ve stok:** "Satış Yap" ekranında Parol satın. İlaçlar ekranında stoğun düştüğünü gösterin (`trg_SatisDetaylari_Insert`).
- **Satış iptali:** "Satışlar" ekranında bir satışı iptal edin. Stok geri artar (`trg_SatisDetaylari_Delete`).
- **Stok kontrolü:** Stoktan fazla satmaya çalışın, uyarı çıkar.
- **Reçete kontrolü:** Ritalin (kırmızı reçete) satarken reçete no istenir.
- **Satışı olan ilaç:** Parol'ü silmeye çalışın, trigger engeller.
- **Satışı olmayan ilaç:** Yeni bir ilaç ekleyip silin. Kayıt "Silinmiş Kayıtlar" ekranında görünür.
- **Fiyat geçmişi:** Bir ilacın satış fiyatını değiştirin. Değişiklik "Silinmiş Kayıtlar → İlaç Fiyat Geçmişi" sekmesinde görünür (`trg_Ilaclar_Update`).
- **CHECK kısıtı:** Satış fiyatını alış fiyatından düşük girin. "Satış fiyatı alış fiyatından düşük olamaz" mesajı çıkar.
- **İçe aktarma:** `Depo_Mal_Girisi.csv` dosyasını içe aktarın. 3 ilacın stoğu güncellenir, 4 yeni ilaç eklenir, 3 hatalı satır nedeniyle birlikte gösterilir.
- **Yetki kontrolü:** `mehmet` ile girin. Çalışanlar, Raporlar ve Kullanıcılar kilitlidir, ilaçlar sadece görüntülenir.
- **Yedekleme:** Yedek alın, bir kayıt ekleyin, yedekten dönün. Kayıt kaybolur.
