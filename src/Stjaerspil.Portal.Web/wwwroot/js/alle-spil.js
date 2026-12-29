// "Alle spil": prikkerne under en karrusel viser, hvilket billede man ser, og et tryk på en prik skifter billede.
// I developer mode hentes sektionen "Undervejs" med de spil, vi arbejder på.
(function () {
    'use strict';
    function karruseller(rod) {
        rod.querySelectorAll('.spilkort').forEach(function (kort) {
            var bane = kort.querySelector('[data-karrusel]');
            var prikker = kort.querySelectorAll('[data-prik]');
            if (!bane || prikker.length < 2) return;
            var aktiv = function () {
                var i = Math.round(bane.scrollLeft / Math.max(1, bane.clientWidth));
                prikker.forEach(function (p, k) { p.classList.toggle('aktiv', k === i); });
            };
            bane.addEventListener('scroll', aktiv, { passive: true });
            prikker.forEach(function (p, k) {
                p.addEventListener('click', function () {
                    bane.scrollTo({ left: k * bane.clientWidth, behavior: 'smooth' });
                });
            });
        });
    }
    karruseller(document);

    // Nøglen er sat af udvikler.js på bykortet og hører til fanen
    var NOEGLE = 'stjaer:udvikler', lager = null, noegle = null;
    try { lager = window.sessionStorage; noegle = lager.getItem(NOEGLE); } catch (e) { /* ingen adgang */ }
    var liste = document.querySelector('[data-testid="alle-spil"]');
    if (!noegle || !liste) return;
    fetch('/alle-spil?handler=undervejs', { cache: 'no-store', headers: { 'X-Stjaer-Udvikler': noegle } }).then(function (r) {
        var ny = r.headers.get('X-Stjaer-Udvikler');
        // Uden en ny nøgle er developer mode slut. Bykortet rydder selv op, næste gang det åbnes
        if (!r.ok || !ny) return;
        lager.setItem(NOEGLE, ny);
        return r.text().then(function (html) {
            liste.insertAdjacentHTML('afterend', html);
            var sektion = document.querySelector('.undervejs');
            karruseller(sektion);
            window.stjaerUdviklerSlut = function () { sektion.remove(); };
            // Melder aktivitet, så timen regnes fra det seneste tryk
            var s = document.createElement('script');
            s.src = '/sdk/udvikler.js';
            document.head.append(s);
        });
    }).catch(function () { /* uden net */ });
})();
