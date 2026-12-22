using System.ComponentModel.DataAnnotations;

namespace MuhasebeAsistanMVC.ViewModels
{
    public class AsistanSohbetOzetViewModel
    {
        public int SohbetId { get; set; }
        public string Baslik { get; set; } = string.Empty;
        public DateTime SonMesajTarihi { get; set; }
        public int MesajSayisi { get; set; }
    }

    public class AsistanMesajViewModel
    {
        public int GecmisId { get; set; }
        public string Soru { get; set; } = string.Empty;
        public string Cevap { get; set; } = string.Empty;
        public DateTime Tarih { get; set; }
    }

    public class AsistanSayfaViewModel
    {
        public int? AktifSohbetId { get; set; }
        public string AktifSohbetBaslik { get; set; } = "Yeni Sohbet";

        [Required(ErrorMessage = "Lütfen asistan için bir soru yazın.")]
        [StringLength(500, MinimumLength = 2, ErrorMessage = "Soru 2 ile 500 karakter arasında olmalıdır.")]
        [Display(Name = "Sorunuz")]
        public string YeniSoru { get; set; } = string.Empty;

        public List<AsistanSohbetOzetViewModel> Sohbetler { get; set; } = new();
        public List<AsistanMesajViewModel> Mesajlar { get; set; } = new();

        public List<string> HazirSorular { get; set; } = new()
        {
            "Bu ay finansal özetim nasıl?",
            "En çok hangi kategoride harcama yaptım?",
            "Yaklaşan veya geciken borçlarım neler?",
            "Geçen aya göre gelir ve gider karşılaştırması yap",
            "En çok işlem yaptığım cari hesaplar hangileri?",
            "Finansal durumuma göre ne tavsiye edersin?"
        };
    }
}