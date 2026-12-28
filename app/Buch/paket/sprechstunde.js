const Sprechstunde = (() => {
  'use strict';
  const STUFEN = ['fehler', 'warnung', 'hinweis', 'harmlos'];
  const MAX_TEXT = 48 * 1024 * 1024;

  function inflate(ein, erwartet, grenze = MAX_TEXT) {
    let aus = new Uint8Array(Math.min(Math.max(erwartet || 0, 1024), grenze)),
      n = 0,
      p = 0,
      bits = 0,
      zahl = 0;
    const gib = c => {
      while (zahl < c) {
        if (p >= ein.length) throw new Error('zip');
        bits |= ein[p++] << zahl;
        zahl += 8;
      }
      const v = bits & ((1 << c) - 1);
      bits >>>= c;
      zahl -= c;
      return v;
    };
    const platz = m => {
      if (n + m > aus.length) {
        const x = new Uint8Array(Math.max(aus.length * 2, n + m));
        x.set(aus);
        aus = x;
      }
    };
    const baum = len => {
      const zaehler = new Uint16Array(16),
        ab = new Uint16Array(16),
        sym = new Uint16Array(len.length);
      for (const l of len) zaehler[l]++;
      zaehler[0] = 0;
      for (let i = 1; i < 16; i++) ab[i] = ab[i - 1] + zaehler[i - 1];
      len.forEach((l, i) => {
        if (l) sym[ab[l]++] = i;
      });
      return { zaehler, sym };
    };
    const lies = b => {
      let code = 0,
        erster = 0,
        i = 0;
      for (let l = 1; l < 16; l++) {
        code |= gib(1);
        const c = b.zaehler[l];
        if (code - erster < c) return b.sym[i + code - erster];
        i += c;
        erster = (erster + c) << 1;
        code <<= 1;
      }
      throw new Error('zip');
    };
    const LB = [
      3, 4, 5, 6, 7, 8, 9, 10, 11, 13, 15, 17, 19, 23, 27, 31, 35, 43, 51, 59, 67, 83, 99, 115, 131, 163, 195, 227, 258,
    ];
    const LX = [0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 4, 4, 5, 5, 5, 5, 0];
    const DB = [
      1, 2, 3, 4, 5, 7, 9, 13, 17, 25, 33, 49, 65, 97, 129, 193, 257, 385, 513, 769, 1025, 1537, 2049, 3073, 4097, 6145, 8193,
      12289, 16385, 24577,
    ];
    const DX = [0, 0, 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8, 9, 9, 10, 10, 11, 11, 12, 12, 13, 13];
    let ende = 0;
    while (!ende) {
      ende = gib(1);
      const art = gib(2);
      if (art === 0) {
        bits = 0;
        zahl = 0;
        const len = ein[p] | (ein[p + 1] << 8);
        p += 4;
        if (p + len > ein.length) throw new Error('zip');
        platz(len);
        aus.set(ein.subarray(p, p + len), n);
        n += len;
        p += len;
      } else if (art === 3) throw new Error('zip');
      else {
        let lang, weit;
        if (art === 1) {
          const l = new Uint8Array(288).fill(8, 0, 144).fill(9, 144, 256).fill(7, 256, 280).fill(8, 280);
          lang = baum(l);
          weit = baum(new Uint8Array(30).fill(5));
        } else {
          const a = gib(5) + 257,
            b = gib(5) + 1,
            c = gib(4) + 4,
            cl = new Uint8Array(19);
          for (let i = 0; i < c; i++) cl[[16, 17, 18, 0, 8, 7, 9, 6, 10, 5, 11, 4, 12, 3, 13, 2, 14, 1, 15][i]] = gib(3);
          const cb = baum(cl),
            l = new Uint8Array(a + b);
          for (let i = 0; i < a + b;) {
            const s = lies(cb);
            if (s < 16) l[i++] = s;
            else {
              const w = s === 16 ? l[i - 1] : 0;
              let m = s === 16 ? 3 + gib(2) : s === 17 ? 3 + gib(3) : 11 + gib(7);
              while (m--) l[i++] = w;
            }
          }
          lang = baum(l.subarray(0, a));
          weit = baum(l.subarray(a));
        }
        for (;;) {
          const s = lies(lang);
          if (s === 256) break;
          if (s < 256) {
            platz(1);
            aus[n++] = s;
            continue;
          }
          const len = LB[s - 257] + gib(LX[s - 257]),
            d = lies(weit),
            ab = DB[d] + gib(DX[d]);
          if (ab > n) throw new Error('zip');
          platz(len);
          for (let i = 0; i < len; i++, n++) aus[n] = aus[n - ab];
          if (n >= grenze) return aus.subarray(0, n);
        }
      }
      if (n >= grenze) break;
    }
    return aus.subarray(0, n);
  }

  function zipLesen(b) {
    const v = new DataView(b.buffer, b.byteOffset, b.byteLength);
    let e = b.length - 22;
    while (e >= 0 && e > b.length - 70000 && v.getUint32(e, true) !== 0x06054b50) e--;
    if (e < 0 || v.getUint32(e, true) !== 0x06054b50) throw new Error('zip');
    const liste = [];
    let p = v.getUint32(e + 16, true);
    for (let i = v.getUint16(e + 10, true); i > 0; i--) {
      if (v.getUint32(p, true) !== 0x02014b50) throw new Error('zip');
      const art = v.getUint16(p + 10, true),
        gepackt = v.getUint32(p + 20, true),
        groesse = v.getUint32(p + 24, true);
      const nl = v.getUint16(p + 28, true),
        xl = v.getUint16(p + 30, true),
        cl = v.getUint16(p + 32, true),
        ort = v.getUint32(p + 42, true);
      const name = new TextDecoder().decode(b.subarray(p + 46, p + 46 + nl));
      if (!name.endsWith('/'))
        liste.push({
          name,
          groesse,
          lesen() {
            const d = ort + 30 + v.getUint16(ort + 26, true) + v.getUint16(ort + 28, true),
              roh = b.subarray(d, d + gepackt);
            if (art === 0) return roh.subarray(0, MAX_TEXT);
            if (art !== 8) throw new Error('zip');
            return inflate(roh, groesse);
          },
        });
      p += 46 + nl + xl + cl;
    }
    return liste;
  }

  function text(b) {
    if (b[0] === 0xff && b[1] === 0xfe) return new TextDecoder('utf-16le').decode(b.subarray(2));
    try {
      return new TextDecoder('utf-8', { fatal: true }).decode(b);
    } catch {
      return new TextDecoder('windows-1252').decode(b);
    }
  }

  const NIE = [
    [/(^|[\\/])(settings\w*|sacred)\.cfg$/i, 'cfg'],
    [/\.(dmp|mdmp)$/i, 'dump'],
    [/(^|[\\/])(game\d+|autosave\w*)\.pak$/i, 'stand'],
    [/\.(pax|hsp|pak)$/i, 'stand'],
  ];
  const verboten = name =>
    (NIE.find(([m]) => m.test(name)) || [])[1] ||
    (/(^|\/)saves\//i.test(name) ? 'stand' : /(^|\/)dumps\//i.test(name) ? 'dump' : null);

  const KOPF_BILD = /^(?:\S+ \[ *\d+\] )?SacredBild (\w{3} [ \d]\d \d{4}) [\d:]+( in gameserver\.exe)?\s*$/m;
  const KOPF_GEAR = /^(?:\S+ \[ *\d+\] )?Sacred Gear (\d+\.\d+\.\d+) (\w{3} [ \d]\d \d{4}) [\d:]+( in gameserver\.exe)?\s*$/m;

  function erkennen(name, t) {
    const n = name.split(/[\\/]/).pop();
    const lauf = /\.prev2\./i.test(n) ? 2 : /\.prev\./i.test(n) ? 1 : 0;
    const k = t.slice(0, 4000);
    let m;
    if ((m = KOPF_BILD.exec(k))) return { art: 'bild', server: !!m[2], lauf };
    if ((m = KOPF_GEAR.exec(k))) return { art: 'gear', server: !!m[3], lauf };
    if (/^gear_mods\b[^/]*\.json$/i.test(n) || (/^\s*\{/.test(t) && /"mods"\s*:/.test(t))) return { art: 'mods', lauf: 0 };
    if (/^# Sacred bug report/m.test(k)) return { art: 'bericht', lauf: 0 };
    const zeit = /^\d\d:\d\d:\d\d\.\d{3} \[ *\d+\]/m.test(t);
    if ((zeit && /^SacredGear.*\.log$/i.test(n)) || /^\S* ?\[ *\d+\] (mod |Overlay|Lua|Site hook|RmlUi)/m.test(t))
      return { art: 'gear', server: /-server/i.test(n), lauf };
    if (zeit && /^SacredBild.*\.log$/i.test(n)) return { art: 'bild', server: /-server/i.test(n), lauf };
    if (/^(\[[\w-]+\] |mod \S+[: ]|Sacred Gear|Overlay:|RmlUi)/m.test(t))
      return { art: 'gear', server: false, lauf, stueck: true };
    if (/^(CRASH:|Host exe|Direct3D 9|Config:|Atlas:|UDP|Language:)/m.test(t))
      return { art: 'bild', server: false, lauf, stueck: true };
    return null;
  }

  const ZEILE = /^(\d\d:\d\d:\d\d)\.\d{3} \[ *\d+\] ?(.*)$/;
  function zeilen(t) {
    const aus = [];
    let hatZeit = false;
    for (const roh of t.split(/\r?\n/)) {
      const m = ZEILE.exec(roh);
      if (m) {
        hatZeit = true;
        aus.push({ zeit: m[1], text: m[2], mehr: [] });
      } else if (!roh.trim()) continue;
      else if (aus.length && (hatZeit || /^(\s|stack traceback)/.test(roh))) {
        const z = aus[aus.length - 1];
        if (z.mehr.length < 12) z.mehr.push(roh);
      } else aus.push({ zeit: '', text: roh.trim(), mehr: [] });
    }
    return aus;
  }

  const teile = v =>
    String(v)
      .split('.')
      .map(x => parseInt(x, 10) || 0);
  function vergleiche(a, b) {
    const x = teile(a),
      y = teile(b);
    for (let i = 0; i < 4; i++) if ((x[i] || 0) !== (y[i] || 0)) return (x[i] || 0) - (y[i] || 0);
    return 0;
  }
  const MONATE = 'JanFebMarAprMayJunJulAugSepOctNovDec';
  const tag = d => {
    const m = /(\w{3}) +(\d+) (\d{4})/.exec(d);
    return `${m[3]}-${String(MONATE.indexOf(m[1]) / 3 + 1).padStart(2, '0')}-${m[2].padStart(2, '0')}`;
  };
  function bildVersion(gebaut, liste) {
    const bis = liste.filter(([d]) => d <= gebaut);
    if (!bis.length) return null;
    const letzter = bis[bis.length - 1],
      gleich = bis.filter(([d]) => d === letzter[0]);
    return gebaut === letzter[0] && gleich.length > 1 ? { von: gleich[0][1], v: letzter[1] } : { von: letzter[1], v: letzter[1] };
  }

  function geheimnisse(texte) {
    const ordner = new Set(),
      namen = new Set();
    for (const t of texte) {
      for (const m of t.matchAll(/mods from ([A-Za-z]:[^\r\n]+?)[\\/]mods\b/g)) ordner.add(m[1]);
      for (const m of t.matchAll(/dumps to ([A-Za-z]:[^\r\n]+?)[\\/]Sacred\w+-crash/g)) ordner.add(m[1]);
      for (const m of t.matchAll(/[\\/](?:Users|Benutzer|home)[\\/]([^\\/\r\n"<>|:]{2,40})[\\/]/gi))
        if (!/^(public|default|all users|sacred|gear|gold|mods?|game|spiel)$/i.test(m[1])) namen.add(m[1]);
    }
    return { ordner: [...ordner].sort((a, b) => b.length - a.length), namen: [...namen] };
  }
  const esc = s => s.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
  function saubern(t, g = { ordner: [], namen: [] }) {
    let s = String(t);
    const TEIL = `(?:[^\\\\/:*?"'<>|\\r\\n]|(?<=\\w)'(?=\\w))+`;
    for (const o of g.ordner) s = s.replace(new RegExp(esc(o).replace(/\\\\|\//g, '[\\\\/]'), 'gi'), '<Spiel>');
    s = s
      .replace(/\b[a-z]{2,10}:\/\/\S+/gi, '<Adresse>')
      .replace(/\S+@\S+\.[a-z]{2,}/gi, '<E-Mail>')
      .replace(new RegExp(`[A-Za-z]:[\\\\/](?:Users|Benutzer)[\\\\/]${TEIL}$`, 'gim'), '<Pfad>')
      .replace(new RegExp(`(?:[A-Za-z]:|\\\\\\\\[^\\\\/\\s]+)[\\\\/](?:${TEIL}[\\\\/])*`, 'g'), '<Pfad>\\')
      .replace(/\/(?:home|Users)\/[^/\s]+(?:\/[^/\s:]+)*\//g, '<Pfad>/')
      .replace(/(?<![\w.])(?:\d{1,3}\.){3}\d{1,3}(?![\d.])(?::\d+)?/g, '<IP>')
      .replace(/(?<![\w:])(?=[0-9a-f:]*[0-9a-f])(?:[0-9a-f]{0,4}:){3,7}[0-9a-f]{0,4}(?![\w:])/gi, '<IP>')
      .replace(
        /\b(?!gear\.net\b)(?:[a-z0-9-]+\.)+(?:com|net|org|info|biz|io|de|at|ch|eu|uk|us|ru|fr|nl|pl|cz|it|es|online|local|lan|home)\b(?::\d+)?/gi,
        '<Adresse>',
      )
      .replace(/\b[A-Z0-9]{4,}(?:-[A-Z0-9]{3,}){2,}\b/g, '<Schlüssel>');
    for (const n of g.namen) if (n.length > 2) s = s.replace(new RegExp(`(?<![\\w])${esc(n)}(?![\\w])`, 'gi'), '<Name>');
    return g.en
      ? s.replace(
          /<(Spiel|Pfad|Name|Adresse|Schlüssel|E-Mail)>/g,
          (_, w) =>
            '<' +
            { Spiel: 'game', Pfad: 'path', Name: 'name', Adresse: 'address', 'Schlüssel': 'key', 'E-Mail': 'e-mail' }[w] +
            '>',
        )
      : s;
  }

  function exeArt(stempel, name) {
    if (/ReBorn/i.test(name)) return 'reborn';
    if (/ClosedNet/i.test(name)) return 'closednet';
    if (/^sacred\.exe, German/i.test(name)) return 'deutsch';
    if (/^Sacred\.exe, English/i.test(name)) return 'englisch';
    return /^45462af0$/i.test(stempel) ? 'purehd' : 'unbekannt';
  }

  function berichtLesen(t, f) {
    t = t.replace(/<details><summary>(?:Settings|sacred)\.cfg[\s\S]*?<\/details>/gi, '');
    const feld = n => (new RegExp(`^\\| ${n} \\| (.*?) \\|\\s*$`, 'm').exec(t) || [])[1];
    const da = n => {
      const w = feld(n);
      return w === 'unknown' ? undefined : w;
    };
    f.programm = feld('Program');
    f.spielart = feld('Play mode');
    f.system = { os: da('OS'), cpu: da('CPU'), ram: da('Memory'), gpu: da('GPU') || da('GPU 1') };
    const ver = s => (/^(\d+\.\d+\.\d+)/.exec(s || '') || [])[1];
    f.gear = f.gear || ver(feld('Sacred Gear'));
    const bv = ver(feld('Sacred-Bild'));
    f.berichtBild = bv;
    const mods = [];
    for (const m of t.matchAll(/^\| (\d+|-) \| (mod|plugin) \| ([^|]+) \| ([^|]+) \| ([^|]+) \| ([^|]+) \|/gm))
      if (m[2] === 'mod') mods.push({ id: m[4], v: m[5] === '?' ? '' : m[5] });
    f.berichtMods = mods;
    return t;
  }

  function auswerten(dateien, r) {
    const erg = {
      dateien: [],
      ausgelassen: [],
      fakten: {},
      befunde: [],
      modFehler: [],
      mods: [],
      unbekannt: [],
      gestutzt: false,
    };
    const quellen = [];
    const nimm = (name, holen, groesse) => {
      const v = verboten(name);
      if (v) {
        erg.ausgelassen.push({ name, warum: v });
        return;
      }
      let b;
      try {
        b = holen();
      } catch {
        erg.ausgelassen.push({ name, warum: 'kaputt' });
        return;
      }
      if (typeof b !== 'string' && b[0] === 0x50 && b[1] === 0x4b && b[2] === 3 && b[3] === 4) {
        let l;
        try {
          l = zipLesen(b);
        } catch {
          erg.ausgelassen.push({ name, warum: 'kaputt' });
          return;
        }
        for (const e of l)
          if (verboten(e.name) || /(^|\/)(report\.md|gear_mods\.json|sacred(bild|gear)[\w.-]*\.log)$/i.test(e.name))
            nimm(e.name, e.lesen, e.groesse);
          else erg.ausgelassen.push({ name: e.name, warum: 'fremd' });
        return;
      }
      if (groesse > MAX_TEXT) erg.gestutzt = true;
      const t = typeof b === 'string' ? b : text(b),
        a = erkennen(name, t);
      if (!a) {
        erg.ausgelassen.push({
          name,
          warum: !t.trim() ? 'leer' : /\.log$/i.test(name) && t.slice(0, 4000).includes('\0') ? 'kaputt' : 'fremd',
        });
        return;
      }
      const kurz = name.split(/[\\/]/).pop(),
        platz = a.stueck
          ? null
          : a.art + '|' + (/log$/i.test(kurz) ? kurz.toLowerCase().replace(/ - (kopie|copy)|\s*\(\d+\)/g, '') : '');
      const alt = platz ? quellen.findIndex(q => q.platz === platz) : -1;
      if (alt >= 0) erg.ausgelassen.push({ name: quellen.splice(alt, 1)[0].name, warum: 'ersetzt' });
      quellen.push({ name: kurz, text: t, platz, ...a });
    };
    for (const d of dateien)
      if (d.warum) erg.ausgelassen.push({ name: d.name, warum: d.warum });
      else nimm(d.name, () => (d.text != null ? d.text : d.bytes), d.text != null ? d.text.length : d.bytes.length);
    quellen.sort((a, b) => a.lauf - b.lauf || a.server - b.server);
    erg.dateien = quellen.map(q => ({ name: q.name, art: q.art, lauf: q.lauf, server: !!q.server }));
    const g = (erg.geheim = geheimnisse(quellen.map(q => q.text)));
    const f = erg.fakten;
    f.laeufe = Math.max(0, ...quellen.map(q => q.lauf));

    for (const q of quellen) {
      if (q.art === 'mods') {
        try {
          const o = JSON.parse(q.text.replace(/^﻿/, ''));
          f.liste = o.mods && typeof o.mods === 'object' ? o.mods : {};
        } catch {
          f.listeKaputt = true;
        }
        continue;
      }
      if (q.art === 'bericht') {
        q.text = berichtLesen(q.text, f);
        q.zeilen = q.text.split('\n').map(t => ({ zeit: '', text: t, mehr: [] }));
        continue;
      }
      q.zeilen = zeilen(q.text);
      if (q.lauf || q.server) continue;
      const erste = q.zeilen.find(z => z.zeit),
        letzte = [...q.zeilen].reverse().find(z => z.zeit);
      const dauer = erste && letzte ? sek(letzte.zeit) - sek(erste.zeit) : 0;
      if (q.art === 'bild') {
        const k = KOPF_BILD.exec(q.text.slice(0, 4000));
        if (k) {
          const gebaut = tag(k[1]);
          f.bild = Object.assign({ gebaut }, bildVersion(gebaut, r.stand.bildGebaut));
          f.bildGanz = true;
        }
        if (erste) f.dauer = dauer < 0 ? dauer + 86400 : dauer;
      } else {
        const k = KOPF_GEAR.exec(q.text.slice(0, 4000));
        if (k) {
          f.gear = k[1];
          f.gearGebaut = tag(k[2]);
          f.gearGanz = true;
        }
        if (erste && f.dauer == null) f.dauer = dauer < 0 ? dauer + 86400 : dauer;
      }
      let m;
      for (const z of q.zeilen) {
        const t = z.text;
        if ((m = /^Host exe: timestamp=(\w+) sizeOfImage=\w+ \((.+)\)$/.exec(t))) {
          f.stempel = m[1];
          f.exe = exeArt(m[1], m[2]);
        } else if (/^Wrapped exe/.test(t)) f.steam = true;
        else if ((m = /^Site hooks: 0 of 6 level sites, 0 of 17 constant sites, 26 of 26/.exec(t)) && !f.exe) {
          f.exe = 'deutsch';
          f.exeGeraten = true;
        } else if (t.startsWith('Config: ') && (m = /Backend=(\w+)/.exec(t))) {
          f.backend = m[1];
          const w = /Width=(\d+) Height=(\d+)/.exec(t);
          if (w) f.bildgroesse = w[1] === '0' ? null : `${w[1]} x ${w[2]}`;
        } else if ((m = /^Resolution: (\d+)x(\d+)/.exec(t))) f.bildgroesse = `${m[1]} x ${m[2]}`;
        else if ((m = /^Language: ([A-Z]{2}) \(settings/.exec(t))) f.sprache = m[1];
        else if ((m = /^mod (\S+) (\S+) loaded \(mods\\(.*)\)$/.exec(t))) {
          if (m[1] !== 'gear-mods') (f.geladen = f.geladen || new Map()).set(m[1], m[2]);
        } else if ((m = /^\d+ mod\(s\) loaded, mod set (\w+)/.exec(t))) {
          f.modSatz = m[1];
          f.geladen = f.geladen || new Map();
        } else if (/^Automation on/.test(t)) f.test = true;
        else if (/^Sacred Gear loaded|^Sacred Gear: SacredGear\.dll does not|^Sacred Gear is blocked/.test(t))
          f.gearGesucht = true;
        else if (t === 'Game hooks installed') f.bildLaeuft = true;
        else if (t === 'Unloading') f.sauberBeendet = true;
        else if (t.startsWith('CRASH: ')) f.absturz = true;
        else if ((m = /largest free (\d+) MB/.exec(t))) f.freiMin = Math.min(f.freiMin ?? 1e9, +m[1]);
      }
    }

    const bv = f.berichtBild,
      b = f.bild;
    if (bv && (!b || !b.v || (vergleiche(bv, b.von) >= 0 && vergleiche(bv, b.v) <= 0)))
      f.bild = { von: bv, v: bv, gebaut: b && b.gebaut };

    const treffer = new Map();
    const muster = r.regeln.filter(x => x.muster).map(x => ({ ...x, re: new RegExp(x.muster, 'i') }));
    const vorab = {};
    for (const wo of ['bild', 'gear', 'bericht']) {
      const l = muster.filter(x => x.wo === wo || (x.wo === 'egal' && wo !== 'bericht'));
      vorab[wo] = {
        regeln: l,
        alle: new RegExp(l.map(x => '(?:' + x.muster.replace(/\(\?<(\w+)>/g, '(?:') + ')').join('|'), 'i'),
      };
    }
    for (const q of quellen) {
      const v = vorab[q.art];
      if (!v) continue;
      for (const z of q.zeilen) {
        if (!v.alle.test(z.text)) {
          unbekannt(erg, q, z);
          continue;
        }
        for (const x of v.regeln) {
          const m = x.re.exec(z.text);
          if (!m) continue;
          if (x.nurExe && !x.nurExe.includes(f.exe)) continue;
          if (x.nichtExe && x.nichtExe.includes(f.exe)) continue;
          const w = m.groups || {};
          if (x.wert && !(+w[x.wert.gruppe] < x.wert.unter)) continue;
          fund(treffer, x, w, z, q);
        }
      }
    }
    berechnet(erg, treffer, r, quellen);
    paare(erg, treffer, r);

    const ids = new Set([...treffer.values()].filter(t => !t.nurFrueher).map(t => t.regel.id));
    const statt = new Set(r.regeln.filter(x => ids.has(x.id)).flatMap(x => x.statt || []));
    const beste = new Map();
    for (const t of treffer.values()) {
      if (statt.has(t.regel.id)) continue;
      const gr = t.regel.gruppe ? 'g:' + t.regel.gruppe : modGruppe(t);
      const k = gr || t.schluessel,
        alt = beste.get(k);
      if (!alt || t.nurFrueher < alt.nurFrueher || (t.nurFrueher === alt.nurFrueher && t.regel.rang > alt.regel.rang)) {
        if (alt) t.neben = [...(alt.neben || []), alt];
        beste.set(k, t);
      } else alt.neben = [...(alt.neben || []), t];
    }
    for (const t of beste.values())
      if (t.neben && modGruppe(t))
        t.zeilen = [...t.neben, t]
          .flatMap(x => x.zeilen)
          .map((z, i) => [z, i])
          .sort(([a, i], [b, j]) =>
            a.zeit < b.zeit ? -1 : a.zeit > b.zeit ? 1 : FOLGE.test(a.text) - FOLGE.test(b.text) || i - j,
          )
          .map(([z]) => z)
          .slice(0, 3);
    erg.befunde = [...beste.values()].sort(
      (a, b) =>
        STUFEN.indexOf(a.regel.stufe) - STUFEN.indexOf(b.regel.stufe) ||
        a.nurFrueher - b.nurFrueher ||
        !!a.paar - !!b.paar ||
        b.regel.rang - a.regel.rang ||
        (a.zeit < b.zeit ? -1 : a.zeit > b.zeit ? 1 : 0),
    );
    modUebersicht(erg, treffer, r);
    f.schlimmste =
      STUFEN.find(s => erg.befunde.some(b => b.regel.stufe === s && !b.nurFrueher)) || (erg.befunde.length ? 'hinweis' : null);
    return erg;
  }

  const sek = z => {
    const [a, b, c] = z.split(':').map(Number);
    return a * 3600 + b * 60 + c;
  };
  const MODREGEL = /^mod-(start-fehler|abgeschaltet|fehler|schreibfehler|datei-fehlt|braucht-gescheitert|kreis)$/;
  const FOLGE = /: main\.lua failed: the mod is switched off|errors: the mod is switched off until/;
  const modGruppe = t => (MODREGEL.test(t.regel.id) ? 'mod:' + t.werte.mod : null);

  function fund(map, x, w, z, q) {
    const k = x.id + (x.je ? '|' + (w[x.je] || '') : '');
    let t = map.get(k);
    if (!t) {
      t = { schluessel: k, regel: x, werte: { ...w }, anzahl: 0, zeit: z.zeit, zeilen: [], laeufe: new Set(), nurFrueher: false };
      map.set(k, t);
    }
    if (x.wert && +w[x.wert.gruppe] < +t.werte[x.wert.gruppe]) t.werte = { ...w };
    if (x.sammle) {
      (t.sammlung = t.sammlung || new Map()).has(w[x.sammle]) ||
        t.sammlung.set(w[x.sammle], { zeit: z.zeit, text: z.text, mehr: z.mehr });
      t.werte.liste = [...t.sammlung.keys()].join(', ');
    }
    t.anzahl++;
    t.laeufe.add(q.lauf);
    t.nurFrueher = !t.laeufe.has(0);
    if (t.zeilen.length < 3 && !t.zeilen.some(y => y.text === z.text))
      t.zeilen.push({ datei: q.name, zeit: z.zeit, text: z.text, mehr: z.mehr });
    return t;
  }

  function unbekannt(erg, q, z) {
    if (q.art === 'bericht' || erg.unbekannt.length >= 12) return;
    if (!/\b(errors?|failed|fail|cannot|can't|could not|exception|refused|missing|not found)\b/i.test(z.text)) return;
    if (/^Config:|^\[[^\]]*(selftest|test)\] |FAIL |0 failed|errors? 0\b|no errors/i.test(z.text)) return;
    const kurz = z.text.replace(/\d+/g, '#');
    const alt = erg.unbekannt.find(u => u.kurz === kurz);
    if (alt) alt.anzahl++;
    else erg.unbekannt.push({ datei: q.name, zeit: z.zeit, text: z.text, kurz, anzahl: 1 });
  }

  function berechnet(erg, map, r, quellen) {
    const f = erg.fakten,
      st = r.stand;
    const regel = id => r.regeln.find(x => x.id === id);
    const setze = (id, w = {}, je = '') => {
      const x = regel(id);
      if (!x) return;
      map.set(id + '|' + je, {
        schluessel: id + '|' + je,
        regel: x,
        werte: w,
        anzahl: w.anzahl || 1,
        zeit: '',
        zeilen: [],
        laeufe: new Set([0]),
        nurFrueher: false,
      });
    };
    f.aktiv = f.geladen
      ? [...f.geladen].map(([id, v]) => ({ id, v }))
      : f.berichtMods && f.berichtMods.length
        ? f.berichtMods
        : f.liste
          ? Object.keys(f.liste)
              .filter(id => f.liste[id] && f.liste[id].enabled === true)
              .map(id => ({ id, v: '' }))
          : [];
    if (f.gear && vergleiche(f.gear, st.gear) < 0) setze('gear-veraltet', { v: f.gear, neu: st.gear });
    if (f.bild && f.bild.v && vergleiche(f.bild.v, st.bild) < 0)
      setze('bild-veraltet', { v: f.bild.von === f.bild.v ? f.bild.v : `${f.bild.von}–${f.bild.v}`, neu: st.bild });
    const alt = f.aktiv.filter(m => m.v && st.mods[m.id] && st.mods[m.id].v && vergleiche(m.v, st.mods[m.id].v) < 0);
    if (alt.length)
      setze('mods-veraltet', { anzahl: alt.length, liste: alt.map(m => `${m.id} ${m.v} → ${st.mods[m.id].v}`).join(', ') });
    if (f.gear)
      for (const m of f.aktiv) {
        const min = st.mods[m.id] && st.mods[m.id].gear;
        if (min && vergleiche(f.gear, min) < 0) setze('mod-braucht-gear', { mod: m.id, min, v: f.gear }, m.id);
      }
    const tasten = new Map();
    for (const m of f.aktiv) {
      const eigen = (f.liste && f.liste[m.id] && f.liste[m.id].keys) || {},
        vor = (st.mods[m.id] && st.mods[m.id].tasten) || {};
      for (const [id, t] of Object.entries({ ...vor, ...eigen }))
        if (typeof t === 'string' && t) {
          const l = tasten.get(t) || new Set();
          l.add(m.id);
          tasten.set(t, l);
        }
    }
    for (const [t, l] of tasten)
      if (l.size > 1)
        setze(
          'taste-doppelt',
          {
            taste: t
              .split('+')
              .map(x => x[0].toUpperCase() + x.slice(1))
              .join('+'),
            liste: [...l].join(', '),
          },
          t,
        );
    if (f.bildGanz && f.bildLaeuft && !f.gearGesucht && !f.gear) setze('bild-ohne-gear');
    if (f.gearGanz && f.geladen && f.liste && !f.test) {
      const gear = quellen.find(q => q.art === 'gear' && !q.lauf && !q.server).text;
      for (const [id, e] of Object.entries(f.liste))
        if (e && e.enabled === true && !f.geladen.has(id) && !new RegExp(`(mod |mods\\\\|\\[)${esc(id)}[ :\\]]`).test(gear))
          setze('mod-nicht-gefunden', { mod: id }, id);
    }
    if (f.listeKaputt) setze('modliste-unlesbar');
    if (f.geladen && f.geladen.size === 0 && !f.test) setze('keine-mods');
    if (f.bildGanz && !f.sauberBeendet && !f.absturz && !f.test) setze('log-bricht-ab');
    if (f.test) setze('teststart');
  }

  function paare(erg, map, r) {
    const f = erg.fakten,
      an = new Set(f.aktiv.map(m => m.id));
    if (f.exe === 'reborn') an.add('reborn');
    for (const p of r.paare) {
      if (!p.mods.every(m => an.has(m))) continue;
      if ((p.gearVon || p.gearUnter) && !f.gear) continue;
      if (p.gearVon && vergleiche(f.gear, p.gearVon) < 0) continue;
      if (p.gearUnter && vergleiche(f.gear, p.gearUnter) >= 0) continue;
      map.set('paar|' + p.id, {
        schluessel: 'paar|' + p.id,
        regel: p,
        paar: true,
        werte: { v: f.gear || '' },
        anzahl: 1,
        zeit: '',
        zeilen: [],
        laeufe: new Set([0]),
        nurFrueher: false,
      });
    }
  }

  function modUebersicht(erg, map, r) {
    const f = erg.fakten,
      st = r.stand,
      je = new Map();
    let nr = 0;
    const auch = [
      'mod-lua-kaputt',
      'mod-fenster-fehlt',
      'mod-item-nummer',
      'mod-config-ignoriert',
      'mod-braucht-fehlt',
      'mod-braucht-aus',
    ];
    for (const t of map.values()) {
      if (!modGruppe(t) && !auch.includes(t.regel.id)) continue;
      for (const [id, z] of t.sammlung || [[t.werte.mod, t.zeilen[0]]]) {
        const e = je.get(id) || {
          mod: id,
          zeit: z.zeit,
          nr: nr++,
          text: '',
          mehr: [],
          anzahl: 0,
          aus: false,
          folgt: null,
          frueher: t.nurFrueher,
        };
        const genau = !!t.werte.text;
        if (!e.text || (genau && !e.genau) || z.zeit < e.zeit) {
          e.text = t.werte.text || z.text;
          e.genau = genau;
          e.mehr = z.mehr;
          e.zeit = z.zeit;
        }
        if (t.regel.id === 'mod-fehler') e.anzahl += t.anzahl;
        if (/^mod-(start-fehler|abgeschaltet|schreibfehler|datei-fehlt|lua-kaputt|braucht|kreis)/.test(t.regel.id)) e.aus = true;
        if (/^mod-braucht/.test(t.regel.id)) e.folgt = t.werte.dazu;
        e.frueher = e.frueher && t.nurFrueher;
        je.set(id, e);
      }
    }
    const tiefe = (e, n = 0) => (e.folgt && je.has(e.folgt) && n < 9 ? 1 + tiefe(je.get(e.folgt), n + 1) : 0);
    erg.modFehler = [...je.values()].sort(
      (a, b) => a.frueher - b.frueher || tiefe(a) - tiefe(b) || (a.zeit < b.zeit ? -1 : a.zeit > b.zeit ? 1 : a.nr - b.nr),
    );
    const alle = new Map();
    for (const m of f.aktiv) alle.set(m.id, { id: m.id, v: m.v, an: true });
    for (const e of erg.modFehler) if (!alle.has(e.mod)) alle.set(e.mod, { id: e.mod, v: '', an: false });
    erg.mods = [...alle.values()]
      .map(m => {
        const s = st.mods[m.id],
          e = je.get(m.id);
        return {
          ...m,
          neu: s && s.v,
          stand:
            !m.v || !s || !s.v ? 'unbekannt' : vergleiche(m.v, s.v) < 0 ? 'alt' : vergleiche(m.v, s.v) > 0 ? 'neuer' : 'aktuell',
          fehler: e ? (e.aus ? 'aus' : 'fehler') : '',
        };
      })
      .sort((a, b) => (b.fehler ? 1 : 0) - (a.fehler ? 1 : 0) || (a.id < b.id ? -1 : 1));
  }

  function fuelle(s, t, g) {
    return s.replace(/\{(\w+)\}/g, (_, k) => (k === 'anzahl' ? String(t.anzahl) : saubern(t.werte[k] ?? '', g)));
  }
  function texte(t, sprache, g) {
    let x = t.regel[sprache];
    if (t.regel.eins && t.anzahl === 1) x = { titel: t.regel.eins[sprache][0], was: t.regel.eins[sprache][1], tun: x.tun };
    return {
      titel: fuelle(x.titel, t, (g = { ordner: [], namen: [], ...g, en: sprache === 'en' })),
      was: fuelle(x.was, t, g),
      tun: x.tun.map(s => fuelle(s, t, g)),
    };
  }

  const EXE = {
    de: {
      deutsch: 'Sacred.exe 2.28, deutsch',
      englisch: 'Sacred.exe 2.28, englisch (GOG/Steam)',
      reborn: 'Sacred ReBorn',
      closednet: 'SacredClosedNet.exe',
      purehd: 'EXE von PureHD oder Sacred NL',
      unbekannt: 'unbekannte Sacred.exe',
    },
    en: {
      deutsch: 'Sacred.exe 2.28, German',
      englisch: 'Sacred.exe 2.28, English (GOG/Steam)',
      reborn: 'Sacred ReBorn',
      closednet: 'SacredClosedNet.exe',
      purehd: 'exe of PureHD or Sacred NL',
      unbekannt: 'unknown Sacred.exe',
    },
  };
  function exeName(f, s) {
    if (!f.exe) return f.programm ? saubern(f.programm) : null;
    return EXE[s][f.exe] + (f.steam ? ' (Steam)' : '') + (f.exeGeraten ? (s === 'de' ? ' (vermutet)' : ' (likely)') : '');
  }

  function kurzbericht(erg, r, s) {
    const f = erg.fakten,
      de = s === 'de',
      g = { ...erg.geheim, en: !de },
      z = [];
    const k = (a, b) => (de ? a : b);
    z.push(
      k('Sacred-Kurzbericht', 'Sacred short report') +
        ` (${k('Fehler-Sprechstunde, Regeln vom', 'Error clinic, rules of')} ${r.stand.datum})`,
    );
    const spiel = [
      exeName(f, s),
      f.stempel && `[${f.stempel}]`,
      f.bildgroesse,
      f.backend,
      f.sprache && k('Sprache ', 'language ') + f.sprache,
    ]
      .filter(Boolean)
      .join(' · ');
    if (spiel) z.push(k('Spiel: ', 'Game: ') + spiel);
    const v = [
      f.bild && f.bild.v && `SacredBild ${f.bild.von === f.bild.v ? f.bild.v : f.bild.von + '–' + f.bild.v}`,
      f.gear && `Sacred Gear ${f.gear}`,
      f.modSatz && `mod set ${f.modSatz}`,
    ]
      .filter(Boolean)
      .join(' · ');
    if (v) z.push(v);
    if (f.system && (f.system.os || f.system.gpu))
      z.push(
        k('PC: ', 'PC: ') +
          [f.system.os, f.system.gpu, f.system.ram]
            .filter(Boolean)
            .map(x => saubern(x, g))
            .join(' · '),
      );
    if (f.aktiv.length) z.push(`Mods (${f.aktiv.length}): ` + f.aktiv.map(m => (m.id + ' ' + m.v).trim()).join(', '));
    const wichtig = erg.befunde.filter(b => b.regel.stufe !== 'harmlos');
    z.push('', k('Befund:', 'Findings:'));
    if (!wichtig.length) z.push(k('- nichts Auffälliges gefunden', '- nothing unusual found'));
    const name = { fehler: k('Fehler', 'error'), warnung: k('Warnung', 'warning'), hinweis: k('Hinweis', 'note') };
    wichtig.slice(0, 12).forEach((b, i) => {
      z.push(
        `${i + 1}. [${name[b.regel.stufe]}] ${texte(b, s, g).titel}${b.nurFrueher ? k(' (nur in einem früheren Start)', ' (only in an earlier start)') : ''}`,
      );
      const l = b.zeilen[0];
      if (l && b.regel.stufe !== 'hinweis') z.push('   > ' + saubern(l.text, g).slice(0, 240));
    });
    if (wichtig.length > 12) z.push(k(`… und ${wichtig.length - 12} weitere`, `… and ${wichtig.length - 12} more`));
    const echte = erg.modFehler.filter(e => e.genau);
    if (echte.length) {
      z.push('', k('Erster Fehler je Mod:', 'First error per mod:'));
      for (const e of echte.slice(0, 8)) {
        z.push(`- ${e.mod}${e.zeit ? ' ' + e.zeit : ''}: ${saubern(e.text, g).slice(0, 240)}`);
        for (const m of e.mehr.filter(x => !/^stack traceback|\[C\]|kernel:/.test(x)).slice(0, 3))
          z.push('    ' + saubern(m.trim(), g).slice(0, 160));
      }
    }
    if (erg.unbekannt.length) {
      z.push('', k('Unbekannte Meldungen:', 'Unknown messages:'));
      for (const u of erg.unbekannt.slice(0, 6))
        z.push('- ' + saubern(u.text, g).slice(0, 200) + (u.anzahl > 1 ? ` (${u.anzahl}x)` : ''));
    }
    const harmlos = erg.befunde.filter(b => b.regel.stufe === 'harmlos').reduce((n, b) => n + b.anzahl, 0);
    if (harmlos) z.push('', k(`Harmlose Zeilen weggelassen: ${harmlos}`, `Harmless lines left out: ${harmlos}`));
    return z.join('\n');
  }

  return {
    auswerten,
    texte,
    kurzbericht,
    saubern,
    geheimnisse,
    zipLesen,
    inflate,
    verboten,
    erkennen,
    zeilen,
    vergleiche,
    bildVersion,
    exeName,
    STUFEN,
  };
})();
