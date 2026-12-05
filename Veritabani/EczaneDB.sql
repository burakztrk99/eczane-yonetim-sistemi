/* =====================================================================
   ECZANE YÖNETİM SİSTEMİ - VERİTABANI SCRIPT'İ (SQL Server)
   ---------------------------------------------------------------------
   Bu script tek başına çalıştırıldığında:
     1) EczaneDB veritabanını (varsa silip) yeniden oluşturur
     2) Tabloları; PK, FK, DEFAULT, CHECK, UNIQUE kısıtları ve
        index'leri ile birlikte kurar
     3) Yardımcı fonksiyonu, trigger'ları ve stored procedure'leri yazar
     4) Örnek verileri ekler

   Çalıştırma (SSMS): Dosyayı açıp F5'e basın.
   Çalıştırma (komut satırı):
     sqlcmd -S "(localdb)\MSSQLLocalDB" -i EczaneDB.sql -f 65001 -I
   ===================================================================== */

-- Filtreli index ve hesaplanan sütun index'leri için gerekli ayarlar
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

USE master;
GO

IF DB_ID(N'EczaneDB') IS NOT NULL
BEGIN
    -- Açık bağlantıları kopararak eski veritabanını siler
    ALTER DATABASE EczaneDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE EczaneDB;
END
GO

CREATE DATABASE EczaneDB;
GO

USE EczaneDB;
GO

/* =====================================================================
   BÖLÜM 1: TABLOLAR
   ===================================================================== */

-------------------------------------------------------------------------
-- 1.1 Kategoriler: İlaçların ait olduğu grup (Ağrı kesici, Antibiyotik...)
-------------------------------------------------------------------------
CREATE TABLE dbo.Kategoriler (
    KategoriID   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Kategoriler PRIMARY KEY,
    KategoriAdi  NVARCHAR(50)  NOT NULL CONSTRAINT UQ_Kategoriler_KategoriAdi UNIQUE,
    Aciklama     NVARCHAR(200) NULL
);
GO

-------------------------------------------------------------------------
-- 1.2 Ureticiler: İlacı üreten / tedarik eden firma
-------------------------------------------------------------------------
CREATE TABLE dbo.Ureticiler (
    UreticiID  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Ureticiler PRIMARY KEY,
    FirmaAdi   NVARCHAR(100) NOT NULL CONSTRAINT UQ_Ureticiler_FirmaAdi UNIQUE,
    Telefon    VARCHAR(15)   NULL,
    Email      VARCHAR(100)  NULL,
    Adres      NVARCHAR(250) NULL,
    -- E-posta girildiyse en azından "x@y.z" biçiminde olmalı
    CONSTRAINT CK_Ureticiler_Email CHECK (Email IS NULL OR Email LIKE '%_@_%._%')
);
GO

-------------------------------------------------------------------------
-- 1.3 Ilaclar: Eczanedeki ilaç stoğu
-------------------------------------------------------------------------
CREATE TABLE dbo.Ilaclar (
    IlacID            INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Ilaclar PRIMARY KEY,
    Barkod            CHAR(13)      NOT NULL CONSTRAINT UQ_Ilaclar_Barkod UNIQUE,
    IlacAdi           NVARCHAR(100) NOT NULL,
    KategoriID        INT           NOT NULL,
    UreticiID         INT           NOT NULL,
    AlisFiyati        DECIMAL(10,2) NOT NULL,
    SatisFiyati       DECIMAL(10,2) NOT NULL,
    StokMiktari       INT           NOT NULL CONSTRAINT DF_Ilaclar_StokMiktari DEFAULT 0,
    KritikStok        INT           NOT NULL CONSTRAINT DF_Ilaclar_KritikStok  DEFAULT 10,
    SonKullanmaTarihi DATE          NOT NULL,
    ReceteTuru        NVARCHAR(10)  NOT NULL CONSTRAINT DF_Ilaclar_ReceteTuru  DEFAULT N'Normal',
    EklenmeTarihi     DATETIME      NOT NULL CONSTRAINT DF_Ilaclar_EklenmeTarihi DEFAULT GETDATE(),

    CONSTRAINT FK_Ilaclar_Kategoriler FOREIGN KEY (KategoriID) REFERENCES dbo.Kategoriler(KategoriID),
    CONSTRAINT FK_Ilaclar_Ureticiler  FOREIGN KEY (UreticiID)  REFERENCES dbo.Ureticiler(UreticiID),

    -- Barkod 13 haneli ve sadece rakamlardan oluşmalı
    CONSTRAINT CK_Ilaclar_Barkod      CHECK (LEN(Barkod) = 13 AND Barkod NOT LIKE '%[^0-9]%'),
    CONSTRAINT CK_Ilaclar_AlisFiyati  CHECK (AlisFiyati >= 0),
    -- Zararına satış yapılmasın: satış fiyatı alış fiyatından düşük olamaz
    CONSTRAINT CK_Ilaclar_SatisFiyati CHECK (SatisFiyati >= AlisFiyati),
    CONSTRAINT CK_Ilaclar_StokMiktari CHECK (StokMiktari >= 0),
    CONSTRAINT CK_Ilaclar_KritikStok  CHECK (KritikStok >= 0),
    -- Türkiye'deki reçete türleri
    CONSTRAINT CK_Ilaclar_ReceteTuru  CHECK (ReceteTuru IN (N'Normal', N'Kırmızı', N'Yeşil', N'Mor', N'Turuncu'))
);
GO
-- Arama ve raporlarda sık kullanılan sütunlara index
CREATE NONCLUSTERED INDEX IX_Ilaclar_IlacAdi           ON dbo.Ilaclar(IlacAdi);
CREATE NONCLUSTERED INDEX IX_Ilaclar_SonKullanmaTarihi ON dbo.Ilaclar(SonKullanmaTarihi);
CREATE NONCLUSTERED INDEX IX_Ilaclar_KategoriID        ON dbo.Ilaclar(KategoriID);
CREATE NONCLUSTERED INDEX IX_Ilaclar_UreticiID         ON dbo.Ilaclar(UreticiID);
GO

-------------------------------------------------------------------------
-- 1.4 Gorevler: Çalışanların pozisyonları
-------------------------------------------------------------------------
CREATE TABLE dbo.Gorevler (
    GorevID   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Gorevler PRIMARY KEY,
    GorevAdi  NVARCHAR(50)  NOT NULL CONSTRAINT UQ_Gorevler_GorevAdi UNIQUE,
    Aciklama  NVARCHAR(200) NULL
);
GO

