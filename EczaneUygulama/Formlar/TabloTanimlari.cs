using EczaneUygulama.Veri;

namespace EczaneUygulama.Formlar
{
    /// <summary>Formdaki bir alanın hangi kontrolle gösterileceği.</summary>
    public enum AlanTipi
    {
        Metin,       // TextBox
        Sayi,        // NumericUpDown (tam sayı)
        Ondalik,     // NumericUpDown (2 basamak)
        Tarih,       // DateTimePicker
        Liste,       // ComboBox - değerleri başka bir tablodan gelir (FK alanları)
        SabitListe   // ComboBox - değerleri sabit (CHECK kısıtındaki değerler)
    }

    /// <summary>Bir tablodaki tek bir sütunun form üzerindeki tanımı.</summary>
    public class AlanTanimi
    {
        public string Sutun;            // Veritabanındaki sütun adı
        public string Baslik;           // Formda görünen etiket
        public AlanTipi Tip = AlanTipi.Metin;
        public bool Zorunlu;
        public int MaksimumUzunluk;     // Metin alanları için
        public string ListeSorgusu;     // Liste tipi için: "SELECT id AS Deger, ad AS Metin FROM ..."
        public string[] Secenekler;     // SabitListe tipi için
        public object Varsayilan;       // Yeni kayıtta gelecek değer
    }

    /// <summary>Genel kayıt formunun (TabloForm) hangi tabloyu nasıl göstereceğini anlatır.</summary>
    public class TabloTanimi
    {
        public string Baslik;           // Sayfa başlığı
        public string Tablo;            // Veritabanı tablo adı
        public string Anahtar;          // Birincil anahtar sütunu (IDENTITY)
        public string Modul;            // Yetki kontrolünde kullanılan modül adı
        public string ListeSorgusu;     // Tabloda gösterilecek liste (JOIN'li olabilir)
        public string SilmeNotu;        // Silme onayında ek açıklama
        public List<AlanTanimi> Alanlar = new();
    }

    /// <summary>
    /// Uygulamadaki kayıt ekranlarının tanımları.
    /// Yeni bir ekran eklemek için buraya yeni bir metot yazmak yeterlidir.
    /// </summary>
    public static class TabloTanimlari
    {
        private const string KategoriListesi = "SELECT KategoriID AS Deger, KategoriAdi AS Metin FROM Kategoriler ORDER BY KategoriAdi";
        private const string UreticiListesi = "SELECT UreticiID AS Deger, FirmaAdi AS Metin FROM Ureticiler ORDER BY FirmaAdi";
        private const string GorevListesi = "SELECT GorevID AS Deger, GorevAdi AS Metin FROM Gorevler ORDER BY GorevAdi";

