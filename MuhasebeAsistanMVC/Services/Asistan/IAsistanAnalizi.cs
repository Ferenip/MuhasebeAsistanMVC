namespace MuhasebeAsistanMVC.Services.Asistan
{
    /// <summary>
    /// Finans Asistanı'nın tek bir analiz konusunu (bugün özeti, borçlar, kategori dağılımı, tavsiyeler vb.)
    /// üstlenen kural tabanlı analiz sözleşmesi.
    /// Her analiz sınıfı kendi önceliğini, hangi anahtar kelimelerle tetikleneceğini ve kullanıcı için
    /// üretilecek yanıt metnini bağımsız olarak tanımlar; <see cref="AsistanCevapMotoru"/> bu sınıfları sırayla dener.
    /// </summary>
    public interface IAsistanAnalizi
    {
        /// <summary>
        /// Niyet eşleştirme önceliği (küçük değer daha önce değerlendirilir).
        /// Birden fazla anahtar kelime içeren sorularda (ör. "Bugün ne kadar giderim oldu?")
        /// daha spesifik analizin önce yakalaması için kullanılır.
        /// </summary>
        int Oncelik { get; }

        /// <summary>
        /// Türkçe (<c>tr-TR</c>) küçük harfe çevrilmiş soru metninin bu analiz konusuna uyup uymadığını döner.
        /// </summary>
        /// <param name="kucukHarfSoru">Önceden <c>tr-TR</c> kültürüyle küçültülmüş kullanıcı sorusu.</param>
        bool EslesirMi(string kucukHarfSoru);

        /// <summary>
        /// İlgili kullanıcının muhasebe kayıtlarını sorgulayıp okunabilir Türkçe analiz cevabını üretir.
        /// </summary>
        /// <param name="kullaniciId">Oturumdaki kullanıcının kimliği (yalnızca kendi kayıtları analiz edilir).</param>
        Task<string> AnalizEtAsync(int kullaniciId);
    }
}
