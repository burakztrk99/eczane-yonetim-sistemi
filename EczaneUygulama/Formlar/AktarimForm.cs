using System.Data;
using EczaneUygulama.Veri;
using EczaneUygulama.Yardimci;
using Microsoft.Data.SqlClient;

namespace EczaneUygulama.Formlar
{
    /// <summary>
    /// VERİ İÇE / DIŞA AKTARMA (IMPORT / EXPORT)
    ///
    /// Senaryo: Ecza deposundan gelen irsaliye (mal girişi listesi) CSV veya Excel dosyası
    /// olarak alınır ve eczane stoğuna işlenir.
    ///   • Barkodu sistemde OLAN ilaç   -> stoğuna dosyadaki adet EKLENİR, fiyat ve SKT güncellenir
    ///   • Barkodu sistemde OLMAYAN ilaç -> yeni ilaç olarak eklenir
    ///   • Kategori / üretici sistemde yoksa otomatik oluşturulur
    ///   • Hatalı satırlar (geçersiz barkod, fiyat, tarih...) atlanır ve nedeni gösterilir
    /// Tüm işlem tek bir transaction içinde yapılır.
    ///
    /// Dışa aktarma: İlaç listesi, satışlar, çalışanlar ve müşteriler CSV veya Excel olarak verilir.
    /// İlaç listesinin dışa aktarılan dosyası, içe aktarma ile aynı formattadır.
    /// </summary>
    public class AktarimForm : Form
    {
        private readonly DataGridView grid = new() { Dock = DockStyle.Fill };
        private readonly Label lblDosya = new() { AutoSize = true, ForeColor = Arayuz.Gri, Margin = new Padding(10, 10, 3, 3) };
        private readonly Button btnAktar;
        private readonly ComboBox cmbVeri = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200, Margin = new Padding(3, 8, 3, 3) };
        private List<IceAktarSatiri> okunanSatirlar = new();

        // Dosyada aranacak sütunlar (başlıklar Türkçe karakterli / boşluklu da olabilir)
        private static readonly (string anahtar, string[] karsiliklar)[] Sutunlar =
        {
            ("Barkod", new[] { "barkod" }),
            ("IlacAdi", new[] { "ilacadi", "ilac" }),
            ("Kategori", new[] { "kategori", "kategoriadi" }),
            ("Uretici", new[] { "uretici", "firma", "firmaadi" }),
            ("AlisFiyati", new[] { "alisfiyati", "alis" }),
            ("SatisFiyati", new[] { "satisfiyati", "satis" }),
            ("Stok", new[] { "stok", "adet", "stokmiktari", "miktar" }),
            ("KritikStok", new[] { "kritikstok" }),
            ("SonKullanmaTarihi", new[] { "sonkultarihi", "sonkullanmatarihi", "skt" }),
            ("ReceteTuru", new[] { "receteturu", "recete" })
        };
        private static readonly string[] ReceteTurleri = { "Normal", "Kırmızı", "Yeşil", "Mor", "Turuncu" };

        private class IceAktarSatiri
        {
            public int SatirNo;
            public string Barkod, IlacAdi, Kategori, Uretici, ReceteTuru;
            public decimal AlisFiyati, SatisFiyati;
            public int Stok, KritikStok = 10;
            public DateTime SonKullanmaTarihi;
            public string Hata;     // null ise satır geçerli
        }

