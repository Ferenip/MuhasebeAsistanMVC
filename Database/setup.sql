-- ============================================================================
-- MuhasebeAsistanMVC — SQL Server Veritabanı Kurulum ve Başlangıç (Seed) Betiği
-- ============================================================================
-- Kullanım: SSMS üzerinde bu dosyayı açıp doğrudan Execute (F5) ile çalıştırın.
-- Uygulama ilk çalıştığında (dotnet run), DatabaseInitializer sınıfı demo
-- hesapların PENDING_HASH şifrelerini otomatik olarak PBKDF2 + Salt ile hashler.
-- ============================================================================

IF DB_ID(N'MuhasebeAsistandb') IS NULL
BEGIN
    CREATE DATABASE [MuhasebeAsistandb];
END
GO

USE [MuhasebeAsistandb];
GO

-- ==================== 1. TABLOLAR ====================

SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[AsistanGecmisi](
	[GecmisId] [int] IDENTITY(1,1) NOT NULL,
	[KullaniciId] [int] NOT NULL,
	[Soru] [nvarchar](500) NOT NULL,
	[Cevap] [nvarchar](max) NOT NULL,
	[Tarih] [datetime2](7) NOT NULL,
	[SohbetId] [int] NULL,
PRIMARY KEY CLUSTERED 
(
	[GecmisId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[AsistanSohbetler](
	[SohbetId] [int] IDENTITY(1,1) NOT NULL,
	[KullaniciId] [int] NOT NULL,
	[Baslik] [nvarchar](150) NOT NULL,
	[OlusturmaTarihi] [datetime] NOT NULL,
	[SonMesajTarihi] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[SohbetId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[CariHesaplar](
	[CariId] [int] IDENTITY(1,1) NOT NULL,
	[KullaniciId] [int] NOT NULL,
	[CariAdi] [nvarchar](150) NOT NULL,
	[CariTuru] [nvarchar](20) NOT NULL,
	[Telefon] [nvarchar](20) NULL,
	[Eposta] [nvarchar](120) NULL,
	[Adres] [nvarchar](300) NULL,
	[OlusturmaTarihi] [datetime2](7) NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[CariId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [UQ_CariHesaplar_Kullanici_Ad] UNIQUE NONCLUSTERED 
(
	[KullaniciId] ASC,
	[CariAdi] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[DogrulamaKodlari](
	[KodId] [int] IDENTITY(1,1) NOT NULL,
	[KullaniciId] [int] NOT NULL,
	[Kod] [nvarchar](64) NOT NULL,
	[Amac] [nvarchar](30) NOT NULL,
	[OlusturmaTarihi] [datetime2](7) NOT NULL,
	[BitisTarihi] [datetime2](7) NOT NULL,
	[KullanildiMi] [bit] NOT NULL,
	[HataliDenemeSayisi] [int] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[KodId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[FinansalIslemler](
	[IslemId] [int] IDENTITY(1,1) NOT NULL,
	[KullaniciId] [int] NOT NULL,
	[KategoriId] [int] NOT NULL,
	[CariId] [int] NULL,
	[IslemTuru] [nvarchar](10) NOT NULL,
	[Tutar] [decimal](18, 2) NOT NULL,
	[IslemTarihi] [date] NOT NULL,
	[FaturaNo] [nvarchar](50) NULL,
	[Aciklama] [nvarchar](300) NULL,
	[OlusturmaTarihi] [datetime2](7) NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[IslemId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Kategoriler](
	[KategoriId] [int] IDENTITY(1,1) NOT NULL,
	[KategoriAdi] [nvarchar](100) NOT NULL,
	[Tur] [nvarchar](10) NOT NULL,
	[AktifMi] [bit] NOT NULL,
	[OlusturmaTarihi] [datetime2](7) NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[KategoriId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [UQ_Kategoriler_Ad_Tur] UNIQUE NONCLUSTERED 
(
	[KategoriAdi] ASC,
	[Tur] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Kullanicilar](
	[KullaniciId] [int] IDENTITY(1,1) NOT NULL,
	[RolId] [int] NOT NULL,
	[AdSoyad] [nvarchar](100) NOT NULL,
	[IsletmeAdi] [nvarchar](150) NOT NULL,
	[KullaniciAdi] [nvarchar](50) NOT NULL,
	[Eposta] [nvarchar](120) NOT NULL,
	[Telefon] [nvarchar](20) NOT NULL,
	[SifreHash] [nvarchar](500) NOT NULL,
	[AktifMi] [bit] NOT NULL,
	[OlusturmaTarihi] [datetime2](7) NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[KullaniciId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[Eposta] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[KullaniciAdi] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[OdemeHatirlaticilar](
	[HatirlaticiId] [int] IDENTITY(1,1) NOT NULL,
	[KullaniciId] [int] NOT NULL,
	[CariId] [int] NULL,
	[Baslik] [nvarchar](150) NOT NULL,
	[Tutar] [decimal](18, 2) NOT NULL,
	[SonOdemeTarihi] [date] NOT NULL,
	[KacGunOnceBildir] [int] NOT NULL,
	[OdendiMi] [bit] NOT NULL,
	[MailGonderildiMi] [bit] NOT NULL,
	[Aciklama] [nvarchar](300) NULL,
	[OlusturmaTarihi] [datetime2](7) NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[HatirlaticiId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Roller](
	[RolId] [int] IDENTITY(1,1) NOT NULL,
	[RolAdi] [nvarchar](50) NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[RolId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[RolAdi] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

-- ==================== 2. VARSAYILAN DEĞERLER (DEFAULT) ====================

ALTER TABLE [dbo].[AsistanGecmisi] ADD DEFAULT (getdate()) FOR [Tarih]
GO
ALTER TABLE [dbo].[AsistanSohbetler] ADD DEFAULT (getdate()) FOR [OlusturmaTarihi]
GO
ALTER TABLE [dbo].[AsistanSohbetler] ADD DEFAULT (getdate()) FOR [SonMesajTarihi]
GO
ALTER TABLE [dbo].[CariHesaplar] ADD DEFAULT (getdate()) FOR [OlusturmaTarihi]
GO
ALTER TABLE [dbo].[DogrulamaKodlari] ADD DEFAULT (getdate()) FOR [OlusturmaTarihi]
GO
ALTER TABLE [dbo].[DogrulamaKodlari] ADD DEFAULT ((0)) FOR [KullanildiMi]
GO
ALTER TABLE [dbo].[DogrulamaKodlari] ADD DEFAULT ((0)) FOR [HataliDenemeSayisi]
GO
ALTER TABLE [dbo].[FinansalIslemler] ADD DEFAULT (getdate()) FOR [OlusturmaTarihi]
GO
ALTER TABLE [dbo].[Kategoriler] ADD DEFAULT ((1)) FOR [AktifMi]
GO
ALTER TABLE [dbo].[Kategoriler] ADD DEFAULT (getdate()) FOR [OlusturmaTarihi]
GO
ALTER TABLE [dbo].[Kullanicilar] ADD DEFAULT ((1)) FOR [AktifMi]
GO
ALTER TABLE [dbo].[Kullanicilar] ADD DEFAULT (getdate()) FOR [OlusturmaTarihi]
GO
ALTER TABLE [dbo].[OdemeHatirlaticilar] ADD DEFAULT ((3)) FOR [KacGunOnceBildir]
GO
ALTER TABLE [dbo].[OdemeHatirlaticilar] ADD DEFAULT ((0)) FOR [OdendiMi]
GO
ALTER TABLE [dbo].[OdemeHatirlaticilar] ADD DEFAULT ((0)) FOR [MailGonderildiMi]
GO
ALTER TABLE [dbo].[OdemeHatirlaticilar] ADD DEFAULT (getdate()) FOR [OlusturmaTarihi]
GO

-- ==================== 3. İLİŞKİLER (FOREIGN KEYS) & KISITLAR (CHECK) ====================

ALTER TABLE [dbo].[AsistanGecmisi] WITH CHECK ADD CONSTRAINT [FK_AsistanGecmisi_AsistanSohbetler] FOREIGN KEY([SohbetId])
REFERENCES [dbo].[AsistanSohbetler] ([SohbetId])
GO
ALTER TABLE [dbo].[AsistanGecmisi] CHECK CONSTRAINT [FK_AsistanGecmisi_AsistanSohbetler]
GO
ALTER TABLE [dbo].[AsistanGecmisi] WITH CHECK ADD CONSTRAINT [FK_AsistanGecmisi_Kullanicilar] FOREIGN KEY([KullaniciId])
REFERENCES [dbo].[Kullanicilar] ([KullaniciId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[AsistanGecmisi] CHECK CONSTRAINT [FK_AsistanGecmisi_Kullanicilar]
GO
ALTER TABLE [dbo].[AsistanSohbetler] WITH CHECK ADD CONSTRAINT [FK_AsistanSohbetler_Kullanicilar] FOREIGN KEY([KullaniciId])
REFERENCES [dbo].[Kullanicilar] ([KullaniciId])
GO
ALTER TABLE [dbo].[AsistanSohbetler] CHECK CONSTRAINT [FK_AsistanSohbetler_Kullanicilar]
GO
ALTER TABLE [dbo].[CariHesaplar] WITH CHECK ADD CONSTRAINT [FK_CariHesaplar_Kullanicilar] FOREIGN KEY([KullaniciId])
REFERENCES [dbo].[Kullanicilar] ([KullaniciId])
GO
ALTER TABLE [dbo].[CariHesaplar] CHECK CONSTRAINT [FK_CariHesaplar_Kullanicilar]
GO
ALTER TABLE [dbo].[DogrulamaKodlari] WITH CHECK ADD CONSTRAINT [FK_DogrulamaKodlari_Kullanicilar] FOREIGN KEY([KullaniciId])
REFERENCES [dbo].[Kullanicilar] ([KullaniciId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[DogrulamaKodlari] CHECK CONSTRAINT [FK_DogrulamaKodlari_Kullanicilar]
GO
ALTER TABLE [dbo].[FinansalIslemler] WITH CHECK ADD CONSTRAINT [FK_FinansalIslemler_CariHesaplar] FOREIGN KEY([CariId])
REFERENCES [dbo].[CariHesaplar] ([CariId])
GO
ALTER TABLE [dbo].[FinansalIslemler] CHECK CONSTRAINT [FK_FinansalIslemler_CariHesaplar]
GO
ALTER TABLE [dbo].[FinansalIslemler] WITH CHECK ADD CONSTRAINT [FK_FinansalIslemler_Kategoriler] FOREIGN KEY([KategoriId])
REFERENCES [dbo].[Kategoriler] ([KategoriId])
GO
ALTER TABLE [dbo].[FinansalIslemler] CHECK CONSTRAINT [FK_FinansalIslemler_Kategoriler]
GO
ALTER TABLE [dbo].[FinansalIslemler] WITH CHECK ADD CONSTRAINT [FK_FinansalIslemler_Kullanicilar] FOREIGN KEY([KullaniciId])
REFERENCES [dbo].[Kullanicilar] ([KullaniciId])
GO
ALTER TABLE [dbo].[FinansalIslemler] CHECK CONSTRAINT [FK_FinansalIslemler_Kullanicilar]
GO
ALTER TABLE [dbo].[Kullanicilar] WITH CHECK ADD CONSTRAINT [FK_Kullanicilar_Roller] FOREIGN KEY([RolId])
REFERENCES [dbo].[Roller] ([RolId])
GO
ALTER TABLE [dbo].[Kullanicilar] CHECK CONSTRAINT [FK_Kullanicilar_Roller]
GO
ALTER TABLE [dbo].[OdemeHatirlaticilar] WITH CHECK ADD CONSTRAINT [FK_OdemeHatirlaticilar_CariHesaplar] FOREIGN KEY([CariId])
REFERENCES [dbo].[CariHesaplar] ([CariId])
GO
ALTER TABLE [dbo].[OdemeHatirlaticilar] CHECK CONSTRAINT [FK_OdemeHatirlaticilar_CariHesaplar]
GO
ALTER TABLE [dbo].[OdemeHatirlaticilar] WITH CHECK ADD CONSTRAINT [FK_OdemeHatirlaticilar_Kullanicilar] FOREIGN KEY([KullaniciId])
REFERENCES [dbo].[Kullanicilar] ([KullaniciId])
GO
ALTER TABLE [dbo].[OdemeHatirlaticilar] CHECK CONSTRAINT [FK_OdemeHatirlaticilar_Kullanicilar]
GO

ALTER TABLE [dbo].[CariHesaplar] WITH CHECK ADD CHECK (([CariTuru]='Tedarikci' OR [CariTuru]='Musteri'))
GO
ALTER TABLE [dbo].[DogrulamaKodlari] WITH CHECK ADD CHECK (([Amac]='SifreKurtarma' OR [Amac]='SifreDegistirme'))
GO
ALTER TABLE [dbo].[FinansalIslemler] WITH CHECK ADD CHECK (([IslemTuru]='Gider' OR [IslemTuru]='Gelir'))
GO
ALTER TABLE [dbo].[FinansalIslemler] WITH CHECK ADD CHECK (([Tutar]>(0)))
GO
ALTER TABLE [dbo].[Kategoriler] WITH CHECK ADD CHECK (([Tur]='Gider' OR [Tur]='Gelir'))
GO
ALTER TABLE [dbo].[OdemeHatirlaticilar] WITH CHECK ADD CHECK (([KacGunOnceBildir]>=(0) AND [KacGunOnceBildir]<=(30)))
GO
ALTER TABLE [dbo].[OdemeHatirlaticilar] WITH CHECK ADD CHECK (([Tutar]>(0)))
GO

-- ==================== 4. BAŞLANGIÇ VERİLERİ (SEED DATA) ====================

-- Roller
IF NOT EXISTS (SELECT 1 FROM [dbo].[Roller] WHERE [RolAdi] = N'Admin')
    INSERT INTO [dbo].[Roller] ([RolAdi]) VALUES (N'Admin');

IF NOT EXISTS (SELECT 1 FROM [dbo].[Roller] WHERE [RolAdi] = N'Kullanici')
    INSERT INTO [dbo].[Roller] ([RolAdi]) VALUES (N'Kullanici');
GO

-- Ortak Gelir / Gider Kategorileri
INSERT INTO [dbo].[Kategoriler] ([KategoriAdi], [Tur], [AktifMi])
SELECT v.[KategoriAdi], v.[Tur], 1
FROM (VALUES
    (N'Satış Geliri',          N'Gelir'),
    (N'Hizmet Geliri',         N'Gelir'),
    (N'Diğer Gelirler',        N'Gelir'),
    (N'Malzeme ve Stok Alımı', N'Gider'),
    (N'Kira Gideri',           N'Gider'),
    (N'Personel Maaşları',     N'Gider'),
    (N'Fatura ve Abonelikler', N'Gider'),
    (N'Vergi ve SGK Ödemeleri',N'Gider'),
    (N'Ulaşım ve Lojistik',    N'Gider'),
    (N'Ofis ve Genel Giderler',N'Gider')
) AS v([KategoriAdi], [Tur])
WHERE NOT EXISTS (
    SELECT 1 FROM [dbo].[Kategoriler] k
    WHERE k.[KategoriAdi] = v.[KategoriAdi] AND k.[Tur] = v.[Tur]
);
GO

-- Demo Hesaplar (DatabaseInitializer ilk açılışta PENDING_HASH şifrelerini PBKDF2 + Salt ile hashler)
-- admin -> Admin123!
-- ahmet -> Ahmet123!
DECLARE @AdminRolId INT = (SELECT [RolId] FROM [dbo].[Roller] WHERE [RolAdi] = N'Admin');
DECLARE @KullaniciRolId INT = (SELECT [RolId] FROM [dbo].[Roller] WHERE [RolAdi] = N'Kullanici');

IF NOT EXISTS (SELECT 1 FROM [dbo].[Kullanicilar] WHERE [KullaniciAdi] = N'admin')
BEGIN
    INSERT INTO [dbo].[Kullanicilar] ([RolId], [AdSoyad], [IsletmeAdi], [KullaniciAdi], [Eposta], [Telefon], [SifreHash], [AktifMi])
    VALUES (@AdminRolId, N'Sistem Yöneticisi', N'MuhasebeAsistan Yönetim', N'admin', N'admin@muhasebeasistan.local', N'05550000001', N'PENDING_HASH', 1);
END

IF NOT EXISTS (SELECT 1 FROM [dbo].[Kullanicilar] WHERE [KullaniciAdi] = N'ahmet')
BEGIN
    INSERT INTO [dbo].[Kullanicilar] ([RolId], [AdSoyad], [IsletmeAdi], [KullaniciAdi], [Eposta], [Telefon], [SifreHash], [AktifMi])
    VALUES (@KullaniciRolId, N'Ahmet Yılmaz', N'Yılmaz Ticaret Ltd.', N'ahmet', N'ahmet@muhasebeasistan.local', N'05550000002', N'PENDING_HASH', 1);
END
GO
