using System.Data;
using EczaneUygulama.Veri;
using EczaneUygulama.Yardimci;

namespace EczaneUygulama.Formlar
{
    /// <summary>
    /// KULLANICI TANIMLAMA VE YETKİLENDİRME (sadece Admin açabilir)
    /// Kullanıcı eklenir / güncellenir / silinir ve her modül için
    /// Okuma - Ekleme - Güncelleme - Silme yetkileri verilir.
    /// </summary>
    public class KullaniciForm : Form
    {
        private readonly DataGridView gridKullanicilar = new() { Dock = DockStyle.Fill };
        private readonly DataGridView gridYetki = new() { Dock = DockStyle.Fill };
        private readonly TextBox txtKullaniciAdi = new() { Width = 230, MaxLength = 30 };
        private readonly TextBox txtSifre = new() { Width = 230, MaxLength = 50, UseSystemPasswordChar = true };
        private readonly ComboBox cmbCalisan = new() { Width = 230, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly CheckBox chkAdmin = new() { Text = "Yönetici (Admin) - her şeye yetkili", AutoSize = true };
        private readonly CheckBox chkAktif = new() { Text = "Hesap aktif", AutoSize = true, Checked = true };
        private readonly Label lblMod = new() { Dock = DockStyle.Top, Height = 36, Font = new Font("Segoe UI Semibold", 12f), ForeColor = Arayuz.Ana };
        private readonly Label lblSifreNot = new() { AutoSize = true, ForeColor = Arayuz.Gri, Font = new Font("Segoe UI", 8.5f) };

        private readonly DataTable yetkiler = new();
        private int? seciliID;
        private bool yukleniyor;

        public KullaniciForm()
        {
            Padding = new Padding(20, 10, 20, 20);

            // Yetki tablosu: her modül bir satır, her işlem bir onay kutusu
            yetkiler.Columns.Add("Modul", typeof(string));
            yetkiler.Columns.Add("ModulAdi", typeof(string));
            yetkiler.Columns.Add("Okuma", typeof(bool));
            yetkiler.Columns.Add("Ekleme", typeof(bool));
            yetkiler.Columns.Add("Guncelleme", typeof(bool));
            yetkiler.Columns.Add("Silme", typeof(bool));

            // ---- Sağ: düzenleme paneli ----
            var sag = new Panel { Dock = DockStyle.Right, Width = 560, BackColor = Color.White, Padding = new Padding(18, 8, 18, 10) };

            var tlp = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2 };
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            tlp.Controls.Add(Arayuz.Etiket("Kullanıcı Adı *", true)); tlp.Controls.Add(txtKullaniciAdi);
            tlp.Controls.Add(Arayuz.Etiket("Şifre", true)); tlp.Controls.Add(txtSifre);
            tlp.Controls.Add(new Label()); tlp.Controls.Add(lblSifreNot);
            tlp.Controls.Add(Arayuz.Etiket("Çalışan")); tlp.Controls.Add(cmbCalisan);
            tlp.Controls.Add(new Label()); tlp.Controls.Add(chkAdmin);
            tlp.Controls.Add(new Label()); tlp.Controls.Add(chkAktif);
            chkAdmin.CheckedChanged += (s, e) => gridYetki.Enabled = !chkAdmin.Checked;

            // Yetki grid'i (düzenlenebilir onay kutuları)
            Arayuz.GridHazirla(gridYetki);
            gridYetki.ReadOnly = false;
            gridYetki.SelectionMode = DataGridViewSelectionMode.CellSelect;
            gridYetki.DataSource = yetkiler;
            gridYetki.DataBindingComplete += (s, e) =>
            {
                gridYetki.Columns["Modul"].Visible = false;
                gridYetki.Columns["ModulAdi"].HeaderText = "Modül";
                gridYetki.Columns["ModulAdi"].ReadOnly = true;
                gridYetki.Columns["ModulAdi"].FillWeight = 230;
                foreach (DataGridViewColumn c in gridYetki.Columns)
                    c.MinimumWidth = c.Name == "ModulAdi" ? 150 : 60;
                gridYetki.Columns["Guncelleme"].HeaderText = "Güncelleme";
            };
            // Onay kutusu tıklanınca değeri hemen işle
            gridYetki.CurrentCellDirtyStateChanged += (s, e) =>
            {
                if (gridYetki.IsCurrentCellDirty) gridYetki.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            // Ekleme / güncelleme / silme verilen modülde okuma da otomatik verilsin
            gridYetki.CellValueChanged += (s, e) =>
            {
                if (e.RowIndex < 0 || yukleniyor) return;
                DataRow r = yetkiler.Rows[e.RowIndex];
                if ((bool)r["Ekleme"] || (bool)r["Guncelleme"] || (bool)r["Silme"]) r["Okuma"] = true;
            };

            var yetkiPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 10, 0, 0) };
            yetkiPanel.Controls.Add(gridYetki);
            yetkiPanel.Controls.Add(new Label { Text = "Modül Yetkileri", Dock = DockStyle.Top, Height = 28, Font = Arayuz.YaziKalin });

