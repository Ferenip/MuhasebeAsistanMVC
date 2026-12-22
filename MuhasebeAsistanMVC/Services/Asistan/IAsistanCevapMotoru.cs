namespace MuhasebeAsistanMVC.Services.Asistan
{
    /// <summary>
    /// Kullanıcının serbest metin sorusunu analiz edip uygun yerel finans yanıtını üreten niyet yönlendirici sözleşmesi.
    /// <see cref="FinansAsistaniService"/> sohbet kaydı akışında cevabı üretmek için bu arayüzü çağırır.
    /// </summary>
    public interface IAsistanCevapMotoru
    {
        /// <summary>
        /// Sorudaki anahtar kelimelere göre ilgili analiz bileşenini seçer ve kullanıcıya özel cevap metnini döner.
        /// </summary>
        Task<string> CevapUretAsync(int kullaniciId, string soru);
    }
}
