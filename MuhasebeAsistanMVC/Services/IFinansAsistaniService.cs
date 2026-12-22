using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Services
{
    /// <summary>
    /// Finans Asistanı iş katmanı sözleşmesi: sohbet oturumlarının yönetimi, soru-cevap kaydı
    /// ve yerel analiz motorunun tetiklenmesi.
    /// <see cref="Controllers.AsistanController"/> tarafından kullanılır; tüm işlemler
    /// <c>kullaniciId</c> ile sınırlandırılarak kullanıcılar arası veri izolasyonu sağlanır.
    /// </summary>
    public interface IFinansAsistaniService
    {
        /// <summary>Kullanıcının sol paneldeki sohbet listesini en son etkileşim tarihine göre azalan sırada getirir.</summary>
        Task<List<AsistanSohbetOzetViewModel>> SohbetleriGetirAsync(int kullaniciId);

        /// <summary>
        /// Sohbetin başlığını döner. Sohbet bu kullanıcıya ait değilse veya bulunamazsa <c>null</c> döner (IDOR koruması).
        /// </summary>
        Task<string?> SohbetBasliginiGetirAsync(int kullaniciId, int sohbetId);

        /// <summary>Seçili sohbetin soru-cevap mesajlarını kronolojik (eskiden yeniye) sırada getirir.</summary>
        Task<List<AsistanMesajViewModel>> SohbetMesajlariniGetirAsync(int kullaniciId, int sohbetId);

        /// <summary>
        /// Soruya yerel analiz motoru üzerinden cevap üretir; geçerli bir sohbet seçiliyse ona ekler,
        /// değilse sorudan başlık türeterek yeni sohbet oluşturur ve hedef <c>SohbetId</c> değerini döner.
        /// </summary>
        Task<int> SoruSorVeKaydetAsync(int kullaniciId, int? sohbetId, string soru);

        /// <summary>Tek bir mesaj kaydını siler. Kayıt kullanıcıya aitse ve silindiyse <c>true</c> döner.</summary>
        Task<bool> MesajSilAsync(int gecmisId, int kullaniciId);

        /// <summary>Sohbeti ve içindeki tüm mesajları siler. Sohbet kullanıcıya aitse ve silindiyse <c>true</c> döner.</summary>
        Task<bool> SohbetSilAsync(int sohbetId, int kullaniciId);

        /// <summary>Kullanıcının tüm sohbetlerini ve mesaj geçmişini kalıcı olarak temizler.</summary>
        Task GecmisiTemizleAsync(int kullaniciId);
    }
}
