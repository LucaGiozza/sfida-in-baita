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
    window.bgSound = {
        play: function (name) { try { if (sounds[name]) sounds[name](); } catch (e) { } },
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
