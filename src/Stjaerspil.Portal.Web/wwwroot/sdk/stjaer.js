// Stjær Spillet: lille hjælper til spil på *.stjaerspillet.dk.
// Brug: <script src="https://stjaerspillet.dk/sdk/stjaer.js"></script>
//   const mig = await Stjaer.mig();   // { loggedIn, player, roles, links }
//   Stjaer.logInd();                  // til login, og tilbage til spillet bagefter
//   Stjaer.skiftSpiller();            // vælg en anden profil, og tilbage igen
(function (global) {
  "use strict";
  var script = document.currentScript;
  var portal = script && script.src ? new URL(script.src).origin : "https://stjaerspillet.dk";

  function api(path, options) {
    var init = Object.assign({ credentials: "include", headers: { Accept: "application/json" } }, options || {});
    return fetch(portal + "/api/v1" + path, init).then(function (r) {
      if (!r.ok) throw new Error("Portalen svarede " + r.status);
      return r.status === 204 ? null : r.json();
    });
  }

  function go(path) {
    global.location.href = portal + path + "?tilbage=" + encodeURIComponent(global.location.href);
  }

  global.Stjaer = {
    portal: portal,
    api: api,
    mig: function () { return api("/mig"); },
    logInd: function () { go("/log-ind"); },
    skiftSpiller: function () { go("/profil/vaelg"); },
  };
})(window);