-------------------------------------------------------------------------
-- 1.5 Calisanlar: Eczane personeli
-------------------------------------------------------------------------
CREATE TABLE dbo.Calisanlar (
    CalisanID      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Calisanlar PRIMARY KEY,
    TCKimlikNo     CHAR(11)      NOT NULL CONSTRAINT UQ_Calisanlar_TCKimlikNo UNIQUE,
    Ad             NVARCHAR(50)  NOT NULL,
    Soyad          NVARCHAR(50)  NOT NULL,
    Cinsiyet       NCHAR(1)      NULL,
    DogumTarihi    DATE          NULL,
    GorevID        INT           NOT NULL,
    Telefon        VARCHAR(15)   NULL,
    Email          VARCHAR(100)  NULL,
    Adres          NVARCHAR(250) NULL,
    IseGirisTarihi DATE          NOT NULL CONSTRAINT DF_Calisanlar_IseGirisTarihi DEFAULT CAST(GETDATE() AS DATE),
    Maas           DECIMAL(10,2) NOT NULL,

    CONSTRAINT FK_Calisanlar_Gorevler FOREIGN KEY (GorevID) REFERENCES dbo.Gorevler(GorevID),

    -- TC kimlik no: 11 hane, sadece rakam, 0 ile başlayamaz
    CONSTRAINT CK_Calisanlar_TCKimlikNo CHECK (LEN(TCKimlikNo) = 11 AND TCKimlikNo NOT LIKE '%[^0-9]%' AND LEFT(TCKimlikNo, 1) <> '0'),
    CONSTRAINT CK_Calisanlar_Cinsiyet   CHECK (Cinsiyet IS NULL OR Cinsiyet IN (N'E', N'K')),
    CONSTRAINT CK_Calisanlar_Maas       CHECK (Maas > 0),
    CONSTRAINT CK_Calisanlar_Email      CHECK (Email IS NULL OR Email LIKE '%_@_%._%')
);
GO
-- Ad / Soyad aramaları için index (rapor 2)
CREATE NONCLUSTERED INDEX IX_Calisanlar_Ad_Soyad ON dbo.Calisanlar(Ad, Soyad);
CREATE NONCLUSTERED INDEX IX_Calisanlar_Soyad    ON dbo.Calisanlar(Soyad);
GO

-------------------------------------------------------------------------
-- 1.6 Musteriler: Eczaneden alışveriş yapan hastalar
-------------------------------------------------------------------------
CREATE TABLE dbo.Musteriler (
    MusteriID       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Musteriler PRIMARY KEY,
    TCKimlikNo      CHAR(11)     NULL,   -- Reçetesiz alışverişte boş bırakılabilir
    Ad              NVARCHAR(50) NOT NULL,
    Soyad           NVARCHAR(50) NOT NULL,
    Telefon         VARCHAR(15)  NULL,
    SosyalGuvence   NVARCHAR(20) NOT NULL CONSTRAINT DF_Musteriler_SosyalGuvence DEFAULT N'SGK',
    KayitTarihi     DATETIME     NOT NULL CONSTRAINT DF_Musteriler_KayitTarihi DEFAULT GETDATE(),

    CONSTRAINT CK_Musteriler_TCKimlikNo    CHECK (TCKimlikNo IS NULL OR (LEN(TCKimlikNo) = 11 AND TCKimlikNo NOT LIKE '%[^0-9]%')),
    CONSTRAINT CK_Musteriler_SosyalGuvence CHECK (SosyalGuvence IN (N'SGK', N'Özel Sigorta', N'Yok'))
);
GO
-- TC boş olabilir ama girildiyse tekrar edemez (filtreli UNIQUE index)
CREATE UNIQUE NONCLUSTERED INDEX UX_Musteriler_TCKimlikNo ON dbo.Musteriler(TCKimlikNo) WHERE TCKimlikNo IS NOT NULL;
CREATE NONCLUSTERED INDEX IX_Musteriler_Ad_Soyad ON dbo.Musteriler(Ad, Soyad);
GO

-------------------------------------------------------------------------
-- 1.7 Satislar: Satış fişinin başlığı (kim, ne zaman, kime sattı)
-------------------------------------------------------------------------
CREATE TABLE dbo.Satislar (
    SatisID     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Satislar PRIMARY KEY,
    SatisTarihi DATETIME      NOT NULL CONSTRAINT DF_Satislar_SatisTarihi DEFAULT GETDATE(),
    CalisanID   INT           NULL,     -- Çalışan silinirse satış kaydı kaybolmasın diye NULL olabilir
    MusteriID   INT           NULL,     -- Kayıtsız (anonim) müşteri olabilir
    ReceteNo    NVARCHAR(20)  NULL,
    OdemeTuru   NVARCHAR(15)  NOT NULL CONSTRAINT DF_Satislar_OdemeTuru   DEFAULT N'Nakit',
    ToplamTutar DECIMAL(12,2) NOT NULL CONSTRAINT DF_Satislar_ToplamTutar DEFAULT 0,

    CONSTRAINT FK_Satislar_Calisanlar FOREIGN KEY (CalisanID) REFERENCES dbo.Calisanlar(CalisanID) ON DELETE SET NULL,
    CONSTRAINT FK_Satislar_Musteriler FOREIGN KEY (MusteriID) REFERENCES dbo.Musteriler(MusteriID) ON DELETE SET NULL,

    CONSTRAINT CK_Satislar_OdemeTuru   CHECK (OdemeTuru IN (N'Nakit', N'Kredi Kartı', N'SGK')),
    CONSTRAINT CK_Satislar_ToplamTutar CHECK (ToplamTutar >= 0)
);
GO
CREATE NONCLUSTERED INDEX IX_Satislar_SatisTarihi ON dbo.Satislar(SatisTarihi);
CREATE NONCLUSTERED INDEX IX_Satislar_CalisanID   ON dbo.Satislar(CalisanID);
GO

-------------------------------------------------------------------------
-- 1.8 SatisDetaylari: Bir satışta hangi ilaçtan kaç adet satıldığı
--     (Satislar ile Ilaclar arasındaki çoka-çok ilişkiyi çözen tablo)
-------------------------------------------------------------------------
CREATE TABLE dbo.SatisDetaylari (
    SatisDetayID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SatisDetaylari PRIMARY KEY,
    SatisID      INT           NOT NULL,
    IlacID       INT           NOT NULL,
    Adet         INT           NOT NULL,
    BirimFiyat   DECIMAL(10,2) NOT NULL,      -- Satış anındaki fiyat (ileride fiyat değişse de bozulmaz)
    AraToplam    AS (Adet * BirimFiyat) PERSISTED,   -- Hesaplanan sütun

    -- Satış silinince detayları da otomatik silinsin
    CONSTRAINT FK_SatisDetaylari_Satislar FOREIGN KEY (SatisID) REFERENCES dbo.Satislar(SatisID) ON DELETE CASCADE,
    CONSTRAINT FK_SatisDetaylari_Ilaclar  FOREIGN KEY (IlacID)  REFERENCES dbo.Ilaclar(IlacID),

    CONSTRAINT CK_SatisDetaylari_Adet       CHECK (Adet > 0),
    CONSTRAINT CK_SatisDetaylari_BirimFiyat CHECK (BirimFiyat >= 0),
    -- Aynı ilaç aynı fişte iki satır olmasın (adet artırılır)
    CONSTRAINT UQ_SatisDetaylari_Satis_Ilac UNIQUE (SatisID, IlacID)
);
GO
CREATE NONCLUSTERED INDEX IX_SatisDetaylari_IlacID ON dbo.SatisDetaylari(IlacID);
GO

-------------------------------------------------------------------------
-- 1.9 IlacFiyatGecmisi: Satış fiyatı her değiştiğinde trigger ile dolar
-------------------------------------------------------------------------
CREATE TABLE dbo.IlacFiyatGecmisi (
    GecmisID            INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_IlacFiyatGecmisi PRIMARY KEY,
    IlacID              INT           NOT NULL,
    EskiFiyat           DECIMAL(10,2) NOT NULL,
    YeniFiyat           DECIMAL(10,2) NOT NULL,
    DegisimTarihi       DATETIME      NOT NULL CONSTRAINT DF_IlacFiyatGecmisi_DegisimTarihi DEFAULT GETDATE(),
    DegistirenKullanici NVARCHAR(50)  NULL,

    CONSTRAINT FK_IlacFiyatGecmisi_Ilaclar FOREIGN KEY (IlacID) REFERENCES dbo.Ilaclar(IlacID)
);
GO

