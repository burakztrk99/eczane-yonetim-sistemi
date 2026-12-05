using System.Data;
using Microsoft.Data.SqlClient;

namespace EczaneUygulama.Veri
{
    /// <summary>
    /// Veritabanı işlemlerinin TEK noktadan yapıldığı yardımcı sınıf.
    /// Formlar doğrudan SqlConnection açmaz; hep bu sınıfın metotlarını kullanır.
    /// Tüm sorgular parametreli yazılır (SQL Injection'a karşı güvenli).
    /// </summary>
    public static class Db
    {
        public const string VeritabaniAdi = "EczaneDB";

        /// <summary>
        /// SQL Server adresi.
        ///   LocalDB (Visual Studio ile gelir) : (localdb)\MSSQLLocalDB
        ///   SQL Server Express               : .\SQLEXPRESS
        ///   Tam sürüm SQL Server             : .   veya  localhost
        /// </summary>
        public static string Sunucu = @"(localdb)\MSSQLLocalDB";

        public static string BaglantiCumlesi(string veritabani = VeritabaniAdi)
        {
            return $"Server={Sunucu};Database={veritabani};Integrated Security=True;TrustServerCertificate=True;";
        }

        /// <summary>
        /// Bağlantıyı açar ve giriş yapmış kullanıcının adını SQL Server oturumuna yazar.
        /// Böylece trigger'lar "kaydı kim sildi / değiştirdi" bilgisini dbo.fn_AktifKullanici()
        /// fonksiyonu ile okuyabilir.
        /// </summary>
        public static SqlConnection BaglantiAc()
        {
            var baglanti = new SqlConnection(BaglantiCumlesi());
            baglanti.Open();

            if (Oturum.KullaniciAdi != null)
            {
                using var komut = new SqlCommand("EXEC sp_set_session_context @key = N'KullaniciAdi', @value = @ad;", baglanti);
                komut.Parameters.AddWithValue("@ad", Oturum.KullaniciAdi);
                komut.ExecuteNonQuery();
            }
            return baglanti;
        }

        /// <summary>Parametre oluşturmak için kısayol. null değerler veritabanına NULL olarak gider.</summary>
        public static SqlParameter P(string ad, object deger)
        {
            return new SqlParameter(ad, deger ?? DBNull.Value);
        }

        /// <summary>SELECT sorgusu çalıştırır, sonucu tablo olarak döndürür.</summary>
        public static DataTable Sorgu(string sql, params SqlParameter[] parametreler)
        {
            return Doldur(sql, CommandType.Text, parametreler);
        }

        /// <summary>Stored procedure çalıştırır, ilk sonuç kümesini tablo olarak döndürür.</summary>
        public static DataTable Prosedur(string prosedurAdi, params SqlParameter[] parametreler)
        {
            return Doldur(prosedurAdi, CommandType.StoredProcedure, parametreler);
        }

        /// <summary>Birden fazla sonuç kümesi döndüren stored procedure'ler için (ör. sp_KullaniciGiris).</summary>
        public static DataSet ProsedurCoklu(string prosedurAdi, params SqlParameter[] parametreler)
        {
            using var baglanti = BaglantiAc();
            using var komut = new SqlCommand(prosedurAdi, baglanti) { CommandType = CommandType.StoredProcedure };
            komut.Parameters.AddRange(parametreler);
            var ds = new DataSet();
            using var adaptor = new SqlDataAdapter(komut);
            adaptor.Fill(ds);
            return ds;
        }

        /// <summary>INSERT / UPDATE / DELETE çalıştırır, etkilenen satır sayısını döndürür.</summary>
        public static int Komut(string sql, params SqlParameter[] parametreler)
        {
            using var baglanti = BaglantiAc();
            using var komut = new SqlCommand(sql, baglanti);
            komut.Parameters.AddRange(parametreler);
            return komut.ExecuteNonQuery();
        }

        /// <summary>Tek bir değer döndüren sorgular için (COUNT, SCOPE_IDENTITY vb.).</summary>
        public static object Deger(string sql, params SqlParameter[] parametreler)
        {
            using var baglanti = BaglantiAc();
            using var komut = new SqlCommand(sql, baglanti);
            komut.Parameters.AddRange(parametreler);
            return komut.ExecuteScalar();
        }

        private static DataTable Doldur(string sql, CommandType tur, SqlParameter[] parametreler)
        {
            using var baglanti = BaglantiAc();
            using var komut = new SqlCommand(sql, baglanti) { CommandType = tur };
            komut.Parameters.AddRange(parametreler);
            var tablo = new DataTable();
            using var adaptor = new SqlDataAdapter(komut);
            adaptor.Fill(tablo);
            return tablo;
        }
    }
}
