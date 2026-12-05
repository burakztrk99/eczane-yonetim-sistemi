using System.Data;
using EczaneUygulama.Veri;
using EczaneUygulama.Yardimci;
using Microsoft.Data.SqlClient;

namespace EczaneUygulama.Formlar
{
    /// <summary>
    /// Yeni satış ekranı (kasa).
    ///  1) İlaçlar barkod okutularak veya listeden seçilerek sepete eklenir.
    ///  2) "Satışı Tamamla" ile Satislar ve SatisDetaylari tablolarına TEK TRANSACTION içinde yazılır.
    ///  3) Stok düşme, fiş toplamı hesaplama ve stok / SKT kontrolü veritabanındaki
    ///     trg_SatisDetaylari_Insert trigger'ı tarafından yapılır.
    /// </summary>
    public class SatisForm : Form
    {
        private readonly ComboBox cmbPersonel = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
        private readonly ComboBox cmbMusteri = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
        private readonly TextBox txtReceteNo = new() { Width = 140, MaxLength = 20 };
        private readonly ComboBox cmbOdeme = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130 };

        private readonly TextBox txtBarkod = new() { Width = 170, Font = new Font("Segoe UI", 11f), PlaceholderText = "Barkod okutun", MaxLength = 13 };
        private readonly ComboBox cmbIlac = new() { Width = 380, Font = new Font("Segoe UI", 11f), AutoCompleteMode = AutoCompleteMode.SuggestAppend, AutoCompleteSource = AutoCompleteSource.ListItems };
        private readonly NumericUpDown numAdet = new() { Width = 70, Minimum = 1, Maximum = 1000, Value = 1, Font = new Font("Segoe UI", 11f) };

        private readonly DataGridView gridSepet = new() { Dock = DockStyle.Fill };
        private readonly Label lblToplam = new() { Dock = DockStyle.Right, Width = 380, Font = new Font("Segoe UI", 20f, FontStyle.Bold), ForeColor = Arayuz.Ana, TextAlign = ContentAlignment.MiddleRight };

        private DataTable ilaclar;                       // Satılabilir ilaçlar
        private readonly DataTable sepet = new();

        public SatisForm()
        {
            Padding = new Padding(20, 10, 20, 20);

            sepet.Columns.Add("IlacID", typeof(int));
            sepet.Columns.Add("Barkod", typeof(string));
            sepet.Columns.Add("IlacAdi", typeof(string));
            sepet.Columns.Add("ReceteTuru", typeof(string));
            sepet.Columns.Add("Adet", typeof(int));
            sepet.Columns.Add("BirimFiyat", typeof(decimal));
            sepet.Columns.Add("Tutar", typeof(decimal), "Adet * BirimFiyat");   // Hesaplanan sütun

            ArayuzOlustur();
            Load += (s, e) =>
            {
                try { ListeleriDoldur(); }
                catch (Exception ex) { Arayuz.Hata(ex); }
            };
        }

        private void ArayuzOlustur()
        {
            // ---- Fiş bilgileri ----
            var ust = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 100, WrapContents = true };
            var baslik = Arayuz.SayfaBasligi("Satış Yap");
            ust.Controls.Add(baslik);
            ust.SetFlowBreak(baslik, true);
            ust.Controls.Add(Arayuz.Etiket("Personel:", true)); ust.Controls.Add(cmbPersonel);
            ust.Controls.Add(Arayuz.Etiket("Müşteri:", true)); ust.Controls.Add(cmbMusteri);
            ust.Controls.Add(Arayuz.Etiket("Reçete No:", true)); ust.Controls.Add(txtReceteNo);
            ust.Controls.Add(Arayuz.Etiket("Ödeme:", true)); ust.Controls.Add(cmbOdeme);
            cmbOdeme.Items.AddRange(new object[] { "Nakit", "Kredi Kartı", "SGK" });
            cmbOdeme.SelectedIndex = 0;