-------------------------------------------------------------------------
-- 1.10 Kullanicilar: Programa giriş yapabilen hesaplar
-------------------------------------------------------------------------
CREATE TABLE dbo.Kullanicilar (
    KullaniciID     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Kullanicilar PRIMARY KEY,
    KullaniciAdi    NVARCHAR(30)   NOT NULL CONSTRAINT UQ_Kullanicilar_KullaniciAdi UNIQUE,
    SifreHash       VARBINARY(32)  NOT NULL,   -- Şifre açık tutulmaz, SHA-256 özeti saklanır
    CalisanID       INT            NULL,       -- Hesap hangi çalışana ait
    AdminMi         BIT            NOT NULL CONSTRAINT DF_Kullanicilar_AdminMi DEFAULT 0,
    Aktif           BIT            NOT NULL CONSTRAINT DF_Kullanicilar_Aktif   DEFAULT 1,
    OlusturmaTarihi DATETIME       NOT NULL CONSTRAINT DF_Kullanicilar_OlusturmaTarihi DEFAULT GETDATE(),
    SonGirisTarihi  DATETIME       NULL,

    CONSTRAINT FK_Kullanicilar_Calisanlar FOREIGN KEY (CalisanID) REFERENCES dbo.Calisanlar(CalisanID) ON DELETE SET NULL,
    CONSTRAINT CK_Kullanicilar_KullaniciAdi CHECK (LEN(KullaniciAdi) >= 3)
);
GO

-------------------------------------------------------------------------
-- 1.11 KullaniciYetkileri: Her kullanıcının her modüldeki yetkisi
--      (Okuma / Ekleme / Güncelleme / Silme)
-------------------------------------------------------------------------
CREATE TABLE dbo.KullaniciYetkileri (
    KullaniciID INT          NOT NULL,
    Modul       NVARCHAR(20) NOT NULL,
    Okuma       BIT          NOT NULL CONSTRAINT DF_KullaniciYetkileri_Okuma      DEFAULT 0,
    Ekleme      BIT          NOT NULL CONSTRAINT DF_KullaniciYetkileri_Ekleme     DEFAULT 0,
    Guncelleme  BIT          NOT NULL CONSTRAINT DF_KullaniciYetkileri_Guncelleme DEFAULT 0,
    Silme       BIT          NOT NULL CONSTRAINT DF_KullaniciYetkileri_Silme      DEFAULT 0,

    -- Bileşik birincil anahtar: bir kullanıcının bir modül için tek satırı olur
    CONSTRAINT PK_KullaniciYetkileri PRIMARY KEY (KullaniciID, Modul),
    CONSTRAINT FK_KullaniciYetkileri_Kullanicilar FOREIGN KEY (KullaniciID) REFERENCES dbo.Kullanicilar(KullaniciID) ON DELETE CASCADE,
    CONSTRAINT CK_KullaniciYetkileri_Modul CHECK (Modul IN (N'Ilaclar', N'Satislar', N'Calisanlar', N'Musteriler', N'Tanimlar', N'Raporlar'))
);
GO

-------------------------------------------------------------------------
-- 1.12 SilinmisIlacKayitlari: Silinen ilaçların arşivi (trigger ile dolar)
-------------------------------------------------------------------------
CREATE TABLE dbo.SilinmisIlacKayitlari (
    SilinmeID         INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SilinmisIlacKayitlari PRIMARY KEY,
    IlacID            INT           NOT NULL,
    Barkod            CHAR(13)      NOT NULL,
    IlacAdi           NVARCHAR(100) NOT NULL,
    KategoriID        INT           NOT NULL,
    UreticiID         INT           NOT NULL,
    AlisFiyati        DECIMAL(10,2) NOT NULL,
    SatisFiyati       DECIMAL(10,2) NOT NULL,
    StokMiktari       INT           NOT NULL,
    SonKullanmaTarihi DATE          NOT NULL,
    ReceteTuru        NVARCHAR(10)  NOT NULL,
    SilinmeTarihi     DATETIME      NOT NULL CONSTRAINT DF_SilinmisIlac_SilinmeTarihi DEFAULT GETDATE(),
    SilenKullanici    NVARCHAR(50)  NULL
);
GO

-------------------------------------------------------------------------
-- 1.13 SilinmisCalisanKayitlari: İşten ayrılan / silinen çalışanların arşivi
-------------------------------------------------------------------------
CREATE TABLE dbo.SilinmisCalisanKayitlari (
    SilinmeID      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SilinmisCalisanKayitlari PRIMARY KEY,
    CalisanID      INT           NOT NULL,
    TCKimlikNo     CHAR(11)      NOT NULL,
    Ad             NVARCHAR(50)  NOT NULL,
    Soyad          NVARCHAR(50)  NOT NULL,
    GorevID        INT           NOT NULL,
    Telefon        VARCHAR(15)   NULL,
    Email          VARCHAR(100)  NULL,
    IseGirisTarihi DATE          NOT NULL,
    Maas           DECIMAL(10,2) NOT NULL,
    SilinmeTarihi  DATETIME      NOT NULL CONSTRAINT DF_SilinmisCalisan_SilinmeTarihi DEFAULT GETDATE(),
    SilenKullanici NVARCHAR(50)  NULL
);
GO

/* =====================================================================
   BÖLÜM 2: YARDIMCI FONKSİYON
   ---------------------------------------------------------------------
   C# uygulaması giriş yapıldıktan sonra her bağlantıda
     EXEC sp_set_session_context N'KullaniciAdi', 'ayse';
   çalıştırır. Böylece trigger'lar "kaydı kim sildi / değiştirdi"
   bilgisini bu fonksiyonla öğrenir. Uygulama dışından (SSMS'ten)
   yapılan işlemlerde SQL Server oturum adı yazılır.
   ===================================================================== */
CREATE FUNCTION dbo.fn_AktifKullanici()
RETURNS NVARCHAR(50)
AS
BEGIN
    RETURN ISNULL(CAST(SESSION_CONTEXT(N'KullaniciAdi') AS NVARCHAR(50)), SUSER_SNAME());
END
GO

/* =====================================================================
   BÖLÜM 3: TRIGGER'LAR
   ---------------------------------------------------------------------
   Tür          Olay     Tablo           Görevi
   ----------   ------   -------------   ------------------------------
   FOR (AFTER)  INSERT   SatisDetaylari  Stok kontrolü + stok düşme + fiş toplamı
   FOR (AFTER)  DELETE   SatisDetaylari  Satış iptalinde stoğu geri ekleme
   FOR (AFTER)  UPDATE   Ilaclar         Fiyat değişimini geçmişe yazma
   INSTEAD OF   DELETE   Ilaclar         Silinen ilacı arşive yazıp silme
   FOR (AFTER)  DELETE   Calisanlar      Silinen çalışanı arşive yazma
   INSTEAD OF   DELETE   Kullanicilar    "admin" hesabının silinmesini engelleme
   ===================================================================== */