        public static TabloTanimi Ilaclar() => new()
        {
            Baslik = "İlaçlar",
            Tablo = "Ilaclar",
            Anahtar = "IlacID",
            Modul = Moduller.Ilaclar,
            SilmeNotu = "Silinen ilaç \"Silinmiş İlaç Kayıtları\" tablosuna taşınacaktır.\n(Satış geçmişi olan ilaçlar silinemez.)",
            ListeSorgusu = @"SELECT il.IlacID, il.Barkod, il.IlacAdi, k.KategoriAdi, u.FirmaAdi AS Uretici,
                                    il.AlisFiyati, il.SatisFiyati, il.StokMiktari, il.KritikStok,
                                    il.SonKullanmaTarihi, il.ReceteTuru
                             FROM Ilaclar il
                             JOIN Kategoriler k ON k.KategoriID = il.KategoriID
                             JOIN Ureticiler  u ON u.UreticiID  = il.UreticiID
                             ORDER BY il.IlacAdi",
            Alanlar =
            {
                new() { Sutun = "Barkod", Baslik = "Barkod", Zorunlu = true, MaksimumUzunluk = 13 },
                new() { Sutun = "IlacAdi", Baslik = "İlaç Adı", Zorunlu = true, MaksimumUzunluk = 100 },
                new() { Sutun = "KategoriID", Baslik = "Kategori", Tip = AlanTipi.Liste, Zorunlu = true, ListeSorgusu = KategoriListesi },
                new() { Sutun = "UreticiID", Baslik = "Üretici", Tip = AlanTipi.Liste, Zorunlu = true, ListeSorgusu = UreticiListesi },
                new() { Sutun = "AlisFiyati", Baslik = "Alış Fiyatı (₺)", Tip = AlanTipi.Ondalik, Zorunlu = true },
                new() { Sutun = "SatisFiyati", Baslik = "Satış Fiyatı (₺)", Tip = AlanTipi.Ondalik, Zorunlu = true },
                new() { Sutun = "StokMiktari", Baslik = "Stok Miktarı", Tip = AlanTipi.Sayi, Varsayilan = 0 },
                new() { Sutun = "KritikStok", Baslik = "Kritik Stok", Tip = AlanTipi.Sayi, Varsayilan = 10 },
                new() { Sutun = "SonKullanmaTarihi", Baslik = "Son Kul. Tarihi", Tip = AlanTipi.Tarih, Zorunlu = true, Varsayilan = DateTime.Today.AddYears(2) },
                new() { Sutun = "ReceteTuru", Baslik = "Reçete Türü", Tip = AlanTipi.SabitListe, Zorunlu = true,
                        Secenekler = new[] { "Normal", "Kırmızı", "Yeşil", "Mor", "Turuncu" }, Varsayilan = "Normal" }
            }
        };

        public static TabloTanimi Calisanlar() => new()
        {
            Baslik = "Çalışanlar",
            Tablo = "Calisanlar",
            Anahtar = "CalisanID",
            Modul = Moduller.Calisanlar,
            SilmeNotu = "Silinen çalışan \"Silinmiş Çalışan Kayıtları\" tablosuna taşınacaktır.\nYaptığı satışlar korunur, sadece personel bağlantısı kaldırılır.",
            ListeSorgusu = @"SELECT c.CalisanID, c.TCKimlikNo, c.Ad, c.Soyad, g.GorevAdi, c.Telefon, c.Email,
                                    c.IseGirisTarihi, c.Maas
                             FROM Calisanlar c
                             JOIN Gorevler g ON g.GorevID = c.GorevID
                             ORDER BY c.Ad, c.Soyad",
            Alanlar =
            {
                new() { Sutun = "TCKimlikNo", Baslik = "TC Kimlik No", Zorunlu = true, MaksimumUzunluk = 11 },
                new() { Sutun = "Ad", Baslik = "Ad", Zorunlu = true, MaksimumUzunluk = 50 },
                new() { Sutun = "Soyad", Baslik = "Soyad", Zorunlu = true, MaksimumUzunluk = 50 },
                new() { Sutun = "Cinsiyet", Baslik = "Cinsiyet (E/K)", Tip = AlanTipi.SabitListe, Secenekler = new[] { "E", "K" } },
                new() { Sutun = "DogumTarihi", Baslik = "Doğum Tarihi", Tip = AlanTipi.Tarih },
                new() { Sutun = "GorevID", Baslik = "Görev", Tip = AlanTipi.Liste, Zorunlu = true, ListeSorgusu = GorevListesi },
                new() { Sutun = "Telefon", Baslik = "Telefon", MaksimumUzunluk = 15 },
                new() { Sutun = "Email", Baslik = "E-posta", MaksimumUzunluk = 100 },
                new() { Sutun = "Adres", Baslik = "Adres", MaksimumUzunluk = 250 },
                new() { Sutun = "IseGirisTarihi", Baslik = "İşe Giriş Tarihi", Tip = AlanTipi.Tarih, Zorunlu = true, Varsayilan = DateTime.Today },
                new() { Sutun = "Maas", Baslik = "Maaş (₺)", Tip = AlanTipi.Ondalik, Zorunlu = true }
            }
        };

