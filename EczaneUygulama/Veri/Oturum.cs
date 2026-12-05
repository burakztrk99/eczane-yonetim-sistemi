using System.Data;

namespace EczaneUygulama.Veri
{
    /// <summary>Bir modülde yapılabilecek işlemler (KullaniciYetkileri tablosundaki sütunlar).</summary>
    public enum Islem { Okuma, Ekleme, Guncelleme, Silme }

    /// <summary>Uygulamadaki modüller (KullaniciYetkileri.Modul sütununun alabileceği değerler).</summary>
    public static class Moduller
    {
        public const string Ilaclar = "Ilaclar";
        public const string Satislar = "Satislar";
        public const string Calisanlar = "Calisanlar";
        public const string Musteriler = "Musteriler";
        public const string Tanimlar = "Tanimlar";     // Kategoriler, Üreticiler, Görevler
        public const string Raporlar = "Raporlar";

        public static readonly string[] Tumu = { Ilaclar, Satislar, Calisanlar, Musteriler, Tanimlar, Raporlar };

        /// <summary>Ekranda gösterilecek Türkçe ad.</summary>
        public static string Ad(string modul) => modul switch
        {
            Ilaclar => "İlaçlar",
            Satislar => "Satışlar",
            Calisanlar => "Çalışanlar",
            Musteriler => "Müşteriler",
            Tanimlar => "Tanımlar (Kat./Üret./Görev)",
            Raporlar => "Raporlar",
            _ => modul
        };
    }

    /// <summary>
    /// Giriş yapmış kullanıcının bilgilerini ve yetkilerini uygulama boyunca tutar.
    /// </summary>
    public static class Oturum
    {
        public static int KullaniciID { get; private set; }
        public static string KullaniciAdi { get; private set; }
        public static string AdSoyad { get; private set; }
        public static bool AdminMi { get; private set; }
        public static int? CalisanID { get; private set; }

        // Modül adı -> [Okuma, Ekleme, Guncelleme, Silme]
        private static readonly Dictionary<string, bool[]> yetkiler = new();

        /// <summary>
        /// sp_KullaniciGiris'i çağırır. Kullanıcı adı / şifre doğruysa oturumu doldurur ve true döner.
        /// </summary>
        public static bool GirisYap(string kullaniciAdi, string sifre)
        {
            DataSet sonuc = Db.ProsedurCoklu("sp_KullaniciGiris",
                Db.P("@KullaniciAdi", kullaniciAdi),
                Db.P("@Sifre", sifre));

            DataTable kullanici = sonuc.Tables[0];
            if (kullanici.Rows.Count == 0)
                return false;

            DataRow satir = kullanici.Rows[0];
            KullaniciID = Convert.ToInt32(satir["KullaniciID"]);
            KullaniciAdi = satir["KullaniciAdi"].ToString();
            AdSoyad = satir["AdSoyad"].ToString();
            AdminMi = Convert.ToBoolean(satir["AdminMi"]);
            CalisanID = satir["CalisanID"] == DBNull.Value ? null : Convert.ToInt32(satir["CalisanID"]);

            yetkiler.Clear();
            foreach (DataRow y in sonuc.Tables[1].Rows)
            {
                yetkiler[y["Modul"].ToString()] = new[]
                {
                    Convert.ToBoolean(y["Okuma"]),
                    Convert.ToBoolean(y["Ekleme"]),
                    Convert.ToBoolean(y["Guncelleme"]),
                    Convert.ToBoolean(y["Silme"])
                };
            }
            return true;
        }

        /// <summary>
        /// Kullanıcının bir modülde bir işlemi yapmaya yetkisi var mı?
        /// Admin her şeyi yapabilir.
        /// </summary>
        public static bool Yetkili(string modul, Islem islem)
        {
            if (AdminMi) return true;
            return yetkiler.TryGetValue(modul, out var y) && y[(int)islem];
        }

        public static void Kapat()
        {
            KullaniciID = 0;
            KullaniciAdi = null;
            AdSoyad = null;
            AdminMi = false;
            CalisanID = null;
            yetkiler.Clear();
        }
    }
}
