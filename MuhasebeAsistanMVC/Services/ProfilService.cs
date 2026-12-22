using System.Globalization;
using MuhasebeAsistanMVC.Common;
using MuhasebeAsistanMVC.Repositories;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Services
{
    /// <summary>
    /// <see cref="IProfilService"/> uygulaması.
    /// Profil özet kartları, son 7 gün / 6 hafta / 6 ay kazanç serileri, bilgi güncelleme ve
    /// iki adımlı (e-posta kodlu) şifre değiştirme kurallarını yönetir.
    /// </summary>
    public class ProfilService : IProfilService
    {
        private const string SifreDegistirmeAmaci = "SifreDegistirme";

        private readonly IProfilRepository _profilRepo;
        private readonly IKullaniciRepository _kullaniciRepo;
        private readonly IDogrulamaKoduService _kodService;
        private readonly ISifrePolitikasiService _sifreService;
        private readonly IAuthService _authService;

        public ProfilService(
            IProfilRepository profilRepo,
            IKullaniciRepository kullaniciRepo,
            IDogrulamaKoduService kodService,
            ISifrePolitikasiService sifreService,
            IAuthService authService)
        {
            _profilRepo = profilRepo;
            _kullaniciRepo = kullaniciRepo;
            _kodService = kodService;
            _sifreService = sifreService;
            _authService = authService;
        }

        /// <inheritdoc />
        public async Task<ProfilSayfaViewModel?> ProfilSayfasiGetirAsync(int kullaniciId)
        {
            // 1) Profil bilgileri
            var bilgi = await _profilRepo.ProfilBilgisiGetirAsync(kullaniciId);
            if (bilgi == null)
                return null;

            // 2) Tüm zamanlar genel kazanç ve işlem adedi
            var genel = await _profilRepo.GenelFinansOzetiGetirAsync(kullaniciId);

            // 3) Günlük / haftalık / aylık seriler için gereken en eski başlangıç tarihini hesapla (tek sorgu)
            var bugun = DateTime.Today;
            var haftaBasi = HaftaBasiGetir(bugun);
            var ayBasi = new DateTime(bugun.Year, bugun.Month, 1);

            var altiAyBas = ayBasi.AddMonths(-5);
            var altiHaftaBas = haftaBasi.AddDays(-35);
            var sorguBaslangic = altiAyBas < altiHaftaBas ? altiAyBas : altiHaftaBas;

            var hareketler = await _profilRepo.DonemHareketleriniGetirAsync(kullaniciId, sorguBaslangic);

            var vm = new ProfilSayfaViewModel
            {
                Bilgi = bilgi,
                MaskeliEposta = EpostaMaskele(bilgi.Eposta),
                ToplamGelir = genel.ToplamGelir,
                ToplamGider = genel.ToplamGider,
                ToplamIslemSayisi = genel.ToplamIslemSayisi
            };

            // Bugün / Bu Hafta / Bu Ay özet kartları
            foreach (var h in hareketler)
            {
                bool gelir = h.IslemTuru == "Gelir";
                if (h.Tarih == bugun)
                {
                    if (gelir) vm.BugunGelir += h.Tutar; else vm.BugunGider += h.Tutar;
                }
                if (h.Tarih >= haftaBasi && h.Tarih <= bugun)
                {
                    if (gelir) vm.BuHaftaGelir += h.Tutar; else vm.BuHaftaGider += h.Tutar;
                }
                if (h.Tarih >= ayBasi && h.Tarih <= bugun)
                {
                    if (gelir) vm.BuAyGelir += h.Tutar; else vm.BuAyGider += h.Tutar;
                }
            }

            var tr = new CultureInfo("tr-TR");

            // Günlük seri (son 7 gün)
            for (int i = 6; i >= 0; i--)
            {
                var gun = bugun.AddDays(-i);
                var gunKayitlari = hareketler.Where(x => x.Tarih == gun);
                vm.GunlukSeri.Add(new DonemKazancSatirViewModel
                {
                    Etiket = gun.ToString("dd MMM (ddd)", tr),
                    Gelir = gunKayitlari.Where(x => x.IslemTuru == "Gelir").Sum(x => x.Tutar),
                    Gider = gunKayitlari.Where(x => x.IslemTuru == "Gider").Sum(x => x.Tutar)
                });
            }

            // Haftalık seri (son 6 hafta — Pazartesi-Pazar)
            for (int i = 5; i >= 0; i--)
            {
                var bas = haftaBasi.AddDays(-7 * i);
                var bit = bas.AddDays(6);
                var haftaKayitlari = hareketler.Where(x => x.Tarih >= bas && x.Tarih <= bit);
                vm.HaftalikSeri.Add(new DonemKazancSatirViewModel
                {
                    Etiket = $"{bas.ToString("dd MMM", tr)} - {bit.ToString("dd MMM", tr)}",
                    Gelir = haftaKayitlari.Where(x => x.IslemTuru == "Gelir").Sum(x => x.Tutar),
                    Gider = haftaKayitlari.Where(x => x.IslemTuru == "Gider").Sum(x => x.Tutar)
                });
            }

            // Aylık seri (son 6 ay)
            for (int i = 5; i >= 0; i--)
            {
                var ay = ayBasi.AddMonths(-i);
                var ayKayitlari = hareketler.Where(x => x.Tarih.Year == ay.Year && x.Tarih.Month == ay.Month);
                vm.AylikSeri.Add(new DonemKazancSatirViewModel
                {
                    Etiket = ay.ToString("MMM yyyy", tr),
                    Gelir = ayKayitlari.Where(x => x.IslemTuru == "Gelir").Sum(x => x.Tutar),
                    Gider = ayKayitlari.Where(x => x.IslemTuru == "Gider").Sum(x => x.Tutar)
                });
            }

            return vm;
        }

        /// <inheritdoc />
        public async Task<ProfilBilgiGuncelleSonucu> BilgileriGuncelleAsync(
            int kullaniciId,
            string kullaniciAdi,
            string rolAdi,
            ProfilBilgiViewModel model)
        {
            string yeniEposta = model.Eposta.Trim().ToLowerInvariant();

            // Başka bir hesaba ait e-posta ile çakışma kontrolü (kendi kaydı hariç)
            if (await _kullaniciRepo.EpostaVarMiAsync(yeniEposta, haricKullaniciId: kullaniciId))
            {
                return new ProfilBilgiGuncelleSonucu(
                    false,
                    "Bu e-posta adresi başka bir hesap tarafından kullanılıyor.",
                    HataAlani: "Bilgi.Eposta");
            }

            string temizAdSoyad = model.AdSoyad.Trim();
            string temizIsletmeAdi = model.IsletmeAdi.Trim();
            string temizTelefon = model.Telefon.Trim();

            await _kullaniciRepo.ProfilBilgileriniGuncelleAsync(
                kullaniciId,
                temizAdSoyad,
                temizIsletmeAdi,
                yeniEposta,
                temizTelefon);

            // Ad/işletme/e-posta değiştiği için oturum çerezindeki claim'lerin yenilenmesi gerekir
            var yeniPrincipal = _authService.ClaimsPrincipalOlustur(
                kullaniciId,
                kullaniciAdi,
                yeniEposta,
                rolAdi,
                temizAdSoyad,
                temizIsletmeAdi);

            return new ProfilBilgiGuncelleSonucu(true, "Profil bilgileriniz güncellendi.", yeniPrincipal);
        }

        /// <inheritdoc />
        public async Task<ProfilSifreSayfaViewModel?> SifreDegistirSayfasiGetirAsync(int kullaniciId)
        {
            string? eposta = await _kullaniciRepo.EpostaGetirAsync(kullaniciId);
            if (eposta == null)
                return null;

            return new ProfilSifreSayfaViewModel
            {
                MaskeliEposta = EpostaMaskele(eposta)
            };
        }

        /// <inheritdoc />
        public async Task<string> MaskeliEpostaGetirAsync(int kullaniciId)
        {
            string? eposta = await _kullaniciRepo.EpostaGetirAsync(kullaniciId);
            return EpostaMaskele(eposta ?? string.Empty);
        }

        /// <inheritdoc />
        public async Task<IslemSonucu> SifreKoduGonderAsync(int kullaniciId)
        {
            var iletisim = await _kullaniciRepo.AktifIletisimBilgisiGetirAsync(kullaniciId);
            if (iletisim == null)
                return IslemSonucu.Hata("Kullanıcı bilgisi doğrulanamadı.");

            var sonuc = await _kodService.KodOlusturVeGonderAsync(
                kullaniciId,
                iletisim.Eposta,
                iletisim.AdSoyad,
                SifreDegistirmeAmaci);

            return sonuc.Basarili ? IslemSonucu.Ok(sonuc.Mesaj) : IslemSonucu.Hata(sonuc.Mesaj);
        }

        /// <inheritdoc />
        public async Task<ProfilSifreDegistirSonucu> SifreDegistirAsync(
            int kullaniciId,
            string kullaniciAdi,
            ProfilSifreDegistirViewModel model)
        {
            // 1) Şifre politikası kod tüketilmeden önce kontrol edilir; zayıf şifre yüzünden kod boşa harcanmaz
            var politika = _sifreService.SifreKontrolEt(model.YeniSifre);
            if (!politika.GecerliMi)
            {
                var hatalar = politika.Hatalar
                    .Select(hata => new AlanHatasi("Sifre.YeniSifre", hata))
                    .ToList();
                return new ProfilSifreDegistirSonucu(false, null, hatalar);
            }

            // 2) E-posta doğrulama kodunu doğrula ve tek kullanımlık olarak tüket
            var kodSonuc = await _kodService.KoduDogrulaVeTuketAsync(
                kullaniciId,
                model.DogrulamaKodu,
                SifreDegistirmeAmaci);

            if (!kodSonuc.Gecerli)
            {
                return new ProfilSifreDegistirSonucu(false, null, new List<AlanHatasi>
                {
                    new("Sifre.DogrulamaKodu", kodSonuc.Mesaj)
                });
            }

            // 3) Yeni şifreyi hashleyip kaydet
            string yeniHash = _sifreService.HashOlustur(kullaniciAdi, model.YeniSifre);
            await _kullaniciRepo.SifreHashGuncelleAsync(kullaniciId, yeniHash);

            return new ProfilSifreDegistirSonucu(true, "Şifreniz doğrulama kodu ile güvenli şekilde güncellendi.");
        }

        /// <inheritdoc />
        public async Task<(IslemSonucu Sonuc, string? HataAlani)> HesabiSilAsync(
            int kullaniciId,
            string kullaniciAdi,
            ProfilHesapSilViewModel model)
        {
            // 1) Açık onay kontrolü (sunucu tarafında da zorunlu tutulur)
            if (!model.Onayliyorum)
                return (IslemSonucu.Hata("Devam etmek için verilerin kalıcı olarak silineceğini onaylamalısınız."), nameof(model.Onayliyorum));

            // 2) Mevcut şifreyi doğrula — açık bırakılmış bir oturumdan yetkisiz silmeyi engeller
            string? mevcutHash = await _kullaniciRepo.SifreHashGetirAsync(kullaniciId);
            if (mevcutHash == null)
                return (IslemSonucu.Hata("Hesap bulunamadı."), null);

            if (!_sifreService.SifreDogrula(kullaniciAdi, mevcutHash, model.MevcutSifre))
                return (IslemSonucu.Hata("Girdiğiniz mevcut şifre hatalı."), nameof(model.MevcutSifre));

            // 3) Tüm alt kayıtlarla birlikte hesabı atomik transaction içinde sil
            bool silindi = await _kullaniciRepo.HesabiVeVerileriniSilAsync(kullaniciId);
            if (!silindi)
                return (IslemSonucu.Hata("Hesap silinemedi. Lütfen tekrar deneyin."), null);

            return (IslemSonucu.Ok("Hesabınız ve tüm ilişkili verileriniz kalıcı olarak silindi."), null);
        }

        /// <inheritdoc />
        public string EpostaMaskele(string eposta)
        {
            var parca = eposta.Split('@');
            if (parca.Length != 2 || parca[0].Length == 0)
                return eposta;

            string on = parca[0].Length <= 2
                ? parca[0][0] + "***"
                : parca[0].Substring(0, 2) + new string('*', Math.Max(3, parca[0].Length - 2));
            return $"{on}@{parca[1]}";
        }

        /// <summary>Verilen tarihin içinde bulunduğu haftanın Pazartesi gününü döner (ISO haftası).</summary>
        private static DateTime HaftaBasiGetir(DateTime tarih)
        {
            int fark = ((int)tarih.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
            return tarih.Date.AddDays(-fark);
        }
    }
}
