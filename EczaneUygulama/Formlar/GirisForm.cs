using EczaneUygulama.Veri;
using EczaneUygulama.Yardimci;

namespace EczaneUygulama.Formlar
{
    /// <summary>
    /// Uygulamanın giriş ekranı. Kullanıcı adı ve şifre sp_KullaniciGiris ile kontrol edilir.
    /// Şifreler veritabanında açık tutulmaz; SHA-256 özeti (hash) ile karşılaştırılır.
    /// 3 hatalı denemeden sonra uygulama kapanır.
    /// </summary>
    public class GirisForm : Form
    {
        private readonly TextBox txtKullanici;
        private readonly TextBox txtSifre;
        private readonly Label lblMesaj;
        private int hataliDeneme = 0;
        private const int MaksimumDeneme = 3;

        public GirisForm()
        {
            Text = "Eczane Yönetim Sistemi - Giriş";
            ClientSize = new Size(420, 400);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.White;
            Font = Arayuz.Yazi;

            // Üstteki mavi şerit
            var ust = new Panel { Dock = DockStyle.Top, Height = 110, BackColor = Arayuz.Ana };
            ust.Controls.Add(new Label
            {
                Text = "ECZANE",
                Font = new Font("Segoe UI", 24f, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Top,
                Height = 65
            });
            ust.Controls.Add(new Label
            {
                Text = "Yönetim Sistemi",
                ForeColor = Arayuz.AnaAcik,
                AutoSize = false,
                TextAlign = ContentAlignment.TopCenter,
                Dock = DockStyle.Bottom,
                Height = 35
            });
            Controls.Add(ust);

            Controls.Add(new Label { Text = "Kullanıcı Adı", Location = new Point(50, 135), AutoSize = true, Font = Arayuz.YaziKalin });
            txtKullanici = new TextBox { Location = new Point(50, 160), Width = 320, Font = new Font("Segoe UI", 12f) };
            Controls.Add(txtKullanici);

            Controls.Add(new Label { Text = "Şifre", Location = new Point(50, 205), AutoSize = true, Font = Arayuz.YaziKalin });
            txtSifre = new TextBox { Location = new Point(50, 230), Width = 320, Font = new Font("Segoe UI", 12f), UseSystemPasswordChar = true };
            Controls.Add(txtSifre);

            lblMesaj = new Label { Location = new Point(50, 270), Size = new Size(320, 22), ForeColor = Arayuz.Kirmizi };
            Controls.Add(lblMesaj);

            var btnGiris = Arayuz.Buton("Giriş Yap", Arayuz.Ana, 320);
            btnGiris.Location = new Point(50, 300);
            btnGiris.Height = 42;
            btnGiris.Click += GirisYap;
            Controls.Add(btnGiris);

            Controls.Add(new Label
            {
                Text = "Deneme: admin / admin123",
                ForeColor = Arayuz.Gri,
                Location = new Point(50, 355),
                AutoSize = true,
                Font = new Font("Segoe UI", 8.5f)
            });

            AcceptButton = btnGiris;     // Enter tuşu = Giriş Yap
            Shown += (s, e) => txtKullanici.Focus();
        }

        private void GirisYap(object sender, EventArgs e)
        {
            string kullanici = txtKullanici.Text.Trim();
            string sifre = txtSifre.Text;

            if (kullanici == "" || sifre == "")
            {
                lblMesaj.Text = "Kullanıcı adı ve şifre boş bırakılamaz.";
                return;
            }

            try
            {
                Cursor = Cursors.WaitCursor;
                if (Oturum.GirisYap(kullanici, sifre))
                {
                    DialogResult = DialogResult.OK;   // Formu kapatır, Program.cs ana formu açar
                    return;
                }

                hataliDeneme++;
                if (hataliDeneme >= MaksimumDeneme)
                {
                    Arayuz.Uyari("3 kez hatalı giriş yapıldı. Program kapatılıyor.");
                    DialogResult = DialogResult.Cancel;
                    return;
                }
                lblMesaj.Text = $"Kullanıcı adı veya şifre hatalı! (Kalan hak: {MaksimumDeneme - hataliDeneme})";
                txtSifre.Clear();
                txtSifre.Focus();
            }
            catch (Exception ex)
            {
                Arayuz.Hata(ex);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }
    }
}
