using System.Data;
using EczaneUygulama.Veri;
using EczaneUygulama.Yardimci;
using Microsoft.Data.SqlClient;

namespace EczaneUygulama.Formlar
{
    /// <summary>
    /// GENEL KAYIT FORMU
    /// Verilen TabloTanimi'na bakarak kendi kontrollerini oluşturur ve
    /// listeleme / arama / ekleme / güncelleme / silme işlemlerini yapar.
    /// İlaçlar, Çalışanlar, Müşteriler, Kategoriler, Üreticiler ve Görevler ekranları bu formu kullanır.
    ///
    /// Yetki kontrolü:
    ///   Yeni kayıt  -> Ekleme yetkisi
    ///   Kaydet      -> Güncelleme yetkisi (mevcut kayıtta)
    ///   Sil         -> Silme yetkisi
    /// </summary>
    public class TabloForm : Form
    {
        private readonly TabloTanimi tanim;
        private readonly DataGridView grid = new() { Dock = DockStyle.Fill };
        private readonly TextBox txtAra = new() { Width = 260, Font = new Font("Segoe UI", 11f), PlaceholderText = "Ara..." };
        private readonly Label lblKayitSayisi = new() { AutoSize = true, ForeColor = Arayuz.Gri, Margin = new Padding(10, 10, 3, 3) };
        private readonly Label lblMod = new() { Dock = DockStyle.Top, Height = 40, Font = new Font("Segoe UI Semibold", 12f), ForeColor = Arayuz.Ana };
        private readonly Panel pnlAlanlar = new() { Dock = DockStyle.Fill, AutoScroll = true };
        private readonly Dictionary<string, Control> kontroller = new();
        private Button btnYeni, btnKaydet, btnSil;

        private DataTable veri;
        private object seciliID;        // null ise "yeni kayıt" modundayız
        private bool yukleniyor;        // Liste yenilenirken seçim olaylarını yok saymak için

        private bool YetkiEkle => Oturum.Yetkili(tanim.Modul, Islem.Ekleme);
        private bool YetkiGuncelle => Oturum.Yetkili(tanim.Modul, Islem.Guncelleme);
        private bool YetkiSil => Oturum.Yetkili(tanim.Modul, Islem.Silme);

        public TabloForm(TabloTanimi tanim)
        {
            this.tanim = tanim;
            Text = tanim.Baslik;
            ArayuzOlustur();

            // Kontrollere veri bağlama işlemleri form görünür olduktan sonra yapılmalı
            Load += (s, e) =>
            {
                try
                {
                    ListeleriDoldur();
                    Listele();
                    YeniKayit();
                }
                catch (Exception ex) { Arayuz.Hata(ex); }
            };
        }

