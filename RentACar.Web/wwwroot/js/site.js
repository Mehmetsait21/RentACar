// Menü: sayfa kaydırılınca koyulaşır
(function () {
    const menu = document.getElementById('ustMenu');
    const guncelle = () => menu && menu.classList.toggle('kaydirildi', window.scrollY > 40);
    window.addEventListener('scroll', guncelle, { passive: true });
    guncelle();
})();

// Yumuşak giriş animasyonu: .belir öğeleri ekrana girince görünür olur
(function () {
    const ogeler = document.querySelectorAll('.belir');
    if (!('IntersectionObserver' in window)) {
        ogeler.forEach(o => o.classList.add('goruldu'));
        return;
    }
    const gozlemci = new IntersectionObserver((kayitlar) => {
        kayitlar.forEach(k => {
            if (k.isIntersecting) {
                k.target.classList.add('goruldu');
                gozlemci.unobserve(k.target);
            }
        });
    }, { threshold: 0.12 });
    ogeler.forEach(o => gozlemci.observe(o));
})();

// Tarih alanlarında bitiş, başlangıçtan önce seçilemesin
(function () {
    document.querySelectorAll('[data-tarih-cifti]').forEach(form => {
        const bas = form.querySelector('[data-bas]');
        const bit = form.querySelector('[data-bit]');
        if (!bas || !bit) return;
        const eslestir = () => {
            bit.min = bas.value || bit.min;
            if (bit.value && bas.value && bit.value < bas.value) bit.value = bas.value;
        };
        bas.addEventListener('change', eslestir);
        eslestir();
    });
})();

// Rezervasyon kutusu: "Farklı şubeye bırak" seçilince dönüş şubesi görünür
(function () {
    document.querySelectorAll('[data-rez]').forEach(form => {
        const onay = form.querySelector('[data-farkli-sube]');
        const alan = form.querySelector('[data-donus-sube]');
        if (!onay || !alan) return;
        const select = alan.querySelector('select');
        const guncelle = () => {
            alan.hidden = !onay.checked;
            select.disabled = !onay.checked;   // kapalıyken forma gönderilmez; dönüş = alış şubesi sayılır
        };
        onay.addEventListener('change', guncelle);
        guncelle();
    });
})();

// Filtre formu: seçim değişince otomatik arar (fiyat kutuları Enter veya Filtrele ile gönderilir)
(function () {
    document.querySelectorAll('[data-otomatik-gonder]').forEach(form => {
        form.querySelectorAll('input[type=radio], select, input[type=date]').forEach(oge => {
            oge.addEventListener('change', () => form.requestSubmit());
        });
    });
})();

// "Bize Ulaşın" düğmesi: iletişim seçeneklerini açar/kapatır
(function () {
    const dugme = document.getElementById('bizeDugme');
    const panel = document.getElementById('bizePanel');
    if (!dugme || !panel) return;
    const ayarla = (ac) => { panel.hidden = !ac; dugme.setAttribute('aria-expanded', String(ac)); };
    dugme.addEventListener('click', () => ayarla(panel.hidden));
    document.addEventListener('click', (e) => { if (!document.getElementById('bizeUlasin').contains(e.target)) ayarla(false); });
    document.addEventListener('keydown', (e) => { if (e.key === 'Escape') ayarla(false); });
})();


// Sabit menünün yüksekliğini ölçer; hero ve sayfa başlıkları bu kadar boşlukla başlar (içerik menünün altında kalmaz)
(function () {
    const menu = document.getElementById('ustMenu');
    if (!menu) return;
    const olc = () => document.documentElement.style.setProperty('--menu-h', menu.offsetHeight + 'px');
    olc();
    window.addEventListener('resize', olc);
    window.addEventListener('load', olc);
    if (document.fonts && document.fonts.ready) document.fonts.ready.then(olc);   // yazı tipi yüklenince menü yüksekliği değişebilir
    menu.addEventListener('shown.bs.collapse', olc);
    menu.addEventListener('hidden.bs.collapse', olc);
})();

// Çerez bilgilendirme bandı: "Anladım" denince 1 yıl geçerli bir çerez yazılır; sunucu bu çerezi görünce bandı hiç göndermez
(function () {
    const bant = document.getElementById('cerezBandi');
    const kabul = document.getElementById('cerezKabul');
    if (!bant || !kabul) return;

    let goruldu = false;
    try { goruldu = localStorage.getItem('cerezBilgisi') === '1'; } catch (e) { /* depolama kapalıysa çereze güvenilir */ }
    bant.hidden = goruldu;

    kabul.addEventListener('click', () => {
        bant.hidden = true;
        document.cookie = 'cerezBilgisi=1; max-age=31536000; path=/; SameSite=Lax';
        try { localStorage.setItem('cerezBilgisi', '1'); } catch (e) { /* önemli değil */ }
    });
})();

// Akıllı Asistan: form gönderilirken yükleniyor göstergesi çıkar, düğme ikinci kez basılamaz
(function () {
    document.querySelectorAll('form[data-bekleme]').forEach(form => {
        const dugme = form.querySelector('button[type=submit]');
        const donen = form.querySelector('[data-donen]');
        const yazi = form.querySelector('[data-yazi]');
        if (!dugme || !donen || !yazi) return;
        const ilkYazi = yazi.textContent;
        const ayarla = (bekliyor) => {
            dugme.disabled = bekliyor;
            donen.hidden = !bekliyor;
            yazi.textContent = bekliyor ? yazi.dataset.beklemeYazisi : ilkYazi;
        };
        form.addEventListener('submit', () => ayarla(true));
        window.addEventListener('pageshow', () => ayarla(false));   // geri tuşuyla dönünce düğme kilitli kalmasın
    });
})();
