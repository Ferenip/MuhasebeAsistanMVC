namespace MuhasebeAsistanMVC.Services
{
    /// <summary>
    /// Kullanıcıya özel makrosuz (.xlsx) finansal özet ve detay raporu üretme sözleşmesi.
    /// </summary>
    public interface IExcelRaporService
    {
        /// <summary>
        /// Oturumdaki kullanıcının mali hareketlerini ve ödeme hatırlatıcılarını bellek içinde (RAM)
        /// 3 sekmeli güvenli bir Excel (.xlsx) dosyasına dönüştürür.
        /// </summary>
        /// <param name="kullaniciId">Verileri çekilecek oturum kullanıcısının kimliği.</param>
        /// <param name="isletmeAdi">Özet sekmesinin başlığında gösterilecek işletme adı.</param>
        /// <returns>İndirilmeye hazır <c>.xlsx</c> dosya baytları.</returns>
        Task<byte[]> KullaniciFinansRaporuOlusturAsync(int kullaniciId, string isletmeAdi);
    }
}
