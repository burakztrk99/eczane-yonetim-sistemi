using EczaneUygulama.Veri;
using EczaneUygulama.Yardimci;

namespace EczaneUygulama.Formlar
{
    /// <summary>
    /// Ana pencere. Solda menü, sağda içerik alanı bulunur.
    /// Menüdeki her buton, kullanıcının yetkisine göre aktif / pasif yapılır.
    /// Açılan ekranlar ayrı pencere olarak değil, içerik alanının içine yerleştirilir.
    /// </summary>
    public class AnaForm : Form
    {
        private readonly Panel pnlIcerik;
        private readonly FlowLayoutPanel pnlMenu;
        private Form aktifForm;
        private Button aktifButon;

        /// <summary>"Oturumu Kapat" ile mi kapandı? (Program.cs giriş ekranına dönmek için bakar)</summary>
        public bool OturumKapatildi { get; private set; }

        public AnaForm()
        {
            Text = "Eczane Yönetim Sistemi";
            Size = new Size(1400, 850);
            MinimumSize = new Size(1150, 700);
            StartPosition = FormStartPosition.CenterScreen;
            Font = Arayuz.Yazi;

            // ---------------- İçerik alanı ----------------
            pnlIcerik = new Panel { Dock = DockStyle.Fill, BackColor = Arayuz.Zemin, Padding = new Padding(0) };
            Controls.Add(pnlIcerik);

            // ---------------- Üst şerit ----------------
            var ust = new Panel { Dock = DockStyle.Top, Height = 50, BackColor = Color.White };
            ust.Controls.Add(new Label
            {
                Text = $"{Oturum.AdSoyad}   ({Oturum.KullaniciAdi}{(Oturum.AdminMi ? " • Yönetici" : "")})      {DateTime.Now:dd MMMM yyyy, dddd}",
                Dock = DockStyle.Right,
                AutoSize = false,
                Width = 600,
                TextAlign = ContentAlignment.MiddleRight,
                Padding = new Padding(0, 0, 20, 0),
                ForeColor = Arayuz.Gri
            });
            Controls.Add(ust);

            // ---------------- Sol menü ----------------
            var sol = new Panel { Dock = DockStyle.Left, Width = 230, BackColor = Arayuz.Koyu };
            pnlMenu = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(10, 0, 0, 10)
            };
            sol.Controls.Add(pnlMenu);
            sol.Controls.Add(new Label
            {
                Text = "ECZANE",
                Dock = DockStyle.Top,
                Height = 60,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 20f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter
            });
            Controls.Add(sol);

            MenuOlustur();
        }

        private void MenuOlustur()
        {
            bool admin = Oturum.AdminMi;
            bool Oku(string modul) => Oturum.Yetkili(modul, Islem.Okuma);

            var anaSayfa = MenuButonu("Ana Sayfa", true, () => new AnaSayfaForm());

            Grup("STOK");
            MenuButonu("İlaçlar", Oku(Moduller.Ilaclar), () => new TabloForm(TabloTanimlari.Ilaclar()));
            MenuButonu("İçe / Dışa Aktar", Oku(Moduller.Ilaclar), () => new AktarimForm());

            Grup("SATIŞ");
            MenuButonu("Satış Yap", Oturum.Yetkili(Moduller.Satislar, Islem.Ekleme), () => new SatisForm());
            MenuButonu("Satışlar", Oku(Moduller.Satislar), () => new SatisListesiForm());
            MenuButonu("Müşteriler", Oku(Moduller.Musteriler), () => new TabloForm(TabloTanimlari.Musteriler()));

            Grup("PERSONEL");
            MenuButonu("Çalışanlar", Oku(Moduller.Calisanlar), () => new TabloForm(TabloTanimlari.Calisanlar()));
            MenuButonu("Görevler", Oku(Moduller.Tanimlar), () => new TabloForm(TabloTanimlari.Gorevler()));

            Grup("TANIMLAR");
            MenuButonu("Kategoriler", Oku(Moduller.Tanimlar), () => new TabloForm(TabloTanimlari.Kategoriler()));
            MenuButonu("Üreticiler", Oku(Moduller.Tanimlar), () => new TabloForm(TabloTanimlari.Ureticiler()));

            Grup("RAPORLAR");
            MenuButonu("Raporlar", Oku(Moduller.Raporlar), () => new RaporForm());
            MenuButonu("Silinmiş Kayıtlar", Oku(Moduller.Raporlar), () => new SilinmisKayitlarForm());

            Grup("SİSTEM");
            MenuButonu("Kullanıcılar", admin, () => new KullaniciForm());
            MenuButonu("Yedekleme", admin, () => new YedekForm());

            var cikis = MenuButonu("Oturumu Kapat", true, null);
            cikis.ForeColor = Color.FromArgb(252, 165, 165);
            cikis.Click += (s, e) =>
            {
                if (Arayuz.Onay("Oturumu kapatmak istiyor musunuz?"))
                {
                    OturumKapatildi = true;
                    Close();
                }
            };

            // Program açılınca ana sayfayı göster
            Load += (s, e) => anaSayfa.PerformClick();
        }

        private void Grup(string baslik)
        {
            pnlMenu.Controls.Add(new Label
            {
                Text = baslik,
                ForeColor = Color.FromArgb(148, 163, 184),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                AutoSize = false,
                Width = 200,
                Height = 24,
                TextAlign = ContentAlignment.BottomLeft,
                Padding = new Padding(8, 0, 0, 2)
            });
        }

        private Button MenuButonu(string metin, bool yetkili, Func<Form> formOlustur)
        {
            var b = new Button
            {
                Text = "   " + metin + (yetkili ? "" : "   🔒"),
                Width = 205,
                Height = 34,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White,
                BackColor = Arayuz.Koyu,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 10.5f),
                Cursor = Cursors.Hand,
                Enabled = yetkili,
                Margin = new Padding(0, 1, 0, 1)
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 41, 59);

            if (formOlustur != null)
                b.Click += (s, e) => FormAc(formOlustur(), b);

            pnlMenu.Controls.Add(b);
            return b;
        }

        /// <summary>Verilen formu içerik alanına yerleştirir (önceki formu kapatır).</summary>
        private void FormAc(Form form, Button buton)
        {
            try
            {
                aktifForm?.Close();
                aktifForm?.Dispose();

                if (aktifButon != null) aktifButon.BackColor = Arayuz.Koyu;
                buton.BackColor = Arayuz.Ana;
                aktifButon = buton;

                form.TopLevel = false;               // Formu başka bir kontrolün içine koyabilmek için
                form.FormBorderStyle = FormBorderStyle.None;
                form.Dock = DockStyle.Fill;
                form.BackColor = Arayuz.Zemin;
                form.Font = Arayuz.Yazi;
                pnlIcerik.Controls.Add(form);
                aktifForm = form;
                form.Show();
            }
            catch (Exception ex)
            {
                Arayuz.Hata(ex);
            }
        }
    }
}
