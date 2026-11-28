// Funzioni JavaScript minime usate dall'app Blazor.
// Tutto il resto della logica è in C#.
(function () {
    'use strict';

    // ---------- Salvataggio locale ----------
    window.bgStore = {
        get: function (key) {
            try { return window.localStorage.getItem(key); } catch (e) { return null; }
        },
        // Restituisce null se ok, altrimenti il messaggio d'errore (es. memoria piena).
        set: function (key, value) {
            try { window.localStorage.setItem(key, value); return null; }
            catch (e) { return (e && e.name ? e.name + ': ' : '') + (e && e.message ? e.message : 'errore'); }
        },
        remove: function (key) {
            try { window.localStorage.removeItem(key); } catch (e) { }
        }
    };

    // ---------- File: download del backup ----------
    window.bgFiles = {
        download: function (fileName, text) {
            const blob = new Blob([text], { type: 'application/json' });
            const url = URL.createObjectURL(blob);
            const a = document.createElement('a');
            a.href = url;
            a.download = fileName;
            document.body.appendChild(a);
            a.click();
            a.remove();
            setTimeout(function () { URL.revokeObjectURL(url); }, 2000);
        }
    };

    // ---------- Schermo sempre acceso ----------
    let wakeLock = null;
    let wakeWanted = false;
    async function requestWake() {
        if (!('wakeLock' in navigator)) return false;
        try {
            wakeLock = await navigator.wakeLock.request('screen');
            wakeLock.addEventListener('release', function () { wakeLock = null; });
            return true;
        } catch (e) { return false; }
    }
    document.addEventListener('visibilitychange', function () {
        if (wakeWanted && document.visibilityState === 'visible' && !wakeLock) requestWake();
    });
    window.bgScreen = {
        keepAwake: async function (on) {
            wakeWanted = !!on;
            if (on) return await requestWake();
            if (wakeLock) { try { await wakeLock.release(); } catch (e) { } wakeLock = null; }
            return false;
        },
        isAwake: function () { return !!wakeLock; },
        supported: function () { return 'wakeLock' in navigator; }
    };

    // ---------- Suoni sintetizzati (nessun file audio) ----------
    let ctx = null;
    function audio() {
        if (!ctx) {
            const C = window.AudioContext || window.webkitAudioContext;
            if (!C) return null;
            ctx = new C();
        }
        if (ctx.state === 'suspended') ctx.resume();
        return ctx;
    }
    function tone(freq, start, dur, type, gain) {
        const a = audio();
        if (!a) return;
        const t0 = a.currentTime + start;
        const osc = a.createOscillator();
        const g = a.createGain();
        osc.type = type || 'sine';
        osc.frequency.setValueAtTime(freq, t0);
        g.gain.setValueAtTime(0.0001, t0);
        g.gain.exponentialRampToValueAtTime(gain || 0.2, t0 + 0.015);
        g.gain.exponentialRampToValueAtTime(0.0001, t0 + dur);
        osc.connect(g).connect(a.destination);
        osc.start(t0);
        osc.stop(t0 + dur + 0.05);
    }
    const sounds = {
        correct: function () { tone(660, 0, 0.18, 'triangle', 0.25); tone(990, 0.12, 0.32, 'triangle', 0.25); },
        wrong: function () { tone(180, 0, 0.45, 'sawtooth', 0.12); tone(150, 0.05, 0.45, 'square', 0.06); },
        reveal: function () { tone(520, 0, 0.12, 'sine', 0.18); tone(780, 0.08, 0.2, 'sine', 0.15); },
        tick: function () { tone(1200, 0, 0.06, 'square', 0.06); },
        timeup: function () { tone(440, 0, 0.6, 'sawtooth', 0.12); tone(330, 0.25, 0.8, 'sawtooth', 0.12); },
        fanfare: function () { [523, 659, 784, 1047].forEach(function (f, i) { tone(f, i * 0.14, 0.4, 'triangle', 0.2); }); },
        halve: function () { tone(400, 0, 0.12, 'square', 0.1); tone(200, 0.1, 0.35, 'square', 0.1); }
    };
    // ---------- Jingle della vittoria ----------
    // Un inno originale di circa 22 secondi, suonato dal sintetizzatore del browser (nessun file).
    // Se nel progetto c'è il file wwwroot/audio/vittoria.mp3, viene suonato quello al suo posto.
    let victoryNodes = [];
    let victoryMaster = null;
    let victoryFile = null;

    function stopVictory() {
        try { if (victoryFile) { victoryFile.pause(); victoryFile.currentTime = 0; } } catch (e) { }
        victoryFile = null;
        const a = ctx;
        if (victoryMaster && a) {
            try {
                victoryMaster.gain.cancelScheduledValues(a.currentTime);
                victoryMaster.gain.setTargetAtTime(0.0001, a.currentTime, 0.05);
            } catch (e) { }
        }
        const nodes = victoryNodes;
        victoryNodes = [];
        victoryMaster = null;
        setTimeout(function () { nodes.forEach(function (n) { try { n.stop(); } catch (e) { } }); }, 300);
    }

    function synthVictory() {
        const a = audio();
        if (!a) return;
        const master = a.createGain();
        master.gain.value = 0.9;
        master.connect(a.destination);
        victoryMaster = master;
        const t0 = a.currentTime + 0.08;
        const beat = 0.7;                       // secondi per battito: lento e solenne

        // una nota: attacco morbido, tenuta, rilascio
        function note(freq, startBeat, beats, type, gain, attack) {
            const s = t0 + startBeat * beat, d = beats * beat;
            const osc = a.createOscillator(), g = a.createGain();
            osc.type = type;
            osc.frequency.setValueAtTime(freq, s);
            g.gain.setValueAtTime(0.0001, s);
            g.gain.exponentialRampToValueAtTime(gain, s + (attack || 0.03));
            g.gain.setValueAtTime(gain, s + Math.max(attack || 0.03, d - 0.12));
            g.gain.exponentialRampToValueAtTime(0.0001, s + d + 0.1);
            osc.connect(g).connect(master);
            osc.start(s);
            osc.stop(s + d + 0.15);
            victoryNodes.push(osc);
        }
        const N = { C3: 130.81, F3: 174.61, G3: 196.00, A3: 220.00, C4: 261.63, D4: 293.66, E4: 329.63, F4: 349.23, G4: 392.00, A4: 440.00, B4: 493.88,
                    C5: 523.25, D5: 587.33, E5: 659.25, F5: 698.46, G5: 783.99, A5: 880.00, C6: 1046.50 };

        // melodia: otto battute da quattro, [nota, durata in battiti]
        const melody = [
            ['G4', 1.5], ['C5', 0.5], ['E5', 2],
            ['D5', 1.5], ['C5', 0.5], ['A4', 2],
            ['F4', 1], ['A4', 1], ['C5', 1], ['F5', 1],
            ['E5', 3], [null, 1],
            ['G4', 1.5], ['C5', 0.5], ['E5', 1], ['G5', 1],
            ['A5', 2], ['G5', 1], ['E5', 1],
            ['F5', 1], ['E5', 1], ['D5', 2],
            ['C5', 4]
        ];
        let at = 0;
        melody.forEach(function (m) {
            if (m[0]) {
                note(N[m[0]], at, m[1], 'sawtooth', 0.085, 0.04);       // ottoni
                note(N[m[0]] * 2, at, m[1], 'triangle', 0.035, 0.04);    // brillantezza all'ottava
            }
            at += m[1];
        });

        // accordi e basso, una battuta ciascuno: Do, La minore, Fa, Do, Do, Fa, Sol, Do
        const chords = [
            ['C4', 'E4', 'G4', 'C3'], ['A3', 'C4', 'E4', 'A3'], ['F3', 'A3', 'C4', 'F3'], ['C4', 'E4', 'G4', 'C3'],
            ['C4', 'E4', 'G4', 'C3'], ['F3', 'A3', 'C4', 'F3'], ['G3', 'B4', 'D4', 'G3'], ['C4', 'E4', 'G4', 'C3']
        ];
        chords.forEach(function (c, bar) {
            const last = bar === chords.length - 1;
            c.slice(0, 3).forEach(function (n) { note(N[n], bar * 4, last ? 6 : 4, 'triangle', 0.05, 0.25); });
            note(N[c[3]] / 2, bar * 4, last ? 6 : 4, 'sine', 0.16, 0.05);
            // colpi di grancassa sul primo e sul terzo tempo
            [0, 2].forEach(function (b) { note(55, bar * 4 + b, 0.35, 'sine', 0.22, 0.005); });
        });
        // finale: accordo pieno in crescendo e campanella
        ['C5', 'E5', 'G5', 'C6'].forEach(function (n, i) { note(N[n], 28 + i * 0.25, 5.5 - i * 0.25, 'triangle', 0.06, 0.05); });
        master.gain.setValueAtTime(0.9, t0 + 28 * beat);
        master.gain.linearRampToValueAtTime(1.15, t0 + 30 * beat);
        master.gain.setValueAtTime(1.15, t0 + 32 * beat);
        master.gain.exponentialRampToValueAtTime(0.0001, t0 + 34.5 * beat);
    }

    function playVictory() {
        stopVictory();
        // prima prova il file scelto dal conduttore; se non c'è, suona il jingle incluso
        try {
            const file = new Audio(new URL('audio/vittoria.mp3', document.baseURI).href);
            let done = false;
            const fallback = function () { if (done) return; done = true; victoryFile = null; synthVictory(); };
            file.addEventListener('error', fallback);
            file.addEventListener('canplaythrough', function () {
                if (done) return; done = true; victoryFile = file;
                file.play().catch(function () { victoryFile = null; synthVictory(); });
            });
            setTimeout(fallback, 1500);     // nessuna risposta in tempo: non si resta in silenzio
            file.load();
        } catch (e) { synthVictory(); }
    }

    window.bgSound = {
        play: function (name) {
            try {
                if (name === 'victory') playVictory();
                else if (sounds[name]) sounds[name]();
            } catch (e) { }
        },
        stop: function () { try { stopVictory(); } catch (e) { } },
        unlock: function () { try { audio(); } catch (e) { } }
    };

    // ---------- Cartina ----------
    // Il punto toccato si calcola nell'istante del tocco: se la cartina sta
    // ancora scorrendo per inerzia, un calcolo fatto dopo sarebbe sbagliato.
    let lastMapRel = null;
    document.addEventListener('click', function (e) {
        const canvas = e.target && e.target.closest ? e.target.closest('.map-canvas') : null;
        if (!canvas) return;
        const r = canvas.getBoundingClientRect();
        lastMapRel = [
            Math.min(1, Math.max(0, (e.clientX - r.left) / r.width)),
            Math.min(1, Math.max(0, (e.clientY - r.top) / r.height))
        ];
    }, true);

    window.bgMap = {
        // Ultimo punto toccato sulla cartina, in coordinate relative (0..1).
        lastRel: function () { return lastMapRel; },
        // Punto toccato in coordinate relative (0..1) rispetto all'elemento.
        rel: function (el, clientX, clientY) {
            if (!el) return [0.5, 0.5];
            const r = el.getBoundingClientRect();
            const x = (clientX - r.left) / r.width;
            const y = (clientY - r.top) / r.height;
            return [Math.min(1, Math.max(0, x)), Math.min(1, Math.max(0, y))];
        },
        // Centro visibile in coordinate relative.
        center: function (viewport) {
            if (!viewport) return [0.5, 0.5];
            const w = viewport.scrollWidth || 1, h = viewport.scrollHeight || 1;
            return [(viewport.scrollLeft + viewport.clientWidth / 2) / w, (viewport.scrollTop + viewport.clientHeight / 2) / h];
        },
        // Porta il punto relativo (x, y) al centro della vista.
        setCenter: function (viewport, x, y, smooth) {
            if (!viewport) return;
            const left = x * viewport.scrollWidth - viewport.clientWidth / 2;
            const top = y * viewport.scrollHeight - viewport.clientHeight / 2;
            viewport.scrollTo({ left: Math.max(0, left), top: Math.max(0, top), behavior: smooth ? 'smooth' : 'auto' });
        },
        size: function (viewport) {
            if (!viewport) return [1, 1];
            return [viewport.clientWidth, viewport.clientHeight];
        }
    };

    // ---------- Ruota del sorteggio ----------
    window.bgWheel = {
        // Fa girare la ruota da "from" a "to" gradi in "ms" millisecondi, rallentando alla fine.
        // Usa requestAnimationFrame e non le animazioni CSS: così gira sempre, anche se il
        // dispositivo ha le animazioni di sistema disattivate. La promessa si chiude a ruota ferma.
        spin: function (el, from, to, ms) {
            return new Promise(function (resolve) {
                if (!el) { resolve(); return; }
                const ease = function (t) { return 1 - Math.pow(1 - t, 4); };
                let start = null;
                function frame(now) {
                    if (start === null) start = now;
                    const t = Math.min(1, (now - start) / ms);
                    el.style.transform = 'rotate(' + (from + (to - from) * ease(t)) + 'deg)';
                    if (t < 1) requestAnimationFrame(frame);
                    else resolve();
                }
                requestAnimationFrame(frame);
            });
        }
    };

    // ---------- QR code (libreria qrcode-generator, inclusa nell'app) ----------
    window.bgQr = {
        // Restituisce l'SVG del QR per il testo dato, oppure stringa vuota.
        svg: function (text) {
            try {
                if (typeof qrcode !== 'function') return '';
                const qr = qrcode(0, 'M');
                qr.addData(text);
                qr.make();
                return qr.createSvgTag({ cellSize: 4, margin: 4, scalable: true });
            } catch (e) { return ''; }
        }
    };

    // Impedisce il menu del tasto lungo sulle immagini del gioco.
    document.addEventListener('contextmenu', function (e) {
        if (e.target && e.target.closest && e.target.closest('.no-menu, img')) e.preventDefault();
    });
})();
