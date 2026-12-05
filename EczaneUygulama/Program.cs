using System.Globalization;
using EczaneUygulama.Formlar;
using EczaneUygulama.Veri;

namespace EczaneUygulama;

static class Program
{
    /// <summary>
    /// Uygulamanın başlangıç noktası.
    /// Önce giriş ekranı açılır; giriş başarılıysa ana form açılır.
    /// Kullanıcı "Oturumu Kapat" derse tekrar giriş ekranına dönülür.
    /// </summary>
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Para ve tarih biçimleri Türkçe olsun (1.234,50 ve 26.11.2026)
        var tr = new CultureInfo("tr-TR");
        CultureInfo.DefaultThreadCurrentCulture = tr;
        CultureInfo.DefaultThreadCurrentUICulture = tr;
        Thread.CurrentThread.CurrentCulture = tr;
        Thread.CurrentThread.CurrentUICulture = tr;

        // QuestPDF öğrenci / küçük projelerde ücretsiz "Community" lisansı ile kullanılır
        QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

        while (true)
        {
            using (var giris = new GirisForm())
            {
                if (giris.ShowDialog() != DialogResult.OK)
                    return;     // Giriş ekranı kapatıldı -> programdan çık
            }

            var ana = new AnaForm();
            Application.Run(ana);

            if (!ana.OturumKapatildi)
                return;         // Pencere X ile kapatıldı -> programdan çık

            Oturum.Kapat();     // Oturumu kapat ve tekrar giriş ekranına dön
        }
    }
}
