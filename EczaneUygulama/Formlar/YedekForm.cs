using EczaneUygulama.Veri;
using EczaneUygulama.Yardimci;
using Microsoft.Data.SqlClient;

namespace EczaneUygulama.Formlar
{
    /// <summary>
    /// VERİTABANI YEDEKLEME (sadece Admin)
    ///   Yedekle       -> BACKUP DATABASE EczaneDB TO DISK = '...bak'
    ///   Yedekten Dön  -> RESTORE DATABASE EczaneDB FROM DISK = '...bak' WITH REPLACE
    /// Geri yükleme için önce diğer bağlantılar kapatılır (SINGLE_USER), işlem bitince
    /// veritabanı tekrar çok kullanıcılı moda (MULTI_USER) alınır ve program yeniden başlatılır.
    /// </summary>
    public class YedekForm : Form
    {
        private readonly Label lblDurum = new() { AutoSize = true, Font = Arayuz.Yazi, ForeColor = Arayuz.Gri, Margin = new Padding(3, 25, 3, 3), MaximumSize = new Size(700, 0) };

        /// <summary>Varsayılan yedek klasörü: Belgeler\EczaneYedekleri</summary>
        private static string YedekKlasoru
        {
            get
            {
                string yol = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "EczaneYedekleri");
                Directory.CreateDirectory(yol);
                return yol;
            }
        }

        public YedekForm()
        {
            Padding = new Padding(20, 10, 20, 20);

            var akis = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
            akis.Controls.Add(Arayuz.SayfaBasligi("Veritabanı Yedekleme"));
            akis.Controls.Add(new Label
            {
                AutoSize = true,
                MaximumSize = new Size(700, 0),
                Margin = new Padding(3, 10, 3, 20),
                Text = "\"Yedekle\" veritabanının tam yedeğini (.bak) alır.\n" +
                       "\"Yedekten Dön\" seçilen yedek dosyasını geri yükler. Yedek alındıktan sonra yapılan " +
                       "tüm değişiklikler kaybolur. Geri yüklemeden sonra program yeniden başlar."
            });

            var butonlar = new FlowLayoutPanel { AutoSize = true };
            var btnYedekle = Arayuz.Buton("Yedekle", Arayuz.Ana, 220);
            btnYedekle.Height = 70;
            btnYedekle.Font = new Font("Segoe UI Semibold", 14f);
            btnYedekle.Click += (s, e) => Yedekle();
            var btnDon = Arayuz.Buton("Yedekten Dön", Arayuz.Turuncu, 220);
            btnDon.Height = 70;
            btnDon.Font = new Font("Segoe UI Semibold", 14f);
            btnDon.Click += (s, e) => YedektenDon();
            butonlar.Controls.Add(btnYedekle);
            butonlar.Controls.Add(btnDon);
            akis.Controls.Add(butonlar);
            akis.Controls.Add(lblDurum);

            Controls.Add(akis);
            Load += (s, e) => lblDurum.Text = $"Sunucu: {Db.Sunucu}\nVeritabanı: {Db.VeritabaniAdi}\nVarsayılan yedek klasörü: {YedekKlasoru}";
        }

        private void Yedekle()
        {
            using var dlg = new SaveFileDialog
            {
                Filter = "SQL Server yedek dosyası (*.bak)|*.bak",
                InitialDirectory = YedekKlasoru,
                FileName = $"EczaneDB_{DateTime.Now:yyyyMMdd_HHmm}.bak"
            };
            if (dlg.ShowDialog() != DialogResult.OK) return;

            try
            {
                Cursor = Cursors.WaitCursor;
                YedekAl(dlg.FileName);
                var boyut = new FileInfo(dlg.FileName).Length / 1024.0;
                lblDurum.Text = $"Son yedek: {DateTime.Now:dd.MM.yyyy HH:mm}\n{dlg.FileName}  ({boyut:N0} KB)";
                Arayuz.Bilgi("Yedek başarıyla alındı:\n" + dlg.FileName);
            }
            catch (Exception ex) { Arayuz.Hata(ex); }
            finally { Cursor = Cursors.Default; }
        }

        /// <summary>Veritabanının tam yedeğini verilen dosyaya alır.</summary>
        private static void YedekAl(string yol)
        {
            using var baglanti = new SqlConnection(Db.BaglantiCumlesi("master"));
            baglanti.Open();
            // WITH INIT: aynı isimli dosya varsa üzerine yaz
            Calistir(baglanti, $"BACKUP DATABASE [{Db.VeritabaniAdi}] TO DISK = @yol WITH INIT, NAME = N'EczaneDB Tam Yedek'", yol);
        }

        /// <summary>Veritabanını verilen yedek dosyasından geri yükler.</summary>
        private static void GeriYukle(string yol)
        {
            // Programın havuzda bekleyen bağlantılarını kapat
            SqlConnection.ClearAllPools();

            using var baglanti = new SqlConnection(Db.BaglantiCumlesi("master"));
            baglanti.Open();
            string db = Db.VeritabaniAdi;
            try
            {
                // 1) Diğer tüm bağlantıları kopar
                Calistir(baglanti, $"ALTER DATABASE [{db}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE");
                // 2) Yedeği geri yükle
                Calistir(baglanti, $"RESTORE DATABASE [{db}] FROM DISK = @yol WITH REPLACE", yol);
            }
            finally
            {
                // 3) Hata olsa da olmasa da veritabanını tekrar çok kullanıcılı yap
                Calistir(baglanti, $"IF DB_ID('{db}') IS NOT NULL ALTER DATABASE [{db}] SET MULTI_USER");
            }
        }

        private void YedektenDon()
        {
            using var dlg = new OpenFileDialog
            {
                Filter = "SQL Server yedek dosyası (*.bak)|*.bak",
                InitialDirectory = YedekKlasoru
            };
            if (dlg.ShowDialog() != DialogResult.OK) return;

            if (!Arayuz.Onay("DİKKAT! Mevcut veritabanı seçilen yedekle DEĞİŞTİRİLECEK.\n" +
                             "Yedekten sonra yapılan tüm değişiklikler kaybolacak.\n\nDevam edilsin mi?"))
                return;

            try
            {
                Cursor = Cursors.WaitCursor;
                GeriYukle(dlg.FileName);
                Arayuz.Bilgi("Veritabanı yedekten geri yüklendi.\nProgram yeniden başlatılacak.");
                Application.Restart();
            }
            catch (Exception ex) { Arayuz.Hata(ex); }
            finally { Cursor = Cursors.Default; }
        }

        private static void Calistir(SqlConnection b, string sql, string yol = null)
        {
            using var cmd = new SqlCommand(sql, b) { CommandTimeout = 300 };
            if (yol != null) cmd.Parameters.AddWithValue("@yol", yol);
            cmd.ExecuteNonQuery();
        }
    }
}
