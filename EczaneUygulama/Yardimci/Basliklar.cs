namespace EczaneUygulama.Yardimci
{
    /// <summary>
    /// Veritabanı sütun adlarını ekranda / raporda görünecek Türkçe başlıklara çevirir.
    /// Örn: "SonKullanmaTarihi" -> "Son Kul. Tarihi"
    /// </summary>
    public static class Basliklar
    {
        private static readonly Dictionary<string, string> sozluk = new(StringComparer.OrdinalIgnoreCase)
        {
            ["IlacID"] = "İlaç No",
            ["Barkod"] = "Barkod",
            ["IlacAdi"] = "İlaç Adı",
            ["KategoriID"] = "Kategori No",
            ["KategoriAdi"] = "Kategori",
            ["Kategori"] = "Kategori",
            ["UreticiID"] = "Üretici No",
            ["Uretici"] = "Üretici",
            ["FirmaAdi"] = "Firma Adı",
            ["AlisFiyati"] = "Alış Fiyatı",
            ["SatisFiyati"] = "Satış Fiyatı",
            ["StokMiktari"] = "Stok",
            ["Stok"] = "Stok",
            ["KritikStok"] = "Kritik Stok",
            ["SonKullanmaTarihi"] = "Son Kul. Tarihi",
            ["ReceteTuru"] = "Reçete Türü",
            ["EklenmeTarihi"] = "Eklenme Tarihi",
            ["StokDurumu"] = "Stok Durumu",
            ["CalisanID"] = "Çalışan No",
            ["TCKimlikNo"] = "TC Kimlik No",
            ["Ad"] = "Ad",
            ["Soyad"] = "Soyad",
            ["Cinsiyet"] = "Cinsiyet",
            ["DogumTarihi"] = "Doğum Tarihi",
            ["GorevID"] = "Görev No",
            ["GorevAdi"] = "Görev",
            ["Telefon"] = "Telefon",
            ["Email"] = "E-posta",
            ["Adres"] = "Adres",
            ["IseGirisTarihi"] = "İşe Giriş",
            ["Maas"] = "Maaş",
            ["SatisSayisi"] = "Satış Sayısı",
            ["ToplamCiro"] = "Toplam Ciro",
            ["MusteriID"] = "Müşteri No",
            ["SosyalGuvence"] = "Sosyal Güvence",
            ["KayitTarihi"] = "Kayıt Tarihi",
            ["SatisID"] = "Satış No",
            ["SatisTarihi"] = "Satış Tarihi",
            ["Personel"] = "Personel",
            ["Musteri"] = "Müşteri",
            ["ReceteNo"] = "Reçete No",
            ["OdemeTuru"] = "Ödeme Türü",
            ["KalemSayisi"] = "Kalem",
            ["ToplamAdet"] = "Toplam Adet",
            ["ToplamTutar"] = "Toplam Tutar",
            ["SatisDetayID"] = "Detay No",
            ["Adet"] = "Adet",
            ["BirimFiyat"] = "Birim Fiyat",
            ["AraToplam"] = "Tutar",
            ["Tutar"] = "Tutar",
            ["KalanGun"] = "Kalan Gün",
            ["Durum"] = "Durum",
            ["RiskAltindakiTutar"] = "Risk Altındaki Tutar",
            ["SatilanAdet"] = "Satılan Adet",
            ["Ciro"] = "Ciro",
            ["TahminiKar"] = "Tahmini Kâr",
            ["Aciklama"] = "Açıklama",
            ["SilinmeID"] = "Kayıt No",
            ["SilinmeTarihi"] = "Silinme Tarihi",
            ["SilenKullanici"] = "Silen Kullanıcı",
            ["KullaniciID"] = "Kullanıcı No",
            ["KullaniciAdi"] = "Kullanıcı Adı",
            ["AdminMi"] = "Admin",
            ["Aktif"] = "Aktif",
            ["SonGirisTarihi"] = "Son Giriş",
            ["OlusturmaTarihi"] = "Oluşturma Tarihi",
            ["GecmisID"] = "No",
            ["EskiFiyat"] = "Eski Fiyat",
            ["YeniFiyat"] = "Yeni Fiyat",
            ["DegisimTarihi"] = "Değişim Tarihi",
            ["DegistirenKullanici"] = "Değiştiren",
            ["IlacSayisi"] = "İlaç Sayısı",
            ["CalisanSayisi"] = "Çalışan Sayısı",
            ["Sonuc"] = "Sonuç"
        };

        public static string Getir(string sutunAdi)
        {
            return sozluk.TryGetValue(sutunAdi, out var baslik) ? baslik : sutunAdi;
        }
    }
}
