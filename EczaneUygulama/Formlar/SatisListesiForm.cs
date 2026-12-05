using System.Data;
using EczaneUygulama.Veri;
using EczaneUygulama.Yardimci;

namespace EczaneUygulama.Formlar
{
    /// <summary>
    /// Yapılmış satışları tarih aralığına göre listeler, seçilen fişin kalemlerini gösterir.
    /// "Satışı İptal Et" fişi siler; CASCADE ile kalemleri de silinir ve
    /// trg_SatisDetaylari_Delete trigger'ı satılan ilaçları stoğa geri ekler.
    /// </summary>
    public class SatisListesiForm : Form
    {
        private readonly DateTimePicker dtBaslangic = new() { Format = DateTimePickerFormat.Short, Width = 120 };
        private readonly DateTimePicker dtBitis = new() { Format = DateTimePickerFormat.Short, Width = 120 };
        private readonly DataGridView gridSatis = new() { Dock = DockStyle.Fill };
        private readonly DataGridView gridDetay = new() { Dock = DockStyle.Fill };
        private readonly Label lblOzet = new() { AutoSize = true, Font = Arayuz.YaziKalin, ForeColor = Arayuz.Ana, Margin = new Padding(15, 10, 3, 3) };

        public SatisListesiForm()
        {
            Padding = new Padding(20, 10, 20, 20);
            dtBaslangic.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            dtBitis.Value = DateTime.Today;

            var ust = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 55, WrapContents = false };
            ust.Controls.Add(Arayuz.SayfaBasligi("Satışlar"));
            ust.Controls.Add(Arayuz.Etiket("Başlangıç:")); ust.Controls.Add(dtBaslangic);
            ust.Controls.Add(Arayuz.Etiket("Bitiş:")); ust.Controls.Add(dtBitis);
            dtBaslangic.Margin = dtBitis.Margin = new Padding(3, 10, 10, 3);
            var btnListele = Arayuz.Buton("Listele", Arayuz.Ana, 100);
            btnListele.Click += (s, e) => Listele();
            ust.Controls.Add(btnListele);
            var btnIptal = Arayuz.Buton("Satışı İptal Et", Arayuz.Kirmizi, 150);
            btnIptal.Enabled = Oturum.Yetkili(Moduller.Satislar, Islem.Silme);
            btnIptal.Click += (s, e) => IptalEt();
            ust.Controls.Add(btnIptal);
            ust.Controls.Add(lblOzet);

            Arayuz.GridHazirla(gridSatis);
            Arayuz.GridHazirla(gridDetay);
            gridSatis.SelectionChanged += (s, e) => DetayGoster();

            var bolme = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
            bolme.Panel1.Controls.Add(gridSatis);
            bolme.Panel2.Controls.Add(gridDetay);
            bolme.Panel2.Controls.Add(new Label { Text = "Seçili satışın kalemleri", Dock = DockStyle.Top, Height = 30, Font = Arayuz.YaziKalin, TextAlign = ContentAlignment.BottomLeft });
            gridDetay.BringToFront();

            Controls.Add(bolme);
            Controls.Add(ust);
            bolme.BringToFront();

            Load += (s, e) =>
            {
                bolme.SplitterDistance = (int)(bolme.Height * 0.6);
                Listele();
            };
        }

        private void Listele()
        {
            try
            {
                DataTable t = Db.Prosedur("sp_SatisRaporu",
                    Db.P("@Baslangic", dtBaslangic.Value.Date),
                    Db.P("@Bitis", dtBitis.Value.Date));
                gridSatis.DataSource = t;
                decimal toplam = t.Rows.Count == 0 ? 0 : Convert.ToDecimal(t.Compute("SUM(ToplamTutar)", ""));
                lblOzet.Text = $"{t.Rows.Count} satış   •   Toplam: {toplam:N2} ₺";
                DetayGoster();
            }
            catch (Exception ex) { Arayuz.Hata(ex); }
        }

        private object SeciliSatisID => gridSatis.CurrentRow?.Cells["SatisID"].Value;

        private void DetayGoster()
        {
            try
            {
                if (SeciliSatisID == null) { gridDetay.DataSource = null; return; }
                gridDetay.DataSource = Db.Prosedur("sp_SatisDetayGetir", Db.P("@SatisID", SeciliSatisID));
            }
            catch (Exception ex) { Arayuz.Hata(ex); }
        }

        private void IptalEt()
        {
            if (SeciliSatisID == null) return;
            if (!Arayuz.Onay($"{SeciliSatisID} numaralı satış iptal edilecek ve satılan ilaçlar stoğa geri eklenecek.\nDevam edilsin mi?"))
                return;
            try
            {
                Db.Komut("DELETE FROM Satislar WHERE SatisID = @id", Db.P("@id", SeciliSatisID));
                Arayuz.Bilgi("Satış iptal edildi, ilaçlar stoğa geri eklendi.");
                Listele();
            }
            catch (Exception ex) { Arayuz.Hata(ex); }
        }
    }
}