-------------------------------------------------------------------------
-- 3.1 FOR INSERT: Satışa ilaç eklendiğinde
--     a) Stok yeterli mi, ilacın tarihi geçmiş mi kontrol eder
--     b) İlacın stoğunu satılan adet kadar düşürür
--     c) Satış fişinin toplam tutarını yeniden hesaplar
-------------------------------------------------------------------------
CREATE TRIGGER dbo.trg_SatisDetaylari_Insert
ON dbo.SatisDetaylari
FOR INSERT
AS
BEGIN
    SET NOCOUNT ON;

    -- a) Stok yetersizse işlemi tamamen geri al
    IF EXISTS (
        SELECT 1
        FROM (SELECT IlacID, SUM(Adet) AS Toplam FROM inserted GROUP BY IlacID) AS i
        JOIN dbo.Ilaclar AS il ON il.IlacID = i.IlacID
        WHERE i.Toplam > il.StokMiktari
    )
    BEGIN
        THROW 50001, N'Yetersiz stok! Satmak istediğiniz adet, stoktaki miktardan fazla.', 1;
    END

    -- Son kullanma tarihi geçmiş ilaç satılamaz
    IF EXISTS (
        SELECT 1
        FROM inserted AS i
        JOIN dbo.Ilaclar AS il ON il.IlacID = i.IlacID
        WHERE il.SonKullanmaTarihi < CAST(GETDATE() AS DATE)
    )
    BEGIN
        THROW 50002, N'Son kullanma tarihi geçmiş ilaç satılamaz!', 1;
    END

    -- b) Stoğu düşür
    UPDATE il
    SET    il.StokMiktari = il.StokMiktari - i.Toplam
    FROM   dbo.Ilaclar AS il
    JOIN  (SELECT IlacID, SUM(Adet) AS Toplam FROM inserted GROUP BY IlacID) AS i
           ON i.IlacID = il.IlacID;

    -- c) Fiş toplamını güncelle
    UPDATE s
    SET    s.ToplamTutar = (SELECT ISNULL(SUM(d.AraToplam), 0)
                            FROM dbo.SatisDetaylari AS d
                            WHERE d.SatisID = s.SatisID)
    FROM   dbo.Satislar AS s
    WHERE  s.SatisID IN (SELECT SatisID FROM inserted);
END
GO

-------------------------------------------------------------------------
-- 3.2 FOR DELETE: Satıştan ilaç çıkarıldığında veya satış iptal edildiğinde
--     (Satislar'dan silme, CASCADE ile buraya da yansır ve bu trigger çalışır)
--     Satılan adet stoğa geri eklenir.
-------------------------------------------------------------------------
CREATE TRIGGER dbo.trg_SatisDetaylari_Delete
ON dbo.SatisDetaylari
FOR DELETE
AS
BEGIN
    SET NOCOUNT ON;

    -- Stoğu geri ekle
    UPDATE il
    SET    il.StokMiktari = il.StokMiktari + d.Toplam
    FROM   dbo.Ilaclar AS il
    JOIN  (SELECT IlacID, SUM(Adet) AS Toplam FROM deleted GROUP BY IlacID) AS d
           ON d.IlacID = il.IlacID;

    -- Fiş hâlâ duruyorsa (sadece bir kalem silindiyse) toplamı güncelle
    UPDATE s
    SET    s.ToplamTutar = (SELECT ISNULL(SUM(sd.AraToplam), 0)
                            FROM dbo.SatisDetaylari AS sd
                            WHERE sd.SatisID = s.SatisID)
    FROM   dbo.Satislar AS s
    WHERE  s.SatisID IN (SELECT SatisID FROM deleted);
END
GO

-------------------------------------------------------------------------
-- 3.3 FOR UPDATE: İlacın satış fiyatı değişirse eski/yeni fiyatı kaydet
-------------------------------------------------------------------------
CREATE TRIGGER dbo.trg_Ilaclar_Update
ON dbo.Ilaclar
FOR UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    -- UPDATE(Sutun): o sütun UPDATE komutunda geçiyorsa TRUE döner
    IF UPDATE(SatisFiyati)
    BEGIN
        INSERT INTO dbo.IlacFiyatGecmisi (IlacID, EskiFiyat, YeniFiyat, DegistirenKullanici)
        SELECT i.IlacID, d.SatisFiyati, i.SatisFiyati, dbo.fn_AktifKullanici()
        FROM   inserted AS i
        JOIN   deleted  AS d ON d.IlacID = i.IlacID
        WHERE  i.SatisFiyati <> d.SatisFiyati;   -- Gerçekten değişenler
    END
END
GO

-------------------------------------------------------------------------
-- 3.4 INSTEAD OF DELETE: İlaç silme komutu geldiğinde silme YERİNE çalışır
--     a) Satış geçmişi olan ilaç silinemez (raporlar bozulmasın)
--     b) Silinecek ilaçlar "SilinmisIlacKayitlari" tablosuna yazılır
--     c) Fiyat geçmişi ve ilacın kendisi silinir
-------------------------------------------------------------------------
CREATE TRIGGER dbo.trg_Ilaclar_InsteadOfDelete
ON dbo.Ilaclar
INSTEAD OF DELETE
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM deleted AS d JOIN dbo.SatisDetaylari AS sd ON sd.IlacID = d.IlacID)
    BEGIN
        THROW 50003, N'Satış geçmişi olan ilaç silinemez! Satış raporlarının bozulmaması için önce ilgili satışları silmelisiniz.', 1;
    END

    -- Arşive yaz
    INSERT INTO dbo.SilinmisIlacKayitlari
        (IlacID, Barkod, IlacAdi, KategoriID, UreticiID, AlisFiyati, SatisFiyati,
         StokMiktari, SonKullanmaTarihi, ReceteTuru, SilenKullanici)
    SELECT IlacID, Barkod, IlacAdi, KategoriID, UreticiID, AlisFiyati, SatisFiyati,
           StokMiktari, SonKullanmaTarihi, ReceteTuru, dbo.fn_AktifKullanici()
    FROM   deleted;

    -- Bağlı fiyat geçmişini temizle, sonra ilacı gerçekten sil
    DELETE FROM dbo.IlacFiyatGecmisi WHERE IlacID IN (SELECT IlacID FROM deleted);
    DELETE FROM dbo.Ilaclar          WHERE IlacID IN (SELECT IlacID FROM deleted);
END
GO

-------------------------------------------------------------------------
-- 3.5 FOR DELETE: Çalışan silindikten SONRA arşive yazılır
--     (Satislar ve Kullanicilar'daki CalisanID otomatik NULL olur)
-------------------------------------------------------------------------
CREATE TRIGGER dbo.trg_Calisanlar_Delete
ON dbo.Calisanlar
FOR DELETE
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.SilinmisCalisanKayitlari
        (CalisanID, TCKimlikNo, Ad, Soyad, GorevID, Telefon, Email, IseGirisTarihi, Maas, SilenKullanici)
    SELECT CalisanID, TCKimlikNo, Ad, Soyad, GorevID, Telefon, Email, IseGirisTarihi, Maas, dbo.fn_AktifKullanici()
    FROM   deleted;
END
GO

-------------------------------------------------------------------------
-- 3.6 INSTEAD OF DELETE: "admin" kullanıcısı asla silinemez
-------------------------------------------------------------------------
CREATE TRIGGER dbo.trg_Kullanicilar_InsteadOfDelete
ON dbo.Kullanicilar
INSTEAD OF DELETE
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM deleted WHERE KullaniciAdi = N'admin')
    BEGIN
        THROW 50004, N'"admin" kullanıcısı silinemez!', 1;
    END

    DELETE FROM dbo.Kullanicilar WHERE KullaniciID IN (SELECT KullaniciID FROM deleted);
END
GO

/* =====================================================================
   BÖLÜM 4: STORED PROCEDURE'LER
   ===================================================================== */

-------------------------------------------------------------------------
-- RAPOR 1: İlaç / stok arama
--   Boş bırakılan parametre filtreye katılmaz. Örnek:
--   EXEC sp_IlacAra @IlacAdi = N'par';
--   EXEC sp_IlacAra @SadeceKritik = 1;
-------------------------------------------------------------------------
CREATE PROCEDURE dbo.sp_IlacAra
    @IlacAdi      NVARCHAR(100) = NULL,
    @Barkod       VARCHAR(13)   = NULL,
    @KategoriID   INT           = NULL,
    @SadeceKritik BIT           = 0
