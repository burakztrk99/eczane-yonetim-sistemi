using System.Data;
using Microsoft.Data.SqlClient;

namespace EczaneUygulama.Yardimci
{
    /// <summary>
    /// Tüm formlarda ortak kullanılan renkler, buton/grid biçimlendirmesi ve mesaj kutuları.
    /// Formların aynı görünmesi ve kod tekrarı olmaması için burada toplandı.
    /// </summary>
    public static class Arayuz
    {
        // ---------------- Renkler ----------------
        public static readonly Color Ana = Color.FromArgb(30, 64, 175);
        public static readonly Color AnaAcik = Color.FromArgb(219, 234, 254);
        public static readonly Color Yesil = Color.FromArgb(5, 150, 105);
        public static readonly Color Kirmizi = Color.FromArgb(220, 38, 38);
        public static readonly Color Turuncu = Color.FromArgb(217, 119, 6);
        public static readonly Color Gri = Color.FromArgb(100, 116, 139);
        public static readonly Color Zemin = Color.FromArgb(241, 245, 249);
        public static readonly Color Koyu = Color.FromArgb(15, 23, 42);

        // ---------------- Yazı tipleri ----------------
        public static readonly Font Yazi = new("Segoe UI", 10f);
        public static readonly Font YaziKalin = new("Segoe UI Semibold", 10f);
        public static readonly Font Baslik = new("Segoe UI Semibold", 16f);

        /// <summary>Düz, renkli buton oluşturur.</summary>
        public static Button Buton(string metin, Color renk, int genislik = 130)
        {
            var b = new Button
            {
                Text = metin,
                Width = genislik,
                Height = 36,
                FlatStyle = FlatStyle.Flat,
                BackColor = renk,
                ForeColor = Color.White,
                Font = YaziKalin,
                Cursor = Cursors.Hand,
                Margin = new Padding(4)
            };
            b.FlatAppearance.BorderSize = 0;
            // Yetki yüzünden pasif olan buton gri görünsün
            b.EnabledChanged += (s, e) => b.BackColor = b.Enabled ? renk : Color.FromArgb(203, 213, 225);
            return b;
        }

        public static Label Etiket(string metin, bool kalin = false)
        {
            return new Label
            {
                Text = metin,
                AutoSize = true,
                Font = kalin ? YaziKalin : Yazi,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(3, 8, 3, 3)
            };
        }

        /// <summary>Form başlığı (sayfanın üstündeki büyük yazı).</summary>
        public static Label SayfaBasligi(string metin)
        {
            return new Label
            {
                Text = metin,
                Font = Baslik,
                ForeColor = Koyu,
                AutoSize = true,
                Margin = new Padding(3, 6, 20, 3)
            };
        }

        /// <summary>DataGridView'i ortak görünüme getirir.</summary>
        public static void GridHazirla(DataGridView g)
        {
            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.MultiSelect = false;
            g.RowHeadersVisible = false;
            g.BackgroundColor = Color.White;
            g.BorderStyle = BorderStyle.None;
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.GridColor = Color.FromArgb(226, 232, 240);
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = 36;
            g.ColumnHeadersDefaultCellStyle.BackColor = Ana;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            g.ColumnHeadersDefaultCellStyle.Font = YaziKalin;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Ana;
            g.DefaultCellStyle.Font = Yazi;
            g.DefaultCellStyle.SelectionBackColor = AnaAcik;
            g.DefaultCellStyle.SelectionForeColor = Color.Black;
            g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            g.RowTemplate.Height = 30;

            // Veri bağlandıktan sonra başlıkları Türkçeleştir ve biçimlendir
            g.DataBindingComplete += (s, e) => SutunlariDuzenle(g);
            // Stok / SKT durumlarını renklendir
            g.CellFormatting += DurumRenklendir;
        }