            var butonlar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 50 };
            var btnYeni = Arayuz.Buton("Yeni", Arayuz.Gri, 105);
            var btnKaydet = Arayuz.Buton("Kaydet", Arayuz.Yesil, 105);
            var btnSil = Arayuz.Buton("Sil", Arayuz.Kirmizi, 105);
            var btnTumu = Arayuz.Buton("Tüm Yetkiler", Arayuz.Ana, 130);
            btnYeni.Click += (s, e) => YeniKayit();
            btnKaydet.Click += (s, e) => Kaydet();
            btnSil.Click += (s, e) => Sil();
            btnTumu.Click += (s, e) =>
            {
                foreach (DataRow r in yetkiler.Rows)
                    r["Okuma"] = r["Ekleme"] = r["Guncelleme"] = r["Silme"] = true;
            };
            butonlar.Controls.AddRange(new Control[] { btnYeni, btnKaydet, btnSil, btnTumu });

            sag.Controls.Add(yetkiPanel);
            sag.Controls.Add(tlp);
            sag.Controls.Add(butonlar);
            sag.Controls.Add(lblMod);
            yetkiPanel.BringToFront();

            // ---- Sol: kullanıcı listesi ----
            var ust = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 55 };
            ust.Controls.Add(Arayuz.SayfaBasligi("Kullanıcı Tanımlama ve Yetkilendirme"));

            Arayuz.GridHazirla(gridKullanicilar);
            gridKullanicilar.SelectionChanged += (s, e) => SecimDegisti();

            Controls.Add(gridKullanicilar);
            Controls.Add(new Panel { Dock = DockStyle.Right, Width = 15 });
            Controls.Add(sag);
            Controls.Add(ust);
            gridKullanicilar.BringToFront();

            Load += (s, e) =>
            {
                try
                {
                    DataTable calisanlar = Db.Sorgu(@"SELECT 0 AS Deger, N'(Bağlı değil)' AS Metin, 0 AS Sira
                                                      UNION ALL
                                                      SELECT CalisanID, Ad + ' ' + Soyad, 1 FROM Calisanlar
                                                      ORDER BY Sira, Metin");
                    cmbCalisan.DataSource = calisanlar;
                    cmbCalisan.DisplayMember = "Metin";
                    cmbCalisan.ValueMember = "Deger";
                    Listele();
                    YeniKayit();
                }
                catch (Exception ex) { Arayuz.Hata(ex); }
            };
        }

        private void Listele(int? secilecek = null)
        {
            yukleniyor = true;
            gridKullanicilar.DataSource = Db.Sorgu(@"
                SELECT k.KullaniciID, k.KullaniciAdi, ISNULL(c.Ad + ' ' + c.Soyad, '-') AS Personel,
                       k.AdminMi, k.Aktif, k.SonGirisTarihi
                FROM Kullanicilar k
                LEFT JOIN Calisanlar c ON c.CalisanID = k.CalisanID
                ORDER BY k.KullaniciAdi");
            gridKullanicilar.ClearSelection();

            // Kaydedilen kullanıcıyı listede seç ve forma yükle
            if (secilecek != null)
            {
                foreach (DataGridViewRow r in gridKullanicilar.Rows)
                    if ((int)r.Cells["KullaniciID"].Value == secilecek)
                    {
                        gridKullanicilar.CurrentCell = r.Cells[1];
                        r.Selected = true;
                    }
                KullaniciYukle(secilecek.Value);
            }
            yukleniyor = false;
        }

        private void YetkileriYukle(int? kullaniciID)
        {
            yukleniyor = true;
            yetkiler.Clear();
            DataTable kayitli = kullaniciID == null ? new DataTable()
                : Db.Sorgu("SELECT * FROM KullaniciYetkileri WHERE KullaniciID = @id", Db.P("@id", kullaniciID));

            foreach (string m in Moduller.Tumu)
            {
                DataRow y = kayitli.Rows.Count == 0 ? null : kayitli.Select($"Modul = '{m}'").FirstOrDefault();
                yetkiler.Rows.Add(m, Moduller.Ad(m),
                    y != null && (bool)y["Okuma"],
                    y != null && (bool)y["Ekleme"],
                    y != null && (bool)y["Guncelleme"],
                    y != null && (bool)y["Silme"]);
            }
            yukleniyor = false;
        }

        private void SecimDegisti()
        {
            if (yukleniyor || gridKullanicilar.CurrentRow == null || !gridKullanicilar.CurrentRow.Selected) return;
            KullaniciYukle((int)gridKullanicilar.CurrentRow.Cells["KullaniciID"].Value);
        }

        /// <summary>Kullanıcının bilgilerini ve yetkilerini sağdaki alanlara doldurur.</summary>
        private void KullaniciYukle(int id)
        {
            try
            {
                DataRow k = Db.Sorgu("SELECT * FROM Kullanicilar WHERE KullaniciID = @id", Db.P("@id", id)).Rows[0];

                seciliID = id;
                txtKullaniciAdi.Text = k["KullaniciAdi"].ToString();
                txtSifre.Clear();
                lblSifreNot.Text = "Boş bırakılırsa şifre değişmez.";
                cmbCalisan.SelectedValue = k["CalisanID"] == DBNull.Value ? 0 : (int)k["CalisanID"];
                chkAdmin.Checked = (bool)k["AdminMi"];
                chkAktif.Checked = (bool)k["Aktif"];
                YetkileriYukle(id);

                // "admin" hesabının adı ve yöneticiliği değiştirilemez (kendini kilitlememek için)
                bool anaAdmin = txtKullaniciAdi.Text == "admin";
                txtKullaniciAdi.Enabled = chkAdmin.Enabled = chkAktif.Enabled = !anaAdmin;
                lblMod.Text = $"Kullanıcı Düzenle  (No: {id})";
            }
            catch (Exception ex) { Arayuz.Hata(ex); }
        }

        private void YeniKayit()
        {
            seciliID = null;
            txtKullaniciAdi.Clear();
            txtSifre.Clear();
            lblSifreNot.Text = "Yeni kullanıcı için şifre zorunludur.";
            cmbCalisan.SelectedIndex = 0;
            chkAdmin.Checked = false;
            chkAktif.Checked = true;
            txtKullaniciAdi.Enabled = chkAdmin.Enabled = chkAktif.Enabled = true;
            YetkileriYukle(null);
            yukleniyor = true;
            gridKullanicilar.ClearSelection();
            yukleniyor = false;
            lblMod.Text = "Yeni Kullanıcı";
            txtKullaniciAdi.Focus();
        }

        private void Kaydet()
        {
            gridYetki.EndEdit();
            string ad = txtKullaniciAdi.Text.Trim();
            if (ad.Length < 3) { Arayuz.Uyari("Kullanıcı adı en az 3 karakter olmalıdır."); return; }
            if (seciliID == null && txtSifre.Text.Length < 4) { Arayuz.Uyari("Şifre en az 4 karakter olmalıdır."); return; }
            if (seciliID != null && txtSifre.Text.Length > 0 && txtSifre.Text.Length < 4) { Arayuz.Uyari("Şifre en az 4 karakter olmalıdır."); return; }

            try
            {
                int calisan = Convert.ToInt32(cmbCalisan.SelectedValue ?? 0);
                DataTable sonuc = Db.Prosedur("sp_KullaniciKaydet",
                    Db.P("@KullaniciID", seciliID),
                    Db.P("@KullaniciAdi", ad),
                    Db.P("@Sifre", txtSifre.Text == "" ? null : txtSifre.Text),
                    Db.P("@CalisanID", calisan == 0 ? null : calisan),
                    Db.P("@AdminMi", chkAdmin.Checked),
                    Db.P("@Aktif", chkAktif.Checked));
                int id = Convert.ToInt32(sonuc.Rows[0]["KullaniciID"]);

                foreach (DataRow r in yetkiler.Rows)
                {
                    // Ekleme / güncelleme / silme yetkisi olan modülü görebilmesi de gerekir
                    if ((bool)r["Ekleme"] || (bool)r["Guncelleme"] || (bool)r["Silme"]) r["Okuma"] = true;

                    Db.Prosedur("sp_YetkiKaydet",
                        Db.P("@KullaniciID", id),
                        Db.P("@Modul", r["Modul"]),
                        Db.P("@Okuma", r["Okuma"]),
                        Db.P("@Ekleme", r["Ekleme"]),
                        Db.P("@Guncelleme", r["Guncelleme"]),
                        Db.P("@Silme", r["Silme"]));
                }

                Arayuz.Bilgi(seciliID == null ? "Kullanıcı oluşturuldu." : "Kullanıcı güncellendi.\n(Yetki değişiklikleri kullanıcının bir sonraki girişinde geçerli olur.)");
                Listele(id);
            }
            catch (Exception ex) { Arayuz.Hata(ex); }
        }

        private void Sil()
        {
            if (seciliID == null) return;
            if (seciliID == Oturum.KullaniciID) { Arayuz.Uyari("Kendi hesabınızı silemezsiniz."); return; }
            if (!Arayuz.Onay($"\"{txtKullaniciAdi.Text}\" kullanıcısı ve tüm yetkileri silinecek. Emin misiniz?")) return;
            try
            {
                // admin silinmeye çalışılırsa trg_Kullanicilar_InsteadOfDelete engeller
                Db.Komut("DELETE FROM Kullanicilar WHERE KullaniciID = @id", Db.P("@id", seciliID));
                Arayuz.Bilgi("Kullanıcı silindi.");
                Listele();
                YeniKayit();
            }
            catch (Exception ex) { Arayuz.Hata(ex); }
        }
    }
}
