using System.Data;
using EczaneUygulama.Veri;
using EczaneUygulama.Yardimci;

namespace EczaneUygulama.Formlar
{
    /// <summary>
    /// Açılış ekranı: özet bilgi kartları ve stok / son kullanma tarihi uyarıları.
    /// </summary>
    public class AnaSayfaForm : Form
    {
        public AnaSayfaForm()
        {
            Padding = new Padding(25);
            Load += (s, e) => Yukle();
        }

        private void Yukle()
        {
            try
            {
                DataRow ozet = Db.Sorgu(@"
                    SELECT
                        (SELECT COUNT(*) FROM Ilaclar)                                    AS IlacCesidi,
                        (SELECT COUNT(*) FROM Ilaclar WHERE StokMiktari <= KritikStok)    AS KritikStok,
                        (SELECT COUNT(*) FROM Ilaclar
                          WHERE SonKullanmaTarihi <= DATEADD(DAY, 90, CAST(GETDATE() AS DATE))) AS SktYaklasan,
                        (SELECT COUNT(*) FROM Satislar
                          WHERE CAST(SatisTarihi AS DATE) = CAST(GETDATE() AS DATE))      AS BugunSatis,
                        (SELECT ISNULL(SUM(ToplamTutar), 0) FROM Satislar
                          WHERE YEAR(SatisTarihi) = YEAR(GETDATE())
                            AND MONTH(SatisTarihi) = MONTH(GETDATE()))                    AS AylikCiro").Rows[0];

                // ---- Uyarı tabloları ----
                var alt = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(0, 15, 0, 0) };
                alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
                alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
                alt.Controls.Add(UyariKutusu("Kritik Stoktaki İlaçlar",
                    Db.Sorgu("SELECT IlacAdi, StokMiktari, KritikStok FROM Ilaclar WHERE StokMiktari <= KritikStok ORDER BY StokMiktari")), 0, 0);
                alt.Controls.Add(UyariKutusu("Son Kullanma Tarihi Yaklaşan / Geçen İlaçlar (90 gün)",
                    Db.Prosedur("sp_SKTYaklasanIlaclar", Db.P("@GunSayisi", 90)).DefaultView.ToTable(false, "IlacAdi", "SonKullanmaTarihi", "KalanGun", "Durum")), 1, 0);
                Controls.Add(alt);

                // ---- Kartlar ----
                var kartlar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 130, WrapContents = false };
                kartlar.Controls.Add(Kart("İlaç Çeşidi", ozet["IlacCesidi"].ToString(), Arayuz.Ana));
                kartlar.Controls.Add(Kart("Kritik Stok", ozet["KritikStok"].ToString(), Arayuz.Turuncu));
                kartlar.Controls.Add(Kart("SKT Yaklaşan", ozet["SktYaklasan"].ToString(), Arayuz.Kirmizi));
                kartlar.Controls.Add(Kart("Bugünkü Satış", ozet["BugunSatis"].ToString(), Arayuz.Yesil));
                kartlar.Controls.Add(Kart("Bu Ayın Cirosu", Convert.ToDecimal(ozet["AylikCiro"]).ToString("N2") + " ₺", Color.FromArgb(124, 58, 237)));
                Controls.Add(kartlar);

                var baslik = Arayuz.SayfaBasligi($"Hoş geldiniz, {Oturum.AdSoyad}");
                baslik.Dock = DockStyle.Top;
                Controls.Add(baslik);
            }
            catch (Exception ex)
            {
                Arayuz.Hata(ex);
            }
        }

        private static Panel Kart(string baslik, string deger, Color renk)
        {
            var p = new Panel { Width = 215, Height = 110, BackColor = Color.White, Margin = new Padding(0, 10, 18, 0) };
            p.Controls.Add(new Label
            {
                Text = deger,
                Font = new Font("Segoe UI", 22f, FontStyle.Bold),
                ForeColor = renk,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(15, 0, 0, 0)
            });
            p.Controls.Add(new Label
            {
                Text = baslik,
                Dock = DockStyle.Top,
                Height = 34,
                ForeColor = Arayuz.Gri,
                TextAlign = ContentAlignment.BottomLeft,
                Padding = new Padding(15, 0, 0, 0)
            });
            p.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 5, BackColor = renk });
            return p;
        }

        private static Control UyariKutusu(string baslik, DataTable veri)
        {
            var p = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 10, 0) };
            var g = new DataGridView { Dock = DockStyle.Fill };
            Arayuz.GridHazirla(g);
            g.DataSource = veri;
            p.Controls.Add(g);
            p.Controls.Add(new Label { Text = baslik, Dock = DockStyle.Top, Height = 32, Font = Arayuz.YaziKalin });
            return p;
        }
    }
}