        public AktarimForm()
        {
            Padding = new Padding(20, 10, 20, 20);
            bool importYetkisi = Oturum.Yetkili(Moduller.Ilaclar, Islem.Ekleme) && Oturum.Yetkili(Moduller.Ilaclar, Islem.Guncelleme);

            // ---- Dışa aktarma ----
            var disa = new GroupBox { Text = "Dışa Aktar (Export)", Dock = DockStyle.Top, Height = 75, Font = Arayuz.YaziKalin };
            var disaAkis = new FlowLayoutPanel { Dock = DockStyle.Fill, Font = Arayuz.Yazi };
            cmbVeri.Items.AddRange(new object[] { "İlaç Listesi", "Satışlar", "Çalışanlar", "Müşteriler" });
            cmbVeri.SelectedIndex = 0;
            var btnCsv = Arayuz.Buton("CSV olarak", Arayuz.Ana, 120);
            var btnXlsx = Arayuz.Buton("Excel olarak", Arayuz.Yesil, 120);
            btnCsv.Click += (s, e) => DisaAktar("csv");
            btnXlsx.Click += (s, e) => DisaAktar("xlsx");
            disaAkis.Controls.AddRange(new Control[] { Arayuz.Etiket("Veri:"), cmbVeri, btnCsv, btnXlsx });
            disa.Controls.Add(disaAkis);

            // ---- İçe aktarma ----
            var ice = new GroupBox { Text = "İçe Aktar (Import) - Depodan Mal Girişi", Dock = DockStyle.Top, Height = 120, Font = Arayuz.YaziKalin };
            var iceAkis = new FlowLayoutPanel { Dock = DockStyle.Fill, Font = Arayuz.Yazi };
            var btnSec = Arayuz.Buton("Dosya Seç (.csv / .xlsx)", Arayuz.Ana, 210);
            btnSec.Click += (s, e) => DosyaSec();
            btnAktar = Arayuz.Buton("Veritabanına Aktar", Arayuz.Yesil, 190);
            btnAktar.Enabled = false;
            btnAktar.Click += (s, e) => VeritabaninaAktar();
            iceAkis.Controls.AddRange(new Control[] { btnSec, btnAktar, lblDosya });
            iceAkis.SetFlowBreak(lblDosya, true);
            iceAkis.Controls.Add(new Label
            {
                AutoSize = true,
                ForeColor = Arayuz.Gri,
                Margin = new Padding(4, 6, 3, 3),
                Text = "Beklenen sütunlar: Barkod; İlaç Adı; Kategori; Üretici; Alış Fiyatı; Satış Fiyatı; Stok; Kritik Stok; Son Kul. Tarihi; Reçete Türü\n" +
                       "Barkodu kayıtlı ilaçların stoğuna \"Stok\" adedi eklenir; kayıtlı olmayanlar yeni ilaç olarak eklenir."
            });
            ice.Controls.Add(iceAkis);
            if (!importYetkisi)
            {
                btnSec.Enabled = false;
                lblDosya.Text = "İçe aktarma için İlaçlar modülünde ekleme ve güncelleme yetkisi gerekir.";
            }

            Arayuz.GridHazirla(grid);
            grid.CellFormatting += (s, e) =>
            {
                if (grid.Columns[e.ColumnIndex].DataPropertyName == "Sonuc" && e.Value is string v)
                    e.CellStyle.ForeColor = v.StartsWith("Hatalı") ? Arayuz.Kirmizi : Arayuz.Yesil;
            };

            var baslik = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 55 };
            baslik.Controls.Add(Arayuz.SayfaBasligi("Veri İçe / Dışa Aktarma"));

