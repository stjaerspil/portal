// Stjær Spillet: lille hjælper til spillene på https://stjaerspillet.dk/spil/<spil>/.
// Brug: <script src="/sdk/stjaer.js"></script>
//   const mig = await Stjaer.mig();   // { loggedIn, player, roles, links }
//   Stjaer.logInd();                  // til login, og tilbage til spillet bagefter
//   Stjaer.skiftSpiller();            // vælg en anden profil, og tilbage igen
//   await Stjaer.gem("bane", "Min bane", { ... }, canvas.toDataURL("image/png"));  // venter på godkendelse
//   const { items } = await Stjaer.hent("bane");   // godkendte + spillerens egne
//   await Stjaer.ret(id, "Ny titel", { ... }, billede);  await Stjaer.slet(id);
//   Stjaer.spil                       // spillets navn ud fra stien, fx "kirken" på /spil/kirken/
(function (global) {
  "use strict";
  var script = document.currentScript;
  var portal = script && script.src ? new URL(script.src).origin : global.location.origin;
  var sameOrigin = portal === global.location.origin;
  // Spillet ligger på portalens domæne under /spil/<spil>/. Navnet sendes med, så portalen ved, hvis indhold det er.
  // (Et spil på et gammelt subdomæne kendes i stedet på sin Origin, og må ikke sende ekstra headers på tværs af domæner.)
  var match = sameOrigin ? /^\/spil\/([a-z0-9](?:[a-z0-9-]*[a-z0-9])?)(?:\/|$)/.exec(global.location.pathname) : null;
  var spil = match ? match[1] : null;

  function api(path, options) {
    var init = Object.assign({ credentials: "include" }, options || {});
    init.headers = Object.assign({ Accept: "application/json" }, spil ? { "X-Stjaer-Spil": spil } : {}, init.headers);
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
    // På samme domæne er "tilbage" en sti (/spil/kirken/?x=1); portalen tager ikke imod fulde adresser til sig selv.
    var here = global.location;
    var back = sameOrigin ? here.pathname + here.search + here.hash : here.href;
    here.href = portal + path + "?tilbage=" + encodeURIComponent(back);
  }

  global.Stjaer = {
    portal: portal,
    spil: spil,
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
