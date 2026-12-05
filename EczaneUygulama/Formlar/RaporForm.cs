using System.Data;
using EczaneUygulama.Veri;
using EczaneUygulama.Yardimci;

namespace EczaneUygulama.Formlar
{
    /// <summary>
    /// RAPORLAR
    /// 5 farklı rapor; hepsi STORED PROCEDURE ile çalışır ve metin kutularına / seçimlere
    /// göre filtrelenir. Ekranda listelenen rapor PDF veya Excel olarak kaydedilebilir.
    ///
    ///   1) İlaç / Stok Raporu       -> sp_IlacAra            (İlaç adı, barkod, kategori, sadece kritik)
    ///   2) Personel Raporu          -> sp_CalisanAra         (Ad, Soyad, Ad+Soyad, Görev)
    ///   3) Satış Raporu             -> sp_SatisRaporu        (Tarih aralığı, personel, ödeme türü)
    ///   4) Son Kullanma Tarihi      -> sp_SKTYaklasanIlaclar (Gün sayısı)
    ///   5) En Çok Satan İlaçlar     -> sp_EnCokSatanIlaclar  (Tarih aralığı, ilk N)
    /// </summary>
    public class RaporForm : Form
    {
        private readonly ComboBox cmbRapor = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 330, Font = new Font("Segoe UI", 11f) };
        private readonly FlowLayoutPanel pnlFiltre = new() { Dock = DockStyle.Top, Height = 58, BackColor = Color.White, Padding = new Padding(8, 10, 8, 0), WrapContents = false };
        private readonly DataGridView grid = new() { Dock = DockStyle.Fill };
        private readonly Label lblOzet = new() { Dock = DockStyle.Bottom, Height = 34, Font = Arayuz.YaziKalin, ForeColor = Arayuz.Ana, TextAlign = ContentAlignment.MiddleLeft };

        // Filtre kontrolleri (rapora göre bir kısmı gösterilir)
        private readonly TextBox txtIlacAdi = MetinKutusu(180);
        private readonly TextBox txtBarkod = MetinKutusu(140);
        private readonly ComboBox cmbKategori = AcilirListe(170);
        private readonly CheckBox chkKritik = new() { Text = "Sadece kritik stok", AutoSize = true, Margin = new Padding(10, 9, 3, 3) };
        private readonly TextBox txtAd = MetinKutusu(150);
        private readonly TextBox txtSoyad = MetinKutusu(150);
        private readonly ComboBox cmbGorev = AcilirListe(170);
        private readonly DateTimePicker dtBaslangic = Tarih();
        private readonly DateTimePicker dtBitis = Tarih();
        private readonly ComboBox cmbPersonel = AcilirListe(170);
        private readonly ComboBox cmbOdeme = AcilirListe(120);
        private readonly NumericUpDown numGun = new() { Minimum = 1, Maximum = 3650, Value = 90, Width = 70, Margin = new Padding(3, 7, 3, 3) };
        private readonly NumericUpDown numIlkN = new() { Minimum = 1, Maximum = 1000, Value = 10, Width = 70, Margin = new Padding(3, 7, 3, 3) };

        private string sonRaporAciklamasi = "";   // PDF / Excel'in üstüne yazılacak filtre bilgisi

        private static readonly string[] Raporlar =
        {
            "1 - İlaç / Stok Raporu",
            "2 - Personel Raporu",
            "3 - Satış Raporu (Tarih Aralığı)",
            "4 - Son Kullanma Tarihi Yaklaşan İlaçlar",
            "5 - En Çok Satan İlaçlar"
        };

        public RaporForm()
        {
            Padding = new Padding(20, 10, 20, 20);

            var ust = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 55, WrapContents = false };
            ust.Controls.Add(Arayuz.SayfaBasligi("Raporlar"));
            cmbRapor.Items.AddRange(Raporlar);
            cmbRapor.Margin = new Padding(3, 9, 15, 3);
            cmbRapor.SelectedIndexChanged += (s, e) => FiltreleriGoster();
            ust.Controls.Add(cmbRapor);

            var btnPdf = Arayuz.Buton("PDF Kaydet", Arayuz.Kirmizi, 120);
            btnPdf.Click += (s, e) => DisaAktar("pdf");
            var btnExcel = Arayuz.Buton("Excel Kaydet", Arayuz.Yesil, 120);
            btnExcel.Click += (s, e) => DisaAktar("xlsx");
            ust.Controls.Add(btnPdf);
            ust.Controls.Add(btnExcel);

            Arayuz.GridHazirla(grid);

