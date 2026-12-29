// Den nye forside: et tryk på en slags viser kun de spil, uden at hente siden igen. Uden JavaScript er knapperne almindelige links.
(() => {
  'use strict';
  const rod = document.getElementById('v3');
  const knapper = [...rod.querySelectorAll('.v3-knap')];

  function vis(slags) {
    const knap = knapper.find((k) => k.dataset.slags === slags);
    for (const k of knapper) {
      if (k === knap) k.setAttribute('aria-current', 'true');
      else k.removeAttribute('aria-current');
    }
    if (knap) {
      // De valgte billeder bliver større, så browseren skal vælge en skarpere udgave.
      for (const b of rod.querySelectorAll(`.v3-felt[data-slags="${knap.dataset.slags}"] img[data-stor]`)) b.sizes = b.dataset.stor;
      rod.dataset.gitter = knap.dataset.gitter;
      rod.dataset.valgt = slags;
    } else {
      delete rod.dataset.gitter;
      delete rod.dataset.valgt;
    }
  }

  function gaaTil(slags) {
    vis(slags);
    history.pushState(null, '', slags ? `?slags=${slags}` : location.pathname);
  }

  // Et tryk med Ctrl, Cmd eller midterste knap skal stadig åbne en ny fane.
  const almindeligt = (e) => e.button === 0 && !e.ctrlKey && !e.metaKey && !e.shiftKey && !e.altKey;
  rod.addEventListener('click', (e) => {
    if (!almindeligt(e)) return;
    const knap = e.target.closest('.v3-knap');
    if (knap) {
      e.preventDefault();
      gaaTil(knap.dataset.slags === rod.dataset.valgt ? null : knap.dataset.slags);
    } else if (e.target.closest('.v3-hjem')) {
      e.preventDefault();
      gaaTil(null);
    } else {
      // Spillet er på vej: billedet hopper, til den nye side er der.
      e.target.closest('.v3-kort[href], .v3-del')?.classList.add('v3-aabner');
    }
  });
  addEventListener('popstate', () => vis(new URLSearchParams(location.search).get('slags')));
  // Tilbage fra et spil kan siden komme fra browserens lager, som den var.
  addEventListener('pageshow', () => rod.querySelectorAll('.v3-aabner').forEach((k) => k.classList.remove('v3-aabner')));
  // Safari på iPad viser kun :active, når siden lytter efter fingre.
  rod.addEventListener('touchstart', () => {}, { passive: true });
})();
