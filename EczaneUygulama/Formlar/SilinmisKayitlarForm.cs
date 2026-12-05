using EczaneUygulama.Veri;
using EczaneUygulama.Yardimci;

namespace EczaneUygulama.Formlar
{
    /// <summary>
    /// Silinen ilaç ve çalışan kayıtlarını gösterir.
    /// Bu tablolar uygulama tarafından değil, veritabanındaki trigger'lar tarafından doldurulur:
    ///   trg_Ilaclar_InsteadOfDelete  -> SilinmisIlacKayitlari
    ///   trg_Calisanlar_Delete        -> SilinmisCalisanKayitlari
    /// Ayrıca fiyat değişiklik geçmişi (trg_Ilaclar_Update) de burada görüntülenir.
    /// </summary>
    public class SilinmisKayitlarForm : Form
    {
        public SilinmisKayitlarForm()
        {
            Padding = new Padding(20, 10, 20, 20);

            var sekmeler = new TabControl { Dock = DockStyle.Fill, Font = Arayuz.YaziKalin, Padding = new Point(14, 6) };
            sekmeler.TabPages.Add(Sekme("Silinmiş İlaç Kayıtları",
                "SELECT SilinmeID, Barkod, IlacAdi, SatisFiyati, StokMiktari, SonKullanmaTarihi, SilinmeTarihi, SilenKullanici FROM SilinmisIlacKayitlari ORDER BY SilinmeTarihi DESC"));
            sekmeler.TabPages.Add(Sekme("Silinmiş Çalışan Kayıtları",
                "SELECT SilinmeID, TCKimlikNo, Ad, Soyad, Telefon, IseGirisTarihi, Maas, SilinmeTarihi, SilenKullanici FROM SilinmisCalisanKayitlari ORDER BY SilinmeTarihi DESC"));
            sekmeler.TabPages.Add(Sekme("İlaç Fiyat Geçmişi",
                @"SELECT f.GecmisID, i.IlacAdi, f.EskiFiyat, f.YeniFiyat, f.DegisimTarihi, f.DegistirenKullanici
                  FROM IlacFiyatGecmisi f JOIN Ilaclar i ON i.IlacID = f.IlacID ORDER BY f.DegisimTarihi DESC"));

            var ust = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 75, FlowDirection = FlowDirection.TopDown };
            ust.Controls.Add(Arayuz.SayfaBasligi("Silinmiş Kayıtlar"));
            ust.Controls.Add(new Label
            {
                Text = "Bu kayıtlar veritabanındaki trigger'lar tarafından otomatik olarak tutulur.",
                AutoSize = true,
                ForeColor = Arayuz.Gri
            });

            Controls.Add(sekmeler);
            Controls.Add(ust);
            sekmeler.BringToFront();
        }

        private static TabPage Sekme(string baslik, string sql)
        {
            var sayfa = new TabPage(baslik) { BackColor = Color.White, Padding = new Padding(5) };
            var grid = new DataGridView { Dock = DockStyle.Fill };
            Arayuz.GridHazirla(grid);
            sayfa.Controls.Add(grid);
            // Sekme ilk kez görüntülendiğinde veriyi çek
            sayfa.VisibleChanged += (s, e) =>
            {
                if (!sayfa.Visible) return;
                try { grid.DataSource = Db.Sorgu(sql); }
                catch (Exception ex) { Arayuz.Hata(ex); }
            };
            return sayfa;
        }
    }
}
