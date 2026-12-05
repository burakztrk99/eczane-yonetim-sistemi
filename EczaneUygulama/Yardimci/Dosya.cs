using System.Data;
using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using EczaneUygulama.Veri;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace EczaneUygulama.Yardimci
{
    /// <summary>
    /// Tabloları PDF / Excel / CSV dosyasına yazar ve Excel / CSV dosyalarını okur.
    ///   PDF   : QuestPDF kütüphanesi
    ///   Excel : ClosedXML kütüphanesi
    ///   CSV   : .NET'in kendi dosya işlemleri (noktalı virgül ile ayrılmış, UTF-8)
    /// </summary>
    public static class Dosya
    {
        private static readonly CultureInfo Tr = new("tr-TR");

        // =====================================================================
        //  PDF
        // =====================================================================
        public static void PdfKaydet(DataTable tablo, string baslik, string aciklama, string yol)
        {
            var sutunlar = tablo.Columns.Cast<DataColumn>().ToList();

            // Her sütunun genişliğini içindeki en uzun metne göre oranla
            // (başlık kelime kelime alt satıra geçebildiği için başlığın en uzun kelimesine bakılır)
            var genislikler = sutunlar.Select(s =>
            {
                int enUzun = Basliklar.Getir(s.ColumnName).Split(' ').Max(k => k.Length);
                foreach (DataRow r in tablo.Rows)
                    enUzun = Math.Max(enUzun, Bicimle(r[s], s, tablo).Length);
                return (float)Math.Clamp(enUzun + 3, 6, 34);
            }).ToList();

            Document.Create(belge =>
            {
                belge.Page(sayfa =>
                {
                    sayfa.Size(PageSizes.A4.Landscape());
                    sayfa.Margin(25);
                    sayfa.DefaultTextStyle(x => x.FontSize(8.5f));

                    // Üst bilgi
                    sayfa.Header().Column(k =>
                    {
                        k.Item().Text(baslik).FontSize(16).Bold().FontColor(Colors.Blue.Darken3);
                        if (!string.IsNullOrWhiteSpace(aciklama))
                            k.Item().Text(aciklama).FontSize(9).FontColor(Colors.Grey.Darken2);
                        k.Item().Text($"Oluşturulma: {DateTime.Now:dd.MM.yyyy HH:mm}   •   Hazırlayan: {Oturum.AdSoyad}   •   Kayıt sayısı: {tablo.Rows.Count}")
                            .FontSize(9).FontColor(Colors.Grey.Darken2);
                        k.Item().PaddingVertical(6).LineHorizontal(1).LineColor(Colors.Blue.Darken3);
                    });

                    // Tablo
                    sayfa.Content().Table(t =>
                    {
                        t.ColumnsDefinition(c =>
                        {
                            foreach (var g in genislikler) c.RelativeColumn(g);
                        });

                        t.Header(h =>
                        {
                            foreach (var s in sutunlar)
                                h.Cell().Background(Colors.Blue.Darken3).Padding(4)
                                 .Text(Basliklar.Getir(s.ColumnName)).FontColor(Colors.White).Bold();
                        });

                        for (int i = 0; i < tablo.Rows.Count; i++)
                        {
                            string zemin = i % 2 == 0 ? Colors.White : Colors.Grey.Lighten4;
                            foreach (var s in sutunlar)
                            {
                                var hucre = t.Cell().Background(zemin).BorderBottom(0.5f)
                                             .BorderColor(Colors.Grey.Lighten2).Padding(3);
                                if (SayiMi(s)) hucre = hucre.AlignRight();
                                hucre.Text(Bicimle(tablo.Rows[i][s], s, tablo));
                            }
                        }
                    });

                    // Alt bilgi: sayfa numarası
                    sayfa.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Eczane Yönetim Sistemi   •   Sayfa ");
                        x.CurrentPageNumber();
                        x.Span(" / ");
                        x.TotalPages();
                    });
                });
            }).GeneratePdf(yol);
        }

        // =====================================================================
        //  EXCEL
        // =====================================================================
        public static void ExcelKaydet(DataTable tablo, string baslik, string aciklama, string yol)
        {
            using var kitap = new XLWorkbook();
            var sayfa = kitap.Worksheets.Add("Rapor");

            sayfa.Cell(1, 1).Value = baslik;
            sayfa.Cell(1, 1).Style.Font.Bold = true;
            sayfa.Cell(1, 1).Style.Font.FontSize = 14;
            sayfa.Cell(2, 1).Value = $"{aciklama}   Oluşturulma: {DateTime.Now:dd.MM.yyyy HH:mm}";
            sayfa.Cell(2, 1).Style.Font.FontColor = XLColor.Gray;

            const int baslikSatiri = 4;
            for (int c = 0; c < tablo.Columns.Count; c++)
                sayfa.Cell(baslikSatiri, c + 1).Value = Basliklar.Getir(tablo.Columns[c].ColumnName);

            for (int r = 0; r < tablo.Rows.Count; r++)
            {
                for (int c = 0; c < tablo.Columns.Count; c++)
                {
                    var hucre = sayfa.Cell(baslikSatiri + 1 + r, c + 1);
                    object deger = tablo.Rows[r][c];
                    DataColumn sutun = tablo.Columns[c];

                    switch (deger)
                    {
                        case DBNull:
                            break;
                        case DateTime d:
                            hucre.Value = d;
                            hucre.Style.DateFormat.Format = Turkce.SaatVarMi(tablo, sutun) ? "dd.MM.yyyy HH:mm" : "dd.MM.yyyy";
                            break;
                        case decimal or double or float:
                            hucre.Value = Convert.ToDouble(deger);
                            hucre.Style.NumberFormat.Format = "#,##0.00";
                            break;
                        case int or long or short or byte:
                            hucre.Value = Convert.ToInt64(deger);
                            break;
                        case bool b:
                            hucre.Value = b ? "Evet" : "Hayır";
                            break;
                        default:
                            // Barkod, TC No gibi değerler sayıya dönüşmesin diye metin olarak yazılır
                            hucre.Value = deger.ToString().Trim();
                            break;
                    }
                }
            }

            var alan = sayfa.Range(baslikSatiri, 1, baslikSatiri + Math.Max(tablo.Rows.Count, 1), tablo.Columns.Count);
            alan.CreateTable().Theme = XLTableTheme.TableStyleMedium2;
            sayfa.Columns().AdjustToContents();
            kitap.SaveAs(yol);
        }

        // =====================================================================
        //  CSV
        // =====================================================================
        public static void CsvKaydet(DataTable tablo, string yol)
        {
            var sb = new StringBuilder();
            sb.AppendLine(string.Join(";", tablo.Columns.Cast<DataColumn>().Select(c => CsvHucre(Basliklar.Getir(c.ColumnName)))));
            foreach (DataRow r in tablo.Rows)
                sb.AppendLine(string.Join(";", tablo.Columns.Cast<DataColumn>().Select(c => CsvHucre(Bicimle(r[c], c, tablo, binlikAyraci: false)))));

            // UTF-8 BOM ile yazılır, böylece Excel Türkçe karakterleri doğru gösterir
            File.WriteAllText(yol, sb.ToString(), new UTF8Encoding(true));
        }

        private static string CsvHucre(string s)
        {
            if (s.Contains(';') || s.Contains('"') || s.Contains('\n'))
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        // =====================================================================
        //  DOSYA OKUMA (içe aktarma için) - tüm hücreler metin olarak okunur
        // =====================================================================

        /// <summary>
        /// CSV veya Excel dosyasını okur. "baslikIceren" metnini içeren ilk satır başlık satırı kabul edilir
        /// (Excel çıktılarımızda üstte başlık/açıklama satırları olduğu için).
        /// </summary>
        public static DataTable Oku(string yol, string baslikIceren)
        {
            return Path.GetExtension(yol).ToLowerInvariant() switch
            {
                ".csv" or ".txt" => CsvOku(yol, baslikIceren),
                ".xlsx" => ExcelOku(yol, baslikIceren),
                _ => throw new Exception("Desteklenmeyen dosya türü. Lütfen .csv, .txt veya .xlsx seçin.")
            };
        }

        private static DataTable CsvOku(string yol, string baslikIceren)
        {
            var satirlar = File.ReadAllLines(yol, Encoding.UTF8).Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
            int b = satirlar.FindIndex(s => Turkce.Sade(s).Contains(Turkce.Sade(baslikIceren)));
            if (b < 0) throw new Exception($"Dosyada başlık satırı bulunamadı (\"{baslikIceren}\" sütunu olmalı).");

            char ayirac = satirlar[b].Contains(';') ? ';' : (satirlar[b].Contains('\t') ? '\t' : ',');
            var tablo = new DataTable();
            foreach (var h in CsvBol(satirlar[b], ayirac))
                tablo.Columns.Add(BenzersizAd(tablo, h.Trim()));

            for (int i = b + 1; i < satirlar.Count; i++)
            {
                var degerler = CsvBol(satirlar[i], ayirac);
                var r = tablo.NewRow();
                for (int c = 0; c < tablo.Columns.Count && c < degerler.Count; c++)
                    r[c] = degerler[c].Trim();
                tablo.Rows.Add(r);
            }
            return tablo;
        }

        /// <summary>Tırnak içindeki ayıraçları dikkate alarak bir CSV satırını böler.</summary>
        private static List<string> CsvBol(string satir, char ayirac)
        {
            var sonuc = new List<string>();
            var sb = new StringBuilder();
            bool tirnakIcinde = false;
            for (int i = 0; i < satir.Length; i++)
            {
                char ch = satir[i];
                if (ch == '"')
                {
                    if (tirnakIcinde && i + 1 < satir.Length && satir[i + 1] == '"') { sb.Append('"'); i++; }
                    else tirnakIcinde = !tirnakIcinde;
                }
                else if (ch == ayirac && !tirnakIcinde) { sonuc.Add(sb.ToString()); sb.Clear(); }
                else sb.Append(ch);
            }
            sonuc.Add(sb.ToString());
            return sonuc;
        }

        private static DataTable ExcelOku(string yol, string baslikIceren)
        {
            using var kitap = new XLWorkbook(yol);
            var sayfa = kitap.Worksheet(1);
            var kullanilan = sayfa.RangeUsed() ?? throw new Exception("Excel sayfası boş.");

            int sonSatir = kullanilan.LastRow().RowNumber();
            int sonSutun = kullanilan.LastColumn().ColumnNumber();

            int baslikSatiri = -1;
            for (int r = 1; r <= Math.Min(sonSatir, 20) && baslikSatiri < 0; r++)
                for (int c = 1; c <= sonSutun; c++)
                    if (Turkce.Sade(sayfa.Cell(r, c).GetString()) == Turkce.Sade(baslikIceren)) { baslikSatiri = r; break; }
            if (baslikSatiri < 0) throw new Exception($"Excel dosyasında başlık satırı bulunamadı (\"{baslikIceren}\" sütunu olmalı).");

            var tablo = new DataTable();
            for (int c = 1; c <= sonSutun; c++)
                tablo.Columns.Add(BenzersizAd(tablo, sayfa.Cell(baslikSatiri, c).GetString().Trim()));

            for (int r = baslikSatiri + 1; r <= sonSatir; r++)
            {
                if (sayfa.Row(r).IsEmpty()) continue;
                var satir = tablo.NewRow();
                for (int c = 1; c <= sonSutun; c++)
                {
                    var hucre = sayfa.Cell(r, c);
                    satir[c - 1] = hucre.DataType switch
                    {
                        XLDataType.DateTime => hucre.GetDateTime().ToString("dd.MM.yyyy"),
                        XLDataType.Number => hucre.GetDouble().ToString(CultureInfo.InvariantCulture),
                        _ => hucre.GetString().Trim()
                    };
                }
                tablo.Rows.Add(satir);
            }
            return tablo;
        }

        private static string BenzersizAd(DataTable t, string ad)
        {
            if (string.IsNullOrEmpty(ad)) ad = "Sutun" + (t.Columns.Count + 1);
            string sonuc = ad;
            int i = 2;
            while (t.Columns.Contains(sonuc)) sonuc = ad + "_" + i++;
            return sonuc;
        }

        // =====================================================================
        //  Yardımcılar
        // =====================================================================

        private static bool SayiMi(DataColumn s) =>
            s.DataType == typeof(decimal) || s.DataType == typeof(double) || s.DataType == typeof(int) || s.DataType == typeof(long);

        /// <summary>Bir hücre değerini ekranda / dosyada görüneceği metne çevirir.</summary>
        public static string Bicimle(object deger, DataColumn sutun, DataTable tablo, bool binlikAyraci = true)
        {
            return deger switch
            {
                DBNull or null => "",
                DateTime d => Turkce.SaatVarMi(tablo, sutun) ? d.ToString("dd.MM.yyyy HH:mm") : d.ToString("dd.MM.yyyy"),
                decimal m => m.ToString(binlikAyraci ? "N2" : "0.00", Tr),
                double x => x.ToString(binlikAyraci ? "N2" : "0.00", Tr),
                bool b => b ? "Evet" : "Hayır",
                _ => deger.ToString().Trim()
            };
        }
    }

    /// <summary>Türkçe metin ve tarih/sayı ayrıştırma yardımcıları.</summary>
    public static class Turkce
    {
        /// <summary>
        /// Karşılaştırma için metni sadeleştirir: küçük harf, Türkçe karakterler İngilizceye,
        /// boşluk ve noktalama silinir. "Son Kul. Tarihi" -> "sonkultarihi"
        /// </summary>
        public static string Sade(string s)
        {
            if (s == null) return "";
            var sb = new StringBuilder();
            foreach (char ch in s.ToLower(new CultureInfo("tr-TR")))
            {
                char c = ch switch { 'ı' => 'i', 'ğ' => 'g', 'ü' => 'u', 'ş' => 's', 'ö' => 'o', 'ç' => 'c', 'â' => 'a', _ => ch };
                if (char.IsLetterOrDigit(c)) sb.Append(c);
            }
            return sb.ToString();
        }

        public static bool SaatVarMi(DataTable t, DataColumn c) => Arayuz.SaatVarMi(t, c);

        /// <summary>"29,90", "29.90", "1.234,50" gibi yazımları ondalık sayıya çevirir.</summary>
        public static bool OndalikCevir(string s, out decimal sonuc)
        {
            s = (s ?? "").Trim().Replace(" ", "").Replace("₺", "").Replace("TL", "");
            if (s.Contains(',') && s.Contains('.'))
                s = s.LastIndexOf(',') > s.LastIndexOf('.') ? s.Replace(".", "").Replace(',', '.') : s.Replace(",", "");
            else
                s = s.Replace(',', '.');
            return decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out sonuc);
        }

        private static readonly string[] TarihBicimleri = { "dd.MM.yyyy", "d.M.yyyy", "yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy", "dd.MM.yyyy HH:mm", "yyyy-MM-dd HH:mm:ss" };

        public static bool TarihCevir(string s, out DateTime sonuc)
        {
            return DateTime.TryParseExact((s ?? "").Trim(), TarihBicimleri, CultureInfo.InvariantCulture, DateTimeStyles.None, out sonuc);
        }
    }
}