AS
BEGIN
    SET NOCOUNT ON;

    SELECT il.IlacID,
           il.Barkod,
           il.IlacAdi,
           k.KategoriAdi,
           u.FirmaAdi        AS Uretici,
           il.AlisFiyati,
           il.SatisFiyati,
           il.StokMiktari,
           il.KritikStok,
           il.SonKullanmaTarihi,
           il.ReceteTuru,
           CASE WHEN il.StokMiktari = 0              THEN N'Tükendi'
                WHEN il.StokMiktari <= il.KritikStok THEN N'Kritik'
                ELSE N'Yeterli' END AS StokDurumu
    FROM   dbo.Ilaclar     AS il
    JOIN   dbo.Kategoriler AS k ON k.KategoriID = il.KategoriID
    JOIN   dbo.Ureticiler  AS u ON u.UreticiID  = il.UreticiID
    WHERE (NULLIF(@IlacAdi, N'') IS NULL OR il.IlacAdi LIKE N'%' + @IlacAdi + N'%')
      AND (NULLIF(@Barkod, '')   IS NULL OR il.Barkod  LIKE @Barkod + '%')
      AND (@KategoriID IS NULL OR il.KategoriID = @KategoriID)
      AND (@SadeceKritik = 0 OR il.StokMiktari <= il.KritikStok)
    ORDER BY il.IlacAdi;
END
GO

-------------------------------------------------------------------------
-- RAPOR 2: Çalışan arama (Ad'a göre, Soyad'a göre, Ad+Soyad'a göre, Göreve göre)
--   EXEC sp_CalisanAra @Ad = N'ay';
--   EXEC sp_CalisanAra @Ad = N'ahmet', @Soyad = N'yıl';
-------------------------------------------------------------------------
CREATE PROCEDURE dbo.sp_CalisanAra
    @Ad      NVARCHAR(50) = NULL,
    @Soyad   NVARCHAR(50) = NULL,
    @GorevID INT          = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT c.CalisanID,
           c.TCKimlikNo,
           c.Ad,
           c.Soyad,
           g.GorevAdi,
           c.Telefon,
           c.Email,
           c.IseGirisTarihi,
           c.Maas,
           -- Çalışanın yaptığı toplam satış sayısı ve cirosu
           (SELECT COUNT(*)                FROM dbo.Satislar s WHERE s.CalisanID = c.CalisanID) AS SatisSayisi,
           (SELECT ISNULL(SUM(ToplamTutar),0) FROM dbo.Satislar s WHERE s.CalisanID = c.CalisanID) AS ToplamCiro
    FROM   dbo.Calisanlar AS c
    JOIN   dbo.Gorevler   AS g ON g.GorevID = c.GorevID
    WHERE (NULLIF(@Ad, N'')    IS NULL OR c.Ad    LIKE @Ad    + N'%')
      AND (NULLIF(@Soyad, N'') IS NULL OR c.Soyad LIKE @Soyad + N'%')
      AND (@GorevID IS NULL OR c.GorevID = @GorevID)
    ORDER BY c.Ad, c.Soyad;
END
GO

-------------------------------------------------------------------------
-- RAPOR 3: Tarih aralığına göre satışlar (isteğe bağlı çalışan / ödeme türü)
--   EXEC sp_SatisRaporu '2026-11-01', '2026-11-30';
-------------------------------------------------------------------------
CREATE PROCEDURE dbo.sp_SatisRaporu
    @Baslangic DATE,
    @Bitis     DATE,
    @CalisanID INT          = NULL,
    @OdemeTuru NVARCHAR(15) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT s.SatisID,
           s.SatisTarihi,
           ISNULL(c.Ad + N' ' + c.Soyad, N'(Silinmiş çalışan)') AS Personel,
           ISNULL(m.Ad + N' ' + m.Soyad, N'Kayıtsız müşteri')   AS Musteri,
           s.ReceteNo,
           s.OdemeTuru,
           (SELECT COUNT(*)  FROM dbo.SatisDetaylari d WHERE d.SatisID = s.SatisID) AS KalemSayisi,
           (SELECT SUM(Adet) FROM dbo.SatisDetaylari d WHERE d.SatisID = s.SatisID) AS ToplamAdet,
           s.ToplamTutar
    FROM   dbo.Satislar        AS s
    LEFT JOIN dbo.Calisanlar   AS c ON c.CalisanID = s.CalisanID
    LEFT JOIN dbo.Musteriler   AS m ON m.MusteriID = s.MusteriID
    WHERE  s.SatisTarihi >= @Baslangic
      AND  s.SatisTarihi <  DATEADD(DAY, 1, @Bitis)       -- Bitiş günü de dahil
      AND (@CalisanID IS NULL OR s.CalisanID = @CalisanID)
      AND (NULLIF(@OdemeTuru, N'') IS NULL OR s.OdemeTuru = @OdemeTuru)
    ORDER BY s.SatisTarihi DESC;
END
GO

-------------------------------------------------------------------------
-- RAPOR 4: Son kullanma tarihi geçmiş veya yaklaşan ilaçlar
--   EXEC sp_SKTYaklasanIlaclar @GunSayisi = 90;
-------------------------------------------------------------------------
CREATE PROCEDURE dbo.sp_SKTYaklasanIlaclar
    @GunSayisi INT = 90
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Bugun DATE = CAST(GETDATE() AS DATE);

    SELECT il.IlacID,
           il.Barkod,
           il.IlacAdi,
           k.KategoriAdi,
           il.StokMiktari,
           il.SonKullanmaTarihi,
           DATEDIFF(DAY, @Bugun, il.SonKullanmaTarihi) AS KalanGun,
           CASE WHEN il.SonKullanmaTarihi < @Bugun THEN N'Süresi Geçmiş'
                ELSE N'Yaklaşıyor' END AS Durum,
           il.StokMiktari * il.AlisFiyati AS RiskAltindakiTutar   -- İmha edilirse oluşacak zarar
    FROM   dbo.Ilaclar     AS il
    JOIN   dbo.Kategoriler AS k ON k.KategoriID = il.KategoriID
    WHERE  il.SonKullanmaTarihi <= DATEADD(DAY, @GunSayisi, @Bugun)
    ORDER BY il.SonKullanmaTarihi;
END
GO

-------------------------------------------------------------------------
-- RAPOR 5: En çok satan ilaçlar (adet, ciro ve kâr)
--   EXEC sp_EnCokSatanIlaclar '2026-01-01', '2026-12-31', 10;
-------------------------------------------------------------------------
CREATE PROCEDURE dbo.sp_EnCokSatanIlaclar
    @Baslangic DATE,
    @Bitis     DATE,
    @Adet      INT = 10
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (@Adet)
           il.IlacID,
           il.IlacAdi,
           k.KategoriAdi,
           SUM(d.Adet)                                    AS SatilanAdet,
           SUM(d.AraToplam)                               AS Ciro,
           SUM(d.AraToplam) - SUM(d.Adet * il.AlisFiyati) AS TahminiKar
    FROM   dbo.SatisDetaylari AS d
    JOIN   dbo.Satislar       AS s  ON s.SatisID     = d.SatisID
    JOIN   dbo.Ilaclar        AS il ON il.IlacID     = d.IlacID
    JOIN   dbo.Kategoriler    AS k  ON k.KategoriID  = il.KategoriID
    WHERE  s.SatisTarihi >= @Baslangic
      AND  s.SatisTarihi <  DATEADD(DAY, 1, @Bitis)
    GROUP BY il.IlacID, il.IlacAdi, k.KategoriAdi
    ORDER BY SatilanAdet DESC, Ciro DESC;
END
GO

-------------------------------------------------------------------------
-- Yardımcı: Bir satışın kalemlerini getirir (satış detay ekranı için)
-------------------------------------------------------------------------
CREATE PROCEDURE dbo.sp_SatisDetayGetir
    @SatisID INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT d.SatisDetayID, il.Barkod, il.IlacAdi, d.Adet, d.BirimFiyat, d.AraToplam
    FROM   dbo.SatisDetaylari AS d
    JOIN   dbo.Ilaclar        AS il ON il.IlacID = d.IlacID
    WHERE  d.SatisID = @SatisID;
END
GO

-------------------------------------------------------------------------
-- GİRİŞ: Kullanıcı adı + şifre kontrolü
--   Başarılıysa 2 sonuç kümesi döner: (1) kullanıcı bilgisi, (2) yetkileri
--   Başarısızsa ilk küme boş gelir.
-------------------------------------------------------------------------
CREATE PROCEDURE dbo.sp_KullaniciGiris
    @KullaniciAdi NVARCHAR(30),
    @Sifre        NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @KullaniciID INT;

    SELECT @KullaniciID = KullaniciID
    FROM   dbo.Kullanicilar
    WHERE  KullaniciAdi = @KullaniciAdi
      AND  SifreHash    = HASHBYTES('SHA2_256', @Sifre)
      AND  Aktif        = 1;

    IF @KullaniciID IS NOT NULL
        UPDATE dbo.Kullanicilar SET SonGirisTarihi = GETDATE() WHERE KullaniciID = @KullaniciID;

    SELECT k.KullaniciID, k.KullaniciAdi, k.AdminMi, k.CalisanID,
           ISNULL(c.Ad + N' ' + c.Soyad, k.KullaniciAdi) AS AdSoyad
    FROM   dbo.Kullanicilar AS k
    LEFT JOIN dbo.Calisanlar AS c ON c.CalisanID = k.CalisanID
    WHERE  k.KullaniciID = @KullaniciID;

    SELECT Modul, Okuma, Ekleme, Guncelleme, Silme
    FROM   dbo.KullaniciYetkileri
    WHERE  KullaniciID = @KullaniciID;
END
GO

-------------------------------------------------------------------------
-- KULLANICI EKLE / GÜNCELLE (sadece Admin ekranından çağrılır)
--   @KullaniciID NULL ise yeni kayıt açar.
--   @Sifre NULL/boş ise (güncellemede) şifre değiştirilmez.
-------------------------------------------------------------------------
CREATE PROCEDURE dbo.sp_KullaniciKaydet
    @KullaniciID  INT          = NULL,
    @KullaniciAdi NVARCHAR(30),
    @Sifre        NVARCHAR(50) = NULL,
    @CalisanID    INT          = NULL,
    @AdminMi      BIT          = 0,
    @Aktif        BIT          = 1
AS
BEGIN
    SET NOCOUNT ON;

    IF @KullaniciID IS NULL
    BEGIN
        IF NULLIF(@Sifre, N'') IS NULL
            THROW 50005, N'Yeni kullanıcı için şifre zorunludur.', 1;

        INSERT INTO dbo.Kullanicilar (KullaniciAdi, SifreHash, CalisanID, AdminMi, Aktif)
        VALUES (@KullaniciAdi, HASHBYTES('SHA2_256', @Sifre), @CalisanID, @AdminMi, @Aktif);

        SET @KullaniciID = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE dbo.Kullanicilar
        SET    KullaniciAdi = @KullaniciAdi,
               SifreHash    = CASE WHEN NULLIF(@Sifre, N'') IS NULL THEN SifreHash
                                   ELSE HASHBYTES('SHA2_256', @Sifre) END,
               CalisanID    = @CalisanID,
               AdminMi      = @AdminMi,
               Aktif        = @Aktif
        WHERE  KullaniciID  = @KullaniciID;
    END

    SELECT @KullaniciID AS KullaniciID;
END
GO

-------------------------------------------------------------------------
-- YETKİ KAYDET: Bir kullanıcının bir modüldeki yetkisini ekler/günceller
-------------------------------------------------------------------------
CREATE PROCEDURE dbo.sp_YetkiKaydet
    @KullaniciID INT,
    @Modul       NVARCHAR(20),
    @Okuma       BIT,
    @Ekleme      BIT,
    @Guncelleme  BIT,
    @Silme       BIT
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM dbo.KullaniciYetkileri WHERE KullaniciID = @KullaniciID AND Modul = @Modul)
        UPDATE dbo.KullaniciYetkileri
        SET    Okuma = @Okuma, Ekleme = @Ekleme, Guncelleme = @Guncelleme, Silme = @Silme
        WHERE  KullaniciID = @KullaniciID AND Modul = @Modul;
    ELSE
        INSERT INTO dbo.KullaniciYetkileri (KullaniciID, Modul, Okuma, Ekleme, Guncelleme, Silme)
        VALUES (@KullaniciID, @Modul, @Okuma, @Ekleme, @Guncelleme, @Silme);
