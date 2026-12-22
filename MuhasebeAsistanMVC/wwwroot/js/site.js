// Şifre gizle / göster ("Şifremi Gör" butonu - Bootstrap Icons)
function sifreGorunumDegistir(inputId, btn) {
    const input = document.getElementById(inputId);
    if (!input) return;

    const gorunur = input.type === "text";
    input.type = gorunur ? "password" : "text";
    btn.setAttribute("aria-label", gorunur ? "Şifremi Gör" : "Şifremi Gizle");
    btn.title = gorunur ? "Şifremi Gör" : "Şifremi Gizle";
    btn.innerHTML = gorunur ? '<i class="bi bi-eye"></i>' : '<i class="bi bi-eye-slash"></i>';
}

// Güncel standart şifre kuralları canlı kontrolü
function sifreKurallariniKontrolEt(inputId, listId) {
    const input = document.getElementById(inputId);
    const list = document.getElementById(listId);
    if (!input || !list) return;

    const val = input.value || "";
    const kurallar = {
        len: val.length >= 8,
        nodigitstart: val.length > 0 && !/^[0-9]/.test(val),
        upper: /[A-ZÇĞİÖŞÜ]/.test(val),
        lower: /[a-zçğıöşü]/.test(val),
        digit: /[0-9]/.test(val),
        special: /[^a-zA-Z0-9çğıöşüÇĞİÖŞÜ\s]/.test(val)
    };

    Object.keys(kurallar).forEach(key => {
        const li = list.querySelector(`[data-rule="${key}"]`);
        if (!li) return;
        li.classList.remove("rule-ok", "rule-fail");
        if (val.length === 0) return;
        li.classList.add(kurallar[key] ? "rule-ok" : "rule-fail");
    });
}

// Koyu / Aydınlık Mod Değiştirme
function temaIkonunuGuncelle() {
    const btn = document.getElementById("themeToggleBtn");
    if (!btn) return;
    const koyuMu = document.documentElement.getAttribute("data-theme") === "dark";
    btn.innerHTML = koyuMu ? '<i class="bi bi-sun"></i>' : '<i class="bi bi-moon-stars"></i>';
    btn.title = koyuMu ? "Aydınlık Moda Geç" : "Koyu Moda Geç";
}

function temaDegistir() {
    const suAnKoyu = document.documentElement.getAttribute("data-theme") === "dark";
    const yeniTema = suAnKoyu ? "light" : "dark";
    document.documentElement.setAttribute("data-theme", yeniTema);
    localStorage.setItem("ma_theme", yeniTema);
    temaIkonunuGuncelle();
    window.dispatchEvent(new CustomEvent("themeChanged", { detail: { theme: yeniTema } }));
}

// Sol Menü Aç / Kapat (Daralt / Genişlet)
function sidebarDegistir() {
    const daraltildi = document.documentElement.classList.toggle("sidebar-collapsed");
    localStorage.setItem("ma_sidebar", daraltildi ? "collapsed" : "expanded");
}

document.addEventListener("DOMContentLoaded", function () {
    temaIkonunuGuncelle();
});