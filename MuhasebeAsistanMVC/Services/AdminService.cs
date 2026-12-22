using System.Globalization;
using MuhasebeAsistanMVC.Common;
using MuhasebeAsistanMVC.Repositories;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Services
{
    /// <summary>
    /// <see cref="IAdminService"/> uygulaması: yönetim panelinin dashboard hesaplamalarını,
    /// kullanıcı durum değiştirme kurallarını ve ortak kategori doğrulamalarını yürütür.
    /// </summary>
    public class AdminService : IAdminService
    {
        private const int VarsayilanSayfaBoyutu = 10;
        private const int DashboardSonKayitAdedi = 6;
        private const int GrafikAySayisi = 6;
        private const string TurGelir = "Gelir";
        private const string TurGider = "Gider";

        private readonly IAdminDashboardRepository _dashboardRepo;
        private readonly IAdminKullaniciRepository _kullaniciRepo;
        private readonly IAdminKategoriRepository _kategoriRepo;
        private readonly IKullaniciRepository _genelKullaniciRepo;

        public AdminService(
            IAdminDashboardRepository dashboardRepo,
            IAdminKullaniciRepository kullaniciRepo,
            IAdminKategoriRepository kategoriRepo,
            IKullaniciRepository genelKullaniciRepo)
        {
            _dashboardRepo = dashboardRepo;
            _kullaniciRepo = kullaniciRepo;
            _kategoriRepo = kategoriRepo;
            _genelKullaniciRepo = genelKullaniciRepo;
        }

        // ==================== SİSTEM DASHBOARD ====================

        /// <inheritdoc />
        public async Task<AdminDashboardViewModel> DashboardGetirAsync()
        {
            var vm = new AdminDashboardViewModel();

            // 1) Anonim sistem sayaçları (tutar veya içerik okunmaz)
            var (toplamKullanici, aktifKullanici, pasifKullanici) = await _dashboardRepo.KullaniciSayilariGetirAsync();
            vm.ToplamKullanici = toplamKullanici;
            vm.AktifKullanici = aktifKullanici;
            vm.PasifKullanici = pasifKullanici;

            var (toplamKategori, aktifKategori) = await _dashboardRepo.KategoriSayilariGetirAsync();
            vm.ToplamKategori = toplamKategori;
            vm.AktifKategori = aktifKategori;

            vm.ToplamIslemAdedi = await _dashboardRepo.ToplamIslemAdediGetirAsync();
            vm.ToplamAsistanSorgusu = await _dashboardRepo.ToplamAsistanSorgusuGetirAsync();

            // 2) Son 6 aylık yeni işletme kayıt grafiği: kayıt olmayan aylar 0 ile doldurulur ki grafikte boşluk kalmasın.
            var ayBasi = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var baslangic = ayBasi.AddMonths(-(GrafikAySayisi - 1));
            var aylikKayitlar = await _dashboardRepo.AylikKayitSayilariGetirAsync(baslangic);

            var tr = new CultureInfo("tr-TR");
            for (int i = GrafikAySayisi - 1; i >= 0; i--)
            {
                var ay = ayBasi.AddMonths(-i);
                vm.GrafikAylar.Add(ay.ToString("MMM yyyy", tr));
                vm.GrafikKayitSayilari.Add(aylikKayitlar.TryGetValue((ay.Year, ay.Month), out int adet) ? adet : 0);
            }

            // 3) Son kayıt olan işletmeler listesi
            vm.SonKayitlar = await _dashboardRepo.SonKayitlarGetirAsync(DashboardSonKayitAdedi);

            return vm;
        }

        // ==================== KULLANICI YÖNETİMİ ====================

        /// <inheritdoc />
        public async Task<AdminKullaniciListeViewModel> KullanicilariGetirAsync(
            string? arama, string? durum, string? rol, string sirala, int sayfa)
        {
            if (sayfa < 1) sayfa = 1;

            var (satirlar, toplamKayit) = await _kullaniciRepo.ListeGetirAsync(
                arama, durum, rol, sirala, sayfa, VarsayilanSayfaBoyutu);

            return new AdminKullaniciListeViewModel
            {
                Kullanicilar = satirlar,
                Arama = arama,
                Durum = durum,
                Rol = rol,
                Sirala = sirala,
                Sayfa = sayfa,
                SayfaBoyutu = VarsayilanSayfaBoyutu,
                ToplamKayit = toplamKayit
            };
        }

        /// <inheritdoc />
        public async Task<IslemSonucu> KullaniciDurumDegistirAsync(int hedefKullaniciId, int oturumAdminId)
        {
            // Güvenlik/erişilebilirlik kuralı: yönetici kendini kilitleyip sistemden dışarıda kalmasın.
            if (hedefKullaniciId == oturumAdminId)
                return IslemSonucu.Hata("Kendi yönetici hesabınızı pasife alamazsınız.");

            int etkilenen = await _kullaniciRepo.DurumDegistirAsync(hedefKullaniciId);
            return etkilenen > 0
                ? IslemSonucu.Ok("Kullanıcının hesap durumu güncellendi.")
                : IslemSonucu.Hata("Kullanıcı bulunamadı.");
        }

        /// <inheritdoc />
        public async Task<AdminKullaniciFormViewModel?> KullaniciGetirAsync(int kullaniciId, int oturumAdminId)
        {
            var vm = await _kullaniciRepo.GetirAsync(kullaniciId);
            if (vm is null)
                return null;

            vm.KendiHesabiMi = kullaniciId == oturumAdminId;
            vm.Roller = await _kullaniciRepo.RolleriGetirAsync();
            return vm;
        }

        /// <inheritdoc />
        public Task<List<SecenekItem>> RolSecenekleriniGetirAsync()
            => _kullaniciRepo.RolleriGetirAsync();

        /// <inheritdoc />
        public async Task<(IslemSonucu Sonuc, string? HataAlani)> KullaniciGuncelleAsync(
            AdminKullaniciFormViewModel model,
            int oturumAdminId)
        {
            var mevcut = await _kullaniciRepo.GetirAsync(model.KullaniciId);
            if (mevcut is null)
                return (IslemSonucu.Hata("Kullanıcı bulunamadı."), null);

            // 1) Rol beyaz listesi: formdan gelen RolId gerçekten Roller tablosunda tanımlı olmalıdır.
            if (!await _kullaniciRepo.RolVarMiAsync(model.RolId))
                return (IslemSonucu.Hata("Geçersiz rol seçimi."), nameof(model.RolId));

            // 2) Kendi hesabını kilitleme / yetkisini düşürme koruması.
            bool kendiHesabi = model.KullaniciId == oturumAdminId;
            if (kendiHesabi)
            {
                if (!model.AktifMi)
                    return (IslemSonucu.Hata("Kendi yönetici hesabınızı pasife alamazsınız."), nameof(model.AktifMi));

                if (model.RolId != mevcut.RolId)
                    return (IslemSonucu.Hata("Kendi yönetici rolünüzü değiştiremezsiniz."), nameof(model.RolId));
            }

            // 3) Başka bir hesaba ait e-posta ile çakışma kontrolü (kullanıcının kendi kaydı hariç).
            string temizEposta = (model.Eposta ?? string.Empty).Trim().ToLowerInvariant();
            if (await _genelKullaniciRepo.EpostaVarMiAsync(temizEposta, haricKullaniciId: model.KullaniciId))
                return (IslemSonucu.Hata("Bu e-posta adresi başka bir kullanıcı tarafından kullanılıyor."), nameof(model.Eposta));

            int etkilenen = await _kullaniciRepo.GuncelleAsync(
                model.KullaniciId,
                (model.AdSoyad ?? string.Empty).Trim(),
                (model.IsletmeAdi ?? string.Empty).Trim(),
                temizEposta,
                model.Telefon?.Trim(),
                model.RolId,
                model.AktifMi);

            return etkilenen > 0
                ? (IslemSonucu.Ok("Kullanıcı bilgileri ve yetkileri güncellendi."), null)
                : (IslemSonucu.Hata("Kullanıcı güncellenemedi."), null);
        }

        /// <inheritdoc />
        public async Task<IslemSonucu> KullaniciSilAsync(int hedefKullaniciId, int oturumAdminId)
        {
            // Güvenlik kuralı: yönetici kendi hesabını silemez.
            if (hedefKullaniciId == oturumAdminId)
                return IslemSonucu.Hata("Kendi yönetici hesabınızı silemezsiniz.");

            // İlişkisel bütünlük: kullanıcının tüm alt kayıtları (işlemler, cariler, hatırlatıcılar, asistan geçmişi)
            // tek SQL transaction içinde sırayla silinir.
            bool silindi = await _genelKullaniciRepo.HesabiVeVerileriniSilAsync(hedefKullaniciId);
            return silindi
                ? IslemSonucu.Ok("Kullanıcı ve bağlı tüm kayıtları kalıcı olarak silindi.")
                : IslemSonucu.Hata("Kullanıcı bulunamadı.");
        }

        // ==================== ORTAK KATEGORİ YÖNETİMİ ====================

        /// <inheritdoc />
        public async Task<AdminKategoriListeViewModel> KategorileriGetirAsync(
            string? arama, string? tur, string? durum, int sayfa)
        {
            if (sayfa < 1) sayfa = 1;

            var (satirlar, toplamKayit) = await _kategoriRepo.ListeGetirAsync(
                arama, tur, durum, sayfa, VarsayilanSayfaBoyutu);

            return new AdminKategoriListeViewModel
            {
                Kategoriler = satirlar,
                Arama = arama,
                Tur = tur,
                Durum = durum,
                Sayfa = sayfa,
                SayfaBoyutu = VarsayilanSayfaBoyutu,
                ToplamKayit = toplamKayit
            };
        }

        /// <inheritdoc />
        public Task<AdminKategoriFormViewModel?> KategoriGetirAsync(int kategoriId)
        {
            return _kategoriRepo.GetirAsync(kategoriId);
        }

        /// <inheritdoc />
        public async Task<(IslemSonucu Sonuc, string? HataAlani)> KategoriEkleAsync(AdminKategoriFormViewModel model)
        {
            // 1) Tür beyaz listesi kontrolü (form kurcalanarak geçersiz tür gönderilmesini engeller).
            if (!KategoriTuruGecerliMi(model.Tur))
                return (IslemSonucu.Hata("Geçersiz kategori türü."), nameof(model.Tur));

            // 2) Aynı türde aynı isimle mükerrer kategori açılmasını engelle.
            string ad = (model.KategoriAdi ?? string.Empty).Trim();
            if (await _kategoriRepo.AdCakismasiVarMiAsync(ad, model.Tur, haricKategoriId: null))
                return (IslemSonucu.Hata("Bu türde aynı isimde bir kategori zaten mevcut."), nameof(model.KategoriAdi));

            // 3) Kaydet.
            await _kategoriRepo.EkleAsync(ad, model.Tur, model.AktifMi);
            return (IslemSonucu.Ok("Yeni ortak kategori eklendi."), null);
        }

        /// <inheritdoc />
        public async Task<(IslemSonucu Sonuc, string? HataAlani)> KategoriGuncelleAsync(AdminKategoriFormViewModel model)
        {
            // 1) Tür beyaz listesi kontrolü.
            if (!KategoriTuruGecerliMi(model.Tur))
                return (IslemSonucu.Hata("Geçersiz kategori türü."), nameof(model.Tur));

            // 2) Kendi Id'si hariç aynı türde aynı adlı başka bir kategori var mı kontrol et.
            string ad = (model.KategoriAdi ?? string.Empty).Trim();
            if (await _kategoriRepo.AdCakismasiVarMiAsync(ad, model.Tur, haricKategoriId: model.KategoriId))
                return (IslemSonucu.Hata("Bu türde aynı isimde başka bir kategori zaten mevcut."), nameof(model.KategoriAdi));

            // 3) Güncelle (etkilenen satır 0 ise kayıt bulunamamıştır; form hatası değil genel sonuç döner).
            int etkilenen = await _kategoriRepo.GuncelleAsync(model.KategoriId, ad, model.Tur, model.AktifMi);
            return etkilenen > 0
                ? (IslemSonucu.Ok("Kategori güncellendi."), null)
                : (IslemSonucu.Hata("Kategori güncellenemedi."), null);
        }

        /// <inheritdoc />
        public async Task<IslemSonucu> KategoriDurumDegistirAsync(int kategoriId)
        {
            int etkilenen = await _kategoriRepo.DurumDegistirAsync(kategoriId);
            return etkilenen > 0
                ? IslemSonucu.Ok("Kategori durumu değiştirildi.")
                : IslemSonucu.Hata("Kategori bulunamadı.");
        }

        /// <inheritdoc />
        public async Task<IslemSonucu> KategoriSilAsync(int kategoriId)
        {
            // Veri bütünlüğü kuralı: geçmiş mali hareketlerde referans verilen kategori silinemez, pasife alınmalıdır.
            int kullanim = await _kategoriRepo.KullanimSayisiGetirAsync(kategoriId);
            if (kullanim > 0)
            {
                return IslemSonucu.Hata(
                    $"Bu kategori {kullanim} adet mali harekette kullanıldığı için silinemez. Bunun yerine 'Pasif' yapabilirsiniz.");
            }

            int silinen = await _kategoriRepo.SilAsync(kategoriId);
            return silinen > 0
                ? IslemSonucu.Ok("Kategori silindi.")
                : IslemSonucu.Hata("Kategori bulunamadı.");
        }

        /// <summary>Kategori türünün sistemin desteklediği iki değerden ("Gelir" / "Gider") biri olduğunu doğrular.</summary>
        private static bool KategoriTuruGecerliMi(string? tur)
            => tur == TurGelir || tur == TurGider;
    }
}
