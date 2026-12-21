/* Jellyfin System Monitor – Live-Anzeige von CPU, RAM und GPU oben im Kopfbereich. (RostigerSpieler) */
(function () {
    'use strict';
    if (window.__systemMonitorLoaded) { return; }
    window.__systemMonitorLoaded = true;

    var ID = 'sysmon-widget';
    var POPUP_ID = 'sysmon-popup';
    var DROP_ID = 'sysmon-drop';
    var dropOpen = false;
    var settings = null;
    var popupOpen = false;
    var lastData = null;
    var timer = null;

    // ---------- Aussehen ----------
    var css = ''
        + '#' + ID + '{display:inline-flex;align-items:center;gap:.9em;margin:0 .8em;padding:.25em .75em;border-radius:1em;'
        + 'background:rgba(0,0,0,.28);border:1px solid rgba(255,255,255,.08);font-size:1em;line-height:1.3;white-space:nowrap;'
        + 'cursor:default;user-select:none;font-variant-numeric:tabular-nums;color:#eee;vertical-align:middle;position:relative}'
        + '#' + ID + '.sysmon-click{cursor:pointer}'
        + '#' + ID + '.sysmon-click:hover{background:rgba(255,255,255,.08)}'
        + '#' + ID + ' .sysmon-item{display:inline-flex;align-items:center;gap:.4em}'
        + '#' + ID + ' .sysmon-label{font-weight:600;opacity:.75;letter-spacing:.03em}'
        + '#' + ID + ' .sysmon-bar{width:3.6em;height:.42em;border-radius:.3em;background:rgba(255,255,255,.14);overflow:hidden}'
        + '#' + ID + ' .sysmon-fill{height:100%;width:0;border-radius:.3em;transition:width .6s ease,background-color .6s ease}'
        + '#' + ID + ' .sysmon-val{min-width:2.8em;text-align:right}'
        + '#' + ID + ' .sysmon-sub{opacity:.6;font-size:.92em}'
        + '#' + ID + '.sysmon-compact{gap:.4em;padding:.15em .45em;margin:0 .4em;background:transparent;border-color:transparent}'
        + '#' + ID + '.sysmon-compact .sysmon-item{gap:.25em}'
        + '#' + ID + '.sysmon-compact .sysmon-val{font-size:.85em;min-width:0!important}'
        + '#' + ID + ' .sysmon-mini{position:relative;display:inline-block;overflow:hidden;border-radius:.25em;background:rgba(255,255,255,.13);'
        + 'border:1px solid rgba(255,255,255,.18);vertical-align:middle;flex:none}'
        + '#' + ID + ' .sysmon-mini-h{width:3.2em;height:1.15em}'
        + '#' + ID + ' .sysmon-mini-v{width:2.3em;height:1.7em}'
        + '#' + ID + ' .sysmon-mini-fill{position:absolute;left:0;bottom:0;transition:width .6s ease,height .6s ease}'
        + '#' + ID + ' .sysmon-mini-h .sysmon-mini-fill{top:0;width:0;background-size:3.2em 100%;background-repeat:no-repeat}'
        + '#' + ID + ' .sysmon-mini-v .sysmon-mini-fill{right:0;height:0;background-size:100% 1.7em;background-position:left bottom;background-repeat:no-repeat}'
        + '#' + ID + ' .sysmon-mini-txt{position:absolute;inset:0;display:flex;align-items:center;justify-content:center;font-size:.68em;font-weight:700;'
        + 'letter-spacing:.04em;color:#fff;text-shadow:0 0 2px #000,0 0 3px #000}'
        + '#' + ID + ' .sysmon-clock{font-variant-numeric:tabular-nums;white-space:nowrap;margin:0 .35em;letter-spacing:.02em;line-height:1;align-self:center}'
        + '#' + ID + ' .sysmon-mini-lbl{text-shadow:0 0 1px #000,0 0 2px #000,0 0 3px #000,1px 1px 2px #000,-1px -1px 2px #000,1px -1px 2px #000,-1px 1px 2px #000}'
        + '#' + ID + ' .sysmon-sep{width:1px;align-self:stretch;background:rgba(255,255,255,.15)}'
        + '#' + POPUP_ID + '{position:fixed;z-index:99999;width:22em;max-width:92vw;padding:1em 1.1em;border-radius:.6em;background:#1f1f1f;'
        + 'color:#eee;box-shadow:0 .5em 2em rgba(0,0,0,.6);border:1px solid rgba(255,255,255,.1);font-size:.9em;font-variant-numeric:tabular-nums}'
        + '#' + POPUP_ID + ' h3{margin:0 0 .6em;font-size:1.05em;display:flex;justify-content:space-between;align-items:center}'
        + '#' + POPUP_ID + ' canvas{width:100%;height:7em;display:block;background:rgba(255,255,255,.04);border-radius:.4em}'
        + '#' + POPUP_ID + ' .sysmon-legend{display:flex;gap:1em;margin:.5em 0;font-size:.9em}'
        + '#' + POPUP_ID + ' .sysmon-dot{display:inline-block;width:.7em;height:.7em;border-radius:50%;margin-right:.35em;vertical-align:-.05em}'
        + '#' + POPUP_ID + ' table{width:100%;border-collapse:collapse;margin-top:.4em}'
        + '#' + POPUP_ID + ' td{padding:.18em 0}#' + POPUP_ID + ' td:last-child{text-align:right}'
        + '#' + POPUP_ID + ' .sysmon-help{display:none;margin-top:.6em;padding:.6em;border-radius:.4em;background:rgba(255,255,255,.06);font-size:.88em;line-height:1.4;white-space:normal}'
        + '#' + POPUP_ID + ' .sysmon-helpbtn{cursor:pointer;width:1.5em;height:1.5em;border-radius:50%;border:1px solid rgba(255,255,255,.35);'
        + 'background:none;color:#eee;font-weight:700;padding:0;line-height:1.4em}'
        + '#' + ID + '.sysmon-iconmode{padding:0;margin:0 .15em;gap:0;background:transparent;border-color:transparent;border-radius:50%;width:2.7em;height:2.7em;justify-content:center;cursor:pointer}'
        + '#' + ID + '.sysmon-iconmode:hover{background:rgba(255,255,255,.1)}'
        + '#' + ID + '.sysmon-iconmode.sysmon-hasclock{width:auto;border-radius:1.35em;padding:0 .5em 0 0;gap:.1em}'
        + '#' + ID + ' .sysmon-gauge{width:1.75em;height:1.75em;display:block}'
        + '#' + ID + ' .sysmon-needle{transition:transform .6s ease;transform-origin:12px 13.5px}'
        + '#' + DROP_ID + '{position:fixed;z-index:99998;min-width:15em;padding:.7em .9em;border-radius:.6em;background:#1f1f1f;color:#eee;'
        + 'box-shadow:0 .5em 2em rgba(0,0,0,.6);border:1px solid rgba(255,255,255,.1);font-size:.92em;font-variant-numeric:tabular-nums}'
        + '#' + DROP_ID + ' .sysmon-drow{display:grid;grid-template-columns:3em 1fr minmax(3.2em,auto);align-items:center;gap:.6em;margin:.35em 0}'
        + '#' + DROP_ID + '.sysmon-wide .sysmon-drow{grid-template-columns:3em 1fr 6.6em}'
        + '#' + DROP_ID + ' .sysmon-dlabel{font-weight:600;opacity:.8;overflow:hidden;text-overflow:ellipsis}'
        + '#' + DROP_ID + ' .sysmon-dhead{margin:.7em 0 .2em;padding-top:.5em;border-top:1px solid rgba(255,255,255,.12);font-size:.85em;opacity:.7;font-weight:600;letter-spacing:.03em}'
        + '#' + DROP_ID + ' .sysmon-dbar{height:.55em;border-radius:.3em;background:rgba(255,255,255,.13);overflow:hidden;position:relative}'
        + '#' + DROP_ID + ' .sysmon-dfill{position:absolute;left:0;top:0;bottom:0;background-size:11em 100%;background-repeat:no-repeat;transition:width .6s ease}'
        + '#' + DROP_ID + ' .sysmon-dval{text-align:right}'
        + '#' + DROP_ID + ' .sysmon-dsub{opacity:.6;font-size:.85em;margin:-.15em 0 .3em 3.6em}'
        + '#' + DROP_ID + ' .sysmon-dmore{display:block;width:100%;margin-top:.5em;padding:.35em;border:1px solid rgba(255,255,255,.2);border-radius:.4em;background:transparent;color:#eee;cursor:pointer;font-size:.9em}'
        + '#' + DROP_ID + ' .sysmon-dmore:hover{background:rgba(255,255,255,.08)}'
        + '@media (max-width:800px){#' + ID + ' .sysmon-bar,#' + ID + ' .sysmon-sub{display:none}#' + ID + '{gap:.6em;margin:0 .3em;padding:.2em .55em}}'
        + '@media (max-width:520px){#' + ID + ' .sysmon-label{display:none}}';
    var style = document.createElement('style');
    style.textContent = css;
    document.head.appendChild(style);

    // ---------- Sprache ----------
    var I18N = window.__smI18n || { order: ['de'], t: { de: {} } };
    var lang = 'de';
    function pickLang(setting) {
        var l = (setting || 'auto').toLowerCase();
        if (l === 'auto') {
            l = (document.documentElement.getAttribute('lang') || navigator.language || 'de').toLowerCase();
        }
        l = l.split('-')[0];
        return I18N.t[l] ? l : (I18N.t.en ? 'en' : 'de');
    }
    function T(key, vars) {
        var v = (I18N.t[lang] && I18N.t[lang][key]) || (I18N.t.de && I18N.t.de[key]) || key;
        if (vars) { Object.keys(vars).forEach(function (k) { v = v.split('{' + k + '}').join(vars[k]); }); }
        return v;
    }

    // ---------- Hilfsfunktionen ----------
    function fmt(n, d) { return Number(n).toLocaleString(lang, { minimumFractionDigits: d, maximumFractionDigits: d }); }
    function gb(bytes) { return fmt(bytes / 1073741824, bytes >= 107374182400 ? 0 : 1); }
    // Festplatten-Größe: ab 1 TB in TB, sonst in GB
    function size(bytes) {
        if (bytes >= 1099511627776) { return fmt(bytes / 1099511627776, bytes >= 10995116277760 ? 1 : 2) + ' TB'; }
        return fmt(bytes / 1073741824, bytes >= 107374182400 ? 0 : 1) + ' GB';
    }
    // Netzwerk: Geschwindigkeit als Text (Mbit/s oder MB/s) und als Anteil an der eingestellten Leitung
    function speed(bps) {
        bps = bps || 0;
        if (settings && settings.netUnit === 'mb') {
            var mb = bps / 1048576;
            if (mb < 1) { return fmt(bps / 1024, 0) + ' KB/s'; }
            return fmt(mb, mb >= 100 ? 0 : 1) + ' MB/s';
        }
        var mbit = bps * 8 / 1000000;
        if (mbit < 1) { return fmt(bps * 8 / 1000, 0) + ' kbit/s'; }
        return fmt(mbit, mbit >= 100 ? 0 : 1) + ' Mbit/s';
    }
    function netPct(bps) {
        var max = (settings && settings.netMax) || 1000;
        return Math.max(0, Math.min(100, (bps || 0) * 8 / 1000000 / max * 100));
    }

    function disks(data) { return (settings && settings.disk && data && data.disks) ? data.disks : []; }
    // Alle angezeigten Laufwerke zusammen (für die Leiste oben)
    function diskSum(list) {
        var used = 0, total = 0, ps = 0;
        list.forEach(function (d) { used += d.used || 0; total += d.total || 0; ps += d.p || 0; });
        var p = total > 0 ? used * 100 / total : (list.length ? ps / list.length : 0);
        return { p: p, used: used, total: total };
    }
    // Text je nach Einstellung „belegt“, „frei“ oder „beides“
    function diskText(d, hw, compact) {
        var mode = settings.diskDisplay || 'both';
        var free = 100 - d.p, hasGb = hw && d.total > 0;
        var r = { txt: '', sub: '' };
        if (mode === 'free') {
            r.txt = fmt(free, 0) + ' % ' + T('d_free');
            if (hasGb) { r.sub = size(d.total - d.used) + ' ' + T('d_free'); }
        } else if (mode === 'used') {
            r.txt = fmt(d.p, 0) + ' %';
            if (hasGb) { r.sub = size(d.used) + ' / ' + size(d.total); }
        } else {
            r.txt = fmt(d.p, 0) + ' %';
            r.sub = hasGb ? size(d.used) + ' ' + T('used') + ' · ' + size(d.total - d.used) + ' ' + T('d_free') : fmt(free, 0) + ' % ' + T('d_free');
        }
        if (compact) { r.sub = ''; }
        return r;
    }
    // Klappmenü: beim Tacho-Symbol immer, sonst wenn die Festplatten nur dort stehen
    function dropMode() { return !!settings && (view.style === 'icon' || (settings.disk && settings.diskMenu && lastData && disks(lastData).length > 0)); }
    function color(p) {
        if (!settings) { return '#4caf50'; }
        if (p >= settings.crit) { return '#f44336'; }
        if (p >= settings.warn) { return '#ffb300'; }
        return '#4caf50';
    }
    function el(tag, cls, text) {
        var e = document.createElement(tag);
        if (cls) { e.className = cls; }
        if (text !== undefined) { e.textContent = text; }
        return e;
    }
    function api() { return window.ApiClient; }
    function loggedIn() {
        var c = api();
        try { return !!(c && c.accessToken && c.accessToken()); } catch (e) { return false; }
    }

    // ---------- Platz im Kopfbereich ----------
    // Jellyfin hat zwei Kopfzeilen: die neue (MUI-AppBar, z. B. Startseite) und die klassische (.skinHeader).
    // Benutzt wird die, die gerade sichtbar ist.
    function visible(e) { return !!e && e.getBoundingClientRect().width > 0; }

    // Video-Player: eigene Kopfleiste (erscheint bei Mausbewegung oben, wie Sync/Cast). Dort immer als Tacho-Symbol rechts.
    function osdBar() {
        var list = document.querySelectorAll('.osdHeader');
        for (var i = 0; i < list.length; i++) {
            var hdr = list[i];
            if (!visible(hdr)) { continue; }
            // neue Variante (MUI) oder klassische Variante mit .headerRight
            var b = hdr.querySelector('.MuiToolbar-root, .videoOsd-appBar') || hdr.querySelector('.headerRight');
            if (b && visible(b)) { return b; }
        }
        return null;
    }
    function skinHeader() {
        var list = document.querySelectorAll('.skinHeader');
        for (var i = 0; i < list.length; i++) { if (visible(list[i])) { return list[i]; } }
        return null;
    }
    function inVideo() { return !!osdBar(); }

    function place(side) {
        var left = (side ? side === 'left' : settings && settings.position === 'left') && !inVideo();
        var bar = osdBar() || document.querySelector('header.MuiAppBar-root .MuiToolbar-root');
        if (bar && osdBar() === bar && bar.classList.contains('headerRight')) {
            return { host: bar, before: bar.firstChild };
        }
        if (bar && osdBar() === bar) {
            // Video-Player: rechte Symbolgruppe (Sync, Cast …) – Anzeige direkt davor, innerhalb der Gruppe
            var okids = Array.prototype.filter.call(bar.children, function (k) { return k.id !== ID; });
            for (var j = 0; j < okids.length; j++) {
                if (parseFloat(window.getComputedStyle(okids[j]).flexGrow || '0') >= 1) {
                    var grp = okids[j];
                    var first = Array.prototype.filter.call(grp.children, function (k) { return k.id !== ID; })[0] || null;
                    if (first) { return { host: grp, before: first }; }
                    return { host: bar, before: okids[j + 1] || null };
                }
            }
            return { host: bar, before: okids.length > 1 ? okids[okids.length - 1] : null };
        }
        if (visible(bar)) {
            var kids = Array.prototype.filter.call(bar.children, function (k) { return k.id !== ID; });
            if (left) {
                return { host: bar, before: kids.length > 1 ? kids[1] : null };
            }
            // Platzhalter (flex-grow) suchen: alles danach ist die rechte Seite mit Suche & Co.
            for (var i = 0; i < kids.length; i++) {
                var g = parseFloat(window.getComputedStyle(kids[i]).flexGrow || '0');
                if (g >= 1) { return { host: bar, before: kids[i + 1] || null }; }
            }
            return { host: bar, before: kids.length ? kids[kids.length - 1] : null };
        }
        var header = skinHeader();
        if (!header) { return null; }
        if (left) {
            var hl = header.querySelector('.headerLeft');
            return hl ? { host: hl, before: null } : null;
        }
        var hr = header.querySelector('.headerRight');
        return hr ? { host: hr, before: hr.firstChild } : null;
    }

    function target() { var p = place(); return p && p.host; }

    function ensureWidget() {
        var p = place();
        if (!p) { return null; }
        var w = document.getElementById(ID);
        if (!w) {
            w = el('div');
            w.id = ID;
            w.addEventListener('click', function (ev) {
                if (!settings) { return; }
                if (dropMode()) { ev.stopPropagation(); toggleDrop(); return; }
                if (!settings.popup) { return; }
                ev.stopPropagation();
                togglePopup();
            });
        }
        var before = p.before === w ? w.nextSibling : p.before;
        if (w.parentNode !== p.host || (before && w.nextSibling !== before && !(before === null && w === p.host.lastChild))) {
            try { p.host.insertBefore(w, before || null); } catch (e) { p.host.appendChild(w); }
        }
        w.classList.toggle('sysmon-click', !!(settings && (settings.popup || dropMode())));
        return w;
    }

    function removeWidget() {
        var w = document.getElementById(ID);
        if (w) { w.remove(); }
        removeClockBox();
        closePopup();
    }

    // Farbverlauf grün → gelb → rot, an den eingestellten Grenzwerten ausgerichtet.
    function gradient(dir) {
        var w = settings ? settings.warn : 70, c = settings ? settings.crit : 90;
        return 'linear-gradient(' + dir + ',#4caf50 0%,#4caf50 ' + Math.max(0, w - 15) + '%,#ffb300 ' + w + '%,#ff7043 '
            + Math.round((w + c) / 2 + 2) + '%,#f44336 ' + c + '%,#f44336 100%)';
    }

    function mini(label, percent, text) {
        var vertical = view.style === 'mini-v';
        var p = Math.max(0, Math.min(100, percent));
        var box = el('span', 'sysmon-item');
        var m = el('span', 'sysmon-mini ' + (vertical ? 'sysmon-mini-v' : 'sysmon-mini-h'));
        var fill = el('span', 'sysmon-mini-fill');
        fill.style.backgroundImage = gradient(vertical ? 'to top' : 'to right');
        if (vertical) { fill.style.height = p + '%'; } else { fill.style.width = p + '%'; }
        m.appendChild(fill);
        var txt = el('span', 'sysmon-mini-txt');
        txt.appendChild(el('span', 'sysmon-mini-lbl', label));
        m.appendChild(txt);
        box.appendChild(m);
        if (view.values) {
            var val = el('span', 'sysmon-val', text);
            val.style.minWidth = '2.4em';
            box.appendChild(val);
        }
        return box;
    }

    function item(label, percent, text, sub, isDisk) {
        if (view.style === 'mini-h' || view.style === 'mini-v') { return mini(label, percent, text); }
        var box = el('span', 'sysmon-item');
        box.appendChild(el('span', 'sysmon-label', label));
        if (view.style !== 'text') {
            var bar = el('span', 'sysmon-bar');
            var fill = el('span', 'sysmon-fill');
            fill.style.display = 'block';
            fill.style.width = Math.max(0, Math.min(100, percent)) + '%';
            if (isDisk) {
                fill.style.backgroundImage = gradient('to right');
                fill.style.backgroundSize = '3.6em 100%';
                fill.style.backgroundRepeat = 'no-repeat';
            } else {
                fill.style.backgroundColor = color(percent);
            }
            bar.appendChild(fill);
            box.appendChild(bar);
        }
        var val = el('span', 'sysmon-val', text);
        val.style.color = view.style === 'text' ? color(percent) : '';
        box.appendChild(val);
        if (sub) { box.appendChild(el('span', 'sysmon-sub', sub)); }
        return box;
    }

    // Aktuell benutzte Darstellung (kann bei Platzmangel automatisch kleiner sein als eingestellt).
    var view = { style: 'bars', values: true };

    function fits(w) {
        var r = w.getBoundingClientRect();
        if (r.width === 0) { return true; }
        if (r.left < 0 || r.right > window.innerWidth - 2) { return false; }
        // Nicht in die Nachbarn (z. B. Suchleiste) hineinragen
        var prev = w.previousElementSibling, next = w.nextElementSibling;
        if (prev && prev.getBoundingClientRect().right > r.left + 1 && prev.getBoundingClientRect().width > 0) { return false; }
        if (next && next.getBoundingClientRect().left < r.right - 1 && next.getBoundingClientRect().width > 0) { return false; }
        // Auch nicht über andere Teile der Kopfleiste legen (z. B. die Reiter „Startseite, Favoriten …“ in der Mitte)
        var hdr = w.closest('.skinHeader, header, .osdHeader');
        if (hdr) {
            var cands = hdr.querySelectorAll('.headerTabs, .sectionTabs, .emby-tabs, .headerLeft, .pageTitle, button, a, h1, h2, h3, input');
            for (var i = 0; i < cands.length; i++) {
                var e = cands[i];
                if (w.contains(e) || e.contains(w)) { continue; }
                var o = e.getBoundingClientRect();
                if (o.width < 2 || o.height < 2) { continue; }
                if (o.left < r.right - 2 && o.right > r.left + 2 && o.top < r.bottom - 2 && o.bottom > r.top + 2) { return false; }
            }
        }
        return true;
    }

    // Eingestellte Darstellung: "mini-h-only"/"mini-v-only" = Mini-Balken ohne Prozentzahl.
    function wanted() {
        var st = settings.style || 'bars';
        var only = /-only$/.test(st);
        return { style: st.replace(/-only$/, ''), values: !only && settings.miniValues !== false };
    }

    function render(data) {
        var want = wanted();
        var chain = [want];
        if (settings.autoCompact !== false) {
            if (want.style !== 'mini-h' && want.style !== 'mini-v') { chain.push({ style: 'mini-h', values: true }); }
            if (want.style !== 'icon' && (want.values || (want.style !== 'mini-h' && want.style !== 'mini-v'))) {
                chain.push({ style: want.style === 'mini-v' ? 'mini-v' : 'mini-h', values: false });
            }
            if (want.style !== 'icon') { chain.push({ style: 'icon', values: false }); }
        }
        var w = null;
        for (var i = 0; i < chain.length; i++) {
            view = chain[i];
            w = renderWith(data);
            if (!w || fits(w)) { break; }
        }
        if (w) { w.classList.toggle('sysmon-auto', view.style !== want.style || view.values !== want.values); }
        if (!dropMode()) { closeDrop(); }
        if (w) { avoidOverlap(w); }
        renderClockBox();
        if (popupOpen) { renderPopup(data); }
        if (dropOpen) { renderDrop(data); }
    }

    // Andere Plugins legen im Video-Player teils eigene, fest positionierte Knöpfe oben rechts ab.
    // Die Anzeige rückt dann so weit nach links, dass sie nichts überdeckt.
    var keptShift = 0;
    function avoidOverlap(w) {
        if (!inVideo()) { keptShift = 0; if (w.style.marginRight) { w.style.marginRight = ''; } return; }
        var cands = document.body.querySelectorAll('body > button, body > a, body > div > button');
        var seen = false, shift = 0;
        w.style.marginRight = '';
        var wr = w.getBoundingClientRect();
        if (!wr.width) { w.style.marginRight = keptShift ? keptShift + 'px' : ''; return; }
        for (var i = 0; i < cands.length; i++) {
            var e = cands[i];
            if (w.contains(e) || e.contains(w)) { continue; }
            var cs = window.getComputedStyle(e);
            if (cs.position !== 'fixed' && cs.position !== 'absolute') { continue; }
            var r = e.getBoundingClientRect();
            if (!r.width || r.width > 160 || r.top > wr.bottom || r.bottom < wr.top) { continue; }
            seen = true;
            if (r.left < wr.right && r.right > wr.left) { shift = Math.max(shift, wr.right - r.left + 8); }
        }
        if (seen) { keptShift = shift; }
        w.style.marginRight = keptShift ? keptShift + 'px' : '';
    }
    var moveTimer = null;
    document.addEventListener('mousemove', function () {
        if (moveTimer || !inVideo()) { return; }
        moveTimer = setTimeout(function () {
            moveTimer = null;
            var w = document.getElementById(ID);
            if (w) { avoidOverlap(w); }
        }, 250);
    }, true);

    // ---------- Tacho-Symbol (klappt beim Klick die Werte auf) ----------
    function gaugeSvg(pct) {
        var wv = settings ? settings.warn : 70, cv = settings ? settings.crit : 90;
        var cx = 12, cy = 13.5, r = 8.6, start = 135, sweep = 270;
        function pt(p) { var a = (start + sweep * p / 100) * Math.PI / 180; return (cx + r * Math.cos(a)).toFixed(2) + ' ' + (cy + r * Math.sin(a)).toFixed(2); }
        function arc(p0, p1, col) {
            var large = (sweep * (p1 - p0) / 100) > 180 ? 1 : 0;
            return '<path d="M ' + pt(p0) + ' A ' + r + ' ' + r + ' 0 ' + large + ' 1 ' + pt(p1) + '" stroke="' + col + '" stroke-width="2.6" fill="none" stroke-linecap="butt"/>';
        }
        var ang = -135 + sweep * Math.max(0, Math.min(100, pct)) / 100;
        return '<svg class="sysmon-gauge" viewBox="0 0 24 24" aria-hidden="true">'
            + arc(0, wv - 1, '#4caf50') + arc(wv, cv - 1, '#ffb300') + arc(cv, 100, '#f44336')
            + '<g class="sysmon-needle" style="transform:rotate(' + ang.toFixed(1) + 'deg)"><line x1="12" y1="13.5" x2="12" y2="6.2" stroke="' + color(pct) + '" stroke-width="2" stroke-linecap="round"/></g>'
            + '<circle cx="12" cy="13.5" r="2" fill="#fff"/></svg>';
    }

    function toggleDrop() { if (dropOpen) { closeDrop(); } else { dropOpen = true; closePopup(); if (lastData) { renderDrop(lastData); } schedule(0); } }
    function closeDrop() {
        dropOpen = false;
        var d = document.getElementById(DROP_ID);
        if (d) { d.remove(); }
    }
    document.addEventListener('click', function (ev) {
        var d = document.getElementById(DROP_ID);
        if (dropOpen && d && !d.contains(ev.target)) { closeDrop(); }
    });
    document.addEventListener('keydown', function (ev) { if (ev.key === 'Escape') { closeDrop(); } });

    function renderDrop(data) {
        var w = document.getElementById(ID);
        var s = data.now;
        if (!w || !s) { return; }
        var d = document.getElementById(DROP_ID);
        if (!d) {
            d = el('div');
            d.id = DROP_ID;
            d.addEventListener('click', function (ev) { ev.stopPropagation(); });
            document.body.appendChild(d);
        }
        var hw = data.hw !== false && s.ramTotal > 0;
        var ramP = s.ramTotal > 0 ? s.ramUsed * 100 / s.ramTotal : (s.ramP || 0);
        d.textContent = '';
        d.classList.toggle('sysmon-wide', !!(settings.netDown || settings.netUp));
        function row(label, p, sub, valText, isDisk) {
            var r = el('div', 'sysmon-drow');
            var lb = el('span', 'sysmon-dlabel', label);
            lb.title = label;
            r.appendChild(lb);
            var bar = el('span', 'sysmon-dbar');
            var f = el('span', 'sysmon-dfill');
            f.style.width = Math.max(0, Math.min(100, p)) + '%';
            f.style.backgroundImage = gradient('to right');
            bar.appendChild(f);
            r.appendChild(bar);
            var dv = el('span', 'sysmon-dval', valText || (fmt(p, 0) + ' %'));
            if (isDisk) { dv.style.color = color(p); dv.style.fontWeight = '600'; }
            r.appendChild(dv);
            d.appendChild(r);
            if (sub) { d.appendChild(el('div', 'sysmon-dsub', sub)); }
        }
        if (settings.cpu) { row('CPU', s.cpu, hw && data.cores ? data.cores + ' ' + T('threads') : ''); }
        if (settings.ram) { row('RAM', ramP, hw ? gb(s.ramUsed) + ' / ' + gb(s.ramTotal) + ' GB' : ''); }
        if (settings.gpu !== false && typeof s.gpu === 'number' && s.gpu >= 0) {
            row('GPU', s.gpu, (s.gpuVideo > 0 ? T('video') + ' ' + fmt(s.gpuVideo, 0) + ' %' : '') + (hw && s.gpuMem > 0 ? (s.gpuVideo > 0 ? ' · ' : '') + gb(s.gpuMem) + ' GB' : ''));
        }
        if (settings.proc) { row('JLF', s.procCpu, hw && s.procRam > 0 ? gb(s.procRam) + ' GB RAM' : ''); }
        if (settings.netDown) { row('DL', netPct(s.netDown), '', speed(s.netDown)); }
        if (settings.netUp) { row('UL', netPct(s.netUp), '', speed(s.netUp)); }
        var dl = disks(data);
        if (dl.length) {
            d.appendChild(el('div', 'sysmon-dhead', T('d_head')));
            dl.forEach(function (x) {
                var dt = diskText(x, data.hw !== false, false);
                var free = settings.diskDisplay === 'free';
                row(x.name, x.p, dt.sub, free ? fmt(100 - x.p, 0) + ' %' : '', true);
            });
        }
        if (settings.popup) {
            var more = el('button', 'sysmon-dmore', T('ic_history'));
            more.type = 'button';
            more.addEventListener('click', function () { closeDrop(); popupOpen = true; schedule(0); });
            d.appendChild(more);
        }
        var r0 = w.getBoundingClientRect();
        var dw = d.offsetWidth;
        var left = settings.position === 'left' ? r0.left : r0.right - dw;
        d.style.left = Math.min(Math.max(8, left), window.innerWidth - dw - 8) + 'px';
        d.style.top = (r0.bottom + 6) + 'px';
    }

    // ---------- Digitaluhr ----------
    // Schrift wie der Servername oben links in der Kopfleiste (Größe, Stärke, Schriftart).
    function clockText() {
        var d = new Date();
        var p = function (n) { return (n < 10 ? '0' : '') + n; };
        return p(d.getHours()) + ':' + p(d.getMinutes()) + (settings && settings.clock === 'hms' ? ':' + p(d.getSeconds()) : '');
    }
    function serverNameStyle() {
        var name = '';
        try { name = (api() && api().serverName && api().serverName()) || ''; } catch (e) { name = ''; }
        var hdr = document.querySelector('header.MuiAppBar-root') || document.querySelector('.skinHeader');
        if (!hdr) { return null; }
        var cands = hdr.querySelectorAll('a, h1, h2, h3, .pageTitle, .headerHomeButton, span, div');
        for (var i = 0; i < cands.length; i++) {
            var e = cands[i];
            if (e.closest('#' + ID)) { continue; }
            var own = '';
            for (var j = 0; j < e.childNodes.length; j++) { if (e.childNodes[j].nodeType === 3) { own += e.childNodes[j].textContent; } }
            own = own.trim();
            if (own && ((name && own === name) || e.classList.contains('pageTitle'))) { return window.getComputedStyle(e); }
        }
        return null;
    }
    var CLOCK_ID = 'sysmon-clockbox';
    var CLOCK_FONTS = {
        sans: '"Noto Sans", "Segoe UI", Roboto, sans-serif',
        condensed: 'Bahnschrift, "DIN Alternate", "Roboto Condensed", "Arial Narrow", sans-serif',
        mono: 'Consolas, "SF Mono", "Courier New", monospace',
        serif: 'Georgia, "Times New Roman", serif',
    };
    function clockOn() { return !!settings && !!settings.clock && settings.clock !== 'off'; }
    function clockSeparate() { return clockOn() && (settings.clockPos === 'left' || settings.clockPos === 'right') && !inVideo(); }
    function styleClock(c) {
        var cs = serverNameStyle();
        var base = cs ? parseFloat(cs.fontSize) || 15 : 15;
        c.style.fontSize = Math.max(8, base + (settings.clockSize || 0)) + 'px';
        c.style.fontWeight = cs ? cs.fontWeight : '700';
        c.style.fontFamily = CLOCK_FONTS[settings.clockFont] || (cs ? cs.fontFamily : 'inherit');
    }
    // Uhr innerhalb der Anzeige (Standard)
    function addClock(w) {
        if (!clockOn() || clockSeparate()) { return; }
        w.classList.add('sysmon-hasclock');
        var c = el('span', 'sysmon-clock', clockText());
        styleClock(c);
        if (settings.position === 'left') { w.insertBefore(c, w.firstChild); } else { w.appendChild(c); }
    }
    // Uhr eigenständig links oder rechts in der Kopfleiste
    function removeClockBox() {
        var b = document.getElementById(CLOCK_ID);
        if (b) { b.remove(); }
    }
    function renderClockBox() {
        if (!clockSeparate()) { removeClockBox(); return; }
        var p = place(settings.clockPos);
        if (!p) { removeClockBox(); return; }
        var b = document.getElementById(CLOCK_ID);
        if (!b) {
            b = el('span', 'sysmon-clock');
            b.id = CLOCK_ID;
            b.style.cssText = 'display:inline-flex;align-items:center;white-space:nowrap;font-variant-numeric:tabular-nums;letter-spacing:.02em;margin:0 .6em;line-height:1;color:inherit;align-self:center';
        }
        var w = document.getElementById(ID);
        var host = p.host, before = p.before === b ? b.nextSibling : p.before;
        // Gleiche Seite wie die Anzeige: Uhr außen daneben
        if (w && w.parentNode === host && settings.clockPos === (settings.position === 'left' ? 'left' : 'right')) {
            before = settings.clockPos === 'left' ? w : w.nextSibling;
        }
        if (b.parentNode !== host || b.nextSibling !== before) {
            try { host.insertBefore(b, before || null); } catch (e) { host.appendChild(b); }
        }
        styleClock(b);
        b.textContent = clockText();
    }
    setInterval(function () {
        var cl = document.querySelectorAll('#' + ID + ' .sysmon-clock, #' + CLOCK_ID);
        for (var i = 0; i < cl.length; i++) { cl[i].textContent = clockText(); }
    }, 1000);

    function renderWith(data) {
        var w = ensureWidget();
        if (!w) { return null; }
        var s = data.now;
        w.textContent = '';
        w.classList.remove('sysmon-hasclock');
        if (!s) { w.appendChild(el('span', 'sysmon-sub', T('measuring'))); return w; }
        var hw = data.hw !== false && s.ramTotal > 0;
        var ramP = s.ramTotal > 0 ? s.ramUsed * 100 / s.ramTotal : (s.ramP || 0);
        w.classList.toggle('sysmon-iconmode', view.style === 'icon');
        if (view.style === 'icon') {
            w.classList.remove('sysmon-compact');
            var vals = [];
            if (settings.cpu) { vals.push(s.cpu); }
            if (settings.ram) { vals.push(ramP); }
            if (settings.gpu !== false && typeof s.gpu === 'number' && s.gpu >= 0) { vals.push(s.gpu); }
            if (!vals.length) { vals.push(s.cpu); }
            w.innerHTML = gaugeSvg(Math.max.apply(null, vals));
            addClock(w);
            w.title = T('tt_title') + (settings.cpu ? '\nCPU: ' + fmt(s.cpu, 0) + ' %' : '') + (settings.ram ? '\nRAM: ' + fmt(ramP, 0) + ' %' : '')
                + (settings.gpu !== false && s.gpu >= 0 ? '\nGPU: ' + fmt(s.gpu, 0) + ' %' : '')
                + (settings.netDown || settings.netUp ? '\n' + T('n_head') + ': ↓ ' + speed(s.netDown) + ' · ↑ ' + speed(s.netUp) : '') + diskTip(data) + '\n\n' + T('ic_click');
            return w;
        }
        var parts = [];
        if (settings.cpu) { parts.push(item('CPU', s.cpu, fmt(s.cpu, 0) + ' %')); }
        if (settings.ram) {
            var txt, sub = '';
            if (settings.ramDisplay === 'percent' || !hw) { txt = fmt(ramP, 0) + ' %'; }
            else if (settings.ramDisplay === 'gb') { txt = gb(s.ramUsed) + ' / ' + gb(s.ramTotal) + ' GB'; }
            else { txt = fmt(ramP, 0) + ' %'; sub = gb(s.ramUsed) + ' / ' + gb(s.ramTotal) + ' GB'; }
            if (view.style === 'mini-h' || view.style === 'mini-v') { txt = fmt(ramP, 0) + ' %'; }
            parts.push(item('RAM', ramP, txt, sub));
        }
        var compact = view.style === 'mini-h' || view.style === 'mini-v';
        var hasGpu = typeof s.gpu === 'number' && s.gpu >= 0;
        if (settings.gpu !== false && hasGpu) {
            var gsub = (hw && !compact && settings.ramDisplay !== 'percent' && s.gpuMem > 0) ? gb(s.gpuMem) + ' GB' : '';
            parts.push(item('GPU', s.gpu, fmt(s.gpu, 0) + ' %', gsub));
        }
        w.classList.toggle('sysmon-compact', compact);
        if (settings.proc && compact) {
            parts.push(mini('JLF', s.procCpu, fmt(s.procCpu, 0) + ' %'));
        } else if (settings.proc) {
            var p = el('span', 'sysmon-item');
            p.appendChild(el('span', 'sysmon-label', 'JLF'));
            p.appendChild(el('span', 'sysmon-sub', fmt(s.procCpu, 0) + ' %' + (hw && s.procRam > 0 ? ' · ' + gb(s.procRam) + ' GB' : '')));
            parts.push(p);
        }
        // Netzwerk: Download (DL) und Upload (UL)
        if (settings.netDown) { parts.push(item('DL', netPct(s.netDown), speed(s.netDown))); }
        if (settings.netUp) { parts.push(item('UL', netPct(s.netUp), speed(s.netUp))); }
        // Festplatten: ein eigenes Symbol je Laufwerk (C:, D: …), ganz hinten
        if (!settings.diskMenu) {
            disks(data).forEach(function (x) {
                var dtx = diskText(x, hw, compact);
                if (compact) { dtx.txt = settings.diskDisplay === 'free' ? fmt(100 - x.p, 0) + ' %' : fmt(x.p, 0) + ' %'; }
                parts.push(item(x.name, x.p, dtx.txt, view.style === 'text' ? '' : dtx.sub, true));
            });
        }
        parts.forEach(function (x, i) {
            if (i > 0 && !compact) { w.appendChild(el('span', 'sysmon-sep')); }
            w.appendChild(x);
        });
        addClock(w);
        var tip = T('tt_title') + '\nCPU: ' + fmt(s.cpu, 1) + ' %' + (hw && data.cores ? ' (' + data.cores + ' ' + T('threads') + ')' : '')
            + '\nRAM: ' + (hw ? gb(s.ramUsed) + ' ' + T('of') + ' ' + gb(s.ramTotal) + ' GB ' + T('used') + ' (' + fmt(ramP, 1) + ' %)' : fmt(ramP, 1) + ' %');
        if (hasGpu) {
            tip += '\nGPU: ' + fmt(s.gpu, 1) + ' %' + (s.gpuVideo > 0 ? ' (' + T('video') + ' ' + fmt(s.gpuVideo, 0) + ' %)' : '')
                + (hw && s.gpuMem > 0 ? ' · ' + gb(s.gpuMem) + ' GB ' + T('gpu_mem') : '') + (hw && data.gpuName ? '\n' + data.gpuName : '');
        }
        tip += '\n' + T('tt_proc') + ': ' + fmt(s.procCpu, 1) + ' % CPU' + (hw && s.procRam > 0 ? ' · ' + gb(s.procRam) + ' GB RAM' : '');
        if (settings.netDown || settings.netUp) { tip += '\n' + T('n_head') + ': ↓ ' + speed(s.netDown) + ' · ↑ ' + speed(s.netUp); }
        tip += diskTip(data);
        if (dropMode()) { tip += '\n\n' + T('ic_click'); } else if (settings.popup) { tip += '\n\n' + T('tt_click'); }
        if (view.style !== wanted().style || view.values !== wanted().values) { tip += '\n' + T('tt_auto'); }
        w.title = tip;
        return w;
    }

    function diskTip(data) {
        var dl = disks(data);
        if (!dl.length) { return ''; }
        var t = '\n' + T('d_head') + ':';
        dl.forEach(function (x) {
            var dt = diskText(x, data.hw !== false, false);
            t += '\n  ' + x.name + ' ' + dt.txt + (dt.sub ? ' · ' + dt.sub : '');
        });
        return t;
    }

    // ---------- Verlauf (Popup) ----------
    function togglePopup() { if (popupOpen) { closePopup(); } else { popupOpen = true; schedule(0); } }
    function closePopup() {
        popupOpen = false;
        var p = document.getElementById(POPUP_ID);
        if (p) { p.remove(); }
    }
    document.addEventListener('click', function (ev) {
        var p = document.getElementById(POPUP_ID);
        if (popupOpen && p && !p.contains(ev.target)) { closePopup(); }
    });
    document.addEventListener('keydown', function (ev) { if (ev.key === 'Escape') { closePopup(); } });

    function renderPopup(data) {
        var w = document.getElementById(ID);
        if (!w) { return; }
        var p = document.getElementById(POPUP_ID);
        if (!p) {
            p = el('div');
            p.id = POPUP_ID;
            p.addEventListener('click', function (ev) { ev.stopPropagation(); });
            var h = el('h3');
            h.appendChild(el('span', '', T('tt_title')));
            var hb = el('button', 'sysmon-helpbtn', '?');
            hb.type = 'button';
            hb.title = T('p_help');
            hb.addEventListener('click', function () {
                var hp = p.querySelector('.sysmon-help');
                hp.style.display = hp.style.display === 'block' ? 'none' : 'block';
            });
            h.appendChild(hb);
            p.appendChild(h);
            p.appendChild(el('canvas'));
            var lg = el('div', 'sysmon-legend');
            lg.innerHTML = '<span><span class="sysmon-dot" style="background:#00a4dc"></span>CPU</span>'
                + '<span><span class="sysmon-dot" style="background:#aa5cc3"></span>RAM</span>'
                + '<span><span class="sysmon-dot" style="background:#ff9800"></span>GPU</span>'
                + '<span style="opacity:.6;margin-left:auto">' + T('p_last2') + '</span>';
            p.appendChild(lg);
            p.appendChild(el('table'));
            var help = el('div', 'sysmon-help');
            help.innerHTML = T('p_help_html');
            p.appendChild(help);
            document.body.appendChild(p);
        }
        // Position unter der Anzeige
        var r = w.getBoundingClientRect();
        var pw = p.offsetWidth;
        var left = Math.min(Math.max(8, r.right - pw), window.innerWidth - pw - 8);
        if (settings.position === 'left') { left = Math.min(Math.max(8, r.left), window.innerWidth - pw - 8); }
        p.style.left = left + 'px';
        p.style.top = (r.bottom + 8) + 'px';

        drawChart(p.querySelector('canvas'), data.history || []);
        var s = data.now;
        if (!s) { return; }
        var hw = data.hw !== false && s.ramTotal > 0;
        var ramP = s.ramTotal > 0 ? s.ramUsed * 100 / s.ramTotal : (s.ramP || 0);
        var rows = [[T('r_cpu'), fmt(s.cpu, 1) + ' %']];
        if (hw && data.cores) { rows.push([T('threads'), String(data.cores)]); }
        if (hw) {
            rows.push([T('r_ram_used'), gb(s.ramUsed) + ' / ' + gb(s.ramTotal) + ' GB (' + fmt(ramP, 1) + ' %)']);
            rows.push([T('r_ram_free'), gb(s.ramTotal - s.ramUsed) + ' GB']);
        } else {
            rows.push([T('r_ram_used'), fmt(ramP, 1) + ' %']);
        }
        if (typeof s.gpu === 'number' && s.gpu >= 0) {
            if (hw && data.gpuName) { rows.push([T('r_gfx'), data.gpuName]); }
            rows.push([T('r_gpu'), fmt(s.gpu, 1) + ' %']);
            rows.push([T('r_video'), fmt(s.gpuVideo, 1) + ' %']);
            if (hw && s.gpuMem > 0) { rows.push([T('r_vram'), gb(s.gpuMem) + ' GB']); }
        }
        rows.push([T('r_jcpu'), fmt(s.procCpu, 1) + ' %']);
        if (hw && s.procRam > 0) { rows.push([T('r_jram'), gb(s.procRam) + ' GB']); }
        if (settings.netDown) { rows.push([T('r_down'), speed(s.netDown)]); }
        if (settings.netUp) { rows.push([T('r_up'), speed(s.netUp)]); }
        disks(data).forEach(function (x) {
            var dt = diskText(x, hw, false);
            rows.push([T('d_one') + ' ' + x.name, dt.txt + (dt.sub && hw ? ' · ' + dt.sub : '')]);
        });
        var hist = data.history || [];
        if (hist.length > 1) {
            var maxCpu = 0, sum = 0;
            hist.forEach(function (x) { maxCpu = Math.max(maxCpu, x[0]); sum += x[0]; });
            rows.splice(1, 0, [T('r_avg'), fmt(sum / hist.length, 0) + ' % / ' + fmt(maxCpu, 0) + ' %']);
        }
        var t = p.querySelector('table');
        t.textContent = '';
        rows.forEach(function (row) {
            var tr = el('tr');
            tr.appendChild(el('td', '', row[0]));
            tr.appendChild(el('td', '', row[1]));
            t.appendChild(tr);
        });
    }

    function drawChart(canvas, hist) {
        var dpr = window.devicePixelRatio || 1;
        var w = canvas.clientWidth, h = canvas.clientHeight;
        canvas.width = w * dpr;
        canvas.height = h * dpr;
        var c = canvas.getContext('2d');
        c.scale(dpr, dpr);
        c.clearRect(0, 0, w, h);
        c.strokeStyle = 'rgba(255,255,255,.08)';
        c.lineWidth = 1;
        [25, 50, 75].forEach(function (v) {
            var y = Math.round(h - v / 100 * h) + .5;
            c.beginPath(); c.moveTo(0, y); c.lineTo(w, y); c.stroke();
        });
        if (settings) {
            c.strokeStyle = 'rgba(244,67,54,.35)';
            c.setLineDash([4, 4]);
            var yc = Math.round(h - settings.crit / 100 * h) + .5;
            c.beginPath(); c.moveTo(0, yc); c.lineTo(w, yc); c.stroke();
            c.setLineDash([]);
        }
        var n = 120;
        [[2, '#ff9800'], [1, '#aa5cc3'], [0, '#00a4dc']].forEach(function (cfg) {
            if (hist.length < 2) { return; }
            var idx = cfg[0];
            if (hist[hist.length - 1].length <= idx || hist[hist.length - 1][idx] < 0) { return; }
            c.beginPath();
            hist.forEach(function (pt, i) {
                var x = w - (hist.length - 1 - i) * (w / (n - 1));
                var y = h - Math.max(0, Math.min(100, pt[idx])) / 100 * (h - 2) - 1;
                if (i === 0) { c.moveTo(x, y); } else { c.lineTo(x, y); }
            });
            c.strokeStyle = cfg[1];
            c.lineWidth = 2;
            c.lineJoin = 'round';
            c.stroke();
            var lastX = w, firstX = w - (hist.length - 1) * (w / (n - 1));
            c.lineTo(lastX, h); c.lineTo(firstX, h); c.closePath();
            c.globalAlpha = .12; c.fillStyle = cfg[1]; c.fill(); c.globalAlpha = 1;
        });
    }

    // ---------- Eigene Einstellungen des Benutzers (Profil → Einstellungen) ----------
    var PREF_ID = 'sysmon-userprefs';

    function removePrefsPanel() {
        var e = document.getElementById(PREF_ID);
        if (e) { e.remove(); }
    }

    function prefsHost() {
        if (!/mypreferencesmenu/i.test(location.hash || '')) { return null; }
        var links = document.querySelectorAll('a.lnkControlsPreferences, a.lnkSubtitlePreferences, a.lnkPlaybackPreferences, a.lnkDisplayPreferences');
        for (var i = 0; i < links.length; i++) { if (links[i].offsetParent) { return links[i]; } }
        return null;
    }

    function injectPrefs() {
        var anchor = prefsHost();
        if (!anchor || !lastData || !lastData.enabled) { return; }
        var existing = document.getElementById(PREF_ID);
        if (existing && existing.isConnected && existing.parentNode === anchor.parentNode && existing.getAttribute('data-lang') === lang) { return; }
        if (existing) { existing.remove(); }
        anchor.parentNode.insertBefore(buildPrefs(), null);
    }

    function buildPrefs() {
        var d = lastData, me = d.me || {}, allowed = d.allowed || {}, admin = d.admin || {};
        var box = el('div');
        box.id = PREF_ID;
        box.setAttribute('data-lang', lang);
        var head = el('div', 'emby-button listItem-border');
        head.style.cssText = 'display:block;cursor:pointer;width:100%;padding:0;margin:0;background:transparent;text-align:left';
        head.innerHTML = '<div class="listItem"><span class="material-icons listItemIcon listItemIcon-transparent speed" aria-hidden="true"></span>'
            + '<div class="listItemBody"><div class="listItemBodyText"></div></div></div>';
        head.querySelector('.listItemBodyText').textContent = T('u_title');
        box.appendChild(head);

        var panel = el('div');
        panel.style.cssText = 'display:none;padding:.5em 1em 1.2em 3.6em;line-height:1.5';
        panel.appendChild(el('div', 'fieldDescription', T('u_desc')));
        var status = el('div', 'fieldDescription');
        status.style.minHeight = '1.4em';

        function row(label, input) {
            var l = el('label');
            l.style.cssText = 'display:flex;align-items:center;gap:.6em;margin:.45em 0;cursor:pointer';
            l.appendChild(input);
            l.appendChild(el('span', '', label));
            return l;
        }
        function check(key, checked) {
            var c = el('input'); c.type = 'checkbox'; c.checked = !!checked; c.setAttribute('data-k', key);
            c.style.cssText = 'width:1.2em;height:1.2em;accent-color:#00a4dc';
            return c;
        }
        function select(key, value, options, adminValue, adminLabelKey) {
            var wrap = el('div'); wrap.style.cssText = 'margin:.6em 0';
            var lab = el('div', '', T(adminLabelKey)); lab.style.cssText = 'opacity:.85;margin-bottom:.2em';
            var sel = el('select', 'emby-select-withcolor emby-select'); sel.setAttribute('data-k', key);
            sel.style.cssText = 'max-width:30em;width:100%';
            var def = el('option', '', T('u_default') + ' (' + T(options.filter(function (o) { return o[0] === adminValue; }).map(function (o) { return o[1]; })[0] || options[0][1]) + ')');
            def.value = '';
            sel.appendChild(def);
            options.forEach(function (o) { var op = el('option', '', T(o[1])); op.value = o[0]; sel.appendChild(op); });
            sel.value = value || '';
            wrap.appendChild(lab); wrap.appendChild(sel);
            return wrap;
        }

        var all = check('hideAll', me.hideAll);
        panel.appendChild(row(T('u_hide_all'), all));
        var group = el('div');
        var h1 = el('div', '', T('u_display')); h1.style.cssText = 'font-weight:600;margin-top:.8em';
        group.appendChild(h1);
        if (allowed.cpu) { group.appendChild(row(T('u_show_cpu'), check('showCpu', !me.hideCpu))); }
        if (allowed.ram) { group.appendChild(row(T('u_show_ram'), check('showRam', !me.hideRam))); }
        if (allowed.gpu) { group.appendChild(row(T('u_show_gpu'), check('showGpu', !me.hideGpu))); }
        if (allowed.proc) { group.appendChild(row(T('u_show_proc'), check('showProc', !me.hideProc))); }
        if (allowed.netDown) { group.appendChild(row(T('u_show_down'), check('showNetDown', !me.hideNetDown))); }
        if (allowed.netUp) { group.appendChild(row(T('u_show_up'), check('showNetUp', !me.hideNetUp))); }
        if (allowed.disk) { group.appendChild(row(T('u_show_disk'), check('showDisk', !me.hideDisk))); }
        var h2 = el('div', '', T('u_look')); h2.style.cssText = 'font-weight:600;margin-top:.8em';
        group.appendChild(h2);
        group.appendChild(select('position', me.position, [['right', 'pos_right'], ['left', 'pos_left']], admin.position, 'l_position'));
        group.appendChild(select('style', me.style, [['bars', 'st_bars'], ['text', 'st_text'], ['mini-h', 'st_mini_h'], ['mini-v', 'st_mini_v'], ['mini-h-only', 'st_mini_h_only'], ['mini-v-only', 'st_mini_v_only'], ['icon', 'st_icon']], admin.style, 'l_style'));
        if (d.hw !== false) {
            group.appendChild(select('ramDisplay', me.ramDisplay, [['both', 'rd_both'], ['percent', 'rd_percent'], ['gb', 'rd_gb']], admin.ramDisplay, 'l_ramdisp'));
        }
        if (allowed.disk) {
            group.appendChild(select('diskDisplay', me.diskDisplay, [['both', 'dd_both'], ['used', 'dd_used'], ['free', 'dd_free']], admin.diskDisplay || 'both', 'l_diskdisp'));
        }
        group.appendChild(select('popup', me.popup, [['on', 'u_popup_on'], ['off', 'u_popup_off']], admin.popup ? 'on' : 'off', 'u_popup'));
        // Uhrzeit: eigener Bereich – erst an/aus, darunter die Einstellungen der Uhr
        var h3 = el('div', '', T('h_clock')); h3.style.cssText = 'font-weight:600;margin-top:.8em';
        group.appendChild(h3);
        group.appendChild(select('clock', me.clock, [['off', 'ck_off'], ['hm', 'ck_hm'], ['hms', 'ck_hms']], admin.clock || 'off', 'l_clock'));
        group.appendChild(select('clockPos', me.clockPos, [['with', 'cp_with'], ['left', 'cp_left'], ['right', 'cp_right']], admin.clockPos || 'with', 'l_clockpos'));
        group.appendChild(select('clockFont', me.clockFont, [['server', 'cf_server'], ['sans', 'cf_sans'], ['condensed', 'cf_condensed'], ['mono', 'cf_mono'], ['serif', 'cf_serif']], admin.clockFont || 'server', 'l_clockfont'));
        var sizes = [];
        for (var sz = -6; sz <= 24; sz += 2) { sizes.push([String(sz), (sz > 0 ? '+' : '') + sz + ' px']); }
        group.appendChild(select('clockSize', me.clockSize, sizes, String(admin.clockSize || 0), 'l_clocksize', true));
        panel.appendChild(group);

        var reset = el('button', 'raised emby-button', T('u_reset'));
        reset.type = 'button';
        reset.style.cssText = 'margin-top:.8em';
        panel.appendChild(reset);
        panel.appendChild(status);
        box.appendChild(panel);

        function sync() { group.style.opacity = all.checked ? '.45' : '1'; group.style.pointerEvents = all.checked ? 'none' : ''; }
        sync();

        function value(k) {
            var e = panel.querySelector('[data-k="' + k + '"]');
            if (!e) { return undefined; }
            return e.type === 'checkbox' ? e.checked : e.value;
        }
        function save(prefs) {
            var c = api();
            status.textContent = '';
            c.ajax({ type: 'POST', url: c.getUrl('SystemMonitor/MyPrefs'), data: JSON.stringify(prefs), contentType: 'application/json' })
                .then(function () { status.textContent = T('u_saved'); schedule(100); },
                      function () { status.textContent = T('u_error'); });
        }
        function collect() {
            return {
                HideAll: !!value('hideAll'),
                HideCpu: value('showCpu') === false,
                HideRam: value('showRam') === false,
                HideGpu: value('showGpu') === false,
                HideProc: value('showProc') === false,
                HideDisk: value('showDisk') === false,
                HideNetDown: value('showNetDown') === false,
                HideNetUp: value('showNetUp') === false,
                DiskDisplay: value('diskDisplay') || '',
                Position: value('position') || '',
                Clock: value('clock') || '',
                ClockPosition: value('clockPos') || '',
                ClockFont: value('clockFont') || '',
                ClockSize: value('clockSize') || '',
                Style: value('style') || '',
                RamDisplay: value('ramDisplay') || '',
                Popup: value('popup') || '',
            };
        }
        panel.addEventListener('change', function () { sync(); save(collect()); });
        reset.addEventListener('click', function () {
            save({ HideAll: false, HideCpu: false, HideRam: false, HideGpu: false, HideProc: false, HideDisk: false, HideNetDown: false, HideNetUp: false, DiskDisplay: '', Clock: '', ClockPosition: '', ClockFont: '', ClockSize: '', Position: '', Style: '', RamDisplay: '', Popup: '' });
            setTimeout(function () { removePrefsPanel(); }, 600);
        });
        head.addEventListener('click', function () { panel.style.display = panel.style.display === 'none' ? 'block' : 'none'; });
        return box;
    }

    window.addEventListener('hashchange', function () { setTimeout(function () { injectPrefs(); fixRepoLinks(); schedule(300); }, 400); });

    // ---------- Abfrage-Schleife ----------
    function schedule(ms) {
        if (timer) { clearTimeout(timer); }
        timer = setTimeout(poll, ms);
    }

    function poll() {
        timer = null;
        if (document.hidden || !loggedIn() || !target()) {
            if (!loggedIn()) { removeWidget(); }
            schedule(3000);
            return;
        }
        var c = api();
        c.ajax({ type: 'GET', url: c.getUrl('SystemMonitor/Stats', popupOpen ? { history: true } : {}), dataType: 'json' })
            .then(function (data) {
                if (data && data.lang) { lang = pickLang(data.lang); }
                if (!data || !data.enabled) {
                    settings = null;
                    lastData = null;
                    removeWidget();
                    removePrefsPanel();
                    schedule(30000); // später nochmal schauen (Einstellungen/Benutzer können sich ändern)
                    return;
                }
                var oldPos = settings && settings.position;
                settings = data.settings;
                if (oldPos && oldPos !== settings.position) { removeWidget(); }
                if (!settings.popup) { closePopup(); }
                lastData = data;
                if (settings.hideAll) { removeWidget(); } else { render(data); }
                injectPrefs();
                schedule(settings.refresh * 1000);
            }, function () {
                removeWidget();
                schedule(15000);
            });
    }

    var resizeTimer = null;
    window.addEventListener('resize', function () {
        if (resizeTimer) { clearTimeout(resizeTimer); }
        resizeTimer = setTimeout(function () { if (settings && lastData && !settings.hideAll) { render(lastData); } }, 250);
    });
    document.addEventListener('visibilitychange', function () { if (!document.hidden) { schedule(200); } });
    // Kopfbereich wird bei Seitenwechseln teils neu aufgebaut – Anzeige dann sofort wieder einsetzen.
    // Plugin-Seite: Link „Repository“ zeigt auf die GitHub-Seite statt auf die Manifest-Datei
    var GITHUB = 'https://github.com/djdanby/Jellyfin-System-Monitor';
    function fixRepoLinks() {
        var links = document.querySelectorAll('a[href*="SystemMonitor/Repository/manifest.json"]');
        for (var i = 0; i < links.length; i++) {
            links[i].href = GITHUB;
            links[i].target = '_blank';
            links[i].rel = 'noopener';
        }
        // Eigene Plugin-Seite: Zeile „Repository“ immer mit Link zur GitHub-Seite
        // (Jellyfin zeigt sonst „Unbekannt“, solange der Browser noch alte Paketdaten hat)
        if (!/dashboard\/plugins\/cd0e9f7a-?5d97-?49b1-?bb2e-?77a71899f36f/i.test(location.hash || '')) { return; }
        var tables = document.querySelectorAll('table');
        for (var t = 0; t < tables.length; t++) {
            var rows = tables[t].querySelectorAll('tr');
            if (rows.length < 3 || !/RostigerSpieler|Status/.test(tables[t].textContent)) { continue; }
            var cell = rows[rows.length - 1].querySelectorAll('td')[1];
            if (!cell || cell.querySelector('.MuiSkeleton-root')) { continue; }
            var a = cell.querySelector('a');
            if (a && a.href === GITHUB) { continue; }
            cell.textContent = '';
            a = document.createElement('a');
            a.href = GITHUB;
            a.target = '_blank';
            a.rel = 'noopener';
            a.textContent = 'Jellyfin System Monitor';
            a.style.color = 'inherit';
            a.style.textDecoration = 'underline';
            cell.appendChild(a);
        }
    }
    var obsBusy = false;
    var obs = new MutationObserver(function () {
        if (obsBusy) { return; }
        obsBusy = true;
        setTimeout(function () {
            obsBusy = false;
            fixRepoLinks();
            injectPrefs();
            if (settings && lastData && !settings.hideAll && target()) {
                var w0 = document.getElementById(ID);
                if (!w0 || !visible(w0) || w0.parentNode !== target()) { render(lastData); }
            }
        }, 300);
    });
    function startObserver() {
        if (document.body) { obs.observe(document.body, { childList: true, subtree: true }); } else { setTimeout(startObserver, 200); }
    }
    startObserver();
    schedule(1500);
})();
