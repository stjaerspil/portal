// Forsidens menu (<details id="menu">): luk ved tryk udenfor og med Escape.
(function () {
    'use strict';
    var menu = document.getElementById('menu');
    if (!menu) return;

    menu.addEventListener('click', function (e) {
        if (e.target instanceof Element && e.target.closest('[data-menu-luk]')) menu.open = false;
    });

    document.addEventListener('keydown', function (e) {
        if (e.key !== 'Escape' || !menu.open) return;
        menu.open = false;
        menu.querySelector('summary').focus();
    });

    // Tilbage-knappen kan vise siden fra cachen med menuen åben. Kun dér: ved en almindelig indlæsning kommer pageshow først, når alt er
    // hentet, og et barn, der allerede havde åbnet menuen, fik den lukket igen.
    window.addEventListener('pageshow', function (e) { if (e.persisted) menu.open = false; });
})();