END
GO

/* =====================================================================
   BÖLÜM 5: ÖRNEK VERİLER
   ===================================================================== */

INSERT INTO dbo.Kategoriler (KategoriAdi, Aciklama) VALUES
 (N'Ağrı Kesici',          N'Analjezik ve ateş düşürücüler'),
 (N'Antibiyotik',          N'Bakteriyel enfeksiyon tedavisi'),
 (N'Vitamin ve Mineral',   N'Takviye edici ürünler'),
 (N'Soğuk Algınlığı',      N'Grip ve nezle ilaçları'),
 (N'Mide ve Sindirim',     N'Antiasit ve mide koruyucular'),
 (N'Kalp ve Tansiyon',     N'Kardiyovasküler ilaçlar'),
 (N'Diyabet',              N'Kan şekerini düzenleyiciler'),
 (N'Dermatoloji',          N'Cilt kremleri ve merhemler'),
 (N'Psikiyatri ve Nöroloji', N'Özel reçeteye tabi ilaçlar');

INSERT INTO dbo.Ureticiler (FirmaAdi, Telefon, Email, Adres) VALUES
 (N'Abdi İbrahim',  '02123660000', 'info@abdiibrahim.com.tr', N'Esenyurt / İstanbul'),
 (N'Bayer Türk',    '02165281000', 'info@bayer.com.tr',       N'Ataşehir / İstanbul'),
 (N'Pfizer',        '02123393000', 'info@pfizer.com.tr',      N'Ortaköy / İstanbul'),
 (N'Sanofi',        '02123392000', 'info@sanofi.com.tr',      N'Levent / İstanbul'),
 (N'Deva Holding',  '02126929292', 'info@deva.com.tr',        N'Küçükçekmece / İstanbul'),
 (N'Nobel İlaç',    '02164649000', 'info@nobel.com.tr',       N'Ümraniye / İstanbul'),
 (N'Novartis',      '02169812000', 'info@novartis.com.tr',    N'Kavacık / İstanbul'),
 (N'GSK',           '02123398000', 'info@gsk.com.tr',         N'Levent / İstanbul');