            // ---- İlaç ekleme satırı ----
            var ekle = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 55, BackColor = Color.White, Padding = new Padding(8, 8, 8, 0) };
            ekle.Controls.Add(txtBarkod);
            ekle.Controls.Add(Arayuz.Etiket("veya İlaç:"));
            ekle.Controls.Add(cmbIlac);
            ekle.Controls.Add(Arayuz.Etiket("Adet:"));
            ekle.Controls.Add(numAdet);
            var btnEkle = Arayuz.Buton("Sepete Ekle", Arayuz.Ana, 130);
            btnEkle.Margin = new Padding(8, 0, 3, 3);
            btnEkle.Click += (s, e) => SepeteEkle(cmbIlac.SelectedValue, (int)numAdet.Value);
            ekle.Controls.Add(btnEkle);

            // Barkod okuyucu Enter tuşu gönderir: barkodu bul ve 1 adet ekle
            txtBarkod.KeyDown += (s, e) =>
            {
                if (e.KeyCode != Keys.Enter) return;
                e.SuppressKeyPress = true;
                BarkodlaEkle();
            };

            // ---- Sepet ----
            Arayuz.GridHazirla(gridSepet);
            gridSepet.DataSource = sepet;
            gridSepet.DataBindingComplete += (s, e) =>
            {
                if (gridSepet.Columns.Contains("IlacID")) gridSepet.Columns["IlacID"].Visible = false;
            };

            // ---- Alt: toplam ve butonlar ----
            var alt = new Panel { Dock = DockStyle.Bottom, Height = 70, BackColor = Color.White, Padding = new Padding(10) };
            var butonlar = new FlowLayoutPanel { Dock = DockStyle.Left, Width = 560, Padding = new Padding(0, 6, 0, 0) };
            var btnCikar = Arayuz.Buton("Seçiliyi Çıkar", Arayuz.Turuncu, 150);
            btnCikar.Click += (s, e) =>
            {
                if (gridSepet.CurrentRow != null) sepet.Rows.RemoveAt(gridSepet.CurrentRow.Index);
                ToplamGuncelle();
            };
            var btnTemizle = Arayuz.Buton("Sepeti Temizle", Arayuz.Gri, 150);
            btnTemizle.Click += (s, e) => { sepet.Clear(); ToplamGuncelle(); };
            var btnTamamla = Arayuz.Buton("Satışı Tamamla", Arayuz.Yesil, 200);
            btnTamamla.Click += (s, e) => SatisiTamamla();
            butonlar.Controls.AddRange(new Control[] { btnCikar, btnTemizle, btnTamamla });
            alt.Controls.Add(lblToplam);
            alt.Controls.Add(butonlar);

            var bosluk = new Panel { Dock = DockStyle.Top, Height = 10 };

            Controls.Add(gridSepet);
            Controls.Add(bosluk);
            Controls.Add(ekle);
            Controls.Add(ust);
            Controls.Add(alt);
            gridSepet.BringToFront();
            ToplamGuncelle();
        }

        private void ListeleriDoldur()
        {
            // Personel: varsayılan olarak giriş yapan kullanıcının bağlı olduğu çalışan
            cmbPersonel.DataSource = Db.Sorgu("SELECT CalisanID AS Deger, Ad + ' ' + Soyad AS Metin FROM Calisanlar ORDER BY Ad, Soyad");
            cmbPersonel.DisplayMember = "Metin";
            cmbPersonel.ValueMember = "Deger";
            if (Oturum.CalisanID.HasValue) cmbPersonel.SelectedValue = Oturum.CalisanID.Value;

            // Müşteri: ilk seçenek "Kayıtsız müşteri" (0 -> veritabanına NULL gider)
            var musteriler = Db.Sorgu(@"SELECT 0 AS Deger, N'(Kayıtsız müşteri)' AS Metin, 0 AS Sira
                                        UNION ALL
                                        SELECT MusteriID, Ad + ' ' + Soyad + ISNULL(' - ' + TCKimlikNo, ''), 1 FROM Musteriler
                                        ORDER BY Sira, Metin");
            cmbMusteri.DataSource = musteriler;
            cmbMusteri.DisplayMember = "Metin";
            cmbMusteri.ValueMember = "Deger";

            IlaclariYukle();
        }

        /// <summary>Sadece stokta olan ve tarihi geçmemiş ilaçlar satılabilir.</summary>
        private void IlaclariYukle()
        {
            ilaclar = Db.Sorgu(@"SELECT IlacID, Barkod, IlacAdi, SatisFiyati, StokMiktari, ReceteTuru,
                                        IlacAdi + N'   (Stok: ' + CAST(StokMiktari AS NVARCHAR(10)) + N', '
                                                + FORMAT(SatisFiyati, 'N2', 'tr-TR') + N' ₺)' AS Gorunen
                                 FROM Ilaclar
                                 WHERE StokMiktari > 0 AND SonKullanmaTarihi >= CAST(GETDATE() AS DATE)
                                 ORDER BY IlacAdi");
            cmbIlac.DataSource = ilaclar;
            cmbIlac.DisplayMember = "Gorunen";
            cmbIlac.ValueMember = "IlacID";
            cmbIlac.SelectedIndex = -1;
        }

        private void BarkodlaEkle()
        {
            string barkod = txtBarkod.Text.Trim();
            if (barkod == "") return;
            DataRow[] bulunan = ilaclar.Select($"Barkod = '{barkod.Replace("'", "")}'");
            if (bulunan.Length == 0)
                Arayuz.Uyari("Bu barkoda ait satılabilir ilaç bulunamadı.\n(İlaç kayıtlı değil, stokta yok veya son kullanma tarihi geçmiş olabilir.)");
            else
                SepeteEkle(bulunan[0]["IlacID"], (int)numAdet.Value);
            txtBarkod.Clear();
            txtBarkod.Focus();
        }

        private void SepeteEkle(object ilacID, int adet)
        {
            if (ilacID == null || ilacID == DBNull.Value)
            {
                Arayuz.Uyari("Lütfen bir ilaç seçin.");
                return;
            }

            DataRow ilac = ilaclar.Select($"IlacID = {ilacID}")[0];
            int stok = Convert.ToInt32(ilac["StokMiktari"]);

            // Aynı ilaç sepette varsa adedini artır
            DataRow mevcut = sepet.Select($"IlacID = {ilacID}").FirstOrDefault();
            int yeniAdet = adet + (mevcut == null ? 0 : (int)mevcut["Adet"]);
            if (yeniAdet > stok)
            {
                Arayuz.Uyari($"Yetersiz stok! \"{ilac["IlacAdi"]}\" için stokta {stok} adet var.");
                return;
            }

            if (mevcut != null)
                mevcut["Adet"] = yeniAdet;
            else
                sepet.Rows.Add(ilac["IlacID"], ilac["Barkod"], ilac["IlacAdi"], ilac["ReceteTuru"], adet, ilac["SatisFiyati"]);

            numAdet.Value = 1;
            cmbIlac.SelectedIndex = -1;
            ToplamGuncelle();
        }

        private void ToplamGuncelle()
        {
            decimal toplam = sepet.Rows.Count == 0 ? 0 : Convert.ToDecimal(sepet.Compute("SUM(Tutar)", ""));
            lblToplam.Text = $"Toplam: {toplam:N2} ₺";
        }

        private void SatisiTamamla()
        {
            if (sepet.Rows.Count == 0) { Arayuz.Uyari("Sepet boş."); return; }
            if (cmbPersonel.SelectedValue == null) { Arayuz.Uyari("Satışı yapan personeli seçin."); return; }

            // Kırmızı / yeşil / mor / turuncu reçeteli ilaçlar reçete numarası olmadan satılamaz
            bool receteliVar = sepet.Rows.Cast<DataRow>().Any(r => r["ReceteTuru"].ToString() != "Normal");
            if (receteliVar && txtReceteNo.Text.Trim() == "")
            {
                Arayuz.Uyari("Sepette özel reçeteye tabi ilaç var. Lütfen reçete numarasını girin.");
                txtReceteNo.Focus();
                return;
            }

            int musteriID = Convert.ToInt32(cmbMusteri.SelectedValue ?? 0);

            using var baglanti = Db.BaglantiAc();
            using var islem = baglanti.BeginTransaction();   // Ya hepsi kaydedilir ya hiçbiri
            try
            {
                // 1) Fiş başlığı
                var cmd = new SqlCommand(@"INSERT INTO Satislar (CalisanID, MusteriID, ReceteNo, OdemeTuru)
                                           OUTPUT INSERTED.SatisID
                                           VALUES (@Calisan, @Musteri, @Recete, @Odeme)", baglanti, islem);
                cmd.Parameters.Add(Db.P("@Calisan", cmbPersonel.SelectedValue));
                cmd.Parameters.Add(Db.P("@Musteri", musteriID == 0 ? DBNull.Value : musteriID));
                cmd.Parameters.Add(Db.P("@Recete", txtReceteNo.Text.Trim() == "" ? DBNull.Value : txtReceteNo.Text.Trim()));
                cmd.Parameters.Add(Db.P("@Odeme", cmbOdeme.Text));
                int satisID = (int)cmd.ExecuteScalar();

                // 2) Fiş kalemleri (her INSERT trigger'ı tetikler: stok düşer, toplam hesaplanır)
                foreach (DataRow r in sepet.Rows)
                {
                    var kalem = new SqlCommand(@"INSERT INTO SatisDetaylari (SatisID, IlacID, Adet, BirimFiyat)
                                                 VALUES (@Satis, @Ilac, @Adet, @Fiyat)", baglanti, islem);
                    kalem.Parameters.Add(Db.P("@Satis", satisID));
                    kalem.Parameters.Add(Db.P("@Ilac", r["IlacID"]));
                    kalem.Parameters.Add(Db.P("@Adet", r["Adet"]));
                    kalem.Parameters.Add(Db.P("@Fiyat", r["BirimFiyat"]));
                    kalem.ExecuteNonQuery();
                }

                // 3) Trigger'ın hesapladığı toplamı oku
                var toplamCmd = new SqlCommand("SELECT ToplamTutar FROM Satislar WHERE SatisID = @id", baglanti, islem);
                toplamCmd.Parameters.Add(Db.P("@id", satisID));
                decimal toplam = (decimal)toplamCmd.ExecuteScalar();

                islem.Commit();
                Arayuz.Bilgi($"Satış tamamlandı.\n\nFiş No: {satisID}\nToplam: {toplam:N2} ₺");

                sepet.Clear();
                txtReceteNo.Clear();
                cmbMusteri.SelectedIndex = 0;
                ToplamGuncelle();
                IlaclariYukle();   // Stoklar değişti
            }
            catch (Exception ex)
            {
                try { islem.Rollback(); } catch { /* Trigger hatasında transaction zaten geri alınmış olabilir */ }
                Arayuz.Hata(ex);
            }
        }
    }
}
