// Stjær Spillet: lille hjælper til spillene på https://stjaerspillet.dk/spil/<spil>/.
// Brug: <script src="/sdk/stjaer.js"></script>
//   const mig = await Stjaer.mig();   // { loggedIn, player, roles, links }
//   Stjaer.logInd();                  // til login, og tilbage til spillet bagefter
//   Stjaer.skiftSpiller();            // vælg en anden profil, og tilbage igen
//   await Stjaer.gem("bane", "Min bane", { ... }, canvas.toDataURL("image/png"));  // venter på godkendelse
//   const { items } = await Stjaer.hent("bane");   // godkendte + spillerens egne
//   await Stjaer.ret(id, "Ny titel", { ... }, billede);  await Stjaer.slet(id);
//   const gemt = await Stjaer.hentGemt("gaard");          // privat, følger profilen: { name, version, updatedAt, data } eller null
//   await Stjaer.gemGemt("gaard", { ... }, gemt && gemt.version);   // 409 hvis en anden enhed har gemt i mellemtiden
//   await Stjaer.gemVindue({ ... }, billede);              // profilens offentlige udgave (fx gården), uden godkendelse
//   const { items } = await Stjaer.hentVinduer();          // andres synlige vinduer + ens eget
//   await Stjaer.sendHilsen(vindueId, "hjerte");           // fast kode, én pr. vindue pr. dag
//   const { items } = await Stjaer.hentHilsner(sidsteId);  // hilsner til ens eget vindue, ældste først
//   const { best, newBest, rank } = await Stjaer.sendPoint(1234);  // en runde til spillets rangliste (kræver login)
//   const { items, mine } = await Stjaer.hentRangliste();  // top 100 og ens egen plads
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
        if (!r.ok) {
          var e = new Error(body.fejl || ("Portalen svarede " + r.status));
          e.status = r.status;
          if (body.current !== undefined) e.current = body.current;
          throw e;
        }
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

    // Privat gemt tilstand pr. profil og spil (kræver login). navn: små bogstaver, tal og bindestreg.
    gemtListe: function () { return api("/gemt"); },
    hentGemt: function (navn) {
      return api("/gemt/" + encodeURIComponent(navn)).catch(function (e) { if (e.status === 404) return null; throw e; });
    },
    // version (valgfri): den version man sidst hentede, 0 hvis intet fandtes. Ved 409 har fejlen .current (portalens udgave).
    gemGemt: function (navn, data, version) {
      var body = { data: data };
      if (version !== undefined && version !== null) body.version = version;
      return api("/gemt/" + encodeURIComponent(navn), { method: "PUT", body: body });
    },
    sletGemt: function (navn) { return api("/gemt/" + encodeURIComponent(navn), { method: "DELETE" }); },

    // Vindue: profilens offentlige udgave i spillet (fx gården). Synligt uden godkendelse, hvis den voksne tillader det.
    hentVinduer: function () { return api("/vindue"); },
    hentVindue: function (id) { return api("/vindue/" + id); },
    mitVindue: function () {
      return api("/vindue/mit").catch(function (e) { if (e.status === 404) return null; throw e; });
    },
    gemVindue: function (data, preview) { return api("/vindue", { method: "PUT", body: { data: data, preview: preview || null } }); },
    sletVindue: function () { return api("/vindue", { method: "DELETE" }); },

    // Hilsner: en fast kode til en andens vindue, fx "hjerte" eller "vand:mark-3". Aldrig fri tekst.
    sendHilsen: function (vindueId, kode) { return api("/vindue/" + vindueId + "/hilsen", { method: "POST", body: { code: kode } }); },
    hentHilsner: function (efterId) { return api("/hilsner" + (efterId ? "?efter=" + encodeURIComponent(efterId) : "")); },

    // Rangliste: hver profils bedste point i spillet. Kun tal og figurer.
    sendPoint: function (point) { return api("/rangliste", { method: "POST", body: { points: point } }); },
    hentRangliste: function () { return api("/rangliste"); },
  };
})(window);