INSERT INTO dbo.Ilaclar
 (Barkod, IlacAdi, KategoriID, UreticiID, AlisFiyati, SatisFiyati, StokMiktari, KritikStok, SonKullanmaTarihi, ReceteTuru) VALUES
 ('8699514010012', N'Parol 500 mg 20 Tablet',            1, 5,  18.50,  29.90, 150, 20, '2028-05-31', N'Normal'),
 ('8699514010029', N'Arveles 25 mg 20 Tablet',           1, 1,  45.00,  72.50,  80, 15, '2027-09-30', N'Normal'),
 ('8699514010036', N'Majezik 100 mg 15 Tablet',          1, 6,  38.00,  61.00,  60, 15, '2027-03-31', N'Normal'),
 ('8699514010043', N'Aspirin 500 mg 20 Tablet',          1, 2,  22.00,  35.90, 120, 20, '2028-01-31', N'Normal'),
 ('8699514010050', N'Augmentin BID 1000 mg 14 Tablet',   2, 8,  95.00, 152.40,  40, 10, '2027-06-30', N'Normal'),
 ('8699514010067', N'Cipro 500 mg 14 Tablet',            2, 2,  70.00, 112.30,  10, 10, '2027-02-28', N'Normal'),
 ('8699514010074', N'Klamoks BID 1000 mg 10 Tablet',     2, 5,  62.00,  99.80,  35, 10, '2027-08-31', N'Normal'),
 ('8699514010081', N'Supradyn 30 Tablet',                3, 2, 140.00, 219.90,  35, 10, '2027-12-31', N'Normal'),
 ('8699514010098', N'Benexol B12 30 Tablet',             3, 2,  60.00,  98.50,  25, 10, '2027-01-15', N'Normal'),
 ('8699514010104', N'Devit-3 Damla 50.000 IU',           3, 5,  30.00,  48.75,  50, 10, '2026-12-20', N'Normal'),
 ('8699514010111', N'Tylol Hot 20 Saşe',                 4, 6,  55.00,  89.90,  70, 15, '2027-10-31', N'Normal'),
 ('8699514010128', N'Theraflu Forte 10 Saşe',            4, 8,  60.00,  97.40,  15, 10, '2027-09-30', N'Normal'),
 ('8699514010135', N'Rennie 24 Çiğneme Tableti',         5, 2,  40.00,  64.90,  45, 10, '2027-08-31', N'Normal'),
 ('8699514010142', N'Gaviscon Likit 200 ml',             5, 1,  75.00, 120.00,  30,  8, '2026-10-31', N'Normal'),
 ('8699514010159', N'Nexium 40 mg 28 Tablet',            5, 3, 110.00, 176.00,  22,  8, '2028-03-31', N'Normal'),
 ('8699514010166', N'Beloc ZOK 50 mg 30 Tablet',         6, 1,  65.00, 104.20,  30, 10, '2027-11-30', N'Normal'),
 ('8699514010173', N'Coraspin 100 mg 30 Tablet',         6, 2,  25.00,  41.50,  90, 20, '2028-06-30', N'Normal'),
 ('8699514010180', N'Norvasc 5 mg 30 Tablet',            6, 3,  85.00, 136.00,   1, 10, '2027-04-30', N'Normal'),
 ('8699514010197', N'Glucophage 1000 mg 100 Tablet',     7, 1,  90.00, 144.50,  26,  8, '2027-07-31', N'Normal'),
 ('8699514010203', N'Diamicron MR 60 mg 30 Tablet',      7, 4,  80.00, 128.00,   8,  8, '2027-05-31', N'Normal'),
 ('8699514010210', N'Bepanthen Krem 30 g',               8, 2,  70.00, 115.00,  40, 10, '2028-02-28', N'Normal'),
 ('8699514010227', N'Fucidin Krem 15 g',                 8, 7,  55.00,  88.90,  20,  8, '2027-01-31', N'Normal'),
 ('8699514010234', N'Lustral 50 mg 28 Tablet',           9, 3,  95.00, 152.00,  15,  5, '2027-09-30', N'Normal'),
 ('8699514010241', N'Xanax 0.5 mg 30 Tablet',            9, 3,  48.00,  77.00,  12,  5, '2027-06-30', N'Yeşil'),
 ('8699514010258', N'Ritalin 10 mg 30 Tablet',           9, 7, 120.00, 192.00,  10,  5, '2027-06-30', N'Kırmızı');

INSERT INTO dbo.Gorevler (GorevAdi, Aciklama) VALUES
 (N'Mesul Eczacı',      N'Eczanenin sorumlu müdürü'),
 (N'Eczacı',            N'Reçete karşılama ve danışmanlık'),
 (N'Eczane Teknisyeni', N'Satış, stok ve depo işleri'),
 (N'Stajyer',           N'Eczacılık fakültesi stajyeri');

INSERT INTO dbo.Calisanlar
 (TCKimlikNo, Ad, Soyad, Cinsiyet, DogumTarihi, GorevID, Telefon, Email, Adres, IseGirisTarihi, Maas) VALUES
 ('23456789012', N'Ahmet',  N'Yılmaz', N'E', '1978-04-12', 1, '05321112233', 'ahmet.yilmaz@eczane.com', N'Çankaya / Ankara',   '2015-03-01', 85000),
 ('34567890124', N'Ayşe',   N'Demir',  N'K', '1990-09-23', 2, '05332223344', 'ayse.demir@eczane.com',   N'Keçiören / Ankara',  '2019-06-15', 62000),
 ('45678901236', N'Mehmet', N'Kaya',   N'E', '1995-01-30', 3, '05343334455', 'mehmet.kaya@eczane.com',  N'Yenimahalle / Ankara','2021-02-01', 38000),
 ('56789012348', N'Zeynep', N'Çelik',  N'K', '1998-07-08', 3, '05354445566', 'zeynep.celik@eczane.com', N'Etimesgut / Ankara', '2023-09-01', 36000),
 ('67890123450', N'Emre',   N'Şahin',  N'E', '2003-11-19', 4, '05365556677', 'emre.sahin@eczane.com',   N'Mamak / Ankara',     '2026-07-01', 22104),
 ('78901234562', N'Elif',   N'Arslan', N'K', '1992-03-05', 2, '05376667788', 'elif.arslan@eczane.com',  N'Çankaya / Ankara',   '2022-01-10', 60000);

INSERT INTO dbo.Musteriler (TCKimlikNo, Ad, Soyad, Telefon, SosyalGuvence) VALUES
 ('11223344556', N'Hasan',  N'Öztürk',  '05411234567', N'SGK'),
 ('22334455667', N'Fatma',  N'Koç',     '05422345678', N'SGK'),
 ('33445566778', N'Ali',    N'Aydın',   '05433456789', N'Özel Sigorta'),
 ('44556677889', N'Merve',  N'Yıldız',  '05444567890', N'SGK'),
 (NULL,          N'Can',    N'Erdem',   '05455678901', N'Yok'),
 ('55667788990', N'Hülya',  N'Kurt',    '05466789012', N'SGK'),
 ('66778899001', N'Burak',  N'Polat',   '05477890123', N'Özel Sigorta'),
 (NULL,          N'Selin',  N'Aksoy',   NULL,          N'Yok');

-- Satış fişleri (başlıklar). ToplamTutar trigger tarafından hesaplanacak.
INSERT INTO dbo.Satislar (SatisTarihi, CalisanID, MusteriID, ReceteNo, OdemeTuru) VALUES
 ('2026-09-03 10:15', 2, 1,    N'1A2B3C4D', N'SGK'),          -- 1
 ('2026-09-10 14:40', 3, NULL, NULL,        N'Nakit'),        -- 2
 ('2026-09-18 09:05', 1, 2,    N'2B3C4D5E', N'SGK'),          -- 3
 ('2026-09-25 17:30', 4, 5,    NULL,        N'Kredi Kartı'),  -- 4
 ('2026-10-02 11:20', 2, 4,    N'3C4D5E6F', N'SGK'),          -- 5
 ('2026-10-08 16:45', 6, NULL, NULL,        N'Nakit'),        -- 6
 ('2026-10-15 13:10', 3, 3,    NULL,        N'Kredi Kartı'),  -- 7
 ('2026-10-22 10:00', 1, 6,    N'4D5E6F7G', N'SGK'),          -- 8
 ('2026-10-29 18:15', 5, 8,    NULL,        N'Nakit'),        -- 9
 ('2026-11-04 09:50', 2, 7,    N'5E6F7G8H', N'Kredi Kartı'),  -- 10
 ('2026-11-10 15:25', 4, NULL, NULL,        N'Nakit'),        -- 11
 ('2026-11-14 12:35', 6, 1,    N'6F7G8H9J', N'SGK'),          -- 12
 ('2026-11-18 10:40', 3, 2,    NULL,        N'Nakit'),        -- 13
 ('2026-11-21 17:05', 2, 4,    N'7G8H9J0K', N'SGK'),          -- 14
 ('2026-11-24 11:55', 1, NULL, NULL,        N'Kredi Kartı'),  -- 15
 ('2026-11-25 14:20', 6, 6,    N'8H9J0K1L', N'SGK');          -- 16

