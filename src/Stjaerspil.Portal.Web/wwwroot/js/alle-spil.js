// "Alle spil": prikkerne under en karrusel viser, hvilket billede man ser, og et tryk på en prik skifter billede.
(function () {
    'use strict';
    document.querySelectorAll('.spilkort').forEach(function (kort) {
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
})();
