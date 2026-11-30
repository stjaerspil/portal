// Forsidens landsbylyde: svag vind, fugle og en gang imellem en hund, en kat, en and, et dyt eller kirkeklokken.
// Alt laves i browseren (Web Audio), så der er ingen lydfiler at hente og ingen licenser.
// Browsere giver først lyd efter et tryk, så lyden starter ved første berøring.
// Knappen [data-lyd-knap] i menuen slår lyden til og fra; valget huskes i localStorage.
(function (global) {
    'use strict';
    var KEY = 'stjaer:lyd-slukket';   // samme nøgle som spillenes stjaer-lyd.js
    var LEVEL = 0.9;                  // samlet styrke; hold den lav

    /* ---------- Lydene. Hver tager (lydkontekst, udgang, starttid) og kan også tegnes til en fil. ---------- */

    function noise(c) {
        var b = c.createBuffer(1, c.sampleRate * 2, c.sampleRate), d = b.getChannelData(0);
        for (var i = 0; i < d.length; i++) d[i] = Math.random() * 2 - 1;
        return b;
    }

    // Kurve for styrken: stille -> top -> stille.
    function env(c, out, t, attack, dur, peak) {
        var g = c.createGain();
        g.gain.setValueAtTime(0.0001, t);
        g.gain.exponentialRampToValueAtTime(peak, t + attack);
        g.gain.exponentialRampToValueAtTime(0.0001, t + dur);
        g.connect(out);
        return g;
    }

    function osc(c, type, t, dur) {
        var o = c.createOscillator();
        o.type = type; o.start(t); o.stop(t + dur + 0.05);
        return o;
    }

    function filter(c, type, freq, q) {
        var f = c.createBiquadFilter();
        f.type = type; f.frequency.value = freq; f.Q.value = q || 1;
        return f;
    }

    // Vinden: støj gennem et lavpasfilter, der langsomt ånder. Kører, til stop() kaldes.
    function wind(c, out, buf) {
        var src = c.createBufferSource(), lp = filter(c, 'lowpass', 800, 0.4), g = c.createGain();
        var lfo = c.createOscillator(), depth = c.createGain();
        src.buffer = buf; src.loop = true;
        g.gain.value = 0.06; lfo.frequency.value = 0.07; depth.gain.value = 0.03;
        lfo.connect(depth); depth.connect(g.gain);
        src.connect(lp); lp.connect(g); g.connect(out);
        src.start(); lfo.start();
    }

    function bird(c, out, t, rnd) {
        var base = 2600 + rnd() * 2000, n = 2 + Math.floor(rnd() * 4), trill = rnd() < 0.4;
        for (var k = 0; k < n; k++) {
            var s = t + k * (trill ? 0.07 : 0.16 + rnd() * 0.06), dur = trill ? 0.05 : 0.11;
            var o = osc(c, 'sine', s, dur), f = base * (trill ? 1 : 0.9 + rnd() * 0.25);
            o.frequency.setValueAtTime(f * 1.25, s);
            o.frequency.exponentialRampToValueAtTime(f * (trill ? 1.1 : 0.8), s + dur);
            o.connect(env(c, out, s, 0.012, dur, 0.12));
        }
    }

    function dog(c, out, t, rnd, buf) {
        var big = rnd() < 0.4, f0 = big ? 300 : 440, n = 2 + Math.floor(rnd() * 2);
        for (var k = 0; k < n; k++) {
            var s = t + k * (0.26 + rnd() * 0.05), dur = big ? 0.2 : 0.15;
            var o = osc(c, 'sawtooth', s, dur), bp = filter(c, 'bandpass', big ? 700 : 950, 1.4), g = env(c, out, s, 0.012, dur, 0.3);
            o.frequency.setValueAtTime(f0, s);
            o.frequency.exponentialRampToValueAtTime(f0 * 0.45, s + dur);
            o.connect(bp); bp.connect(g);
            // lidt hæs luft oveni
            var nz = c.createBufferSource(), nbp = filter(c, 'bandpass', 1300, 0.8), ng = env(c, out, s, 0.01, dur * 0.8, 0.07);
            nz.buffer = buf; nz.start(s, rnd()); nz.stop(s + dur);
            nz.connect(nbp); nbp.connect(ng);
        }
    }

    function cat(c, out, t, rnd) {
        var f0 = 520 + rnd() * 120, dur = 0.65 + rnd() * 0.2;
        var o = osc(c, 'sawtooth', t, dur), bp = filter(c, 'bandpass', 1000, 3.5), lp = filter(c, 'lowpass', 3200, 0.7);
        var g = c.createGain();
        o.frequency.setValueAtTime(f0, t);
        o.frequency.linearRampToValueAtTime(f0 * 1.45, t + dur * 0.3);
        o.frequency.linearRampToValueAtTime(f0 * 1.1, t + dur);
        bp.frequency.setValueAtTime(900, t);                              // "mi-"
        bp.frequency.linearRampToValueAtTime(2300, t + dur * 0.3);        // "-a-"
        bp.frequency.linearRampToValueAtTime(1000, t + dur);              // "-u"
        g.gain.setValueAtTime(0.0001, t);
        g.gain.exponentialRampToValueAtTime(0.32, t + dur * 0.25);
        g.gain.setValueAtTime(0.32, t + dur * 0.55);
        g.gain.exponentialRampToValueAtTime(0.0001, t + dur);
        o.connect(bp); bp.connect(lp); lp.connect(g); g.connect(out);
    }

    function duck(c, out, t, rnd) {
        var n = 2 + Math.floor(rnd() * 3);
        for (var k = 0; k < n; k++) {
            var s = t + k * 0.19, dur = 0.11;
            var o = osc(c, 'sawtooth', s, dur), bp = filter(c, 'bandpass', 1500, 4);
            o.frequency.setValueAtTime(360, s);
            o.frequency.exponentialRampToValueAtTime(270, s + dur);
            o.connect(bp); bp.connect(env(c, out, s, 0.01, dur, 0.3));
        }
    }

    // Et venligt lille dyt: to toner, to korte tryk.
    function honk(c, out, t, rnd) {
        var low = 370 + rnd() * 60, lp = filter(c, 'lowpass', 1700, 0.7);
        lp.connect(out);
        [[0, 0.11], [0.17, 0.2]].forEach(function (b) {
            [low, low * 1.26].forEach(function (f) {
                var o = osc(c, 'square', t + b[0], b[1]), g = c.createGain();
                o.frequency.value = f;
                g.gain.setValueAtTime(0.0001, t + b[0]);
                g.gain.exponentialRampToValueAtTime(0.035, t + b[0] + 0.015);
                g.gain.setValueAtTime(0.035, t + b[0] + b[1] - 0.03);
                g.gain.exponentialRampToValueAtTime(0.0001, t + b[0] + b[1]);
                o.connect(g); g.connect(lp);
            });
        });
    }

    // Kirkeklokken: grundtone plus skæve overtoner, der dør hurtigere ud.
    var PARTIALS = [[0.5, 0.22, 2.4], [1, 0.5, 2.1], [1.19, 0.18, 1.5], [1.5, 0.14, 1.2], [2, 0.2, 1.0], [2.51, 0.08, 0.7], [3.01, 0.05, 0.45]];
    function bell(c, out, t, rnd) {
        var n = 2 + Math.floor(rnd() * 2);
        for (var k = 0; k < n; k++) PARTIALS.forEach(function (p) {
            var s = t + k * 1.1, o = osc(c, 'sine', s, p[2]);
            o.frequency.value = 392 * p[0];
            o.connect(env(c, out, s, 0.012, p[2], p[1] * 0.16));
        });
    }

    // Hvor tit hver lyd kommer (vægte) og hvor længe den cirka varer.
    var EVENTS = [[bird, 9, 1], [dog, 3, 1], [cat, 3, 1], [duck, 2, 1], [honk, 3, 0.5], [bell, 1, 3.5]];

    function pick(rnd, last) {
        var list = EVENTS.filter(function (e) { return e[0] === bird || e[0] !== last; }), sum = 0, r;
        list.forEach(function (e) { sum += e[1]; });
        r = rnd() * sum;
        for (var i = 0; i < list.length; i++) { r -= list[i][1]; if (r < 0) return list[i]; }
        return list[0];
    }

    // Spiller én tilfældig lyd et sted i lydbilledet (venstre/højre). Returnerer lyden, så den næste kan blive en anden.
    function playRandom(c, out, t, rnd, buf, last) {
        var e = pick(rnd, last), dest = out;
        if (c.createStereoPanner) { dest = c.createStereoPanner(); dest.pan.value = rnd() * 1.4 - 0.7; dest.connect(out); }
        e[0](c, dest, t, rnd, buf);
        return e;
    }

    /* ---------- Afspilning på siden ---------- */

    var AC = global.AudioContext || global.webkitAudioContext;
    var knap = document.querySelector('[data-lyd-knap]');
    var muted = false, ctx = null, master = null, buf = null, timer = 0, last = null;
    try { muted = global.localStorage.getItem(KEY) === '1'; } catch (e) { /* privat vindue */ }

    function show() {
        document.documentElement.dataset.lyd = muted ? 'fra' : ctx && ctx.state === 'running' ? 'spiller' : 'venter';
        if (!knap) return;
        knap.hidden = !AC;
        knap.setAttribute('aria-pressed', String(!muted));
        knap.querySelector('[data-lyd-ikon]').textContent = muted ? '🔇' : '🔊';
        knap.querySelector('[data-lyd-tekst]').textContent = muted ? 'Lyd er slukket' : 'Lyd er tændt';
    }

    function next(first) {
        clearTimeout(timer);
        // Sparsomt: 5-12 sekunder mellem lydene. Den første kommer hurtigt, så man opdager, at der er lyd.
        timer = setTimeout(function () {
            if (!muted && ctx.state === 'running' && !document.hidden) last = playRandom(ctx, master, ctx.currentTime + 0.05, Math.random, buf, last && last[0]);
            next(false);
        }, first ? 1200 : 5000 + Math.random() * 7000 + (last ? last[2] * 1000 : 0));
    }

    // Kaldes ved tryk: lav lyden første gang, og væk den, hvis browseren har sat den på pause.
    function wake() {
        if (!AC || muted || document.hidden) return;
        if (!ctx) {
            ctx = new AC();
            master = ctx.createGain();
            master.gain.setValueAtTime(0.0001, ctx.currentTime);
            master.gain.exponentialRampToValueAtTime(LEVEL, ctx.currentTime + 2);
            master.connect(ctx.destination);
            buf = noise(ctx);
            wind(ctx, master, buf);
            ctx.addEventListener('statechange', show);
            next(true);
        }
        if (ctx.state !== 'running') ctx.resume().then(show, function () { /* venter på næste tryk */ });
        show();
    }

    function sleep() {
        if (ctx && ctx.state === 'running') ctx.suspend().then(show, function () { });
    }

    if (AC) {
        ['pointerup', 'touchend', 'click', 'keydown'].forEach(function (ev) { global.addEventListener(ev, wake, true); });
        document.addEventListener('visibilitychange', function () { if (document.hidden) sleep(); else if (ctx) wake(); });
        global.addEventListener('pagehide', sleep);
        if (knap) knap.addEventListener('click', function () {
            muted = !muted;
            try { global.localStorage.setItem(KEY, muted ? '1' : '0'); } catch (e) { /* ok */ }
            if (muted) sleep(); else wake();
            show();
        });
    }
    show();

    // Til test og forhåndslytning: de samme lyde kan tegnes ind i en OfflineAudioContext.
    global.StjaerLandsby = { noise: noise, wind: wind, playRandom: playRandom, lyde: { bird: bird, dog: dog, cat: cat, duck: duck, honk: honk, bell: bell } };
})(window);