        public static TabloTanimi Musteriler() => new()
        {
            Baslik = "Müşteriler",
            Tablo = "Musteriler",
            Anahtar = "MusteriID",
            Modul = Moduller.Musteriler,
            ListeSorgusu = "SELECT MusteriID, TCKimlikNo, Ad, Soyad, Telefon, SosyalGuvence, KayitTarihi FROM Musteriler ORDER BY Ad, Soyad",
            Alanlar =
            {
                new() { Sutun = "TCKimlikNo", Baslik = "TC Kimlik No", MaksimumUzunluk = 11 },
                new() { Sutun = "Ad", Baslik = "Ad", Zorunlu = true, MaksimumUzunluk = 50 },
                new() { Sutun = "Soyad", Baslik = "Soyad", Zorunlu = true, MaksimumUzunluk = 50 },
                new() { Sutun = "Telefon", Baslik = "Telefon", MaksimumUzunluk = 15 },
                new() { Sutun = "SosyalGuvence", Baslik = "Sosyal Güvence", Tip = AlanTipi.SabitListe, Zorunlu = true,
                        Secenekler = new[] { "SGK", "Özel Sigorta", "Yok" }, Varsayilan = "SGK" }
            }
        };

        public static TabloTanimi Kategoriler() => new()
        {
            Baslik = "Kategoriler",
            Tablo = "Kategoriler",
            Anahtar = "KategoriID",
            Modul = Moduller.Tanimlar,
            ListeSorgusu = @"SELECT k.KategoriID, k.KategoriAdi, k.Aciklama,
                                    (SELECT COUNT(*) FROM Ilaclar i WHERE i.KategoriID = k.KategoriID) AS IlacSayisi
                             FROM Kategoriler k ORDER BY k.KategoriAdi",
            Alanlar =
            {
                new() { Sutun = "KategoriAdi", Baslik = "Kategori Adı", Zorunlu = true, MaksimumUzunluk = 50 },
                new() { Sutun = "Aciklama", Baslik = "Açıklama", MaksimumUzunluk = 200 }
            }
        };

        public static TabloTanimi Ureticiler() => new()
        {
            Baslik = "Üreticiler",
            Tablo = "Ureticiler",
            Anahtar = "UreticiID",
            Modul = Moduller.Tanimlar,
            ListeSorgusu = "SELECT UreticiID, FirmaAdi, Telefon, Email, Adres FROM Ureticiler ORDER BY FirmaAdi",
            Alanlar =
            {
                new() { Sutun = "FirmaAdi", Baslik = "Firma Adı", Zorunlu = true, MaksimumUzunluk = 100 },
                new() { Sutun = "Telefon", Baslik = "Telefon", MaksimumUzunluk = 15 },
                new() { Sutun = "Email", Baslik = "E-posta", MaksimumUzunluk = 100 },
                new() { Sutun = "Adres", Baslik = "Adres", MaksimumUzunluk = 250 }
            }
        };

        public static TabloTanimi Gorevler() => new()
        {
            Baslik = "Görevler",
            Tablo = "Gorevler",
            Anahtar = "GorevID",
            Modul = Moduller.Tanimlar,
            ListeSorgusu = @"SELECT g.GorevID, g.GorevAdi, g.Aciklama,
                                    (SELECT COUNT(*) FROM Calisanlar c WHERE c.GorevID = g.GorevID) AS CalisanSayisi
                             FROM Gorevler g ORDER BY g.GorevAdi",
            Alanlar =
            {
                new() { Sutun = "GorevAdi", Baslik = "Görev Adı", Zorunlu = true, MaksimumUzunluk = 50 },
                new() { Sutun = "Aciklama", Baslik = "Açıklama", MaksimumUzunluk = 200 }
            }
        };
    }
}