            Controls.Add(grid);
            Controls.Add(new Panel { Dock = DockStyle.Top, Height = 10 });
            Controls.Add(ice);
            Controls.Add(new Panel { Dock = DockStyle.Top, Height = 10 });
            Controls.Add(disa);
            Controls.Add(baslik);
            grid.BringToFront();
        }

        // =====================================================================
        //  DIŞA AKTARMA
        // =====================================================================
        private void DisaAktar(string uzanti)
        {
            string sql = cmbVeri.SelectedIndex switch
            {
                0 => @"SELECT il.Barkod, il.IlacAdi, k.KategoriAdi AS Kategori, u.FirmaAdi AS Uretici,
                              il.AlisFiyati, il.SatisFiyati, il.StokMiktari AS Stok, il.KritikStok,
                              il.SonKullanmaTarihi, il.ReceteTuru
                       FROM Ilaclar il JOIN Kategoriler k ON k.KategoriID = il.KategoriID
                                       JOIN Ureticiler u ON u.UreticiID = il.UreticiID
                       ORDER BY il.IlacAdi",
                1 => @"SELECT s.SatisID, s.SatisTarihi, ISNULL(c.Ad + ' ' + c.Soyad, '-') AS Personel,
                              ISNULL(m.Ad + ' ' + m.Soyad, N'Kayıtsız müşteri') AS Musteri, s.ReceteNo, s.OdemeTuru, s.ToplamTutar
                       FROM Satislar s LEFT JOIN Calisanlar c ON c.CalisanID = s.CalisanID
                                       LEFT JOIN Musteriler m ON m.MusteriID = s.MusteriID
                       ORDER BY s.SatisTarihi DESC",
                2 => @"SELECT c.TCKimlikNo, c.Ad, c.Soyad, g.GorevAdi, c.Telefon, c.Email, c.IseGirisTarihi, c.Maas
                       FROM Calisanlar c JOIN Gorevler g ON g.GorevID = c.GorevID ORDER BY c.Ad",
                _ => "SELECT TCKimlikNo, Ad, Soyad, Telefon, SosyalGuvence, KayitTarihi FROM Musteriler ORDER BY Ad"
            };

            // Okuma yetkisi olmayan modülün verisi dışa aktarılamaz
            string modul = new[] { Moduller.Ilaclar, Moduller.Satislar, Moduller.Calisanlar, Moduller.Musteriler }[cmbVeri.SelectedIndex];
            if (!Oturum.Yetkili(modul, Islem.Okuma))
            {
                Arayuz.Uyari($"{Moduller.Ad(modul)} modülünde okuma yetkiniz yok.");
                return;
            }

            using var dlg = new SaveFileDialog
            {
                Filter = uzanti == "csv" ? "CSV dosyası (*.csv)|*.csv" : "Excel dosyası (*.xlsx)|*.xlsx",
                FileName = $"{cmbVeri.Text.Replace(" ", "_")}_{DateTime.Now:yyyyMMdd_HHmm}.{uzanti}"
            };
            if (dlg.ShowDialog() != DialogResult.OK) return;

            try
            {
                DataTable t = Db.Sorgu(sql);
                if (uzanti == "csv")
                    Dosya.CsvKaydet(t, dlg.FileName);
                else
                    Dosya.ExcelKaydet(t, cmbVeri.Text, "Eczane Yönetim Sistemi - dışa aktarım", dlg.FileName);

                grid.DataSource = t;
                Arayuz.Bilgi($"{t.Rows.Count} kayıt dışa aktarıldı:\n{dlg.FileName}");
            }
            catch (Exception ex) { Arayuz.Hata(ex); }
        }

        // =====================================================================
        //  İÇE AKTARMA - 1) Dosyayı oku ve doğrula
        // =====================================================================
        private void DosyaSec()
        {
            using var dlg = new OpenFileDialog { Filter = "CSV veya Excel (*.csv;*.txt;*.xlsx)|*.csv;*.txt;*.xlsx" };
            if (dlg.ShowDialog() == DialogResult.OK)
                DosyaYukle(dlg.FileName);
        }

        private void DosyaYukle(string yol)
        {
            try
            {
                DataTable ham = Dosya.Oku(yol, "Barkod");

                // Dosyadaki başlıkları beklenen sütunlarla eşleştir
                var eslesme = new Dictionary<string, string>();
                foreach (var (anahtar, karsiliklar) in Sutunlar)
                {
                    var sutun = ham.Columns.Cast<DataColumn>().FirstOrDefault(c => karsiliklar.Contains(Turkce.Sade(c.ColumnName)));
                    if (sutun != null) eslesme[anahtar] = sutun.ColumnName;
                }
                var eksik = new[] { "Barkod", "IlacAdi", "Kategori", "Uretici", "AlisFiyati", "SatisFiyati", "Stok", "SonKullanmaTarihi" }
                            .Where(s => !eslesme.ContainsKey(s)).ToList();
                if (eksik.Count > 0)
                    throw new Exception("Dosyada şu sütunlar bulunamadı: " + string.Join(", ", eksik.Select(Basliklar.Getir)));

                okunanSatirlar = new List<IceAktarSatiri>();
                for (int i = 0; i < ham.Rows.Count; i++)
                {
                    DataRow r = ham.Rows[i];
                    string Al(string anahtar) => eslesme.TryGetValue(anahtar, out var s) ? r[s]?.ToString().Trim() ?? "" : "";
                    if (string.IsNullOrWhiteSpace(Al("Barkod")) && string.IsNullOrWhiteSpace(Al("IlacAdi"))) continue;   // boş satır
                    okunanSatirlar.Add(Dogrula(i + 1, Al));
                }

                GosterOnizleme();
                lblDosya.Text = $"{Path.GetFileName(yol)}  •  {okunanSatirlar.Count(x => x.Hata == null)} geçerli, {okunanSatirlar.Count(x => x.Hata != null)} hatalı satır";
                btnAktar.Enabled = okunanSatirlar.Any(x => x.Hata == null);
            }
            catch (Exception ex)
            {
                btnAktar.Enabled = false;
                Arayuz.Hata(ex);
            }
        }

        /// <summary>Bir satırın değerlerini kontrol eder; hatalıysa nedenini yazar.</summary>
        private static IceAktarSatiri Dogrula(int no, Func<string, string> al)
        {
            var s = new IceAktarSatiri
            {
                SatirNo = no,
                Barkod = al("Barkod"),
                IlacAdi = al("IlacAdi"),
                Kategori = al("Kategori"),
                Uretici = al("Uretici"),
                ReceteTuru = al("ReceteTuru") == "" ? "Normal" : al("ReceteTuru")
            };
            var hatalar = new List<string>();

            if (s.Barkod.Length != 13 || !s.Barkod.All(char.IsDigit)) hatalar.Add("barkod 13 haneli rakam olmalı");
            if (s.IlacAdi == "") hatalar.Add("ilaç adı boş");
            if (s.Kategori == "") hatalar.Add("kategori boş");
            if (s.Uretici == "") hatalar.Add("üretici boş");
            if (!Turkce.OndalikCevir(al("AlisFiyati"), out s.AlisFiyati) || s.AlisFiyati < 0) hatalar.Add("alış fiyatı geçersiz");
            if (!Turkce.OndalikCevir(al("SatisFiyati"), out s.SatisFiyati) || s.SatisFiyati < 0) hatalar.Add("satış fiyatı geçersiz");
            else if (s.SatisFiyati < s.AlisFiyati) hatalar.Add("satış fiyatı alış fiyatından düşük");
            if (!Turkce.OndalikCevir(al("Stok"), out decimal stok) || stok < 0 || stok != Math.Floor(stok)) hatalar.Add("stok adedi geçersiz");
            else s.Stok = (int)stok;
            if (al("KritikStok") != "")
            {
                if (Turkce.OndalikCevir(al("KritikStok"), out decimal kritik) && kritik >= 0) s.KritikStok = (int)kritik;
                else hatalar.Add("kritik stok geçersiz");
            }
            if (!Turkce.TarihCevir(al("SonKullanmaTarihi"), out s.SonKullanmaTarihi)) hatalar.Add("son kullanma tarihi okunamadı");
            else if (s.SonKullanmaTarihi < DateTime.Today) hatalar.Add("son kullanma tarihi geçmiş");

            string recete = ReceteTurleri.FirstOrDefault(r => Turkce.Sade(r) == Turkce.Sade(s.ReceteTuru));
            if (recete == null) hatalar.Add("reçete türü geçersiz");
            else s.ReceteTuru = recete;

            s.Hata = hatalar.Count == 0 ? null : string.Join(", ", hatalar);
            return s;
        }

        private void GosterOnizleme(Dictionary<int, string> sonuclar = null)
        {
            var t = new DataTable();
            t.Columns.Add("Satır", typeof(int));
            t.Columns.Add("Barkod");
            t.Columns.Add("IlacAdi");
            t.Columns.Add("Kategori");
            t.Columns.Add("Uretici");
            t.Columns.Add("AlisFiyati", typeof(decimal));
            t.Columns.Add("SatisFiyati", typeof(decimal));
            t.Columns.Add("Stok", typeof(int));
            t.Columns.Add("SonKullanmaTarihi", typeof(DateTime));
            t.Columns.Add("ReceteTuru");
            t.Columns.Add("Sonuc");

            foreach (var s in okunanSatirlar)
            {
                string sonuc = s.Hata != null ? "Hatalı: " + s.Hata
                             : sonuclar != null && sonuclar.TryGetValue(s.SatirNo, out var x) ? x
                             : "Aktarılmaya hazır";
                t.Rows.Add(s.SatirNo, s.Barkod, s.IlacAdi, s.Kategori, s.Uretici,
                    s.Hata == null ? s.AlisFiyati : DBNull.Value, s.Hata == null ? s.SatisFiyati : DBNull.Value,
                    s.Hata == null ? s.Stok : DBNull.Value, s.Hata == null ? s.SonKullanmaTarihi : DBNull.Value,
                    s.ReceteTuru, sonuc);
            }
            grid.DataSource = t;
            if (grid.Columns.Contains("Sonuc"))
            {
                grid.Columns["Sonuc"].HeaderText = "Sonuç";
                grid.Columns["Sonuc"].FillWeight = 250;
            }
        }

        // =====================================================================
        //  İÇE AKTARMA - 2) Geçerli satırları veritabanına yaz
        // =====================================================================
        private void VeritabaninaAktar()
        {
            var gecerli = okunanSatirlar.Where(x => x.Hata == null).ToList();
            if (!Arayuz.Onay($"{gecerli.Count} satır veritabanına aktarılacak. Devam edilsin mi?")) return;

            var sonuclar = new Dictionary<int, string>();
            int eklenen = 0, guncellenen = 0;

            using var baglanti = Db.BaglantiAc();
            using var islem = baglanti.BeginTransaction();
            try
            {
                foreach (var s in gecerli)
                {
                    int kategoriID = IdBulVeyaEkle(baglanti, islem, "Kategoriler", "KategoriID", "KategoriAdi", s.Kategori);
                    int ureticiID = IdBulVeyaEkle(baglanti, islem, "Ureticiler", "UreticiID", "FirmaAdi", s.Uretici);

                    var bul = new SqlCommand("SELECT IlacID FROM Ilaclar WHERE Barkod = @b", baglanti, islem);
                    bul.Parameters.Add(Db.P("@b", s.Barkod));
                    object mevcutID = bul.ExecuteScalar();

                    SqlCommand cmd;
                    if (mevcutID != null)
                    {
                        // Mal girişi: stok eklenir, fiyat ve SKT son gelen partiye göre güncellenir
                        cmd = new SqlCommand(@"UPDATE Ilaclar SET StokMiktari = StokMiktari + @Stok,
                                                      AlisFiyati = @Alis, SatisFiyati = @Satis,
                                                      SonKullanmaTarihi = @Skt
                                               WHERE IlacID = @id", baglanti, islem);
                        cmd.Parameters.Add(Db.P("@id", mevcutID));
                        guncellenen++;
                        sonuclar[s.SatirNo] = $"Stok güncellendi (+{s.Stok})";
                    }
                    else
                    {
                        cmd = new SqlCommand(@"INSERT INTO Ilaclar (Barkod, IlacAdi, KategoriID, UreticiID, AlisFiyati, SatisFiyati,
                                                                   StokMiktari, KritikStok, SonKullanmaTarihi, ReceteTuru)
                                               VALUES (@Barkod, @Ad, @Kat, @Ure, @Alis, @Satis, @Stok, @Kritik, @Skt, @Recete)", baglanti, islem);
                        cmd.Parameters.Add(Db.P("@Barkod", s.Barkod));
                        cmd.Parameters.Add(Db.P("@Ad", s.IlacAdi));
                        cmd.Parameters.Add(Db.P("@Kat", kategoriID));
                        cmd.Parameters.Add(Db.P("@Ure", ureticiID));
                        cmd.Parameters.Add(Db.P("@Kritik", s.KritikStok));
                        cmd.Parameters.Add(Db.P("@Recete", s.ReceteTuru));
                        eklenen++;
                        sonuclar[s.SatirNo] = "Yeni ilaç eklendi";
                    }
                    cmd.Parameters.Add(Db.P("@Stok", s.Stok));
                    cmd.Parameters.Add(Db.P("@Alis", s.AlisFiyati));
                    cmd.Parameters.Add(Db.P("@Satis", s.SatisFiyati));
                    cmd.Parameters.Add(Db.P("@Skt", s.SonKullanmaTarihi));
                    cmd.ExecuteNonQuery();
                }

                islem.Commit();
                GosterOnizleme(sonuclar);
                btnAktar.Enabled = false;
                Arayuz.Bilgi($"Aktarım tamamlandı.\n\nYeni eklenen ilaç: {eklenen}\nStoğu güncellenen ilaç: {guncellenen}\nAtlanan hatalı satır: {okunanSatirlar.Count - gecerli.Count}");
            }
            catch (Exception ex)
            {
                try { islem.Rollback(); } catch { }
                Arayuz.Hata(new Exception("Aktarım iptal edildi, hiçbir değişiklik kaydedilmedi.\n\n" + Arayuz.HataMesaji(ex)));
            }
        }

        /// <summary>Kategori / üretici adı ile ID'yi bulur; yoksa yeni kayıt açar.</summary>
        private static int IdBulVeyaEkle(SqlConnection b, SqlTransaction t, string tablo, string idSutun, string adSutun, string ad)
        {
            var bul = new SqlCommand($"SELECT {idSutun} FROM {tablo} WHERE {adSutun} = @ad", b, t);
            bul.Parameters.Add(Db.P("@ad", ad));
            object id = bul.ExecuteScalar();
            if (id != null) return (int)id;

            var ekle = new SqlCommand($"INSERT INTO {tablo} ({adSutun}) OUTPUT INSERTED.{idSutun} VALUES (@ad)", b, t);
            ekle.Parameters.Add(Db.P("@ad", ad));
            return (int)ekle.ExecuteScalar();
        }
    }
}
