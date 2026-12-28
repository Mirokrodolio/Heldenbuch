(function () {
  'use strict';
  const NW = window.NW,
    R = NW.regeln,
    $ = (s, e = document) => e.querySelector(s),
    $$ = (s, e = document) => [...e.querySelectorAll(s)];
  const merke = {
    lies(k) {
      try {
        return localStorage.getItem(k);
      } catch (e) {
        return null;
      }
    },
    schreib(k, v) {
      try {
        localStorage.setItem(k, v);
      } catch (e) {}
    },
  };
  let sp =
    ['de', 'en'].find(x => x === merke.lies('nw-sprache')) ||
    ((navigator.language || 'de').toLowerCase().startsWith('de') ? 'de' : 'en');
  const D = () => (sp === 'de' ? 0 : 1);
  const t = (k, ...a) => (NW.texte[sp][k] ?? k).replace(/\{(\d)\}/g, (_, i) => a[i]);
  const esc = s =>
    String(s).replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[c]);
  const zahl = (x, st = 0) =>
    x.toLocaleString(sp === 'de' ? 'de-DE' : 'en-GB', { minimumFractionDigits: 0, maximumFractionDigits: st });
  const vz = x => (x < 0 ? '−' : '+') + zahl(Math.abs(x));
  const NB = '\u00a0',
    proz = x => vz(x) + NB + '%';
  const grenze = (x, a, b) => Math.min(b, Math.max(a, x));
  const EL = ['phys', 'fire', 'magic', 'poison'];

  const name = z => (sp === 'de' || z[2] === 1 ? z[1] : z[2] || z[1]);
  const namezusatz = z => (sp === 'en' && !z[2] ? ` <small class="dim">(${t('keinen')})</small>` : '');
  const fertName = id => NW.helden.fertigkeiten[id].name[D()];
  const klName = k => k.name[D()];
  const kunstName = id => {
    const n = NW.kuenste.namen[id];
    return n ? n[D()] || n[0] : '#' + id;
  };

  const norm = s =>
    s
      .toLowerCase()
      .replace(/ß/g, 'ss')
      .normalize('NFD')
      .replace(/[\u0300-\u036f]/g, '')
      .replace(/[´`’]/g, "'");
  const formen = w => {
    const a = [w],
      b = w.replace(/([aou])e/g, '$1');
    if (b !== w) a.push(b);
    return a;
  };
  function abstand(w, s, max) {
    const n = s.length,
      m = w.length;
    let v2 = null,
      v = new Uint8Array(n + 1),
      c = new Uint8Array(n + 1);
    for (let i = 1; i <= m; i++) {
      c[0] = i;
      let klein = i;
      for (let j = 1; j <= n; j++) {
        let x = Math.min(v[j] + 1, c[j - 1] + 1, v[j - 1] + (w[i - 1] === s[j - 1] ? 0 : 1));
        if (i > 1 && j > 1 && w[i - 1] === s[j - 2] && w[i - 2] === s[j - 1]) x = Math.min(x, v2[j - 2] + 1);
        c[j] = x;
        if (x < klein) klein = x;
      }
      if (klein > max) return 99;
      const a = v2 || new Uint8Array(n + 1);
      v2 = v;
      v = c;
      c = a;
    }
    let b = 99;
    for (let j = 0; j <= n; j++) if (v[j] < b) b = v[j];
    return b;
  }
  const erlaubt = w => (w.length < 4 ? 0 : w.length < 6 ? 1 : w.length < 10 ? 2 : 3);
  function suche(alle, eingabe, text) {
    const w = norm(eingabe).split(/\s+/).filter(Boolean);
    if (!w.length) return { liste: alle, aehnlich: false };
    const f = w.map(formen),
      genau = alle.filter(z => {
        const s = text(z);
        return f.every(a => a.some(x => s.includes(x)));
      });
    if (genau.length) {
      const erst = norm(eingabe).trim(),
        rang = new Map(
          genau.map(z => {
            const s = text(z),
              i = s.indexOf(erst);
            return [z, i === 0 ? 0 : i > 0 && /[^a-z]/.test(s[i - 1]) ? 1 : 2];
          }),
        );
      return { liste: genau, aehnlich: false, rang };
    }
    const rang = new Map(),
      liste = alle.filter(z => {
        const s = text(z);
        let sum = 0;
        for (const a of f) {
          let b = 99;
          for (const x of a) b = Math.min(b, abstand(x, s, erlaubt(x)));
          if (b > erlaubt(a[0])) return false;
          sum += b;
        }
        rang.set(z, sum);
        return true;
      });
    if (liste.length) {
      const best = Math.min(...liste.map(z => rang.get(z)));
      return { liste: liste.filter(z => rang.get(z) <= best + 1), aehnlich: true, rang };
    }
    return { liste, aehnlich: false };
  }

  const ATTR = () => NW.attribute[sp];
  function bonusText(b) {
    const [id, v, fl, at] = b,
      vor = [],
      a = NW.attrNummer[at] !== undefined ? ATTR()[NW.attrNummer[at]] : '';
    const kl = (fl >> 8) & 15,
      wen = NW.gegenWen[sp][fl & 255];
    if (kl && kl < 10) {
      const k = NW.helden.klassen.find(x => x.id === (kl === 7 ? 6 : kl));
      if (k) vor.push(t('nur', klName(k)));
    }
    if (wen) vor.push(t('gegen', wen));
    const vonAttr = a ? ' ' + NW.vonAttribut[sp][NW.attrNummer[at]] : '';
    let s;
    if (id >= 801 && id <= 808) {
      const e = (id - 801) % 4,
        el = t(EL[e]);
      if (fl & 0x8000) s = `${t('widerstand')} (${el}) ${proz(v)}${vonAttr}`;
      else if (id < 805) s = `${NW.zeilen.schadenswirkung[D()]} (${el}) ${a ? proz(v) + vonAttr : vz(v)}`;
      else
        s = `${fl & 0x4000 ? NW.zeilen.schadenswirkung[D()] : fl & 0x2000 ? (sp === 'de' ? 'Zauberschaden' : 'Spell damage') : t('schaden')} (${el}) ${proz(v)}`;
      s = `<span class="${EL[e]}">${esc(s)}</span>`;
    } else if (id >= 600 && id < 700) s = esc(`${fertName(id - 599)} ${vz(v)}`);
    else if (NW.boni[id]) {
      const x = NW.boni[id];
      s = esc(x[2] === 'ja' ? x[D()] : `${x[D()]} ${x[2] === '%' ? proz(v) : vz(v)}${id === 809 || id === 810 ? vonAttr : ''}`);
    } else s = esc(`${kunstName(id)} ${vz(v)}`);
    return (vor.length ? `<span class="dim">${esc(vor.join(', '))}:</span> ` : '') + s;
  }
  const boniListe = z => {
    const r = [];
    if (z[13]) for (let i = 0; i < z[13].length; i += 4) r.push(z[13].slice(i, i + 4));
    return r;
  };
  const bonusArt = b => (b[0] >= 801 && b[0] <= 808 ? (b[2] & 0x8000 ? 'r' : 'd') + ((b[0] - 801) % 4) : String(b[0]));
  const schadenSumme = z => (z[9] ? [0, 1, 2, 3].reduce((a, i) => [a[0] + z[9][i], a[1] + z[9][i + 4]], [0, 0]) : null);
  const spanne = (a, b) => (a === b ? zahl(a) : zahl(a) + '–' + zahl(b));

  const DING = NW.gegenstaende.zeilen,
    ARTEN = NW.gegenstaende.arten,
    nachNr = new Map(),
    dingText = new Map();
  for (const z of DING) {
    for (const i of [].concat(z[0])) nachNr.set(i, z);
    dingText.set(z, norm(z[1]) + ' | ' + (z[2] && z[2] !== 1 ? norm(z[2]) : ''));
  }
  const leerF = () => ({ q: '', art: '', kl: '', von: '', bis: '', g: '', b: '', s: 'name', geg: '', nr: '' });
  let F = leerF(),
    zeige = 60;

  function bonusAuswahl() {
    const zahlen = new Map();
    for (const z of DING) for (const k of new Set(boniListe(z).map(bonusArt))) zahlen.set(k, (zahlen.get(k) || 0) + 1);
    const gr = [[], [], [], []];
    for (const k of zahlen.keys()) {
      if (k[0] === 'd' || k[0] === 'r') gr[0].push([k, `${t(k[0] === 'd' ? 'schaden' : 'widerstand')}: ${t(EL[k[1]])}`]);
      else if (+k >= 600 && +k < 700) gr[2].push([k, fertName(+k - 599)]);
      else if (NW.boni[k]) gr[1].push([k, NW.boni[k][D()]]);
      else gr[3].push([k, kunstName(+k)]);
    }
    const kopf =
      sp === 'de'
        ? ['Schaden und Widerstand', 'Attribute und Besonderes', 'Fertigkeiten', 'Kampfkünste und Zauber']
        : ['Damage and resistance', 'Attributes and special', 'Skills', 'Combat arts and spells'];
    return gr
      .map(
        (g, i) =>
          `<optgroup label="${kopf[i]}">${g
            .sort((a, b) => a[1].localeCompare(b[1], sp))
            .map(o => `<option value="${o[0]}"${F.b === o[0] ? ' selected' : ''}>${esc(o[1])}</option>`)
            .join('')}</optgroup>`,
      )
      .join('');
  }
  const opt = (w, x, jetzt) => `<option value="${w}"${String(jetzt) === String(w) ? ' selected' : ''}>${esc(x)}</option>`;

  function zeichneDinge() {
    $('main').innerHTML = `<h2>${t('t_gegenstaende')}</h2><p class="unter">${t('grundwerte')}</p>
    <button class="filterauf" aria-expanded="false" data-tu="filterauf">${t('filter')}</button>
    <form class="filter zu" data-form="ding" onsubmit="return false">
      <label class="breit"><span>${t('suche')}</span><input type="search" name="q" value="${esc(F.q)}" placeholder="${t('suchehilfe')}" autocomplete="off" enterkeyhint="search"></label>
      <label><span>${t('art')}</span><select name="art">${opt('', t('alle'), F.art)}${ARTEN.map((a, i) => opt(i, a[1 + D()], F.art)).join('')}</select></label>
      <label><span>${t('klasse')}</span><select name="kl">${opt('', t('alle'), F.kl)}${NW.helden.klassen.map(k => opt(k.bit, klName(k), F.kl)).join('')}</select></label>
      <label><span>${t('bonus')}</span><select name="b">${opt('', t('alle'), F.b)}${bonusAuswahl()}</select></label>
      <label><span>${t('guete')}</span><select name="g">${opt('', t('alle'), F.g)}${[3, 1, 2, 0].map(g => opt(g, t('g' + g), F.g)).join('')}</select></label>
      <div class="von"><label><span>${t('stufevon')}</span><input type="number" name="von" min="0" max="216" value="${esc(F.von)}" inputmode="numeric"></label><label><span>${t('stufebis')}</span><input type="number" name="bis" min="0" max="216" value="${esc(F.bis)}" inputmode="numeric"></label></div>
      <label><span>${t('sortieren')}</span><select name="s">${['name', 'stufe', 'stufeab', 'schaden', 'vert'].map(s => opt(s, t('s_' + s), F.s)).join('')}</select></label>
      <label class="haken"><input type="checkbox" name="geg" value="1"${F.geg ? ' checked' : ''}><span>${t('nurgegner')}</span></label>
    </form><div id="treffer"></div>`;
    zeichneTreffer();
  }
  function findeDinge() {
    if (F.nr) {
      const z = nachNr.get(+F.nr);
      return { liste: z ? [z] : [], aehnlich: false };
    }
    const von = F.von === '' ? -1 : +F.von,
      bis = F.bis === '' ? 999 : +F.bis;
    const vor = DING.filter(
      z =>
        (F.art === '' || z[3] === +F.art) &&
        (F.kl === '' || z[4] & +F.kl) &&
        z[5] >= von &&
        z[5] <= bis &&
        (F.g === '' || z[6] === +F.g) &&
        (F.geg || z[4]) &&
        (F.b === '' || boniListe(z).some(b => bonusArt(b) === F.b)),
    );
    const e = suche(vor, F.q, z => dingText.get(z)),
      rang = z => (e.rang ? e.rang.get(z) : 0);
    const top = z => (z[9] ? schadenSumme(z)[1] : -1),
      nach = (a, b) => name(a).localeCompare(name(b), sp) || a[5] - b[5];
    const wie = {
      name: (a, b) => rang(a) - rang(b) || nach(a, b),
      stufe: (a, b) => a[5] - b[5] || nach(a, b),
      stufeab: (a, b) => b[5] - a[5] || nach(a, b),
      schaden: (a, b) => top(b) - top(a) || nach(a, b),
      vert: (a, b) => b[11] - a[11] || nach(a, b),
    };
    e.liste = [...e.liste].sort(wie[F.s] || wie.name);
    return e;
  }
  const klassenText = bits =>
    bits === 255
      ? t('alleklassen')
      : !bits
        ? t('nurgegnerk')
        : NW.helden.klassen
            .filter(k => bits & k.bit)
            .map(klName)
            .join(', ');
  function dingZeile(z, offen) {
    const s = schadenSumme(z),
      kurz = boniListe(z).slice(0, 3).map(bonusText).join(' · ') + (z[13] && z[13].length > 12 ? ' …' : '');
    const rechts = s ? t('kurzschaden', spanne(...s)) : z[11] ? t('kurzverteidigung', zahl(z[11])) : '';
    return `<details class="ding g${z[6]}" data-nr="${[].concat(z[0])[0]}"${offen ? ' open' : ''}><summary><span><b>${esc(name(z))}</b>${namezusatz(z)}<span class="art">${ARTEN[z[3]][1 + D()]}${z[5] > 1 ? ' · ' + t('ab', z[5]) : ''}${z[6] ? ' · ' + t('g' + z[6]) : ''}</span></span><span class="kurz">${kurz}</span><span class="rechts">${rechts}</span></summary>${offen ? dingInnen(z) : ''}</details>`;
  }
  function dingInnen(z) {
    const b = boniListe(z),
      w = [];
    if (z[9])
      EL.forEach((e, i) => {
        if (z[9][i] || z[9][i + 4])
          w.push(`<dt>${t('schaden')} (${t(e)})</dt><dd class="${e}">${spanne(z[9][i], z[9][i + 4])}</dd>`);
      });
    if (z[10]) w.push(`<dt>${t('angriff')}</dt><dd>${zahl(z[10])}</dd>`);
    if (z[11]) w.push(`<dt>${t('verteidigung')}</dt><dd>${zahl(z[11])}</dd>`);
    if (z[12])
      EL.forEach((e, i) => {
        if (z[12][i]) w.push(`<dt>${t('schutz')} (${t(e)})</dt><dd class="${e}">${zahl(z[12][i])}</dd>`);
      });
    w.push(`<dt>${t('traegt')}</dt><dd>${esc(klassenText(z[4]))}</dd>`);
    if (z[5] > 1) w.push(`<dt>${t('stufe')}</dt><dd>${t('ab', z[5])}</dd>`);
    if (z[14]) w.push(`<dt>${t('braucht')}</dt><dd>${esc(fertName(z[14][0]))} ${z[14][1]}</dd>`);
    if (z[8]) w.push(`<dt>${t('preis')}</dt><dd>${zahl(z[8])} ${t('gold')}</dd>`);
    const ids = [].concat(z[0]);
    w.push(`<dt>${t('nummer')}</dt><dd>${ids.slice(0, 6).join(', ')}${ids.length > 6 ? ' …' : ''}</dd>`);
    const s = z[7] && NW.sets.find(x => x[0] === z[7]);
    return `<div class="innen"><div><dl class="paare">${w.join('')}</dl></div><div><h4>${t('boni')}</h4>${b.length ? `<ul>${b.map(x => `<li>${bonusText(x)}</li>`).join('')}</ul>` : `<p class="dim">${t('keineboni')}</p>`}${s ? `<p style="margin-top:10px">Set: <button class="teil" data-tu="set" data-nr="${s[0]}">${esc(name(s))}</button></p>` : ''}</div></div>`;
  }
  function zeichneTreffer() {
    const e = findeDinge(),
      n = e.liste.length,
      gefiltert = JSON.stringify({ ...F, s: '' }) !== JSON.stringify({ ...leerF(), s: '' });
    $('#treffer').innerHTML =
      `<div class="zahl"><p role="status">${n === 1 ? t('treffer1') : t('treffer', zahl(n))}${e.aehnlich ? ` <span class="dim">· ${t('aehnlich')}</span>` : ''}</p>${gefiltert ? `<button data-tu="leeren">${t('zurueck')}</button>` : ''}</div>` +
      (n
        ? `<div class="liste">${e.liste
            .slice(0, zeige)
            .map(z => dingZeile(z, F.nr !== ''))
            .join('')}</div>${n > zeige ? `<button class="mehr" data-tu="mehr">${t('mehr')}</button>` : ''}`
        : `<p class="hinweis">${t('keine')}</p>`);
    adresse();
  }

  const leerS = () => ({ q: '', kl: '', nr: '', d: 0 });
  let SF = leerS();
  const setTeile = s => s[3].map(i => nachNr.get(i)).filter(Boolean);
  const setBits = s => setTeile(s).reduce((a, z) => a & (z[4] || 255), 255);
  const setText = new Map(
    NW.sets.map(s => [
      s,
      norm(s[1] + ' ' + (s[2] || '')) +
        ' | ' +
        setTeile(s)
          .map(z => dingText.get(z))
          .join(' '),
    ]),
  );
  function zeichneSets() {
    $('main').innerHTML = `<h2>${t('t_sets')}</h2><p class="unter">${t('setssub')}</p>
    <form class="filter" data-form="set" onsubmit="return false"><label class="breit"><span>${t('setsuche')}</span><input type="search" name="q" value="${esc(SF.q)}" placeholder="${t('suchehilfe')}" autocomplete="off"></label>
    <label><span>${t('klasse')}</span><select name="kl">${opt('', t('alle'), SF.kl)}${NW.helden.klassen.map(k => opt(k.bit, klName(k), SF.kl)).join('')}</select></label>
    <label class="immer"><span>${t('grad')}</span><select name="d">${NW.grade[sp].map((x, i) => opt(i, x, SF.d)).join('')}</select></label></form><div id="treffer"></div>`;
    zeichneSetListe();
  }
  function zeichneSetListe() {
    const offen = new Set($$('details[data-set][open]').map(e => e.dataset.set));
    let vor = NW.sets.filter(s => SF.kl === '' || setBits(s) & +SF.kl);
    if (SF.nr) vor = vor.filter(s => s[0] === +SF.nr);
    const e = suche(vor, SF.q, s => setText.get(s));
    const l = [...e.liste].sort((a, b) => name(a).localeCompare(name(b), sp));
    $('#treffer').innerHTML =
      `${SF.nr || SF.q || SF.kl ? `<div class="zahl"><p>${e.aehnlich ? t('aehnlich') : ''}</p><button data-tu="leeren">${t('zurueck')}</button></div>` : ''}` +
      (l.length
        ? `<div class="liste">${l
            .map(s => {
              const T = setTeile(s),
                auf = SF.nr || offen.has(String(s[0]));
              return `<details class="ding g3" data-set="${s[0]}"${auf ? ' open' : ''}><summary><span><b>${esc(name(s))}</b>${namezusatz(s)}<span class="art">${esc(klassenText(setBits(s)))}</span></span><span class="kurz">${T.map(
                z => esc(name(z)),
              )
                .slice(0, 4)
                .join(
                  ' · ',
                )}${T.length > 4 ? ' …' : ''}</span><span class="rechts">${t('teile', T.length)}</span></summary>${auf ? setInnen(s) : ''}</details>`;
            })
            .join('')}</div>`
        : `<p class="hinweis">${t('nosets')}</p>`);
    adresse();
  }
  const setBoni = s =>
    s[5].length
      ? `<dl class="stufen">${s[5].map(([n, ersetzt, zeilen]) => `<dt>${t('abteilen', n)}${ersetzt ? `<br><span class="klein">${t('ersetzt')}</span>` : ''}</dt><dd>${zeilen.map(z => `<div>${esc(z[D()].replace('{0}', () => (z[2] ? zahl(z[2][SF.d], 1) : '')))}</div>`).join('')}</dd>`).join('')}</dl>`
      : `<p class="dim">${t('keinesetboni')}</p>`;
  function setInnen(s) {
    const T = setTeile(s),
      sum = new Map();
    let v = 0;
    const res = [0, 0, 0, 0];
    for (const z of T) {
      v += z[3] === ARTEN.findIndex(a => a[0] === 'schild') || !z[9] ? z[11] : 0;
      if (z[12]) z[12].forEach((x, i) => (res[i] += x));
      for (const b of boniListe(z)) {
        const k = b[0] + '/' + b[2] + '/' + b[3];
        const o = sum.get(k);
        if (o) o[1] += b[1];
        else sum.set(k, [...b]);
      }
    }
    const alle = [...sum.values()].sort((a, b) => a[0] - b[0]),
      kopf = [];
    if (v) kopf.push(`${t('verteidigung')} ${zahl(v)}`);
    EL.forEach((e, i) => {
      if (res[i]) kopf.push(`<span class="${e}">${t('schutz')} (${t(e)}) ${zahl(res[i])}</span>`);
    });
    return `<div class="innen"><div><h4>${t('teile', T.length)}</h4><ul>${T.map(z => `<li><button class="teil" data-tu="ding" data-nr="${[].concat(z[0])[0]}">${esc(name(z))}</button><br><span class="dim klein">${ARTEN[z[3]][1 + D()]}${z[5] > 1 ? ' · ' + t('ab', z[5]) : ''}</span></li>`).join('')}</ul></div>
    <div><h4>${t('setboni')} (${NW.grade[sp][SF.d]})</h4>${setBoni(s)}</div>
    <div><h4>${t('summe')}</h4><ul>${kopf.map(x => `<li>${x}</li>`).join('')}${alle.map(b => `<li>${bonusText(b)}</li>`).join('')}</ul></div></div><p class="unterinnen dim klein">${t('summehilfe')}</p>`;
  }

  let GF = { q: '', gr: '', L: 10, d: 0 },
    gzeige = 60;
  const WESEN = [
    ...NW.gegner
      .reduce((m, z) => {
        const k = z[1] + '/' + z[2] + '/' + z[3];
        if (m.has(k)) m.get(k).push(z);
        else m.set(k, [z]);
        return m;
      }, new Map())
      .values(),
  ];
  const wesenText = new Map(WESEN.map(([z]) => [z, norm(z[1]) + ' | ' + (z[2] && z[2] !== 1 ? norm(z[2]) : '')]));
  function zeichneGegner() {
    const gr = NW.gruppen[sp],
      da = [...new Set(NW.gegner.map(z => z[3]))].sort((a, b) => gr[a].localeCompare(gr[b], sp));
    $('main').innerHTML = `<h2>${t('t_gegner')}</h2><p class="unter">${t('gegnersub')}</p>
    <form class="filter" data-form="geg" onsubmit="return false"><label><span>${t('suche')}</span><input type="search" name="q" value="${esc(GF.q)}" placeholder="${t('suchehilfe')}" autocomplete="off"></label>
    <label><span>${t('gruppe')}</span><select name="gr">${opt('', t('alle'), GF.gr)}${da.map(g => opt(g, gr[g], GF.gr)).join('')}</select></label>
    <label class="regler"><span>${t('wesenstufe')}</span><input type="range" name="Lr" min="1" max="216" value="${GF.L}" aria-label="${t('wesenstufe')}"><input type="number" name="L" min="1" max="216" value="${GF.L}" inputmode="numeric"></label>
    <label><span>${t('grad')}</span><select name="d">${NW.grade[sp].map((x, i) => opt(i, x, GF.d)).join('')}</select></label></form><div id="treffer"></div><p class="hinweis klein">${t('gegnerhinweis')}</p>`;
    zeichneGegnerListe();
  }
  function zeichneGegnerListe() {
    const offen = new Set($$('details.ding[open]').map(e => e.dataset.wesen));
    const e = suche(
        WESEN.filter(([z]) => GF.gr === '' || z[3] === +GF.gr),
        GF.q,
        ([z]) => wesenText.get(z),
      ),
      l = [...e.liste].sort((a, b) => (e.rang ? e.rang.get(a) - e.rang.get(b) : 0) || name(a[0]).localeCompare(name(b[0]), sp));
    $('#treffer').innerHTML =
      `<div class="zahl"><p role="status">${t('gegnerzahl', l.length)}${e.aehnlich ? ` <span class="dim">· ${t('aehnlich')}</span>` : ''}</p></div>` +
      (l.length
        ? `<div class="liste">${l
            .slice(0, gzeige)
            .map(g => {
              const z = g[0],
                w = R.wesen(z, GF.L, GF.d),
                lb = g.map(x => R.wesen(x, GF.L, GF.d).leben),
                auf = offen.has(String(z[0]));
              const sch = w.schaden
                .map((s, i) => s && `<span class="${EL[i]}">${t(EL[i])} ${spanne(Math.trunc(s[0]), Math.trunc(s[1]))}</span>`)
                .filter(Boolean)
                .join(' · ');
              const merk = [NW.gruppen[sp][z[3]], z[4] & 1 && t('fliegt'), z[4] & 2 && t('gross'), z[4] & 4 && t('geist')]
                .filter(Boolean)
                .join(' · ');
              return `<details class="ding" data-wesen="${z[0]}"${auf ? ' open' : ''}><summary><span><b>${esc(name(z))}</b>${namezusatz(z)}<span class="art">${merk}${g.length > 1 ? ' · ' + t('fassungen', g.length) : ''}</span></span><span class="kurz">${sch ? t('schaden') + ': ' + sch : t('ohneschaden')}</span><span class="rechts">${spanne(Math.min(...lb), Math.max(...lb))} <span class="dim">${t('leben')}</span></span></summary>${auf ? wesenInnen(g) : ''}</details>`;
            })
            .join('')}</div>${l.length > gzeige ? `<button class="mehr" data-tu="gmehr">${t('mehr')}</button>` : ''}`
        : `<p class="hinweis">${t('keine')}</p>`);
    adresse();
  }
  const wesenInnen = g =>
    `<div class="innen">${g.map((z, i) => (g.length > 1 ? `<h4 class="fassung">${t('fassung', i + 1)}: ${zahl(R.wesen(z, GF.L, GF.d).leben)} ${t('leben')}</h4>` : '') + wesenWerte(z)).join('')}</div>`;
  function wesenWerte(z) {
    const w = R.wesen(z, GF.L, GF.d),
      sch = w.schaden
        .map((s, i) => s && `<dt>${t(EL[i])}</dt><dd class="${EL[i]}">${spanne(Math.trunc(s[0]), Math.trunc(s[1]))}</dd>`)
        .filter(Boolean)
        .join('');
    return `<div><h4>${t('attribute')}</h4><dl class="paare">${ATTR()
      .map((a, i) => `<dt>${a}</dt><dd>${zahl(w.werte[i])}</dd>`)
      .join('')}</dl></div>
    <div><h4>${t('schaden')}</h4>${sch ? `<dl class="paare">${sch}</dl>` : `<p class="dim">${t('ohneschaden')}</p>`}<h4 style="margin-top:12px">${t('widerstand')}</h4><dl class="paare">${EL.map((e, i) => `<dt>${t(e)}</dt><dd class="${e}">${zahl(w.res[i], 1)}</dd>`).join('')}</dl></div>
    <div><h4>${t('angebfert')}</h4><p>${z[6].map(f => esc(fertName(f))).join(', ') || '–'}</p><h4 style="margin-top:12px">${t('geschwindigkeit')}</h4><p>${t('gehen')} ${z[7][0]}, ${t('laufen')} ${z[7][1]}</p>${z[9] > 1 ? `<p class="dim klein" style="margin-top:8px">${t('wesenarten', z[9])}</p>` : ''}</div>`;
  }

  let K = { k: 1, S: 1, L: 10, F: 10 };
  const helfer = id =>
    Object.keys(NW.kuenste.beschleunigt)
      .filter(s => NW.kuenste.beschleunigt[s].includes(id))
      .map(Number);
  function zeileWert(z, S, L) {
    const [art, einheit, f] = z,
      v = R.formel(f, S, L);
    if (f[0] === 'dmg') {
      const da = v.map((x, i) => (x ? `<span class="${EL[i]}">${zahl(x)} ${t(EL[i])}</span>` : '')).filter(Boolean);
      return da.join(' + ') || '0';
    }
    if (f[0] === 'gegner') return `${zahl(Math.min(100, Math.trunc((100 * f[1] * S) / L)))}${NB}%`;
    if (einheit === '%') return /_auf$|blocken|wandelt/.test(art) ? `${zahl(v)}${NB}%` : proz(v);
    if (einheit === '+%') return proz(v);
    if (einheit === '+') return vz(v);
    if (einheit === 's') return t('sek', zahl(v));
    if (einheit === 'm') return zahl(v, 1) + NB + 'm';
    if (einheit === 'x') return t('mal', zahl(v, 2));
    return zahl(v);
  }
  function kunstKachel(k, S, L) {
    const h = helfer(k[0]).filter(s => R.klasse(k[2]).liste.includes(s)),
      zauber = (k[1] === 'z' || k[0] === 1019) && k[2] !== 8;
    if (zauber) h.push(12);
    const hh = h.filter(s => R.klasse(k[2]).liste.includes(s));
    return `<div class="kachel"><h3>${esc(kunstName(k[0]))}</h3>${k[5] ? `<p class="dim klein">${t('nacht')}</p>` : ''}<dl class="paare"><dt>${t('regen')}</dt><dd>${t('sek', zahl(k[3][0] + k[3][1] * S, 1))}</dd>${k[6].map(z => `<dt>${NW.zeilen[z[0]][D()]}${z[2][0] === 'gegner' ? ' ' + t('gegen', t('stufe') + ' ' + L) : ''}</dt><dd>${zeileWert(z, S, L)}</dd>`).join('')}</dl>${hh.length ? `<p class="fuss">${t('schneller', hh.map(s => esc(fertName(s))).join(', '))}</p>` : ''}</div>`;
  }
  function zeichneKuenste() {
    $('main').innerHTML =
      `<h2>${t('t_kuenste')}</h2><p class="unter">${t('kuenstesub')}</p><div class="wahl" role="group" aria-label="${t('klasse')}">${NW.helden.klassen.map(k => `<button data-tu="kklasse" data-nr="${k.id}" aria-pressed="${k.id === K.k}">${esc(klName(k))}</button>`).join('')}</div>
    <form class="filter" data-form="kunst" onsubmit="return false"><label class="breit regler"><span>${t('kunststufe')}</span><input type="range" name="Sr" min="1" max="100" value="${K.S}" aria-label="${t('kunststufe')}"><input type="number" name="S" min="1" max="255" value="${K.S}" inputmode="numeric"></label>
    <label class="breit regler"><span>${t('heldenstufe')}</span><input type="range" name="Lr" min="1" max="216" value="${K.L}" aria-label="${t('heldenstufe')}"><input type="number" name="L" min="1" max="216" value="${K.L}" inputmode="numeric"></label></form><div id="treffer"></div>`;
    zeichneKunstListe();
  }
  function zeichneKunstListe() {
    const alle = NW.kuenste.liste.filter(k => k[2] === K.k),
      kk = alle.filter(k => k[1] === 'k'),
      zz = alle.filter(k => k[1] === 'z'),
      kl = R.klasse(K.k);
    const wert = f => NW.helden.fertigkeiten[f].kurven;
    $('#treffer').innerHTML =
      `${kk.length ? `<h3>${t('kampfkuenste')}</h3><div class="kacheln">${kk.map(k => kunstKachel(k, K.S, K.L)).join('')}</div>` : ''}${zz.length ? `<h3>${t('zauber')}</h3><div class="kacheln">${zz.map(k => kunstKachel(k, K.S, K.L)).join('')}</div>` : ''}
    <h3>${t('fertigkeitenvon', esc(klName(kl)))}</h3><p class="dim" style="margin:6px 0 10px">${t('reihenfolge')}</p><form class="wahl" data-form="kunst" onsubmit="return false"><label class="regler" style="width:min(420px,100%)"><span>${t('stufe')}</span><input type="range" name="Fr" min="1" max="216" value="${K.F}" aria-label="${t('stufe')}"><input type="number" name="F" min="1" max="255" value="${K.F}" inputmode="numeric"></label></form>
    <div class="kacheln" id="ferts">${fertKacheln(kl, wert)}</div>`;
    adresse();
  }
  function fertKacheln(kl) {
    return kl.liste
      .map(f => {
        const kv = NW.helden.fertigkeiten[f].kurven;
        return `<div class="kachel"><h3>${esc(fertName(f))}</h3>${kl.start.includes(f) ? `<p class="ok klein">${t('startf')}</p>` : ''}<p style="margin-top:4px">${esc(NW.fertigkeitText[f][D()])}</p>${kv.length ? `<p class="dim klein" style="margin-top:8px">${t('wert', K.F)}</p><dl class="paare" style="margin-top:2px">${kv.map(z => `<dt>${t('e_' + z[0])}</dt><dd>+${zahl(Math.trunc(R.kurve(K.F, z[1], z[2])))} %</dd>`).join('')}</dl>` : `<p class="fuss">${t('wirktnicht')}</p>`}</div>`;
      })
      .join('');
  }

  const jeKlasse = {};
  let P = R.vonCode(merke.lies('nw-plan') || '') || R.neuerPlan(2),
    meldung = '',
    ladeMeldung = '',
    RS = 1,
    frage = false,
    ziehe = false;
  const dreher = (art, i, wert, name, runter, hoch, max) =>
    `<span class="dreher"><button data-tu="dreh" data-art="${art}" data-i="${i}" data-d="-1" data-fokus="${art}${i}-"${runter ? '' : ' disabled'} aria-label="${esc(t('minus', name))}">−</button><input type="number" inputmode="numeric" min="0" max="${max}" value="${wert}" data-art="${art}" data-i="${i}" data-fokus="${art}${i}" aria-label="${esc(name)}"><button data-tu="dreh" data-art="${art}" data-i="${i}" data-d="1" data-fokus="${art}${i}+"${hoch ? '' : ' disabled'} aria-label="${esc(t('plus', name))}">+</button></span>`;
  const rest = (frei, gesamt) =>
    `<p class="${frei < 0 ? 'warn' : frei ? 'ok' : 'dim'}">${frei < 0 ? t('punktezuviel', zahl(-frei)) : t('punktefrei', zahl(frei))} <span class="dim klein">· ${t('vonpunkten', zahl(gesamt - frei), zahl(gesamt))}</span></p>`;
  function zeichnePlaner() {
    const fok = document.activeElement && document.activeElement.dataset ? document.activeElement.dataset.fokus : null;
    const kl = R.klasse(P.k),
      st = R.stand(P),
      basis = R.basis(P),
      v = R.werte(P),
      fert = Object.fromEntries(P.f),
      L = P.L,
      sch = NW.helden.schwellen;
    const zeilen = [];
    for (let i = 0; i < Math.max(st.plaetze, P.f.length); i++) {
      const f = P.f[i],
        start = i < 2,
        vorher = P.f.slice(0, i).map(x => x[0]),
        frueh = i >= st.plaetze;
      if (!f && i > P.f.length) {
        zeilen.push(`<div class="zeile"><span class="dim">${t('platz', i + 1)}</span><span></span></div>`);
        continue;
      }
      const wahl = R.auswahl(kl, vorher);
      if (f && !wahl.includes(f[0])) wahl.unshift(f[0]);
      const kopf = start
        ? `<b>${esc(fertName(f[0]))}</b>`
        : `<select data-tu="fertwahl" data-i="${i}" data-fokus="w${i}" aria-label="${t('platz', i + 1)}">${f ? '' : opt('', t('waehlen'), '')}${wahl.map(x => opt(x, fertName(x), f ? f[0] : '')).join('')}${f ? `<option value="0">${t('entfernen')}</option>` : ''}</select>`;
      const w = f
        ? NW.helden.fertigkeiten[f[0]].kurven
            .map(z => `${t('e_' + z[0])} +${zahl(Math.trunc(R.kurve(f[1], z[1], z[2])))} %`)
            .join(' · ')
        : '';
      zeilen.push(
        `<div class="zeile mitwahl"><span>${kopf}<br><span class="dim klein">${w || (f ? esc(NW.fertigkeitText[f[0]][D()]) : t('achtangebote'))}</span>${f && f[1] > L ? `<br><span class="warn klein">${t('zuhoch')}</span>` : ''}${frueh ? `<br><span class="warn klein">${t('platzab', sch[i - 2])}</span>` : ''}</span>${f ? dreher('f', i, f[1], fertName(f[0]), f[1] > 1, st.fertFrei > 0 && f[1] < L, L) : '<span></span>'}</div>`,
      );
    }
    const np = R.naechsterPlatz(L);
    const mehr = P.p,
      ko = fert[10] || 0,
      wl = R.fertProzent(2, fert[2] || 0, 'waffenschaden'),
      ag = fert[8] || 0;
    const res = R.widerstand(basis, v, mehr, L, fert[11] || 0);
    const waffen = P.f
      .filter(f => [3, 4, 5, 6, 7, 13, 24].includes(f[0]))
      .map(
        f =>
          `<p class="dim klein">${t('waffenplus', esc(fertName(f[0])), zahl(Math.trunc(R.fertProzent(f[0], f[1], 'angriff'))))}</p>`,
      )
      .join('');
    const kunst = NW.kuenste.liste.filter(k => k[2] === P.k);
    const html = `<h2>${t('t_planer')}</h2><p class="unter">${t('planersub')}</p><div class="wahl" role="group" aria-label="${t('klasse')}">${NW.helden.klassen.map(k => `<button data-tu="pklasse" data-nr="${k.id}" data-fokus="k${k.id}" aria-pressed="${k.id === P.k}">${esc(klName(k))}</button>`).join('')}</div>
    <div class="plan"><div>
      <section class="feld"><div class="oben"><label class="regler"><span>${t('heldenstufe')}</span><input type="range" min="1" max="216" value="${L}" data-tu="stufe" data-fokus="Lr" aria-label="${t('heldenstufe')}"><input type="number" min="1" max="216" value="${L}" inputmode="numeric" data-tu="stufe" data-fokus="L"></label>
        <label><span>${t('planname')}</span><input type="text" maxlength="24" value="${esc(P.n)}" data-tu="name" data-fokus="name" autocomplete="off"></label></div>${P.b ? `<p class="meldung warn">${t('eigenegrund')}. <button data-tu="grund">${t('grundnormal')}</button></p>` : ''}</section>
      <section class="feld"><div class="zahl"><h3>${t('punktattr')}</h3>${rest(st.attrFrei, st.attrGesamt)}</div>${ATTR()
        .map(
          (a, i) =>
            `<div class="zeile"><span>${a} <b class="wert">${zahl(v[i])}</b></span>${dreher('p', i, mehr[i], a, mehr[i] > 0, st.attrFrei > 0 && mehr[i] < 255, 255)}</div>`,
        )
        .join('')}</section>
      <section class="feld"><div class="zahl"><h3>${t('punktfert')}</h3>${rest(st.fertFrei, st.fertGesamt)}</div>${zeilen.join('')}<p class="dim klein" style="margin-top:8px">${np ? t('platzab', np) + '. ' : ''}${t('hoechste', L)}</p></section>
      <section class="feld regen"><h3>${t('regenzeiten')}</h3><p class="dim klein" style="margin:6px 0 10px">${t('regenzeitenhilfe')}</p><label class="regler"><span>${t('kunststufe')}</span><input type="range" min="1" max="60" value="${RS}" data-tu="rs" data-fokus="rsr" aria-label="${t('kunststufe')}"><input type="number" min="1" max="255" value="${RS}" data-tu="rs" data-fokus="rs" inputmode="numeric"></label><div class="zeiten">${kunst.map(k => `<span>${esc(kunstName(k[0]))}</span><b>${t('sek', zahl(R.regeneration(k, RS, P.k, v, fert), 1))}</b>`).join('')}</div></section>
      <div class="reihe ende">${frage ? `<span style="align-self:center">${t('neufrage')}</span><button data-tu="neuja" data-fokus="ja">${t('ja')}</button><button data-tu="neunein">${t('nein')}</button>` : `<button data-tu="neu" data-fokus="neu">${t('neu')}</button>`}</div>
    </div><div>
      <section class="feld ergebnis"><h3>${t('ergebnis')} <span class="dim klein">${t('ohneausr')}</span></h3><dl class="paare" style="margin-top:12px"><dt>${t('leben')}</dt><dd class="gross" id="leben">${zahl(R.leben(basis, v, L, ko))}</dd>
        <dt>${t('angriffwert')}</dt><dd>${zahl(Math.trunc(R.angriff(v) * (1 + R.fertProzent(8, ag, 'angriff') / 100)))}</dd><dt>${t('vertwert')}</dt><dd>${zahl(Math.trunc(R.verteidigung(v) * (1 + R.fertProzent(8, ag, 'verteidigung') / 100)))}</dd>
        <dt>${t('waffennah')}</dt><dd>+${zahl(Math.trunc(R.schadenPhys(basis, mehr, L, 0) + wl))} %</dd><dt>${t('waffenfern')}</dt><dd>+${zahl(Math.trunc(R.schadenPhys(basis, mehr, L, 2) + wl))} %</dd>${fert[14] ? `<dt>${t('zauberschaden')}</dt><dd>+${zahl(Math.trunc(R.fertProzent(14, fert[14], 'zauberschaden')))} %</dd>` : ''}
        <dt>${t('ep')}</dt><dd>${zahl(R.erfahrung(L))}</dd></dl>${waffen}<h4 style="margin:14px 0 6px">${t('widerstaende')}</h4><dl class="paare">${EL.map((e, i) => `<dt>${t(e)}</dt><dd class="${e}">${zahl(res[i])}</dd>`).join('')}</dl></section>
      <section class="feld teil2"><h3>${t('teilen')}</h3><div class="reihe"><button data-tu="link" data-fokus="link">${t('linkkopieren')}</button><button data-tu="code" data-fokus="code">${t('codekopieren')}</button></div><div class="code" id="code">${R.zuCode(P)}</div>${location.protocol === 'file:' ? `<p class="dim klein meldung">${t('filelink')}</p>` : ''}<p class="ok meldung" role="status" id="meldung">${esc(meldung)}</p>
        <label style="display:block;margin-top:12px"><span>${t('codeeinfuegen')}</span><input type="text" id="einfuegen" autocomplete="off" spellcheck="false" data-fokus="einf"></label><div class="reihe"><button data-tu="laden" data-fokus="laden">${t('laden')}</button></div></section>
      <section class="feld teil2"><h3>${t('heldladen')}</h3><p class="dim klein" style="margin:6px 0 12px">${t('heldladenhilfe')}</p><label class="datei"><span>${t('heldladen')}</span><input type="file" accept=".pax" data-tu="datei" aria-label="${t('heldladen')}"></label><div role="status" class="meldung" id="lademeldung">${ladeMeldung}</div></section>
    </div></div>`;
    const aktiv = document.activeElement,
      regler = ziehe && aktiv && aktiv.type === 'range' && aktiv.closest('.feld');
    ziehe = false;
    if (regler) {
      const neu = document.createElement('div');
      neu.innerHTML = html;
      const alt = $$('main .feld'),
        n = $$('.feld', neu);
      alt.forEach((f, i) => {
        if (f !== regler) f.replaceWith(n[i]);
        else {
          $('input[type=number]', f).value = aktiv.value;
          const z = $('.zeiten', f);
          if (z) z.innerHTML = $('.zeiten', n[i]).innerHTML;
        }
      });
    } else $('main').innerHTML = html;
    if (fok && !regler) {
      const e = $(`[data-fokus="${fok}"]`);
      if (e && !e.disabled) e.focus({ preventScroll: true });
      else if (e) {
        const n = e.parentElement.querySelector('input');
        if (n) n.focus({ preventScroll: true });
      }
    }
    merke.schreib('nw-plan', R.zuCode(P));
    adresse();
  }
  function setze(art, i, wert) {
    const st = R.stand(P);
    wert = Math.trunc(wert) || 0;
    if (art === 'p') P.p[i] = grenze(wert, 0, Math.min(255, P.p[i] + Math.max(0, st.attrFrei)));
    else P.f[i][1] = grenze(wert, 1, Math.max(1, Math.min(P.L, P.f[i][1] + Math.max(0, st.fertFrei))));
    meldung = '';
  }
  async function kopiere(text) {
    let ok = false;
    try {
      await navigator.clipboard.writeText(text);
      ok = true;
    } catch (e) {
      try {
        const a = document.createElement('textarea');
        a.value = text;
        document.body.append(a);
        a.select();
        ok = document.execCommand('copy');
        a.remove();
      } catch (f) {
        ok = false;
      }
    }
    meldung = ok ? t('kopiert') : t('kopierfehler');
    const m = $('#meldung');
    if (m) m.textContent = meldung;
  }
  async function ladeHeld(datei) {
    try {
      const h = await R.leseHeld(await datei.arrayBuffer());
      P = h.plan;
      const k = R.klasse(P.k);
      ladeMeldung =
        `<p class="ok">${esc(t('heldgeladen', h.plan.n || datei.name, klName(k), P.L))}</p>` +
        (P.b ? `<p class="warn">${t('heldanders')}</p>` : `<p class="dim klein">${t('heldleben', zahl(h.leben))}</p>`);
    } catch (e) {
      ladeMeldung = `<p class="warn">${t(['klasse', 'alt'].includes(e.message) ? 'f_' + e.message : 'f_datei')}</p>`;
    }
    zeichnePlaner();
    const m = $('#lademeldung');
    if (m) m.scrollIntoView({ block: 'nearest' });
  }

  const REITER = ['gegenstaende', 'sets', 'gegner', 'kuenste', 'planer'];
  let reiter = 'gegenstaende',
    letzte = '';
  function adresse() {
    const q = new URLSearchParams(),
      nimm = (o, leer) => {
        for (const k in o) if (String(o[k]) !== String(leer[k])) q.set(k, o[k]);
      };
    if (reiter === 'gegenstaende') nimm(F, leerF());
    if (reiter === 'sets') nimm(SF, leerS());
    if (reiter === 'gegner') nimm(GF, { q: '', gr: '', L: 10, d: 0 });
    if (reiter === 'kuenste') nimm(K, { k: 1, S: 1, L: 10, F: 10 });
    letzte = '#' + reiter + (reiter === 'planer' ? '/' + R.zuCode(P) : q.toString() ? '?' + q : '');
    try {
      history.replaceState(null, '', letzte);
    } catch (e) {}
  }
  function ausAdresse() {
    let h = location.hash.slice(1);
    try {
      h = decodeURIComponent(h);
    } catch (e) {}
    const m = h.match(/^([a-z]+)(?:\/([\w-]*))?(?:\?(.*))?$/) || [];
    if (!REITER.includes(m[1])) return;
    reiter = m[1];
    const q = new URLSearchParams(location.hash.split('?')[1] || '');
    if (reiter === 'gegenstaende') {
      F = leerF();
      for (const k in F) if (q.has(k)) F[k] = q.get(k);
    }
    if (reiter === 'sets') {
      SF = leerS();
      for (const k in SF) if (q.has(k)) SF[k] = q.get(k);
      SF.d = grenze(Math.trunc(+SF.d) || 0, 0, 4);
    }
    if (reiter === 'gegner') {
      GF = {
        q: q.get('q') || '',
        gr: q.get('gr') || '',
        L: grenze(Math.trunc(+q.get('L')) || 10, 1, 216),
        d: grenze(Math.trunc(+q.get('d')) || 0, 0, 4),
      };
    }
    if (reiter === 'kuenste') {
      K = {
        k: R.klasse(+q.get('k')) ? +q.get('k') : 1,
        S: grenze(Math.trunc(+q.get('S')) || 1, 1, 255),
        L: grenze(Math.trunc(+q.get('L')) || 10, 1, 216),
        F: grenze(Math.trunc(+q.get('F')) || 10, 1, 255),
      };
    }
    if (reiter === 'planer' && m[2]) {
      const p = R.vonCode(m[2]);
      if (p) {
        P = p;
        meldung = '';
      } else ladeMeldung = `<p class="warn">${t('codefalsch')}</p>`;
    }
  }
  const ZEICHNE = {
    gegenstaende: zeichneDinge,
    sets: zeichneSets,
    gegner: zeichneGegner,
    kuenste: zeichneKuenste,
    planer: zeichnePlaner,
  };
  function gehe(r, oben = true) {
    reiter = r;
    zeige = 60;
    gzeige = 60;
    $$('.leiste button').forEach(b => {
      if (b.dataset.nr === r) {
        b.setAttribute('aria-current', 'page');
        b.scrollIntoView({ block: 'nearest', inline: 'nearest' });
      } else b.removeAttribute('aria-current');
    });
    ZEICHNE[r]();
    if (oben) {
      const y = $('.leiste').offsetTop;
      if (scrollY > y) scrollTo(0, y);
    }
  }
  function seite() {
    document.documentElement.lang = sp;
    document.title = sp === 'de' ? 'Nachschlagewerk für Sacred Gold' : 'Sacred Gold Compendium';
    const s = NW.stand,
      dat = new Date(s.datum + 'T12:00:00').toLocaleDateString(sp === 'de' ? 'de-DE' : 'en-GB', {
        day: 'numeric',
        month: 'long',
        year: 'numeric',
      });
    $('#app').innerHTML =
      `<header class="w kopf"><div><h1>${t('titel')}</h1><p>${t('unter')}</p></div><div class="sprache" role="group" aria-label="${t('sprache')}"><button data-tu="sprache" data-nr="de" aria-pressed="${sp === 'de'}" lang="de">Deutsch</button><button data-tu="sprache" data-nr="en" aria-pressed="${sp === 'en'}" lang="en">English</button></div></header>
    <nav class="leiste"><div class="w">${REITER.map(r => `<button data-tu="reiter" data-nr="${r}">${t('t_' + r)}</button>`).join('')}</div></nav><main class="w"></main>
    <footer><div class="w"><p>${t('quelle', dat, zahl(s.gegenstaende), zahl(s.tabelle))}</p>${s.en ? `<p>${t('quelleen')}</p>` : ''}<p>${t('fan')}</p></div></footer>`;
    gehe(reiter, false);
  }

  let halte = null,
    gehalten = false;
  const stopp = () => {
    clearTimeout(halte);
    clearInterval(halte);
    halte = null;
  };
  document.addEventListener('pointerdown', e => {
    const b = e.target.closest('[data-tu=dreh]');
    if (!b || b.disabled) return;
    gehalten = false;
    const { art, i, d } = b.dataset;
    stopp();
    halte = setTimeout(() => {
      halte = setInterval(() => {
        gehalten = true;
        setze(art, +i, (art === 'p' ? P.p[i] : P.f[i][1]) + +d);
        zeichnePlaner();
      }, 70);
    }, 380);
  });
  ['pointerup', 'pointercancel', 'blur'].forEach(n =>
    window.addEventListener(n, () => {
      stopp();
      setTimeout(() => {
        gehalten = false;
      }, 0);
    }),
  );
  document.addEventListener('click', e => {
    const b = e.target.closest('button[data-tu]');
    if (!b) return;
    const { tu, nr } = b.dataset;
    if (tu === 'dreh') {
      if (gehalten) {
        gehalten = false;
        return;
      }
      const { art, i, d } = b.dataset;
      setze(art, +i, (art === 'p' ? P.p[i] : P.f[i][1]) + +d);
      zeichnePlaner();
    } else if (tu === 'sprache') {
      sp = nr;
      merke.schreib('nw-sprache', sp);
      meldung = '';
      ladeMeldung = '';
      seite();
    } else if (tu === 'reiter') gehe(nr);
    else if (tu === 'mehr') {
      zeige += 120;
      zeichneTreffer();
    } else if (tu === 'gmehr') {
      gzeige += 120;
      zeichneGegnerListe();
    } else if (tu === 'leeren') {
      if (reiter === 'sets') {
        SF = { ...leerS(), d: SF.d };
        zeichneSets();
      } else {
        F = leerF();
        zeige = 60;
        zeichneDinge();
      }
    } else if (tu === 'filterauf') {
      const zu = $('.filter').classList.toggle('zu');
      b.setAttribute('aria-expanded', !zu);
    } else if (tu === 'set') {
      SF = { ...leerS(), nr, d: SF.d };
      gehe('sets');
    } else if (tu === 'ding') {
      F = { ...leerF(), nr, geg: '1' };
      gehe('gegenstaende');
    } else if (tu === 'kklasse') {
      K.k = +nr;
      zeichneKuenste();
    } else if (tu === 'pklasse') {
      if (+nr !== P.k) {
        jeKlasse[P.k] = P;
        P = jeKlasse[nr] || { ...R.neuerPlan(+nr), L: P.L };
        meldung = ladeMeldung = '';
        frage = false;
        zeichnePlaner();
      }
    } else if (tu === 'neu') {
      frage = true;
      zeichnePlaner();
      $('[data-fokus=ja]').focus();
    } else if (tu === 'neuja') {
      P = R.neuerPlan(P.k);
      frage = false;
      meldung = ladeMeldung = '';
      zeichnePlaner();
    } else if (tu === 'neunein') {
      frage = false;
      zeichnePlaner();
    } else if (tu === 'grund') {
      P.b = null;
      zeichnePlaner();
    } else if (tu === 'link') kopiere(location.href.split('#')[0] + '#planer/' + R.zuCode(P));
    else if (tu === 'code') kopiere(R.zuCode(P));
    else if (tu === 'laden') {
      const x = $('#einfuegen').value.trim(),
        p = R.vonCode(x.includes('#') ? x.split('planer/')[1] || '' : x);
      if (p) {
        P = p;
        meldung = '';
        ladeMeldung = '';
        zeichnePlaner();
      } else $('#meldung').innerHTML = `<span class="warn">${t('codefalsch')}</span>`;
    }
  });
  document.addEventListener(
    'toggle',
    e => {
      const d = e.target;
      if (!d.matches || !d.matches('details.ding') || !d.open || $('.innen', d)) return;
      const h = d.dataset.nr
        ? dingInnen(nachNr.get(+d.dataset.nr))
        : d.dataset.set
          ? setInnen(NW.sets.find(s => s[0] === +d.dataset.set))
          : wesenInnen(WESEN.find(g => g[0][0] === +d.dataset.wesen));
      d.insertAdjacentHTML('beforeend', h);
    },
    true,
  );
  let warte = 0;
  const gleich = f => {
    cancelAnimationFrame(warte);
    warte = requestAnimationFrame(f);
  };
  document.addEventListener('input', e => {
    const f = e.target.closest('[data-form]'),
      n = e.target.name,
      w = e.target.type === 'checkbox' ? (e.target.checked ? '1' : '') : e.target.value;
    if (f && f.dataset.form === 'ding') {
      F.nr = '';
      F[n] = w;
      zeige = 60;
      gleich(zeichneTreffer);
    } else if (f && f.dataset.form === 'set') {
      if (n === 'd') SF.d = +w;
      else {
        SF.nr = '';
        SF[n] = w;
      }
      gleich(zeichneSetListe);
    } else if (f && f.dataset.form === 'geg') {
      if (n === 'L' || n === 'Lr') {
        if (!+w) return;
        GF.L = grenze(Math.trunc(+w), 1, 216);
        $(`[name=${n === 'L' ? 'Lr' : 'L'}]`, f).value = GF.L;
      } else GF[n] = n === 'd' ? +w : w;
      gzeige = Math.max(60, gzeige);
      gleich(zeichneGegnerListe);
    } else if (f && f.dataset.form === 'kunst') {
      if (!+w) return;
      const k = n[0],
        x = grenze(Math.trunc(+w), 1, k === 'L' ? 216 : 255);
      K[k] = x;
      const a = $(`[name=${n.length > 1 ? k : k + 'r'}]`, f);
      if (a) a.value = x;
      if (k === 'F') {
        $('#ferts').innerHTML = fertKacheln(R.klasse(K.k));
        adresse();
      } else gleich(zeichneKunstListe);
    } else if (e.target.dataset.tu === 'name') {
      P.n = e.target.value.slice(0, 24);
      $('#code').textContent = R.zuCode(P);
      merke.schreib('nw-plan', R.zuCode(P));
      adresse();
    } else if (e.target.type === 'range' && e.target.dataset.tu) {
      if (e.target.dataset.tu === 'stufe') P.L = +w;
      else RS = +w;
      gleich(() => {
        ziehe = true;
        zeichnePlaner();
      });
    }
  });
  document.addEventListener('change', e => {
    const x = e.target,
      d = x.dataset;
    if (d.tu === 'datei') {
      if (x.files[0]) ladeHeld(x.files[0]);
    } else if (d.tu === 'stufe' && x.type === 'number') {
      P.L = grenze(Math.trunc(+x.value) || 1, 1, 216);
      zeichnePlaner();
    } else if (d.tu === 'rs' && x.type === 'number') {
      RS = grenze(Math.trunc(+x.value) || 1, 1, 255);
      zeichnePlaner();
    } else if (d.tu === 'fertwahl') {
      const i = +d.i,
        id = +x.value;
      if (id) P.f[i] = [id, P.f[i] ? P.f[i][1] : 1];
      else P.f.splice(i, 1);
      const L = P.L;
      P.f = P.f.filter((f, j) => P.f.findIndex(g => g[0] === f[0]) === j);
      if (P.f.length <= R.plaetze(L)) R.ordnen(P);
      zeichnePlaner();
    } else if (d.art && x.type === 'number') {
      setze(d.art, +d.i, +x.value);
      zeichnePlaner();
    }
  });
  window.addEventListener('hashchange', () => {
    if (location.hash !== letzte) {
      ausAdresse();
      gehe(reiter, false);
    }
  });
  ausAdresse();
  seite();
})();
