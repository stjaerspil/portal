// Testspil: viser den aktive spiller fra portalen. Bruges til at prøve fælles login på et subdomæne.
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
  }).catch(function () {
    $("status").textContent = "Kunne ikke nå Stjær Spillet. Prøv igen senere.";
  });

  $("login").addEventListener("click", function () { Stjaer.logInd(); });
  $("switch").addEventListener("click", function () { Stjaer.skiftSpiller(); });
})();
