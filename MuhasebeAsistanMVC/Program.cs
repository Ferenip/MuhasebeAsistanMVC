using MuhasebeAsistanMVC.Extensions;

// ==================== SERVİS KAYITLARI ====================
// Ayrıntılar Extensions/ klasöründeki uzantı metotlarındadır; burada yalnızca sıra ve niyet görünür.
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddUygulamaAltyapisi();                 // DbHelper, filtreler ve tüm iş modülleri (Kimlik, Cari, İşlem, Yönetim, Asistan)
builder.Services.AddGuvenliOturum(builder.Environment);  // Çerez oturumu, anlık oturum iptali, CSRF/TempData çerezleri
builder.Services.AddIstekSiniri();                       // Giriş/kayıt/şifre kurtarma için brute-force koruması

var app = builder.Build();

// ==================== AÇILIŞ HAZIRLIĞI ====================
await app.VeritabaniniHazirlaAsync();

// ==================== İSTEK HATTI (SIRA ÖNEMLİDİR) ====================
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseGuvenlikBasliklari(app.Environment.IsDevelopment()); // statik dosyalar dahil her yanıta güvenlik başlıkları
app.UseStaticFiles();
app.UseSayfaOnbellegiKapali();                               // yalnızca dinamik sayfalar için no-store

app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Auth}/{action=Login}/{id?}");

app.Run();