        // =====================================================================
        //  ARAYÜZ
        // =====================================================================
        private void ArayuzOlustur()
        {
            Padding = new Padding(20, 10, 20, 20);

            // ---- Sağ taraf: kayıt düzenleme paneli ----
            var sag = new Panel { Dock = DockStyle.Right, Width = 400, BackColor = Color.White, Padding = new Padding(18, 8, 18, 10) };

            var tlp = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2 };
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 135));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            foreach (var alan in tanim.Alanlar)
            {
                Control k = KontrolOlustur(alan);
                k.Dock = DockStyle.Fill;
                k.Margin = new Padding(3, 4, 3, 4);
                kontroller[alan.Sutun] = k;

                var etiket = Arayuz.Etiket(alan.Baslik + (alan.Zorunlu ? " *" : ""));
                if (alan.Zorunlu) etiket.Font = Arayuz.YaziKalin;
                tlp.Controls.Add(etiket);
                tlp.Controls.Add(k);
            }
            pnlAlanlar.Controls.Add(tlp);

            var butonlar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 50, FlowDirection = FlowDirection.LeftToRight };
            btnYeni = Arayuz.Buton("Yeni", Arayuz.Gri, 105);
            btnKaydet = Arayuz.Buton("Kaydet", Arayuz.Yesil, 105);
            btnSil = Arayuz.Buton("Sil", Arayuz.Kirmizi, 105);
            btnYeni.Click += (s, e) => YeniKayit();
            btnKaydet.Click += (s, e) => Kaydet();
            btnSil.Click += (s, e) => Sil();
            butonlar.Controls.AddRange(new Control[] { btnYeni, btnKaydet, btnSil });

            sag.Controls.Add(pnlAlanlar);
            sag.Controls.Add(butonlar);
            sag.Controls.Add(lblMod);

            // ---- Üst: başlık + arama ----
            var ust = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 55, WrapContents = false };
            ust.Controls.Add(Arayuz.SayfaBasligi(tanim.Baslik));
            txtAra.Margin = new Padding(3, 10, 3, 3);
            txtAra.TextChanged += (s, e) => Filtrele();
            ust.Controls.Add(txtAra);
            var btnYenile = Arayuz.Buton("Yenile", Arayuz.Ana, 90);
            btnYenile.Margin = new Padding(8, 8, 3, 3);
            btnYenile.Click += (s, e) => { try { ListeleriDoldur(); Listele(); } catch (Exception ex) { Arayuz.Hata(ex); } };
            ust.Controls.Add(btnYenile);
            ust.Controls.Add(lblKayitSayisi);

            // ---- Orta: liste ----
            Arayuz.GridHazirla(grid);
            grid.SelectionChanged += (s, e) => SecimDegisti();
            var araBosluk = new Panel { Dock = DockStyle.Right, Width = 15 };

            Controls.Add(grid);
            Controls.Add(araBosluk);
            Controls.Add(sag);
            Controls.Add(ust);
            grid.BringToFront();    // Dock=Fill olan kontrol en son yerleşsin
        }

        /// <summary>Alan tipine göre uygun Windows Forms kontrolünü oluşturur.</summary>
        private static Control KontrolOlustur(AlanTanimi a)
        {
            switch (a.Tip)
            {
                case AlanTipi.Sayi:
                    return new NumericUpDown { Maximum = 1_000_000, Minimum = 0, ThousandsSeparator = true, TextAlign = HorizontalAlignment.Right };
                case AlanTipi.Ondalik:
                    return new NumericUpDown { Maximum = 100_000_000, Minimum = 0, DecimalPlaces = 2, ThousandsSeparator = true, TextAlign = HorizontalAlignment.Right };
                case AlanTipi.Tarih:
                    return new DateTimePicker { Format = DateTimePickerFormat.Short, ShowCheckBox = !a.Zorunlu };
                case AlanTipi.Liste:
                    return new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
                case AlanTipi.SabitListe:
                    var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
                    if (!a.Zorunlu) cb.Items.Add("");          // Zorunlu değilse boş seçenek
                    cb.Items.AddRange(a.Secenekler);
                    return cb;
                default:
                    return new TextBox { MaxLength = a.MaksimumUzunluk > 0 ? a.MaksimumUzunluk : 32767 };
            }
        }

        /// <summary>Başka tablodan beslenen açılır listeleri (Kategori, Üretici, Görev) doldurur.</summary>
        private void ListeleriDoldur()
        {
            foreach (var a in tanim.Alanlar.Where(x => x.Tip == AlanTipi.Liste))
            {
                var cb = (ComboBox)kontroller[a.Sutun];
                cb.DataSource = Db.Sorgu(a.ListeSorgusu);
                cb.DisplayMember = "Metin";
                cb.ValueMember = "Deger";
                cb.SelectedIndex = -1;
            }
        }

        // =====================================================================
        //  LİSTELEME / ARAMA
        // =====================================================================
        private void Listele(object secilecekID = null)
        {
            yukleniyor = true;
            veri = Db.Sorgu(tanim.ListeSorgusu);
            grid.DataSource = veri;
            Filtrele();
            grid.ClearSelection();

            // Kaydedilen kaydı listede bul, seç ve forma yükle
            if (secilecekID != null)
            {
                foreach (DataGridViewRow r in grid.Rows)
                {
                    if (r.Cells[tanim.Anahtar].Value.ToString() == secilecekID.ToString())
                    {
                        grid.CurrentCell = r.Cells[0];
                        r.Selected = true;
                        break;
                    }
                }
                KayitYukle(secilecekID);
            }
            yukleniyor = false;
        }

        /// <summary>Arama kutusuna yazılan metni tüm sütunlarda arar (bellekteki tablo üzerinde).</summary>
        private void Filtrele()
        {
            if (veri == null) return;
            string aranan = txtAra.Text.Trim().Replace("'", "''").Replace("[", "").Replace("]", "").Replace("*", "").Replace("%", "");

            if (aranan == "")
                veri.DefaultView.RowFilter = "";
            else
                veri.DefaultView.RowFilter = string.Join(" OR ",
                    veri.Columns.Cast<DataColumn>().Select(c => $"CONVERT([{c.ColumnName}], 'System.String') LIKE '%{aranan}%'"));

            lblKayitSayisi.Text = $"{veri.DefaultView.Count} kayıt";
        }

        // =====================================================================
        //  SEÇİM / FORM DOLDURMA
        // =====================================================================
        private void SecimDegisti()
        {
            if (yukleniyor || grid.CurrentRow == null || !grid.CurrentRow.Selected) return;
            KayitYukle(grid.CurrentRow.Cells[tanim.Anahtar].Value);
        }

        /// <summary>Kaydı veritabanından okuyup sağdaki alanlara doldurur.</summary>
        private void KayitYukle(object id)
        {
            try
            {
                DataTable t = Db.Sorgu($"SELECT * FROM {tanim.Tablo} WHERE {tanim.Anahtar} = @id", Db.P("@id", id));
                if (t.Rows.Count == 0) return;
                seciliID = id;
                Doldur(t.Rows[0]);
                ModuGuncelle();
            }
            catch (Exception ex) { Arayuz.Hata(ex); }
        }

        private void Doldur(DataRow r)
        {
            foreach (var a in tanim.Alanlar)
                DegerYaz(a, kontroller[a.Sutun], r[a.Sutun]);
        }

        private static void DegerYaz(AlanTanimi a, Control k, object deger)
        {
            bool bos = deger == null || deger == DBNull.Value;
            switch (k)
            {
                case NumericUpDown n:
                    n.Value = bos ? 0 : Math.Min(n.Maximum, Convert.ToDecimal(deger));
                    break;
                case DateTimePicker d:
                    d.Value = bos ? DateTime.Today : Convert.ToDateTime(deger);
                    if (d.ShowCheckBox) d.Checked = !bos;
                    break;
                case ComboBox c when a.Tip == AlanTipi.Liste:
                    if (bos) c.SelectedIndex = -1; else c.SelectedValue = deger;
                    break;
                case ComboBox c:
                    c.SelectedItem = bos ? (c.Items.Contains("") ? "" : null) : deger.ToString().Trim();
                    break;
                case TextBox t:
                    t.Text = bos ? "" : deger.ToString().Trim();
                    break;
            }
        }

        /// <summary>Kontroldeki değeri veritabanına gönderilecek değere çevirir (boş -> NULL).</summary>
        private static object DegerOku(AlanTanimi a, Control k)
        {
            switch (k)
            {
                case NumericUpDown n:
                    return a.Tip == AlanTipi.Sayi ? (object)(int)n.Value : n.Value;
                case DateTimePicker d:
                    return d.ShowCheckBox && !d.Checked ? DBNull.Value : d.Value.Date;
                case ComboBox c when a.Tip == AlanTipi.Liste:
                    return c.SelectedValue ?? DBNull.Value;
                case ComboBox c:
                    string s = c.SelectedItem as string;
                    return string.IsNullOrEmpty(s) ? DBNull.Value : s;
                default:
                    string metin = k.Text.Trim();
                    return metin == "" ? DBNull.Value : metin;
            }
        }

        private void YeniKayit()
        {
            seciliID = null;
            foreach (var a in tanim.Alanlar)
                DegerYaz(a, kontroller[a.Sutun], a.Varsayilan);
            yukleniyor = true;
            grid.ClearSelection();
            yukleniyor = false;
            ModuGuncelle();
            if (tanim.Alanlar.Count > 0) kontroller[tanim.Alanlar[0].Sutun].Focus();
        }

        /// <summary>Yeni / düzenleme moduna ve yetkilere göre butonları ayarlar.</summary>
        private void ModuGuncelle()
        {
            bool yeni = seciliID == null;
            lblMod.Text = yeni ? "Yeni Kayıt" : $"Kayıt Düzenle  (No: {seciliID})";
            btnYeni.Enabled = YetkiEkle;
            btnKaydet.Enabled = yeni ? YetkiEkle : YetkiGuncelle;
            btnSil.Enabled = !yeni && YetkiSil;
            pnlAlanlar.Enabled = btnKaydet.Enabled;   // Yetki yoksa alanlar da düzenlenemez

            if (!btnKaydet.Enabled)
                lblMod.Text += yeni ? "  - ekleme yetkiniz yok" : "  - sadece görüntüleme";
        }

        // =====================================================================
        //  KAYDET / SİL
        // =====================================================================
        private void Kaydet()
        {
            // Zorunlu alan kontrolü
            foreach (var a in tanim.Alanlar.Where(x => x.Zorunlu))
            {
                if (DegerOku(a, kontroller[a.Sutun]) == DBNull.Value)
                {
                    Arayuz.Uyari($"\"{a.Baslik}\" alanı boş bırakılamaz.");
                    kontroller[a.Sutun].Focus();
                    return;
                }
            }

            var sutunlar = tanim.Alanlar.Select(a => a.Sutun).ToList();
            var parametreler = tanim.Alanlar.Select(a => Db.P("@" + a.Sutun, DegerOku(a, kontroller[a.Sutun]))).ToList();

            try
            {
                object id;
                if (seciliID == null)
                {
                    // INSERT INTO Tablo (A, B) VALUES (@A, @B); SELECT SCOPE_IDENTITY();
                    string sql = $"INSERT INTO {tanim.Tablo} ({string.Join(", ", sutunlar)}) " +
                                 $"VALUES ({string.Join(", ", sutunlar.Select(s => "@" + s))}); " +
                                 "SELECT CAST(SCOPE_IDENTITY() AS INT);";
                    id = Db.Deger(sql, parametreler.ToArray());
                    Arayuz.Bilgi("Kayıt eklendi.");
                }
                else
                {
                    // UPDATE Tablo SET A = @A, B = @B WHERE Anahtar = @__id
                    string sql = $"UPDATE {tanim.Tablo} SET {string.Join(", ", sutunlar.Select(s => $"{s} = @{s}"))} " +
                                 $"WHERE {tanim.Anahtar} = @__id";
                    parametreler.Add(Db.P("@__id", seciliID));
                    Db.Komut(sql, parametreler.ToArray());
                    id = seciliID;
                    Arayuz.Bilgi("Kayıt güncellendi.");
                }
                Listele(id);
            }
            catch (Exception ex) { Arayuz.Hata(ex); }
        }

        private void Sil()
        {
            if (seciliID == null) return;
            string mesaj = "Seçili kaydı silmek istediğinize emin misiniz?";
            if (!string.IsNullOrEmpty(tanim.SilmeNotu)) mesaj += "\n\n" + tanim.SilmeNotu;
            if (!Arayuz.Onay(mesaj)) return;

            try
            {
                // İlaç ve çalışan silmede trigger'lar devreye girer ve kaydı "Silinmiş ... Kayıtları" tablosuna yazar
                Db.Komut($"DELETE FROM {tanim.Tablo} WHERE {tanim.Anahtar} = @id", Db.P("@id", seciliID));
                Arayuz.Bilgi("Kayıt silindi.");
                Listele();
                YeniKayit();
            }
            catch (Exception ex)
            {
                Arayuz.Hata(ex);
            }
        }
    }
}
