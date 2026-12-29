// Developer mode: melder aktivitet til portalen, så den kan lukke efter en time uden. Hentes kun i en fane, hvor developer mode er slået
// til: af /sdk/stjaer.js i spillene og af forsiden. Aktivitet er tryk og tast, og det meldes højst én gang i minuttet.
(function (global) {
  "use strict";
  var MELLEMRUM = 60000;
  var sidst = -MELLEMRUM, ur = null;

  function meld() {
    if (ur) { global.clearTimeout(ur); ur = null; }
    sidst = Date.now();
    var noegle = null;
    try { noegle = global.sessionStorage.getItem("stjaer:udvikler"); } catch (e) { /* ingen adgang */ }
    if (!noegle) return;
    global.fetch("/api/v1/developer/activity", { method: "POST", keepalive: true, credentials: "omit", headers: { "X-Stjaer-Udvikler": noegle } })
      .then(function (r) {
        var ny = r.headers.get("X-Stjaer-Udvikler");
        // Er developer mode slået fra imens, må svaret ikke tænde den igen
        if (ny && global.sessionStorage.getItem("stjaer:udvikler")) global.sessionStorage.setItem("stjaer:udvikler", ny);
        if (r.status === 401 && global.stjaerUdviklerSlut) global.stjaerUdviklerSlut();
      })
      .catch(function () { /* uden net */ });
  }
  function aktiv() {
    var vent = sidst + MELLEMRUM - Date.now();
    // Det sidste tryk i minuttet meldes også, så timen regnes fra det
    if (vent <= 0 || vent > MELLEMRUM) meld();
    else if (!ur) ur = global.setTimeout(meld, vent);
  }
  ["pointerdown", "keydown"].forEach(function (navn) { global.addEventListener(navn, aktiv, { capture: true, passive: true }); });
  global.addEventListener("pagehide", function () { if (ur) meld(); });
})(window);
