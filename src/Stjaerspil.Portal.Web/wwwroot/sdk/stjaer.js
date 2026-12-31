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
//   const { best, newBest, rank } = await Stjaer.sendPoint(1234, 2);  // en runde til spillets rangliste for bane 2 (kræver login)
//   const { items, mine } = await Stjaer.hentRangliste(2);  // top 100 og ens egen plads (bane 2; udeladt: hele spillet)
//   await Stjaer.sendRunde({ level: 2, points: 1234, trophy: "bronze" });  // statistik over spillede runder, også uden login
//   Besøget i spillet (hvor længe det er fremme) tælles af sig selv, også uden login. Spillet skal ikke gøre noget.
//   Stjaer.spil                       // spillets faste navn: <meta name="stjaer-spil" content="orm">, ellers ud fra stien
(function (global) {
  "use strict";
  var script = document.currentScript;
  var portal = script && script.src ? new URL(script.src).origin : global.location.origin;
  var sameOrigin = portal === global.location.origin;
  // Spillet ligger på portalens domæne under /spil/<spil>/. Navnet sendes med, så portalen ved, hvis indhold det er.
  var match = sameOrigin ? /^\/spil\/([a-z0-9](?:[a-z0-9-]*[a-z0-9])?)(?:\/|$)/.exec(global.location.pathname) : null;
  // Et spil, hvis adresse ikke er dets navn, skriver navnet i <meta name="stjaer-spil"> før dette script. Gemte data hører til navnet.
  var meta = match ? document.querySelector('meta[name="stjaer-spil"]') : null;
  var fast = meta && /^[a-z0-9](?:[a-z0-9-]*[a-z0-9])?$/.test(meta.content) ? meta.content : null;
  var spil = fast || (match ? match[1] : null);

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

  // Kaldet gælder netop den spiller (id fra mig()), også når der er skiftet i en anden fane imens. Uden spiller gælder den valgte.
  function forSpiller(spiller, init) {
    var o = init || {};
    if (spiller) o.headers = { "X-Stjaer-Spiller": spiller };
    return o;
  }

  // Et tilfældigt id for enheden (til statistik over spillede runder og besøg), lavet første gang og gemt i localStorage.
  // Det kan ikke føres tilbage til en person og deles af alle spil på enheden.
  function enhed() {
    var key = "stjaer:enhed";
    try {
      var id = global.localStorage.getItem(key);
      if (id && /^[0-9a-f-]{36}$/.test(id)) return id;
      id = global.crypto && global.crypto.randomUUID ? global.crypto.randomUUID() : nytId();
      global.localStorage.setItem(key, id);
      return id;
    } catch (e) {
      return null;
    }
  }

  function nytId() {
    var b = new Uint8Array(16);
    global.crypto.getRandomValues(b);
    b[6] = (b[6] & 0x0f) | 0x40;
    b[8] = (b[8] & 0x3f) | 0x80;
    var h = Array.prototype.map.call(b, function (x) { return (x + 0x100).toString(16).slice(1); }).join("");
    return h.slice(0, 8) + "-" + h.slice(8, 12) + "-" + h.slice(12, 16) + "-" + h.slice(16, 20) + "-" + h.slice(20);
  }

  // Developer mode (kun i den fane, hvor en voksen har tastet koden på forsiden): spillet tæller ikke i statistikken, og et spil under
  // udvikling sender ikke point. Uden nøglen i fanen er alt, som det plejer. Aktiviteten meldes af /sdk/udvikler.js.
  var udvikler = false, underUdvikling = false;
  try {
    udvikler = sameOrigin && !!global.sessionStorage.getItem("stjaer:udvikler");
    underUdvikling = udvikler && JSON.parse(global.sessionStorage.getItem("stjaer:udvikler-spil") || "[]").some(function (sti) {
      return global.location.pathname.indexOf(sti) === 0;
    });
  } catch (e) { /* ingen adgang til sessionStorage */ }

  // Statistikken skal kun vise, hvad børnene spiller. Automatiske browsere og søgerobotter tæller ikke med, og en browser kan
  // meldes fra ved at åbne et spil med ?tael=nej (og til igen med ?tael=ja). Det huskes i localStorage for alle spil.
  var talt = (function () {
    var key = "stjaer:tael-ikke";
    var valg = /[?&]tael=(ja|nej)(?:&|$)/.exec(global.location.search);
    var fra = valg ? valg[1] === "nej" : false;
    try {
      if (valg && fra) global.localStorage.setItem(key, "1");
      else if (valg) global.localStorage.removeItem(key);
      else fra = global.localStorage.getItem(key) !== null;
    } catch (e) { /* uden localStorage gælder valget kun denne side */ }
    var n = global.navigator || {};
    return !udvikler && !fra && !n.webdriver && !/bot[/-]|crawl|spider|headless|lighthouse/i.test(n.userAgent || "");
  })();

  // Besøget: meldes, når spillet åbnes, og derefter tiden, spillet har været fremme på skærmen. Fejl er uden betydning
  // for spillet.
  function taelBesoeg() {
    if (!spil || !talt) return;
    var besoeg, sekunder = 0, sendt = -1, fra = null;
    try { besoeg = nytId(); } catch (e) { return; }
    function synlig() { return document.visibilityState !== "hidden"; }
    function maal() {
      var nu = Date.now();
      // Er der gået længe mellem to målinger, har enheden sovet, og så tæller tiden ikke.
      if (fra !== null) sekunder += Math.max(0, Math.min(nu - fra, 30000)) / 1000;
      fra = synlig() ? nu : null;
    }
    function meld() {
      var s = Math.min(Math.floor(sekunder), 43200);
      if (s === sendt) return;
      sendt = s;
      try {
        api("/visits", { method: "POST", keepalive: true, body: { visit: besoeg, device: enhed(), seconds: s } }).catch(function () {});
      } catch (e) { /* meget gammel browser */ }
    }
    function forlad() { maal(); meld(); }
    maal();
    meld();
    global.setInterval(function () { maal(); if (fra !== null && sekunder - sendt >= 60) meld(); }, 15000);
    document.addEventListener("visibilitychange", function () { if (synlig()) maal(); else forlad(); });
    global.addEventListener("pagehide", function () { forlad(); fra = null; });
    global.addEventListener("pageshow", function (e) { if (e.persisted) maal(); });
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
    // spiller (valgfri, også ved vinduer og hilsner): id'et på den, det hører til. Så kan det ikke havne hos en søskende.
    gemtListe: function () { return api("/gemt"); },
    hentGemt: function (navn, spiller) {
      return api("/gemt/" + encodeURIComponent(navn), forSpiller(spiller)).catch(function (e) { if (e.status === 404) return null; throw e; });
    },
    // version (valgfri): den version man sidst hentede, 0 hvis intet fandtes. Ved 409 har fejlen .current (portalens udgave).
    gemGemt: function (navn, data, version, spiller) {
      var body = { data: data };
      if (version !== undefined && version !== null) body.version = version;
      return api("/gemt/" + encodeURIComponent(navn), forSpiller(spiller, { method: "PUT", body: body }));
    },
    sletGemt: function (navn) { return api("/gemt/" + encodeURIComponent(navn), { method: "DELETE" }); },

    // Vindue: profilens offentlige udgave i spillet (fx gården). Synligt uden godkendelse, hvis den voksne tillader det.
    hentVinduer: function () { return api("/vindue"); },
    hentVindue: function (id) { return api("/vindue/" + id); },
    mitVindue: function () {
      return api("/vindue/mit").catch(function (e) { if (e.status === 404) return null; throw e; });
    },
    gemVindue: function (data, preview, spiller) {
      return api("/vindue", forSpiller(spiller, { method: "PUT", body: { data: data, preview: preview || null } }));
    },
    sletVindue: function () { return api("/vindue", { method: "DELETE" }); },

    // Hilsner: en fast kode til en andens vindue, fx "hjerte" eller "vand:mark-3". Aldrig fri tekst.
    sendHilsen: function (vindueId, kode, spiller) {
      return api("/vindue/" + vindueId + "/hilsen", forSpiller(spiller, { method: "POST", body: { code: kode } }));
    },
    hentHilsner: function (efterId, spiller) {
      return api("/hilsner" + (efterId ? "?efter=" + encodeURIComponent(efterId) : ""), forSpiller(spiller));
    },

    // Rangliste: hver profils bedste point i spillet, pr. bane (level; udeladt: hele spillet). Kun tal og figurer.
    sendPoint: function (point, level) {
      if (underUdvikling) {
        // Samme svar, som når ingen er logget ind
        var e = new Error("Et spil under udvikling sender ikke point.");
        e.status = 401;
        return Promise.reject(e);
      }
      return api("/leaderboard", { method: "POST", body: level ? { points: point, level: level } : { points: point } });
    },
    hentRangliste: function (level) { return api("/leaderboard" + (level ? "?level=" + encodeURIComponent(level) : "")); },

    // Barnets stjerner i spillet lagt sammen, til siden "Mine stjerner". Portalen husker det højeste tal. Kræver login.
    sendStjerner: function (antal) {
      if (underUdvikling) return Promise.resolve(null);
      return api("/stars", { method: "POST", body: { stars: antal } });
    },

    // Spillede runder: hver færdig runde, også uden login, til statistik. Kun tal og enhedens tilfældige id.
    // Tæller browseren ikke med, får spillet samme svar som ellers, så det ikke prøver igen.
    sendRunde: function (runde) {
      if (!talt) return Promise.resolve(null);
      var r = runde || {};
      return api("/rounds", { method: "POST", body: { level: r.level || 0, points: r.points, trophy: r.trophy || null, device: enhed() } });
    },
  };

  taelBesoeg();
  if (udvikler) {
    var aktiv = document.createElement("script");
    aktiv.src = portal + "/sdk/udvikler.js";
    document.head.appendChild(aktiv);
  }
})(window);
