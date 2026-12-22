namespace MuhasebeAsistanMVC.Common
{
    /// <summary>
    /// Servis katmanının controller'a döndürdüğü standart sonuç: işlem başarılı mı ve kullanıcıya gösterilecek mesaj nedir.
    /// Controller yalnızca bu sonuca bakıp <c>TempData</c> mesajını ve yönlendirmeyi belirler; iş kuralı bilmez.
    /// </summary>
    public sealed record IslemSonucu(bool Basarili, string Mesaj)
    {
        public static IslemSonucu Ok(string mesaj) => new(true, mesaj);
        public static IslemSonucu Hata(string mesaj) => new(false, mesaj);
    }
}

