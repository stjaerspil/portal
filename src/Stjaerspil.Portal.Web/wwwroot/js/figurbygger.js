// Figurbyggeren på /profil/barn, /profil/ny og Ret: et tryk på et valg skifter den store figur og alle små billeder,
// så hvert valg viser figuren med netop dét valg. Terningen slår en tilfældig figur. Uden JavaScript virker formularen stadig.
(function () {
    'use strict';
    var byg = document.querySelector('[data-figurbygger]');
    if (!byg) return;
    var vis = byg.querySelector('[data-figur-vis]');
    var terning = byg.querySelector('[data-figur-terning]');
    var navne = ['FigurDyr', 'FigurFarve', 'FigurPynt', 'FigurTing', 'FigurBund'];

    function lag(i) { return byg.querySelectorAll('input[name="' + navne[i] + '"]'); }
    function valgt(i) { var v = byg.querySelector('input[name="' + navne[i] + '"]:checked'); return v ? v.value : (i === 0 ? 'fox' : '0'); }
    function url(dele) { return '/figur/' + dele.join('-') + '.svg'; }

    function opdater() {
        var nu = navne.map(function (_, i) { return valgt(i); });
        vis.src = url(nu);
        navne.forEach(function (_, i) {
            lag(i).forEach(function (input) {
                var dele = nu.slice();
                dele[i] = input.value;
                var img = input.parentElement.querySelector('img');
                var ny = url(dele);
                if (img.getAttribute('src') !== ny) img.setAttribute('src', ny);
            });
        });
    }

    byg.addEventListener('change', opdater);

    if (terning) {
        terning.hidden = false;
        terning.addEventListener('click', function () {
            navne.forEach(function (_, i) {
                var alle = lag(i);
                // Farven er oftest dyrets egen, så figurerne ser naturlige ud.
                var nr = i === 1 && Math.random() < 0.6 ? 0 : Math.floor(Math.random() * alle.length);
                alle[nr].checked = true;
            });
            opdater();
            terning.classList.remove('rul');
            void terning.offsetWidth;
            terning.classList.add('rul');
        });
    }
})();
