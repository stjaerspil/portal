// Stjær Spillet: lille hjælper til spil på *.stjaerspillet.dk.
// Brug: <script src="https://stjaerspillet.dk/sdk/stjaer.js"></script>
//   const mig = await Stjaer.mig();   // { loggedIn, player, roles, links }
//   Stjaer.logInd();                  // til login, og tilbage til spillet bagefter
//   Stjaer.skiftSpiller();            // vælg en anden profil, og tilbage igen
//   await Stjaer.gem("bane", "Min bane", { ... }, canvas.toDataURL("image/png"));  // venter på godkendelse
//   const { items } = await Stjaer.hent("bane");   // godkendte + spillerens egne
//   await Stjaer.ret(id, "Ny titel", { ... }, billede);  await Stjaer.slet(id);
(function (global) {
  "use strict";
  var script = document.currentScript;
  var portal = script && script.src ? new URL(script.src).origin : "https://stjaerspillet.dk";

  function api(path, options) {
    var init = Object.assign({ credentials: "include", headers: { Accept: "application/json" } }, options || {});
    if (init.body !== undefined && typeof init.body !== "string") {
      init.body = JSON.stringify(init.body);
      init.headers = Object.assign({ "Content-Type": "application/json" }, init.headers);
    }
    return fetch(portal + "/api/v1" + path, init).then(function (r) {
      if (r.status === 204) return null;
      return r.json().catch(function () { return {}; }).then(function (body) {
        if (!r.ok) { var e = new Error(body.fejl || ("Portalen svarede " + r.status)); e.status = r.status; throw e; }
        return body;
      });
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
    hent: function (type) { return api("/indhold" + (type ? "?type=" + encodeURIComponent(type) : "")); },
    hentEn: function (id) { return api("/indhold/" + id); },
    gem: function (type, title, data, preview) {
      return api("/indhold", { method: "POST", body: { type: type, title: title, data: data, preview: preview || null } });
    },
    ret: function (id, title, data, preview) {
      return api("/indhold/" + id, { method: "PUT", body: { title: title, data: data, preview: preview || null } });
    },
    slet: function (id) { return api("/indhold/" + id, { method: "DELETE" }); },
  };
})(window);