        /// <summary>Sütun başlıklarını Türkçe yapar; para ve tarih sütunlarını biçimlendirir.</summary>
        public static void SutunlariDuzenle(DataGridView g)
        {
            if (g.DataSource is not DataTable tablo) return;

            foreach (DataGridViewColumn s in g.Columns)
            {
                if (!tablo.Columns.Contains(s.DataPropertyName)) continue;
                DataColumn dc = tablo.Columns[s.DataPropertyName];

                s.HeaderText = Basliklar.Getir(dc.ColumnName);
                s.MinimumWidth = TextRenderer.MeasureText(s.HeaderText, YaziKalin).Width + 24;

                if (dc.DataType == typeof(decimal) || dc.DataType == typeof(double))
                {
                    s.DefaultCellStyle.Format = "N2";
                    s.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
                else if (dc.DataType == typeof(int))
                {
                    s.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
                else if (dc.DataType == typeof(DateTime))
                {
                    s.DefaultCellStyle.Format = SaatVarMi(tablo, dc) ? "dd.MM.yyyy HH:mm" : "dd.MM.yyyy";
                }

                // Sütun en az başlığı ve içindeki en uzun değeri gösterecek genişlikte olsun
                // (sığmazsa yatay kaydırma çubuğu çıkar)
                int genislik = s.MinimumWidth;
                if (dc.DataType != typeof(bool))
                {
                    int sayac = 0;
                    foreach (DataRow r in tablo.Rows)
                    {
                        if (sayac++ > 200) break;
                        string metin = Dosya.Bicimle(r[dc], dc, tablo);
                        genislik = Math.Max(genislik, Math.Min(TextRenderer.MeasureText(metin, Yazi).Width + 16, 320));
                    }
                }
                s.MinimumWidth = genislik;

                // Uzun metin sütunları daha geniş olsun
                s.FillWeight = dc.ColumnName is "IlacAdi" or "Adres" or "Aciklama" or "Personel" or "Musteri" ? 180 : 100;
            }
        }

        /// <summary>Tarih sütunundaki değerlerde saat bilgisi var mı? (DATE mi DATETIME mi)</summary>
        public static bool SaatVarMi(DataTable tablo, DataColumn sutun)
        {
            foreach (DataRow r in tablo.Rows)
                if (r[sutun] is DateTime d && d.TimeOfDay != TimeSpan.Zero)
                    return true;
            return false;
        }

        private static void DurumRenklendir(object sender, DataGridViewCellFormattingEventArgs e)
        {
            var g = (DataGridView)sender;
            string sutun = g.Columns[e.ColumnIndex].DataPropertyName;
            if (sutun != "StokDurumu" && sutun != "Durum") return;

            string deger = e.Value?.ToString();
            if (deger == "Tükendi" || deger == "Süresi Geçmiş")
            {
                e.CellStyle.ForeColor = Kirmizi;
                e.CellStyle.Font = YaziKalin;
            }
            else if (deger == "Kritik" || deger == "Yaklaşıyor")
            {
                e.CellStyle.ForeColor = Turuncu;
                e.CellStyle.Font = YaziKalin;
            }
            else if (deger == "Yeterli")
            {
                e.CellStyle.ForeColor = Yesil;
            }
        }

        // ---------------- Mesaj kutuları ----------------

        public static void Bilgi(string mesaj) =>
            MessageBox.Show(mesaj, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);

        public static void Uyari(string mesaj) =>
            MessageBox.Show(mesaj, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        public static bool Onay(string mesaj) =>
            MessageBox.Show(mesaj, "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

        public static void Hata(Exception ex) =>
            MessageBox.Show(HataMesaji(ex), "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);

        // CHECK ve UNIQUE kısıtlarının kullanıcıya gösterilecek açıklamaları
        private static readonly Dictionary<string, string> kisitAciklamalari = new()
        {
            ["CK_Ilaclar_Barkod"] = "Barkod 13 haneli olmalı ve sadece rakamlardan oluşmalıdır.",
            ["CK_Ilaclar_AlisFiyati"] = "Alış fiyatı negatif olamaz.",
            ["CK_Ilaclar_SatisFiyati"] = "Satış fiyatı alış fiyatından düşük olamaz.",
            ["CK_Ilaclar_StokMiktari"] = "Stok miktarı negatif olamaz.",
            ["CK_Ilaclar_KritikStok"] = "Kritik stok negatif olamaz.",
            ["CK_Ilaclar_ReceteTuru"] = "Geçersiz reçete türü.",
            ["CK_Calisanlar_TCKimlikNo"] = "TC Kimlik No 11 haneli olmalı, sadece rakam içermeli ve 0 ile başlamamalıdır.",
            ["CK_Calisanlar_Maas"] = "Maaş sıfırdan büyük olmalıdır.",
            ["CK_Calisanlar_Email"] = "E-posta adresi geçerli değil.",
            ["CK_Calisanlar_Cinsiyet"] = "Cinsiyet E veya K olmalıdır.",
            ["CK_Ureticiler_Email"] = "E-posta adresi geçerli değil.",
            ["CK_Musteriler_TCKimlikNo"] = "TC Kimlik No 11 haneli olmalı ve sadece rakam içermelidir.",
            ["CK_Kullanicilar_KullaniciAdi"] = "Kullanıcı adı en az 3 karakter olmalıdır.",
            ["CK_SatisDetaylari_Adet"] = "Adet sıfırdan büyük olmalıdır.",
            ["UQ_Ilaclar_Barkod"] = "Bu barkod ile kayıtlı başka bir ilaç var.",
            ["UQ_Calisanlar_TCKimlikNo"] = "Bu TC Kimlik No ile kayıtlı başka bir çalışan var.",
            ["UX_Musteriler_TCKimlikNo"] = "Bu TC Kimlik No ile kayıtlı başka bir müşteri var.",
            ["UQ_Kullanicilar_KullaniciAdi"] = "Bu kullanıcı adı zaten alınmış.",
            ["UQ_Kategoriler_KategoriAdi"] = "Bu kategori zaten kayıtlı.",
            ["UQ_Ureticiler_FirmaAdi"] = "Bu firma zaten kayıtlı.",
            ["UQ_Gorevler_GorevAdi"] = "Bu görev zaten kayıtlı.",
            ["UQ_SatisDetaylari_Satis_Ilac"] = "Aynı ilaç bir satışta iki kez yer alamaz."
        };

        /// <summary>
        /// Veritabanından gelen hatayı kullanıcının anlayacağı Türkçe mesaja çevirir.
        /// </summary>
        public static string HataMesaji(Exception ex)
        {
            if (ex is not SqlException sql)
                return ex.Message;

            // Trigger'larda THROW ile fırlattığımız kendi hatalarımız (50000 ve üzeri)
            foreach (SqlError e in sql.Errors)
                if (e.Number >= 50000)
                    return e.Message;

            // Kısıt adı mesajın içinde geçiyorsa açıklamasını göster
            foreach (var k in kisitAciklamalari)
                if (sql.Message.Contains(k.Key))
                    return k.Value;

            return sql.Number switch
            {
                547 when sql.Message.Contains("REFERENCE") =>
                    "Bu kayıt başka kayıtlarda kullanıldığı için silinemez.\n(Örn. içinde ilaç bulunan bir kategori silinemez.)",
                547 => "Girilen değerler veritabanı kurallarına uymuyor.\n\n" + sql.Message,
                2627 or 2601 => "Bu değer zaten kayıtlı. Benzersiz olması gereken bir alan tekrar ediyor.",
                2 or 53 or -1 or 4060 =>
                    "Veritabanına bağlanılamadı.\n\n• SQL Server (LocalDB) kurulu ve çalışıyor mu?\n• EczaneDB.sql script'i çalıştırıldı mı?\n\nAyrıntı: " + sql.Message,
                _ => sql.Message
            };
        }
    }
}