-- Satış kalemleri. Birim fiyat ilacın güncel satış fiyatından alınır.
-- Bu INSERT, trg_SatisDetaylari_Insert trigger'ını çalıştırır:
-- stoklar düşer ve fiş toplamları otomatik hesaplanır.
DECLARE @Kalemler TABLE (SatisID INT, IlacID INT, Adet INT);
INSERT INTO @Kalemler VALUES
 (1, 5, 1), (1, 1, 2),
 (2, 4, 1), (2, 11, 2),
 (3, 16, 1), (3, 17, 2),
 (4, 1, 3), (4, 13, 1), (4, 21, 1),
 (5, 19, 2), (5, 20, 1),
 (6, 8, 1), (6, 9, 1),
 (7, 2, 2), (7, 11, 1),
 (8, 18, 1), (8, 17, 1), (8, 15, 1),
 (9, 1, 1), (9, 12, 2),
 (10, 23, 1), (10, 3, 1),
 (11, 11, 3), (11, 4, 2),
 (12, 5, 1), (12, 7, 1), (12, 1, 2),
 (13, 22, 1), (13, 21, 1),
 (14, 24, 1), (14, 6, 1),
 (15, 1, 4), (15, 12, 1), (15, 8, 1),
 (16, 25, 1), (16, 19, 1);

INSERT INTO dbo.SatisDetaylari (SatisID, IlacID, Adet, BirimFiyat)
SELECT k.SatisID, k.IlacID, k.Adet, il.SatisFiyati
FROM   @Kalemler AS k
JOIN   dbo.Ilaclar AS il ON il.IlacID = k.IlacID;
GO

-- Kullanıcılar (şifreler SHA-256 ile özetlenir)
--   admin  / admin123  -> her şeye yetkili
--   ayse   / 1234      -> eczacı
--   mehmet / 1234      -> teknisyen (kısıtlı yetki)
EXEC dbo.sp_KullaniciKaydet @KullaniciAdi = N'admin',  @Sifre = N'admin123', @CalisanID = 1, @AdminMi = 1;
EXEC dbo.sp_KullaniciKaydet @KullaniciAdi = N'ayse',   @Sifre = N'1234',     @CalisanID = 2;
EXEC dbo.sp_KullaniciKaydet @KullaniciAdi = N'mehmet', @Sifre = N'1234',     @CalisanID = 3;
GO

-- Yetkiler                         KullID Modul           Oku Ekle Gün Sil
-- admin: tüm modüllerde tam yetki
INSERT INTO dbo.KullaniciYetkileri (KullaniciID, Modul, Okuma, Ekleme, Guncelleme, Silme)
SELECT 1, m.Modul, 1, 1, 1, 1
FROM (VALUES (N'Ilaclar'), (N'Satislar'), (N'Calisanlar'), (N'Musteriler'), (N'Tanimlar'), (N'Raporlar')) AS m(Modul);

-- ayse (eczacı): çalışanları sadece görür, diğerlerinde silme hariç her şey
EXEC dbo.sp_YetkiKaydet 2, N'Ilaclar',    1, 1, 1, 0;
EXEC dbo.sp_YetkiKaydet 2, N'Satislar',   1, 1, 1, 1;
EXEC dbo.sp_YetkiKaydet 2, N'Calisanlar', 1, 0, 0, 0;
EXEC dbo.sp_YetkiKaydet 2, N'Musteriler', 1, 1, 1, 0;
EXEC dbo.sp_YetkiKaydet 2, N'Tanimlar',   1, 1, 1, 0;
EXEC dbo.sp_YetkiKaydet 2, N'Raporlar',   1, 0, 0, 0;

-- mehmet (teknisyen): ilaçları görür, satış yapar, müşteri ekler
EXEC dbo.sp_YetkiKaydet 3, N'Ilaclar',    1, 0, 0, 0;
EXEC dbo.sp_YetkiKaydet 3, N'Satislar',   1, 1, 0, 0;
EXEC dbo.sp_YetkiKaydet 3, N'Musteriler', 1, 1, 0, 0;
GO

-- Fiyat değişikliği örneği (trg_Ilaclar_Update trigger'ını tetikler)
EXEC sp_set_session_context N'KullaniciAdi', N'admin';
UPDATE dbo.Ilaclar SET SatisFiyati = 31.50 WHERE Barkod = '8699514010012';   -- Parol zam
UPDATE dbo.Ilaclar SET SatisFiyati = 75.90 WHERE Barkod = '8699514010029';   -- Arveles zam
GO

PRINT N'EczaneDB başarıyla oluşturuldu.';
GO

/* =====================================================================
   SUNUMDA GÖSTERİLEBİLECEK TEST KOMUTLARI
   (Seçip F5 ile tek tek çalıştırabilirsiniz)
   ---------------------------------------------------------------------
   -- Trigger 3.1: Stoktan fazla satış -> hata verir
   INSERT INTO SatisDetaylari (SatisID, IlacID, Adet, BirimFiyat) VALUES (2, 25, 999, 192);

   -- Trigger 3.1: Tarihi geçmiş ilaç (Gaviscon) satışı -> hata verir
   INSERT INTO SatisDetaylari (SatisID, IlacID, Adet, BirimFiyat) VALUES (2, 14, 1, 120);

   -- Trigger 3.2: Satış iptali -> stok geri artar
   SELECT StokMiktari FROM Ilaclar WHERE IlacID = 1;
   DELETE FROM Satislar WHERE SatisID = 15;
   SELECT StokMiktari FROM Ilaclar WHERE IlacID = 1;

   -- Trigger 3.4: Satışı olan ilaç silinemez / satışı olmayan arşive gider
   DELETE FROM Ilaclar WHERE IlacID = 1;     -- hata
   DELETE FROM Ilaclar WHERE IlacID = 14;    -- başarılı
   SELECT * FROM SilinmisIlacKayitlari;

   -- Trigger 3.5: Çalışan silme -> arşive gider, satışlarındaki CalisanID NULL olur
   DELETE FROM Calisanlar WHERE CalisanID = 5;
   SELECT * FROM SilinmisCalisanKayitlari;

   -- Trigger 3.6: admin silinemez
   DELETE FROM Kullanicilar WHERE KullaniciAdi = 'admin';

   -- Raporlar
   EXEC sp_IlacAra @IlacAdi = N'par';
   EXEC sp_CalisanAra @Ad = N'A';
   EXEC sp_SatisRaporu '2026-11-01', '2026-11-30';
   EXEC sp_SKTYaklasanIlaclar 90;
   EXEC sp_EnCokSatanIlaclar '2026-01-01', '2026-12-31', 5;
   EXEC sp_KullaniciGiris N'admin', N'admin123';
   ===================================================================== */