            // Metin kutularında Enter'a basınca listele
            foreach (var t in new[] { txtIlacAdi, txtBarkod, txtAd, txtSoyad })
                t.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Listele(); } };

            Controls.Add(grid);
            Controls.Add(new Panel { Dock = DockStyle.Top, Height = 10 });
            Controls.Add(pnlFiltre);
            Controls.Add(ust);
            Controls.Add(lblOzet);
            grid.BringToFront();

            Load += (s, e) =>
            {
                try
                {
                    ListeDoldur(cmbKategori, "SELECT KategoriID AS Deger, KategoriAdi AS Metin FROM Kategoriler", "(Tüm kategoriler)");
                    ListeDoldur(cmbGorev, "SELECT GorevID AS Deger, GorevAdi AS Metin FROM Gorevler", "(Tüm görevler)");
                    ListeDoldur(cmbPersonel, "SELECT CalisanID AS Deger, Ad + ' ' + Soyad AS Metin FROM Calisanlar", "(Tüm personel)");
                    cmbOdeme.Items.AddRange(new object[] { "(Tümü)", "Nakit", "Kredi Kartı", "SGK" });
                    cmbOdeme.SelectedIndex = 0;
                    dtBaslangic.Value = new DateTime(DateTime.Today.Year, 1, 1);
                    dtBitis.Value = DateTime.Today;
                    cmbRapor.SelectedIndex = 0;
                }
                catch (Exception ex) { Arayuz.Hata(ex); }
            };
        }

        // ---------------- Kontrol oluşturma kısayolları ----------------
        private static TextBox MetinKutusu(int g) => new() { Width = g, Margin = new Padding(3, 7, 10, 3) };
        private static ComboBox AcilirListe(int g) => new() { Width = g, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3, 7, 10, 3) };
        private static DateTimePicker Tarih() => new() { Format = DateTimePickerFormat.Short, Width = 115, Margin = new Padding(3, 7, 10, 3) };

        private static void ListeDoldur(ComboBox cb, string sql, string tumuMetni)
        {
            DataTable t = Db.Sorgu(sql + " ORDER BY Metin");
            DataRow ilk = t.NewRow();
            ilk["Deger"] = 0;
            ilk["Metin"] = tumuMetni;
            t.Rows.InsertAt(ilk, 0);
            cb.DataSource = t;
            cb.DisplayMember = "Metin";
            cb.ValueMember = "Deger";
        }

        /// <summary>Seçilen rapora ait filtre kontrollerini gösterir.</summary>
        private void FiltreleriGoster()
        {
            pnlFiltre.Controls.Clear();
            void Ekle(string etiket, Control k)
            {
                if (etiket != null) pnlFiltre.Controls.Add(Arayuz.Etiket(etiket));
                pnlFiltre.Controls.Add(k);
            }

            switch (cmbRapor.SelectedIndex)
            {
                case 0:
                    Ekle("İlaç Adı:", txtIlacAdi);
                    Ekle("Barkod:", txtBarkod);
                    Ekle("Kategori:", cmbKategori);
                    Ekle(null, chkKritik);
                    break;
                case 1:
                    Ekle("Ad:", txtAd);
                    Ekle("Soyad:", txtSoyad);
                    Ekle("Görev:", cmbGorev);
                    break;
                case 2:
                    Ekle("Başlangıç:", dtBaslangic);
                    Ekle("Bitiş:", dtBitis);
                    Ekle("Personel:", cmbPersonel);
                    Ekle("Ödeme:", cmbOdeme);
                    break;
                case 3:
                    Ekle("Önümüzdeki kaç gün:", numGun);
                    break;
                case 4:
                    Ekle("Başlangıç:", dtBaslangic);
                    Ekle("Bitiş:", dtBitis);
                    Ekle("İlk kaç ilaç:", numIlkN);
                    break;
            }

            var btnListele = Arayuz.Buton("Listele", Arayuz.Ana, 100);
            btnListele.Margin = new Padding(10, 2, 3, 3);
            btnListele.Click += (s, e) => Listele();
            pnlFiltre.Controls.Add(btnListele);

            Listele();
        }

        private static object SeciliDeger(ComboBox cb)
        {
            int deger = Convert.ToInt32(cb.SelectedValue ?? 0);
            return deger == 0 ? null : deger;    // 0 = "Tümü" -> NULL -> SP filtre uygulamaz
        }

        /// <summary>Seçili raporun stored procedure'ünü filtrelerle çalıştırır.</summary>
        private void Listele()
        {
            try
            {
                DataTable sonuc;
                switch (cmbRapor.SelectedIndex)
                {
                    case 0:
                        sonuc = Db.Prosedur("sp_IlacAra",
                            Db.P("@IlacAdi", txtIlacAdi.Text.Trim()),
                            Db.P("@Barkod", txtBarkod.Text.Trim()),
                            Db.P("@KategoriID", SeciliDeger(cmbKategori)),
                            Db.P("@SadeceKritik", chkKritik.Checked));
                        sonRaporAciklamasi = Aciklama(("İlaç adı", txtIlacAdi.Text), ("Barkod", txtBarkod.Text),
                            ("Kategori", SeciliDeger(cmbKategori) == null ? "" : cmbKategori.Text), ("Filtre", chkKritik.Checked ? "Sadece kritik stok" : ""));
                        break;

                    case 1:
                        sonuc = Db.Prosedur("sp_CalisanAra",
                            Db.P("@Ad", txtAd.Text.Trim()),
                            Db.P("@Soyad", txtSoyad.Text.Trim()),
                            Db.P("@GorevID", SeciliDeger(cmbGorev)));
                        sonRaporAciklamasi = Aciklama(("Ad", txtAd.Text), ("Soyad", txtSoyad.Text),
                            ("Görev", SeciliDeger(cmbGorev) == null ? "" : cmbGorev.Text));
                        break;

                    case 2:
                        sonuc = Db.Prosedur("sp_SatisRaporu",
                            Db.P("@Baslangic", dtBaslangic.Value.Date),
                            Db.P("@Bitis", dtBitis.Value.Date),
                            Db.P("@CalisanID", SeciliDeger(cmbPersonel)),
                            Db.P("@OdemeTuru", cmbOdeme.SelectedIndex <= 0 ? null : cmbOdeme.Text));
                        sonRaporAciklamasi = Aciklama(("Tarih", $"{dtBaslangic.Value:dd.MM.yyyy} - {dtBitis.Value:dd.MM.yyyy}"),
                            ("Personel", SeciliDeger(cmbPersonel) == null ? "" : cmbPersonel.Text),
                            ("Ödeme", cmbOdeme.SelectedIndex <= 0 ? "" : cmbOdeme.Text));
                        break;

                    case 3:
                        sonuc = Db.Prosedur("sp_SKTYaklasanIlaclar", Db.P("@GunSayisi", (int)numGun.Value));
                        sonRaporAciklamasi = $"Son kullanma tarihi geçmiş veya önümüzdeki {numGun.Value} gün içinde dolacak ilaçlar";
                        break;

                    case 4:
                        sonuc = Db.Prosedur("sp_EnCokSatanIlaclar",
                            Db.P("@Baslangic", dtBaslangic.Value.Date),
                            Db.P("@Bitis", dtBitis.Value.Date),
                            Db.P("@Adet", (int)numIlkN.Value));
                        sonRaporAciklamasi = Aciklama(("Tarih", $"{dtBaslangic.Value:dd.MM.yyyy} - {dtBitis.Value:dd.MM.yyyy}"), ("İlk", numIlkN.Value.ToString()));
                        break;

                    default:
                        return;
                }

                grid.DataSource = sonuc;
                lblOzet.Text = OzetMetni(sonuc);
            }
            catch (Exception ex) { Arayuz.Hata(ex); }
        }

        /// <summary>Doldurulan filtreleri "Ad: ah, Görev: Eczacı" biçiminde yazar.</summary>
        private static string Aciklama(params (string ad, string deger)[] filtreler)
        {
            var dolu = filtreler.Where(f => !string.IsNullOrWhiteSpace(f.deger)).Select(f => $"{f.ad}: {f.deger.Trim()}").ToList();
            return dolu.Count == 0 ? "Filtre: (yok - tüm kayıtlar)" : "Filtre: " + string.Join(",  ", dolu);
        }

        private static string OzetMetni(DataTable t)
        {
            string metin = $"   {t.Rows.Count} kayıt listelendi";
            foreach (var sutun in new[] { "ToplamTutar", "Ciro", "RiskAltindakiTutar" })
                if (t.Columns.Contains(sutun) && t.Rows.Count > 0)
                    metin += $"   •   {Basliklar.Getir(sutun)} toplamı: {Convert.ToDecimal(t.Compute($"SUM({sutun})", "")):N2} ₺";
            return metin;
        }

        /// <summary>Ekranda listelenmekte olan raporu PDF veya Excel olarak kaydeder.</summary>
        private void DisaAktar(string uzanti)
        {
            if (grid.DataSource is not DataTable tablo || tablo.Rows.Count == 0)
            {
                Arayuz.Uyari("Kaydedilecek rapor yok. Önce rapor listeleyin.");
                return;
            }

            string raporAdi = cmbRapor.Text.Substring(4);   // "1 - " kısmını at
            using var dlg = new SaveFileDialog
            {
                Filter = uzanti == "pdf" ? "PDF dosyası (*.pdf)|*.pdf" : "Excel dosyası (*.xlsx)|*.xlsx",
                FileName = $"{raporAdi.Replace("/", "-").Replace(" ", "_")}_{DateTime.Now:yyyyMMdd_HHmm}.{uzanti}"
            };
            if (dlg.ShowDialog() != DialogResult.OK) return;

            try
            {
                Cursor = Cursors.WaitCursor;
                // Arama kutusu vb. ile süzülmüş olabileceği için ekranda görünen satırları al
                DataTable gorunen = tablo.DefaultView.ToTable();
                if (uzanti == "pdf")
                    Dosya.PdfKaydet(gorunen, raporAdi, sonRaporAciklamasi, dlg.FileName);
                else
                    Dosya.ExcelKaydet(gorunen, raporAdi, sonRaporAciklamasi, dlg.FileName);

                if (Arayuz.Onay("Rapor kaydedildi:\n" + dlg.FileName + "\n\nDosya açılsın mı?"))
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(dlg.FileName) { UseShellExecute = true });
            }
            catch (Exception ex) { Arayuz.Hata(ex); }
            finally { Cursor = Cursors.Default; }
        }
    }
}
