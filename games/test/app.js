// Testspil: viser den aktive spiller fra portalen. Ligger på /spil/test/ og bruges til at prøve fælles login.
(function () {
  "use strict";
  var $ = function (id) { return document.getElementById(id); };

  Stjaer.mig().then(function (mig) {
    if (!mig.loggedIn) {
      $("status").textContent = "Du er ikke logget ind.";
      $("login").hidden = false;
      return;
    }
    if (!mig.player) {
      $("status").textContent = "Lav en profil først.";
      $("switch").hidden = false;
      return;
    }
    $("player").hidden = false;
    $("avatar").textContent = mig.player.avatarEmoji;
    $("avatar").setAttribute("aria-label", mig.player.avatarName);
    $("name").textContent = mig.player.name || mig.player.avatarName;
    $("admin").hidden = mig.roles.indexOf("admin") < 0;
    $("status").textContent = mig.player.isAdult ? "Den voksne spiller." : "Et barn spiller.";
    $("switch").hidden = false;
    $("stars").hidden = false;
    draw();
    load();
  }).catch(function () {
    $("status").textContent = "Kunne ikke nå Stjær Spillet. Prøv igen senere.";
  });

  // Lille test af indholdslageret: tegn en tilfældig stjerne, gem den, og vis godkendte + egne.
  var star = null;
  function draw() {
    var c = $("canvas"), g = c.getContext("2d");
    star = { hue: Math.floor(Math.random() * 360), points: 5 + Math.floor(Math.random() * 4) };
    g.fillStyle = "#fdf6e3"; g.fillRect(0, 0, c.width, c.height);
    g.fillStyle = "hsl(" + star.hue + ", 80%, 55%)";
    g.beginPath();
    for (var i = 0; i < star.points * 2; i++) {
      var r = i % 2 ? 30 : 70, a = Math.PI * i / star.points - Math.PI / 2;
      g.lineTo(80 + r * Math.cos(a), 80 + r * Math.sin(a));
    }
    g.closePath(); g.fill();
  }

  var statusText = { pending: "Venter", approved: "Godkendt", rejected: "Ikke godkendt", hidden: "Skjult" };
  function load() {
    Stjaer.hent("stjerne").then(function (res) {
      var list = $("list");
      list.textContent = "";
      res.items.forEach(function (item) {
        var li = document.createElement("li");
        li.setAttribute("data-testid", "star");
        if (item.previewUrl) {
          var img = document.createElement("img");
          img.src = item.previewUrl; img.alt = ""; img.width = 64; img.height = 64;
          li.appendChild(img);
        }
        var who = document.createElement("span");
        who.textContent = (item.creator ? item.creator.avatarEmoji + " " : "") + (item.mine ? statusText[item.status] : "");
        li.appendChild(who);
        list.appendChild(li);
      });
    });
  }

  $("save").addEventListener("click", function () {
    $("save").disabled = true;
    Stjaer.gem("stjerne", "Stjerne", star, $("canvas").toDataURL("image/png"))
      .then(function () { $("saved").textContent = "Gemt! Den venter på godkendelse."; draw(); load(); })
      .catch(function (e) { $("saved").textContent = e.message; })
      .then(function () { $("save").disabled = false; });
  });

  $("login").addEventListener("click", function () { Stjaer.logInd(); });
  $("switch").addEventListener("click", function () { Stjaer.skiftSpiller(); });
})();
