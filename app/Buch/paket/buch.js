'use strict';
const $ = s => document.querySelector(s),
  nf = new Intl.NumberFormat('de-DE'),
  esc = s => String(s ?? '').replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[c]);
const host = window.chrome && window.chrome.webview,
  warten = {};
let rufNr = 0;
const MITART = new Set(['speichern', 'nachladen', 'standkopie', 'standweg', 'laufendladen', 'start']);
function ruf(tu, d) {
  if (!MITART.has(tu) || !LAGE.spielart || (tu === 'start' && !(d && d.stand >= 0))) return rufen(tu, d);
  return rufen(tu, { ...d, spielart: LAGE.spielart.id }).catch(async e => {
    const j = await rufen('lage').catch(() => null);
    if (j && j.spielart && j.spielart.id !== LAGE.spielart.id) {
      await lageNeu(j);
      male();
    }
    throw e;
  });
}
function rufen(tu, d) {
  if (host)
    return new Promise((r, x) => {
      const id = ++rufNr;
      warten[id] = [r, x];
      host.postMessage({ id, tu, d });
    });
  return fetch('/ruf', {
    method: 'POST',
    headers: { 'X-Buch': new URLSearchParams(location.search).get('k') },
    body: JSON.stringify({ tu, d }),
  })
    .then(r => r.json())
    .then(j => {
      if (!j.ok) throw new Error(j.text);
      return j.wert;
    });
}
if (host)
  host.addEventListener('message', e => {
    const m = e.data;
    if (m.id) {
      const o = warten[m.id];
      delete warten[m.id];
      if (o) m.ok ? o[0](m.wert) : o[1](new Error(m.text));
    } else ereignis(m);
  });

const MALEREI = {
  buch: 'bilder/gui_book_tabs_box_64_153_128_254_b_260.webp',
  schwert: 'bilder/gui_book_tabs_box_128_153_192_254_b_260.webp',
  leer: 'bilder/tab_leer_b_260.webp',
  welt: 'bilder/gui_book_tabs_box_0_153_64_254_b_260.webp',
  sera: 'bilder/gui_book_tabs_box_0_1_64_102_b_260.webp',
  glad: 'bilder/gui_book_tabs_box_64_1_128_102_b_260.webp',
  welf: 'bilder/gui_book_tabs_box_128_1_192_102_b_260.webp',
  vamp: 'bilder/gui_book_tabs_box_192_1_256_102_b_260.webp',
  mage: 'bilder/gui_book_tabs_box_0_153_64_254_b_260.webp',
  delf: 'bilder/gui_book_tabs_box_192_153_256_254_b_260.webp',
  dae: 'bilder/gui_book_tabs2_box_64_1_128_102_b_260.webp',
  dwa: 'bilder/gui_book_tabs2_box_128_1_192_102_b_260.webp',
};
const WBILD = [
    'bilder/GUI_COMBO01_box_64_0_128_64_b_200.webp',
    'bilder/GUI_COMBO02_box_64_0_128_64_b_200.webp',
    'bilder/GUI_COMBO01_box_192_0_256_64_b_200.webp',
    'bilder/GUI_COMBO02_box_0_0_64_64_b_200.webp',
  ],
  WJETZT = 'bilder/GUI_COMBO01_box_0_0_64_64_b_200.webp',
  UNTER = 'bilder/unterwelt_b_1100_q_74.webp',
  EISBILD = 'bilder/eis_b_1100_q_76.webp',
  THRON = 'bilder/tempel_b_1100_q_76.webp';
const NAV = [
  ['spielen', 'Start'],
  ['mods', 'Mods'],
  ['grafik', 'Grafik'],
  ['helden', 'Held'],
  ['stand', 'Spielstand'],
  ['modden', 'Modden'],
  ['hilfe', 'Hilfe'],
  ['einst', 'Einstellungen'],
];
const KLASSE = { 1: 'sera', 2: 'glad', 3: 'mage', 4: 'delf', 5: 'welf', 6: 'vamp', 8: 'dwa', 9: 'dae' };
const FAEH = {
  1: 'Himmelsmagie',
  2: 'Waffenkunde',
  3: 'Stumpfe Waffen',
  4: 'Schwertkunde',
  5: 'Axtkunde',
  6: 'Zwei Waffen',
  7: 'Fernkampf',
  8: 'Wendigkeit',
  9: 'Parade',
  10: 'Konstitution',
  11: 'Rüstung',
  12: 'Meditation',
  13: 'Klingenkampf',
  14: 'Magiekunde',
  15: 'Feuermagie',
  16: 'Wassermagie',
  17: 'Erdmagie',
  18: 'Luftmagie',
  19: 'Mondmagie',
  20: 'Vampirismus',
  21: 'Handel',
  22: 'Reiten',
  23: 'Entwaffnung',
  24: 'Faustkampf',
  25: 'Konzentration',
  26: 'Ballistik',
  27: 'Fallenkunst',
  28: 'Blutrausch',
  29: 'Waffentechnik',
  30: 'Zweihandwaffen',
  31: 'Zwergenkunde',
  32: 'Höllenmacht',
  33: 'Schmieden',
};
const PLATZN = {
    kopf: 'Kopf',
    schultern: 'Schultern',
    schultern2: 'Rücken',
    brust: 'Rüstung',
    arme: 'Arme',
    haende: 'Hände',
    waffe: 'Waffe',
    schild: 'Schild',
    fluegel: 'Flügel',
    guertel: 'Gürtel',
    beine: 'Beine',
    fuesse: 'Füße',
  },
  LINKS = ['kopf', 'schultern', 'schultern2', 'brust', 'arme', 'haende'],
  RECHTS = ['waffe', 'schild', 'fluegel', 'guertel', 'beine', 'fuesse'];
const PLATZBILD = {
  kopf: [3846],
  schultern: [4058],
  schultern2: [3015],
  brust: [3760],
  arme: [3334, '250%', '-3%'],
  haende: [4075, '270%', '2%'],
  waffe: [1752],
  schild: [1200],
  fluegel: [4086],
  guertel: [3420, '115%'],
  beine: [3345],
  fuesse: [3292],
};
const ATTR = ['Stärke', 'Ausdauer', 'Geschick', 'Phys. Regeneration', 'Ment. Regeneration', 'Charisma'],
  EL = [
    ['phys', 'Körper', '#ffd9a0', '#8a5a2a'],
    ['feuer', 'Feuer', '#ff5a1c', '#b23a12'],
    ['magie', 'Magie', '#4c86ff', '#2c4f9c'],
    ['gift', 'Gift', '#4ed13c', '#3d7a22'],
  ];
const ARTW = [
  ['Schwerter', [0, 3]],
  ['Zweihänder', [4]],
  ['Dolche', [1]],
  ['Äxte', [5, 6]],
  ['Hämmer, Keulen', [11, 22]],
  ['Klingen', [10]],
  ['Speere, Hellebarden', [21, 23]],
  ['Stäbe', [24]],
  ['Bögen', [8]],
  ['Armbrüste', [9]],
  ['Feuerwaffen', [30, 31]],
];
const CAT = {
  0: 'Schwert',
  1: 'Dolch',
  3: 'Säbel',
  4: 'Zweihänder',
  5: 'Axt',
  6: 'Zweihandaxt',
  7: 'Schild',
  8: 'Bogen',
  9: 'Armbrust',
  10: 'Klinge',
  11: 'Morgenstern',
  13: 'Rüstung',
  14: 'Ring',
  15: 'Amulett',
  16: 'Helm',
  17: 'Armschienen',
  18: 'Beinschienen',
  19: 'Gürtel',
  20: 'Schulterpanzer',
  21: 'Speer',
  22: 'Hammer oder Keule',
  23: 'Hellebarde',
  24: 'Magierstab',
  26: 'Stiefel',
  27: 'Handschuhe',
  28: 'Flügel',
  30: 'Pistole',
  31: 'Flinte',
  32: 'Kanone',
};
const GRUPPE = {
  alle: 'Alle',
  an: 'Nur an',
  werkstatt: 'Von uns',
  bequem: 'Bequemer',
  spiel: 'Neues',
  regeln: 'Regeln',
  netz: 'Netzspiel',
  modder: 'Für Modder',
  sonst: 'Andere',
};
const TASCHE = [
  ['quest', 'Quest und mehr'],
  ['rune', 'Runen'],
  ['schmuck', 'Schmuck'],
  ['waffe', 'Waffen'],
  ['ruest', 'Rüstung'],
];
const NAMELINKS = new Set([
    'Shaddar-Nur',
    'Burg Sternental',
    'Tal von Zhurag-Nar',
    'Burg Hohenmut',
    'Khorad-Nur',
    'Heckenheim',
    'Porto Vallum',
  ]),
  NAMERUECK = { 'Burg Sternental': '1.5rem,-1.45rem', 'Tal von Zhurag-Nar': '0,.4rem' },
  PORTAL = [
    ['Schönblick', 180182, 131990],
    ['Porto Vallum', 141811, 164082],
    ['Eisbachpass', 72099, 120184],
    ['Ebene von Urkuk', 128064, 223275],
    ['Biberingen', 74783, 151856],
    ['Mascarell', 99844, 187641],
    ['Khorad-Nur', 187856, 192686],
    ['Burg Hohenmut', 131775, 107894],
    ['Klosterfeste der Seraphim', 74890, 80954],
    ['Heckenheim', 168107, 119164],
    ['Tal von Zhurag-Nar', 176640, 74997],
    ['Burg Sternental', 218016, 134620],
    ['Shaddar-Nur', 248230, 133600],
  ].map(([n, x, y]) => {
    const u = 53.66563,
      a = x / u,
      b = y / u;
    return {
      n,
      wx: x,
      wy: y,
      x: ((0.357408 * (a - b) + 1018.75) / 2048) * 100,
      y: ((0.357936 * (a + b) - 186.947 - 768) / 2048) * 100,
    };
  });
const QLAGE = { laeuft: 'Läuft', erledigt: 'Geschafft', gescheitert: 'Gescheitert', wartet: 'Noch offen' };
const LICHT = {
  halle: {
    haupt: ['#ffe9b8', 0.66, [45, 150, 70]],
    kante: ['#ffcf7a', 0.5, [60, 90, -90]],
    fuell: ['#8fa0c0', 0.15, [-90, 40, 60]],
    himmel: ['#e8d9b0', '#3a2712', 0.34],
    schatten: 0.6,
  },
  hoehle: {
    haupt: ['#fbf3cd', 0.62, [60, 150, 80]],
    kante: ['#dfe08a', 0.6, [80, 80, -80]],
    fuell: ['#7f9cc0', 0.15, [-90, 50, 50]],
    himmel: ['#d8dcae', '#1b2416', 0.34],
    schatten: 0.6,
  },
};

const Z = {
  k: 'spielen',
  t: 'dinge',
  datei: null,
  platz: 'waffe',
  pose: 'ruhe',
  weise: 'jetzt',
  mod: null,
  grp: 'alle',
  msuch: '',
  such: '',
  art: -1,
  stueck: null,
  targ: 'waffe',
  zuletzt: {},
  tt: { stand: 'info', helden: 'dinge' },
  tsuch: '',
  qlage: 'laeuft',
  qsuch: '',
  sich: null,
  haken: {},
  sacra: null,
  w: null,
  wvon: null,
};
let LAGE = { staende: [], mods: [], weisen: [], grafik: null },
  B;
const HE = {};
const S = () => HE[Z.datei],
  D = i => Daten.ding[i],
  M = i => LAGE.mods.find(m => m.i === i),
  stand = () => LAGE.staende.find(s => s.datei === Z.datei),
  spielbar = () => LAGE.staende.filter(s => !s.held && !s.netz && !s.fehler),
  lesbar = () => LAGE.staende.filter(s => !s.fehler),
  VORB = k => Daten.helden.find(h => h.key === KLASSE[k]) || Daten.helden[1];
const MAX = 32000,
  pos = v => (v <= 0 ? 0 : Math.min(100, (Math.log(v + 1) / Math.log(MAX + 1)) * 100)),
  wert = p => Math.min(MAX, Math.round(Math.exp((p / 100) * Math.log(MAX + 1)) - 1)),
  istW = d => d.p === 'waffe',
  grundEl = d => (istW(d) ? d.s.slice(4) : d.r),
  el = d => S().el[d.i] || S().echt[d.i] || grundEl(d);
const dname = d => (d ? d.n || CAT[d.c] || 'Gegenstand' : 'Unbekanntes Stück'),
  datum = ms => new Date(ms).toLocaleString('de-DE', { day: 'numeric', month: 'long', hour: '2-digit', minute: '2-digit' }),
  bild = d => (d && d.b !== undefined ? `<img src="bildchen/${d.b}.webp" alt="" loading="lazy">` : ''),
  gleich = (a, b) => JSON.stringify(a) === JSON.stringify(b),
  alsWaffe = (p, i) => p === 'waffe' || (p === 'schild' && !!D(i) && istW(D(i))),
  Zp = n => (n === 'schild' && S() && alsWaffe(n, S().t.schild) ? 'Zweite Waffe' : PLATZN[n]);
const plaetze = () => Object.keys(PLATZN).filter(p => S().t[p] || Daten.alle.some(d => d.p === p && d.k & S().h.bit));

function aufnehmen(datei, j) {
  const v = VORB(j.klasse),
    t = {},
    echt = {};
  for (const [p, x] of Object.entries(j.traegt)) {
    t[p] = x.i;
    echt[x.i] = alsWaffe(p, x.i) ? x.s.slice(4) : [...x.r];
  }
  return (HE[datei] = {
    j,
    h: { ...v, name: j.name || v.klasse },
    t,
    echt,
    el: {},
    a: [...j.attr],
    st: j.stufe,
    gold: j.gold,
    f: j.faeh.map(x => [...x]),
    por: j.portale,
    weg: [],
    dazu: [],
    q: {},
    quests: HE[datei] ? null : undefined,
    starten: [...j.nach.quests],
    ort: j.nach.ort.length === 2 ? [...j.nach.ort] : null,
  });
}
async function hole(datei) {
  return HE[datei] || aufnehmen(datei, await ruf('held', { datei }));
}
function wunsch(s = S()) {
  const w = {},
    j = s.j;
  if (s.st !== j.stufe) w.Stufe = s.st;
  if (s.gold !== j.gold) w.Gold = s.gold;
  if (!gleich(s.a, j.attr)) w.Attribute = s.a.map((v, i) => (v === j.attr[i] ? null : v));
  if (!gleich(s.f, j.faeh)) w.Faehigkeiten = Object.fromEntries(s.f.filter(([, v], i) => v !== j.faeh[i][1]));
  if (s.por !== j.portale) {
    w.Portale = s.por;
    w.Portalmaske = s.por ^ j.portale;
  }
  const t = {};
  for (const p in PLATZN) {
    const neu = s.t[p] || 0,
      alt = j.traegt[p] ? j.traegt[p].i : 0,
      e = neu && s.el[neu];
    if (neu !== alt || e) t[p] = { Typ: neu, ...(e ? (alsWaffe(p, neu) ? { Schaden: e } : { Wider: e }) : {}) };
  }
  if (Object.keys(t).length) w.Traegt = t;
  if (s.weg.length) w.Weg = s.weg;
  if (s.dazu.length) w.Dazu = s.dazu;
  if (Object.keys(s.q).length) w.Quests = s.q;
  return w;
}
const nach = s => ({ quests: s.starten, ort: s.ort || [] }),
  nachNeu = s => !gleich(nach(s), { quests: s.j.nach.quests, ort: s.j.nach.ort }),
  offen = (s = S()) => zahl(wunsch(s)) + (nachNeu(s) ? 1 : 0) + (s.laden ? 1 : 0),
  LAUF = 'GAME96.PAK',
  imLauf = () => LAGE.laeuft && Z.datei === LAUF;
const zahl = w =>
  Object.entries(w).reduce(
    (n, [k, v]) =>
      n +
      (['Traegt', 'Quests'].includes(k)
        ? Object.keys(v).length
        : ['Weg', 'Dazu'].includes(k)
          ? v.length
          : k === 'Portalmaske'
            ? 0
            : 1),
    0,
  );
const werdas = f => `${HE[f].h.name} (${(LAGE.staende.find(s => s.datei === f) || { titel: f }).titel})`,
  aufzaehlen = l =>
    l.length > 3
      ? `${l.slice(0, 2).join(', ')} und ${l.length - 2} weitere`
      : l.length === 3
        ? `${l[0]}, ${l[1]} und ${l[2]}`
        : l.join(' und '),
  ungesp = () =>
    Object.keys(HE)
      .filter(f => offen(HE[f]))
      .map(werdas);
const geholt = () => !!(LAGE.laeuft && Z.geholt);

let mt;
function sag(t, fehler) {
  const m = $('#meld');
  m.textContent = t;
  m.classList.toggle('fehl', !!fehler);
  m.classList.add('da');
  clearTimeout(mt);
  mt = setTimeout(() => m.classList.remove('da'), fehler ? 7000 : 4200);
}
function wahl(w) {
  return new Promise(r => {
    const f = $('#frage'),
      l = w.knoepfe,
      e = w.eingabe !== undefined && w.eingabe !== null;
    f.innerHTML = `<div><h2>${esc(w.titel)}</h2><p>${esc(w.text)}</p>${w.punkte && w.punkte.length ? `<ul class="merk gross">${w.punkte.map(x => `<li>${esc(x).replace(/github\.com\S+[^.\s]/g, '<span class="ganz">$&</span>')}</li>`).join('')}</ul>` : ''}${w.unten ? `<p class="leise">${esc(w.unten)}</p>` : ''}${e ? `<input class="suche" id="frageein" maxlength="${w.lang || 80}" value="${esc(w.eingabe)}" aria-label="${esc(w.titel)}">` : ''}${w.liste ? `<div class="waehlliste">${w.liste.map(([n, z], i) => `<button data-antwort="${i + 1}"><b>${esc(n)}</b>${esc(z)}</button>`).join('')}</div>` : ''}<footer>${l.map((n, i) => `<button class="${i === l.length - 1 && !w.liste ? 'stempel' : 'link'}" data-antwort="${i}">${esc(n)}</button>`).join('')}</footer></div>`;
    f.classList.add('da');
    const vorher = document.activeElement;
    $('#buch').inert = true;
    const s = f.querySelector('.stempel') || f.querySelector('footer button'),
      ein = $('#frageein');
    (ein || s).focus();
    if (ein) {
      ein.select();
      ein.onkeydown = x => {
        if (x.key === 'Enter') {
          x.stopPropagation();
          s.click();
        }
      };
    }
    const seit = Date.now();
    f.onclick = x => {
      const a = x.target.dataset.antwort;
      if ((a === undefined && x.target !== f) || (x.isTrusted && Date.now() - seit < 350)) return;
      const text = ein ? ein.value : null;
      f.classList.remove('da');
      f.onclick = null;
      $('#buch').inert = false;
      if (vorher && vorher.isConnected && vorher !== document.body) vorher.focus();
      r({ knopf: +(a || 0), text });
    };
  });
}
const frage = (titel, text, ja, nein = 'Abbrechen') => wahl({ titel, text, knoepfe: [nein, ja] }).then(a => a.knopf === 1);
const satzzu = e => {
  if (!(e instanceof TypeError || e instanceof ReferenceError || e instanceof RangeError)) return e.message;
  console.error(e);
  return 'Das hat nicht geklappt. Versuch es bitte noch einmal.';
};
let beschaeftigt = false;
async function arbeite(text, tu) {
  if (beschaeftigt) return;
  beschaeftigt = true;
  const a = $('#arbeit');
  a.textContent = text;
  const w = setTimeout(() => a.classList.add('da'), 180);
  try {
    return await tu();
  } catch (e) {
    sag(satzzu(e), true);
  } finally {
    clearTimeout(w);
    a.classList.remove('da');
    beschaeftigt = false;
  }
}

const wort = (tu, n, an) => `<button class="wort" data-tu="${esc(tu)}" aria-pressed="${!!an}">${n}</button>`,
  schalter = (tu, an, was) =>
    `<button class="schalter" role="switch" aria-checked="${an}" data-tu="${esc(tu)}" aria-label="${esc(was)}"><i></i><b>${an ? 'An' : 'Aus'}</b></button>`;
const HREITER = {
  stand: [
    ['info', 'Überblick'],
    ['dinge', 'Ausrüstung'],
    ['werte', 'Werte'],
    ['tasche', 'Rucksack'],
    ['quests', 'Quests'],
    ['portale', 'Portale'],
    ['ort', 'Ort'],
  ],
  helden: [
    ['info', 'Überblick'],
    ['dinge', 'Ausrüstung'],
    ['werte', 'Werte'],
    ['tasche', 'Rucksack'],
    ['portale', 'Portale'],
  ],
};
const sorte = k => lesbar().filter(s => !!s.held === (k === 'helden')),
  hierda = () => !!HREITER[Z.k] && !!S() && !!stand() && !!stand().held === (Z.k === 'helden'),
  figurda = () => !wz() && hierda() && ['dinge', 'werte'].includes(Z.t);
const wovon = v =>
  !v
    ? ''
    : v.datei === LAUF
      ? geholt()
        ? 'Laufendes Spiel'
        : 'geholt am ' + new Date(v.zeit).toLocaleDateString('de-DE', { day: 'numeric', month: 'numeric' })
      : v.held
        ? `exportiert als ${v.datei}`
        : v.titel;
const kopftext = () => {
  const s = S();
  return `<h1 ${s.h.name.length > 15 ? 'class="lang"' : ''} title="${esc(s.h.name)}">${esc(s.h.name)}</h1><p class="leise">${s.h.klasse}, Stufe <span class="zahl">${s.st}</span>, ${esc(wovon(stand()))}</p>`;
};
const kopf = () => {
  const v = stand();
  return `<header class="kopf"><button class="pfeil" data-tu="naechster:-1" aria-label="${v && v.held ? 'Voriger Held' : 'Voriger Spielstand'}"></button><div>${kopftext()}</div><button class="pfeil re" data-tu="naechster:1" aria-label="${v && v.held ? 'Nächster Held' : 'Nächster Spielstand'}"></button></header>`;
};
const wessen = () =>
  `<div class="wahl wessen"><span>${Z.k === 'helden' ? 'Exportierter Held' : 'Held im Spielstand'}</span><select id="welcher" aria-label="Welchen Helden ändern">${sorte(
    Z.k,
  )
    .map(
      s =>
        `<option value="${s.datei}" ${s.datei === Z.datei ? 'selected' : ''}>${esc(s.name)}, Stufe ${s.stufe} (${esc(s.held ? s.datei : wovon(s))})</option>`,
    )
    .join(
      '',
    )}</select></div><div class="kapitel reiterzeile" role="tablist">${HREITER[Z.k].map(([k, n]) => `<button class="wort" role="tab" data-tu="t:${k}" aria-selected="${Z.t === k}">${n}</button>`).join('')}</div>`;
const figurlinks = () => {
  const p = plaetze();
  return (
    kopf() +
    `<div class="reihe l">${LINKS.filter(x => p.includes(x))
      .map(fach)
      .join('')}</div><div class="reihe r">${RECHTS.filter(x => p.includes(x))
      .map(fach)
      .join('')}</div>` +
    posen()
  );
};
const ahnung = p => {
  const [i, g, x] = PLATZBILD[p],
    d = Daten.ding[i];
  return d ? `style="--n:url(bildchen/${d.b}.webp)${g ? `;--g:${g}` : ''}${x ? `;--x:${x}` : ''}"` : '';
};
const fach = p => {
  const i = S().t[p],
    d = D(i);
  return `<button class="fach ${i ? (d && d.g ? 'set' : '') : 'leer'}" ${i ? '' : ahnung(p)} data-tu="platz:${p}" ${i ? `data-i="${i}" data-n="${nrAn(p)}"` : ''} aria-pressed="${Z.platz === p && Z.t === 'dinge' && !Z.sets}" ${i ? `aria-label="${Zp(p)}: ${esc(dname(d))}"` : `title="${Zp(p)}: leer"`}>${i ? bild(d) : `<span class="was">${Zp(p)}</span>`}</button>`;
};
const posen = () =>
  `<div class="posen">${[['ruhe', 'Stehen'], ['laufen', 'Laufen'], ['angriff', 'Zuschlagen'], ...(S().h.bew.zauber ? [['zauber', 'Zaubern']] : []), ...(S().h.bew.pose ? [['pose', 'Angeben']] : [])].map(([k, n]) => wort('pose:' + k, n, Z.pose === k)).join('')}</div>`;
const vorschau = i => `<img src="mods/${i}.webp" data-mod="${esc(i)}" alt="">`;
const L = {
  mods: () => {
    const m = M(Z.mod);
    if (!m)
      return `<div class="modtext" style="top:16rem"><h1>Keine Mods da</h1><p class="t">In diesem Spielordner liegen noch keine Mods.</p></div>`;
    return `<div class="foto">${vorschau(m.i)}</div><div class="modtext"><h1>${esc(m.n)}</h1><div class="vonwem"><b>${esc(m.werzeile)}</b>${netzknopf(m.seite, 'hseite:' + m.i)}${m.v ? `<span>Fassung ${esc(m.v)}</span>` : ''}</div><p class="t">${esc(m.t)}</p>${m.kaputt ? `<p class="t" style="color:var(--siegel)">${esc(m.kaputt)}</p>` : m.fehlt.length ? `<p class="t" style="color:var(--siegel)">${m.an ? 'Läuft nicht, weil' : 'Geht noch nicht, weil'} ${esc(m.fehltn.join(' und '))} fehlt.</p>` : m.braucht.length ? `<p class="leise" style="margin-top:.5rem">Braucht ${esc(m.braucht.join(', '))}. Das geht von selbst mit an.</p>` : ''}${!m.dreht && m.drehtmehr ? '<p class="leise" style="margin-top:.5rem">Die Einstellungen dieses Mods änderst du im Spiel mit F11.</p>' : ''}${m.original ? `<p class="leise" id="imoriginal" style="margin-top:.5rem">${esc(m.original)}</p>` : ''}${m.eigenstaende ? `<p class="leise" id="eigenstaende" style="margin-top:.5rem">${EIGENSTAENDE[m.eigenstaende]}</p>` : ''}<div class="modtun">${m.fest ? '<p class="leise">Läuft immer mit, damit das Buch deine laufende Partie holen kann. Im Spiel ändert er nichts.</p>' : `<button class="riegel" role="switch" aria-checked="${m.an}" data-tu="schalte:${m.i}"><i></i>${m.an ? 'Ist an' : 'Ist aus'}</button>`}${m.fehlt.length ? `<button class="stempel klein" data-tu="fehltholen:${m.i}">${m.fehlt.length > 1 ? 'Alles holen' : esc(m.fehltn[0]) + ' holen'}</button>` : ''}${m.dreht && !Z.w ? `<button class="link" data-tu="wz:modwerte:${m.i}">Einstellungen</button>` : ''}${m.fest || Z.w ? '' : `<button class="link" data-tu="modweg:${m.i}">Entfernen</button>`}</div></div>`;
  },
  grafik: () => {
    if (Z.sacra) return sacraLinks();
    const g = LAGE.grafik || {},
      a = g.aktiv || 'Original';
    if (LAGE.spiel && !g.aktiv && g.fremd)
      return `<div class="foto"><img src="bilder/grafik_Original.webp" alt=""></div><div class="modtext"><h1>Eine andere Grafik</h1><p class="leise">${esc(g.fremd)}</p><p class="t">Im Spielordner liegt eine Grafikdatei (ddraw.dll), die ich nicht kenne. Was sie kann, weiß ich nicht. Mods laufen damit nicht.</p><p class="t">Such dir rechts aus, was du stattdessen willst. Die fremde Datei hebe ich dann auf, gelöscht wird sie nicht.</p></div>`;
    const T = {
      Original: [
        'Das Original',
        'So sah Sacred 2004 aus: feste Auflösung und grobe Pixel. Auf Windows 11 kann das Spiel damit ruckeln oder schwarz bleiben. Deine Mods laufen auch hier.',
      ],
      SacredBild: [
        'SacredBild',
        'Sacred füllt deinen ganzen Bildschirm, läuft flüssig und stürzt seltener ab. Die Bilder bleiben die alten. Deine Mods laufen damit.',
        'Von kirides',
        '<button class="link klein" data-tu="webseite:bild" title="github.com/kirides/sacred-bild">Auf GitHub ansehen</button>',
      ],
      SacraAncaria: [
        'Sacra Ancaria',
        'Ein Fan hat Boden, Häuser und Gegner neu gemalt, dazu gibt es Licht, Nebel und Schatten. Deine Mods laufen auch hier. Braucht rund 12 GB Platz.',
        'Von Bardur',
        '<button class="link klein" data-tu="webseite:sacra" title="github.com/byBardur/sacra-ancaria">Auf GitHub ansehen</button>',
      ],
    }[a];
    return `<div class="foto"><img src="bilder/grafik_${a}.webp" data-mod="grafik_${a}" alt=""></div><div class="modtext"><h1>${T[0]}</h1><div class="vonwem">${T[2] ? `<b>${T[2]}</b>${T[3]}` : ''}<span>${LAGE.spiel ? 'Ist gerade eingeschaltet' : ''}${a === 'SacredBild' && g.bildVersion ? ', Fassung ' + esc(g.bildVersion) : ''}</span></div><p class="t">${T[1]}</p>${g.fremd ? `<p class="t" style="color:var(--siegel)">Im Spielordner liegt eine fremde Grafikdatei (${esc(g.fremd)}). Mit SacredBild ersetzt du sie, die alte Datei hebe ich auf.</p>` : ''}</div>`;
  },
  hilfe: () =>
    `<div class="foto"><img src="${UNTER}" alt=""></div><div class="status"><h1>Wie geht es Sacred?</h1><ul style="margin-top:1rem"><li><span>Spiel</span><b>${esc(LAGE.version || '?')}, ${esc(LAGE.sprache || '')}</b></li><li><span>SacredBild</span><b>${esc(bildstand())}</b></li><li><span>Sacred Gear</span><b>${esc(LAGE.gear || 'nicht eingebaut')}</b></li><li><span>Mods</span><b class="zahl">${LAGE.mods.filter(m => m.an && !m.fest).length} von ${LAGE.mods.filter(m => !m.fest).length} an</b></li><li><span>Spielstände</span><b class="zahl">${LAGE.staende.filter(s => !s.held).length}</b></li>${
      LAGE.staende.some(s => s.fehler)
        ? `<li><span>Nicht lesbar</span><b>${esc(
            LAGE.staende
              .filter(s => s.fehler)
              .map(s => s.titel)
              .join(', '),
          )}</b></li>`
        : `<li><span>Läuft gerade</span><b>${LAGE.laeuft ? 'Ja' : 'Nein'}</b></li>`
    }</ul><div class="ktun" style="padding:0"><button class="link" data-tu="wz:danke">Danke an alle, die geholfen haben</button></div></div>`,
};

const suchsatz = () => {
  const l = LAGE;
  return !l.wegordner
    ? 'Ich finde Sacred nicht. Zeig mir einmal den Ordner mit der sacred.exe.'
    : `${l.wegda ? `In ${esc(l.wegordner)} fehlt die sacred.exe. Vielleicht hat sie der Virenschutz weggenommen.` : `Dein Sacred liegt nicht mehr in ${esc(l.wegordner)}.`} ${l.gefunden ? `Ich habe ein anderes gefunden: ${esc(l.gefunden)}. Soll ich dieses nehmen?` : 'Zeig mir, wo es jetzt liegt.'}`;
};
const ohneSpiel = () =>
  `<div class="ergebnis schlecht" style="margin-top:3rem"><p>${suchsatz()}</p><div class="ktun">${LAGE.gefunden ? '<button class="stempel klein" data-tu="dasnehmen">Dieses nehmen</button><button class="link" data-tu="ordner">Anderen Ordner wählen</button>' : '<button class="stempel klein" data-tu="ordner">Sacred suchen</button>'}</div></div>`;
const modsaus = immer => {
  const g = LAGE.grafik || {};
  return !LAGE.modsaus || (!immer && !LAGE.mods.some(m => m.an && !m.fest))
    ? null
    : LAGE.modsaus === 'bild'
      ? [
          'Deine Mods laufen gerade nicht',
          'Im Spielordner liegt eine fremde Grafik, die keine Mods lädt.',
          g.sacraDa && !g.sacraFehlt
            ? ['grafikwechsel:SacraAncaria', 'Sacra Ancaria einschalten']
            : g.bildDa
              ? ['grafikwechsel:SacredBild', 'SacredBild einschalten']
              : g.sacraDa
                ? ['zusacra', 'Sacra Ancaria reparieren']
                : ['bildholen', 'SacredBild holen'],
        ]
      : [
          'Deine Mods laufen gerade nicht',
          'Es fehlt Sacred Gear. Das ist das Programm, das die Mods ins Spiel bringt.',
          ['gearholen', 'Sacred Gear holen'],
        ];
};

const standzeile = s =>
  `<li class="stand" data-tu="stand:${s.datei}" aria-selected="${s.datei === Z.datei}" role="option" tabindex="0">${s.bild ? `<img src="${s.bild}" alt="">` : `<span class="ohne">${esc(VORB(s.klasse).klasse[0])}</span>`}<h3>${esc(s.name)}</h3><span class="zahl">Stufe ${s.stufe}</span><p>${esc(VORB(s.klasse).klasse)}, ${s.datei === LAUF ? esc(wovon(s)) : esc(s.titel) + (s.eigen ? ' „' + esc(s.eigen) + '“' : '')}</p><small>${datum(s.zeit)}</small></li>`;
const R = {
  mods: () => {
    const da = LAGE.mods.filter(m => !m.fest),
      an = da.filter(m => m.an).length,
      aus = modsaus();
    return `<div class="zeil"><h2>Mods</h2><span class="leise zahl">${an} an, ${da.length - an} aus</span></div><div class="werkzeug"><input class="suche" id="msuch" value="${esc(Z.msuch)}" placeholder="Mod suchen" aria-label="Mod suchen"></div><div class="arten">${Object.entries(
      GRUPPE,
    )
      .filter(([k]) => k === 'alle' || k === 'an' || LAGE.mods.some(m => m.g === k))
      .map(([k, n]) => wort('grp:' + k, n, Z.grp === k))
      .join(
        '',
      )}</div>${LAGE.modkaputt ? `<div class="ergebnis schlecht"><p>${esc(LAGE.modkaputt)}</p><div class="ktun"><button class="stempel klein" data-tu="modretten">Reparieren</button></div></div>` : aus ? `<div class="ergebnis schlecht"><p><b>${aus[0]}.</b> ${aus[1]}</p><div class="ktun"><button class="stempel klein" data-tu="${aus[2][0]}">${aus[2][1]}</button></div></div>` : ''}<ul class="liste rolle" id="modliste">${modliste()}</ul><div class="fuss"><button class="link" data-tu="wz:mods">Neue Mods holen${LAGE.neueMods ? `, ${LAGE.neueMods} ${LAGE.neueMods === 1 ? 'Erneuerung' : 'Erneuerungen'}` : ''}</button><button class="link" data-tu="wz:konflikte">Konflikte prüfen</button>${Z.vorher && !an ? '<button class="link" data-tu="allesan">Wieder einschalten</button>' : '<button class="link" data-tu="allesaus">Alle aus</button>'}</div>`;
  },
  grafik: () => {
    if (Z.sacra) return sacraRechts();
    const g = LAGE.grafik;
    if (!g) return '<p class="nix leise">Einen Moment …</p>';
    const z = (art, n, t, da) =>
        `<li class="wahlbild"><img src="bilder/grafik_${art}.webp" data-mod="grafik_${art}" alt=""><div><h3>${n}</h3><p>${t}</p></div><span class="wtun">${g.aktiv === art ? '<span class="an">Ist an</span>' : da ? `<button class="stempel" data-tu="grafikwechsel:${art}">Einschalten</button>` : art === 'SacredBild' && !g.sacraDa && !g.halb ? '<button class="stempel" data-tu="bildholen">Holen</button>' : ''}${art === 'SacraAncaria' ? `<button class="${g.sacraDa ? 'link klein' : 'link'}" data-tu="sacra" id="sacraknopf">${g.lauf != null ? `Lädt, ${Math.floor(g.lauf * 100)} %` : g.halb ? 'Fortsetzen' : g.sacraNeu ? 'Neu: ' + esc(g.sacraNeu) : g.sacraDa ? 'Verwalten' : 'Einrichten'}</button>` : ''}</span></li>`,
      w = (id, n, l, v) =>
        `<label>${n}<select data-bild="${id}">${l.map(([k, t]) => `<option value="${k}" ${String(k) === String(v) ? 'selected' : ''}>${t}</option>`).join('')}</select></label>`,
      rate = [...new Set([60, 75, 100, 120, 144, 165, 240, g.takt, g.rate].filter(x => x > 0))].sort((a, b) => a - b);
    return `<h2>Grafik</h2><ul class="liste" style="flex:none;margin-top:.4rem">${z('SacredBild', 'SacredBild', g.bildDa || (!g.sacraDa && !g.halb) ? 'Die alten Bilder, scharf und im ganzen Bildschirm. Mit Mods.' : 'Holen kann ich es erst, wenn Sacra Ancaria entfernt ist.', g.bildDa)}${z('SacraAncaria', 'Sacra Ancaria', 'Neu gemalte Welt mit Licht und Schatten, 12 GB. Mit Mods.', g.sacraDa && !g.sacraFehlt)}${z('Original', 'Original', 'Wie 2004, mit fester Auflösung und groben Pixeln. Mit Mods.', true)}</ul>${g.sacraFehlt && g.lauf == null ? `<div class="ergebnis schlecht" style="margin-top:.8rem"><p>${g.fremd && !g.aktiv ? 'Die fremde Grafik hat eine Datei von Sacra Ancaria ersetzt.' : 'Von Sacra Ancaria fehlen Dateien. Vielleicht hat sie der Virenschutz weggenommen.'}${g.lader ? ' Du siehst gerade andere Spielstände. Deine sind noch da.' : ''}</p><div class="ktun"><button class="stempel klein" data-tu="zusacra">Reparieren</button></div></div>` : ''}${
      g.aktiv === 'SacredBild'
        ? `<h2 style="margin-top:1.3rem;font-size:2.1rem">So soll es aussehen</h2><div class="einst">${w('aufl', 'Auflösung', [['0x0', 'Automatisch'], ...g.aufl.map(([b, h]) => [b + 'x' + h, `${b} × ${h}`]), ...(g.breite > 0 && g.hoehe > 0 && !g.aufl.some(([b, h]) => b === g.breite && h === g.hoehe) ? [[g.breite + 'x' + g.hoehe, `${g.breite} × ${g.hoehe} (von Hand eingestellt)`]] : [])], g.breite + 'x' + g.hoehe)}${w(
            'fenster',
            'Fenster',
            [
              ['Automatisch', 'Automatisch'],
              ['OhneRahmen', 'Ohne Rahmen'],
              ['MitRahmen', 'Mit Rahmen'],
              ...(g.vollbild
                ? [
                    ['Vollbild', 'Vollbild'],
                    ['Gestreckt', 'Vollbild, gestreckt'],
                  ]
                : []),
            ],
            g.fenster,
          )}${w('rate', 'Bildrate', [...rate.map(x => [x, x]), [0, 'So viele wie möglich']], g.rate)}${w(
            'schaerfe',
            'Bildschärfe',
            [
              ['Point', 'Klare Pixel'],
              ['Sharp', 'Scharf'],
              ['Bilinear', 'Weich'],
            ],
            g.schaerfe,
          )}${w(
            'kanten',
            'Kanten glätten',
            [
              ['Off', 'Aus'],
              ['Low', 'Wenig'],
              ['Medium', 'Mittel'],
              ['High', 'Stark'],
            ],
            g.kanten,
          )}${w('nah', 'Heranzoomen', [['0.5', 'Wie im Spiel'], ['0.35', 'Näher'], ['0.25', 'Ganz nah'], ...(['0.5', '0.35', '0.25'].includes(g.nah) ? [] : [[g.nah, 'Von Hand eingestellt']])], g.nah)}<div>Bild ohne Risse ${schalter('bild:vsync', g.vsync, 'VSync')}</div><div>Vorher nachfragen ${schalter('bild:fragen', g.fragen, 'Einstellungsfenster vor dem Start')}</div></div>`
        : ''
    }${Spielarten.wahl()}<p class="leise" style="margin-top:auto">Wechseln geht nur, wenn Sacred aus ist. Es wird nichts gelöscht.</p>`;
  },
  hilfe: () =>
    Z.sich
      ? sicherungen()
      : `<h2>Reparieren</h2><p class="leise" style="margin:.4rem 0 .6rem">Dein Spiel spinnt? Such dir aus, was am besten passt.</p>${[
          ['wz:startklar', 'Sacred startet nicht', 'Sieht nach, woran es liegt, richtet es und testet.'],
          [
            'sicherungen',
            'Spielstand zurückholen',
            sichert() ? 'Vor jedem Spielen wird von selbst gesichert.' : 'Das Sichern vor dem Spielen ist aus.',
          ],
          ['wz:rettung', 'Mein Spiel stürzt ab', 'Startet Sacred unsichtbar und findet den Mod, der Ärger macht.'],
          ['questhilfe', 'Eine Quest hängt fest', 'Setz sie zurück, gib sie als geschafft an oder fang sie neu an.'],
          [
            'bugfix',
            'Bekannte Fehler beheben',
            M('ancaria-bugfix') && M('ancaria-bugfix').an ? 'Das Bugfix-Paket ist schon an.' : 'Schaltet unser Bugfix-Paket ein.',
          ],
          ['allesaus', 'Alle Mods aus', 'Zum Testen, ob es an einem Mod liegt. Deine Helden bleiben.'],
          ['wz:hilfe', 'Was war los?', 'Liest das Protokoll, erklärt Fehler und packt einen Bericht für Helfer.'],
        ]
          .map(
            ([t, n, s]) =>
              `<button class="liste handlung" style="flex:none;display:grid;align-items:center;border-bottom:.08rem solid var(--linie)" data-tu="${t}"><span><b>${n}</b>${s}</span></button>`,
          )
          .join(
            '',
          )}${Handbuch.da() ? `<h3 class="abschnitt">Nachlesen</h3>${tat('wz:handbuch', 'Handbuch', 'Erklärt Schritt für Schritt, wie alles geht.')}` : ''}`,
};
const sacraLinks = () => {
  const s = Z.sacra;
  return `<div class="foto"><img src="bilder/grafik_SacraAncaria.webp" data-mod="grafik_SacraAncaria" alt=""></div><div class="modtext"><h1>Sacra Ancaria</h1><div class="vonwem"><b>Von Bardur</b><button class="link klein" data-tu="oeffnen:sacra" title="github.com/byBardur/sacra-ancaria">Auf GitHub ansehen</button><span>${s.version ? 'Fassung ' + esc(s.version) : s.neueste ? 'Neueste Fassung ' + esc(s.neueste) : ''}</span></div><p class="t">Die ganze Welt ist in doppelter Auflösung neu gemalt. Dazu kommen Sonne, Mond und Laternen mit Schatten, Regen, Nebel und Schnee, neue Menüs und Filme in 4K. Regeln und Kampfwerte bleiben, wie sie sind.</p><div class="modtun">${s.lage === 'laeuft' ? '' : '<button class="link" data-tu="sacrafenster">Programm des Autors öffnen</button>'}</div></div>`;
};
const dauer = m =>
  m <= 1 ? 'etwa eine Minute' : m < 60 ? `etwa ${m} Minuten` : `etwa ${Math.floor(m / 60)} Std. ${m % 60} Min.`;
const sacraZahl = l =>
  [
    l.text,
    l.gesamt
      ? `${l.getan} von rund ${l.gesamt}` +
        (l.tempo ? `, ${nf.format(l.tempo)} MB je Sekunde` : '') +
        (l.rest ? `, noch ${dauer(l.rest)}` : '')
      : '',
  ]
    .filter(Boolean)
    .join('\n');
const sacraWissen = da =>
  `<h3>Gut zu wissen</h3><ul class="merk">${['Es ist noch eine Beta. Auf einzelnen Grafikkarten ist sie schon stehen geblieben.', 'Online hat es noch niemand getestet.', 'Du hast die Wahl: die Welt wie früher oder mit neuen Tieren und volleren Städten. Beides stellst du auf der Seite Grafik um.', da ? 'Solange es eingebaut ist, lässt sich SacredBild nicht erneuern.' : 'Windows warnt vielleicht vor dem Einrichter, weil er keine bezahlte Signatur hat.'].map(x => `<li>${x}</li>`).join('')}</ul>`;
const sacraPunkte = l =>
  l.length
    ? `<ul class="punkte">${l.map(p => `<li class="${p.s}"><i></i><div><b>${esc(p.n)}</b><p>${esc(p.t)}</p></div></li>`).join('')}</ul>`
    : '';
const sacraRechts = () => {
  const s = Z.sacra,
    l = s.lauf,
    kopf = t => `<div class="zeil"><h2>${t}</h2><button class="link" data-tu="sacrazu">Zurück</button></div>`,
    tat = (tu, n, t) =>
      `<button class="liste handlung" style="flex:none;display:grid;align-items:center;border-bottom:.08rem solid var(--linie)" data-tu="${tu}"><span><b>${n}</b>${t}</span></button>`;
  if (s.lage === 'laeuft') {
    const weg = l.was === 'Entfernen';
    return `${kopf(weg ? 'Wird entfernt' : 'Wird eingebaut')}${weg ? '' : `<p class="prozent zahl" id="sproz">${Math.floor(l.anteil * 100)} %</p><div class="lade" role="progressbar" aria-label="Fortschritt"><i id="sbalken" style="width:${l.anteil * 100}%"></i></div>`}<p class="lagetext" id="stext">${esc(sacraZahl(l))}</p>${weg ? '' : `<p class="leise" style="margin-top:1.4rem">Du kannst das Buch schließen oder solange weiterspielen, es lädt von allein weiter. Nur ganz am Ende muss Sacred zu sein, und der PC muss an bleiben.</p><div class="tun"><span class="leise" style="max-width:22rem">Was schon da ist, bleibt liegen. Du kannst später weitermachen.</span><button class="stempel" data-tu="sacrahalt">Anhalten</button></div>`}`;
  }
  const erg = l
      ? `<div class="ergebnis ${l.gut ? 'gut' : 'schlecht'}"><p>${esc([l.text, ...l.hinweise].join('\n'))}</p><div>${l.protokoll ? '<button class="link" data-tu="oeffnen:sacralog">Protokoll ansehen</button>' : ''}<button class="link" data-tu="sacraok">Alles klar</button></div></div>`
      : '',
    netz = s.netz ? `<p class="leise">${esc(s.netz)}</p>` : '';
  if (s.lage === 'hand')
    return `${kopf('Schon von Hand eingebaut')}${erg}${sacraPunkte(s.punkte.filter(p => p.id === 'hand' || p.id === 'notiz'))}`;
  if (s.lage === 'da')
    return `${kopf(s.aktiv ? 'Ist eingebaut und an' : 'Ist eingebaut')}${erg}${sacraPunkte(s.punkte)}<div style="margin:.3rem 0 1rem">${s.fehlt ? tat('sacratun:Reparieren', 'Reparieren', 'Es fehlen Dateien. Sie werden nachgeladen.') : s.aktiv ? tat('grafikwechsel:SacredBild', 'Zurück zu SacredBild', 'Sacra Ancaria bleibt liegen, du kannst jederzeit wieder umschalten.') : tat('grafikwechsel:SacraAncaria', 'Einschalten', 'Gilt ab dem nächsten Start.')}${s.aelter ? tat('sacratun:Aktualisieren', `Auf ${esc(s.neueste)} bringen`, 'Es wird nur geladen, was sich geändert hat.') : ''}${s.fehlt ? '' : tat('sacratun:Reparieren', 'Prüfen und reparieren', 'Liest alle Dateien und lädt nach, was fehlt oder kaputt ist.')}${tat('sacratun:Entfernen', 'Entfernen', 'Stellt das Spiel wieder her wie vorher und macht rund 12 GB frei.')}</div><p class="leise">Licht an und aus im Spiel: ${s.gear ? 'F10, Schnee mit Umschalt+F10.' : 'F11, Schnee mit Umschalt+F11.'}</p>${netz}<div style="margin-top:1rem">${sacraWissen(true)}</div>`;
  const stop = s.punkte.some(p => p.s === 'stopp'),
    halb = s.lage === 'halb';
  return `${kopf(halb ? 'Halb eingebaut' : 'Passt es auf deinen PC?')}${erg}${halb ? `<p class="lagetext">${s.entfernt ? 'Das Entfernen kam nicht zu Ende.' : 'Was schon geladen ist, liegt bereit, es geht dort weiter. Bis dahin läuft dein Spiel wie vorher.'}</p>` : ''}${sacraPunkte(s.punkte)}<div style="margin-top:.8rem">${erg ? '' : sacraWissen(false)}</div>${netz}<div class="tun">${halb ? `<button class="link" data-tu="sacratun:Entfernen">${s.entfernt ? 'Fertig entfernen' : 'Doch nicht, wieder entfernen'}</button>` : `<span class="leise" style="max-width:23rem">${stop ? 'So geht es noch nicht. Der rote Punkt oben sagt, warum.' : 'Lädt rund 12 GB. Bei 100 MBit/s dauert das etwa 18 Minuten.'}</span>`}${s.entfernt ? '' : `<button class="siegel" data-tu="sacratun:Einbauen" style="${halb ? 'font-size:1.14rem;' : ''}${stop ? 'filter:grayscale(.7) brightness(.95);opacity:.75' : ''}">${halb ? 'Fortsetzen' : 'Einbauen'}</button>`}</div>`;
};
const sacraOffen = () => Z.k === 'grafik' && Z.sacra;
let sacraUhr;
function sacraTakt() {
  clearTimeout(sacraUhr);
  sacraUhr = setTimeout(async () => {
    let s;
    try {
      s = await ruf('sacra');
    } catch {
      sacraTakt();
      return;
    }
    const war = Z.sacra && Z.sacra.lage;
    if (Z.sacra) Z.sacra = s;
    if (s.lage === 'laeuft') {
      if (LAGE.grafik) LAGE.grafik.lauf = s.lauf.anteil;
      const k = $('#sacraknopf'),
        p = $('#sproz'),
        x = $('#stext');
      if (k) k.textContent = `Lädt, ${Math.floor(s.lauf.anteil * 100)} %`;
      if (p) {
        p.textContent = Math.floor(s.lauf.anteil * 100) + ' %';
        $('#sbalken').style.width = s.lauf.anteil * 100 + '%';
      }
      if (x) x.textContent = sacraZahl(s.lauf);
      else if (sacraOffen() && war !== 'laeuft') {
        links();
        rechts();
      }
      sacraTakt();
      return;
    }
    await lageNeu().catch(() => {});
    if (Z.k === 'grafik' || Z.k === 'hilfe') {
      links();
      rechts();
    }
    if (s.lauf && !sacraOffen()) sag(s.lauf.text, !s.lauf.gut);
  }, 900);
}
function sacraNeu(s) {
  Z.sacra = s;
  if (LAGE.grafik) LAGE.grafik.lauf = s.lage === 'laeuft' ? s.lauf.anteil : null;
  if (s.lage === 'laeuft') sacraTakt();
  if (Z.k === 'grafik') {
    links();
    rechts();
  }
}
const SFRAGE = {
  Einbauen: [
    'Sacra Ancaria einbauen?',
    'Zuerst sichere ich deine Spielstände. Dann hole ich den Einrichter des Autors von GitHub und prüfe, ob er wirklich von dort kommt. Der lädt die neue Grafik in deinen Spielordner.\n\nWindows warnt vielleicht vor dem Programm, weil es keine bezahlte Signatur hat. Wenn du ihm vertraust, klick auf „Weitere Informationen“ und dann auf „Trotzdem ausführen“.\n\nMit „Entfernen“ wird später alles wieder wie vorher.',
    'Einbauen',
  ],
  Aktualisieren: [
    'Neue Fassung holen?',
    'Deine Spielstände werden vorher gesichert. Geladen wird nur, was sich geändert hat.',
    'Holen',
  ],
  Reparieren: [
    'Prüfen und reparieren?',
    'Der Einrichter liest alle 12 GB und lädt nach, was fehlt oder kaputt ist. Das dauert ein paar Minuten.',
    'Los',
  ],
  Entfernen: [
    'Sacra Ancaria entfernen?',
    'Die geladenen Dateien werden gelöscht und das Spiel ist wieder wie vorher. Willst du es später doch, musst du alles neu laden.\n\nZum kurzen Wechseln brauchst du das nicht: Dafür reicht „Einschalten“ bei SacredBild.',
    'Entfernen',
  ],
};
const bildstand = () => LAGE.bild || (LAGE.grafik && LAGE.grafik.bildDa ? 'ausgeschaltet' : 'nicht eingebaut');
const TRUHE = 'mods/shared-stash/stash.json',
  sichert = () => !LAGE.einst || LAGE.einst.sichern !== false;
const EIGENSTAENDE = {
  spiel:
    'Dieser Mod hat eigene Spielstände. Solange er an ist, siehst du im Spiel nur diese, und hier im Buch stehen sie nicht. Gesichert werden sie trotzdem.',
  buch: 'Solange er an ist, siehst du nur seine Spielstände. Deine anderen kommen wieder, sobald er aus ist.',
};
const holbar = q => {
  if (!q) return '';
  if (!Z.holbar) {
    Z.holbar = [];
    ruf('holen')
      .then(w => {
        Z.holbar = w.liste.filter(m => !m.da);
        const l = $('#modliste');
        if (l && Z.msuch) l.innerHTML = modliste();
      })
      .catch(() => {});
  }
  const l = Z.holbar.filter(m => (m.n + ' ' + m.k + ' ' + m.i).toLowerCase().includes(q));
  return l.length
    ? `<li class="nochnicht"><h3>Noch nicht eingebaut</h3></li>` +
        l
          .map(
            m =>
              `<li class="modz" data-tu="holzeig:${m.i}" tabindex="0"><img src="mods/${m.i}.webp" data-mod="${esc(m.i)}" alt="" loading="lazy"><div><h3>${esc(m.n)}${m.wer ? ` <small>${esc(m.wer)}</small>` : ''}</h3><p>${esc(m.k)}</p></div><button class="stempel klein" data-tu="holzeig:${m.i}">Ansehen</button></li>`,
          )
          .join('')
    : '';
};
const modliste = () => {
  const q = Z.msuch.trim().toLowerCase(),
    l = LAGE.mods.filter(
      m =>
        (Z.grp === 'alle' || (Z.grp === 'an' ? m.an && !m.fest : m.g === Z.grp)) &&
        (!q || (m.n + ' ' + m.t).toLowerCase().includes(q)),
    );
  return (
    l
      .map(
        m =>
          `<li class="modz ${m.an ? '' : 'aus'}" data-tu="mod:${m.i}" tabindex="0" aria-selected="${m.i === Z.mod}"><img src="mods/${m.i}.webp" data-mod="${esc(m.i)}" alt="" loading="lazy"><div><h3>${esc(m.n)}${m.wer ? ` <small>${esc(m.wer)}</small>` : ''}</h3><p>${esc(m.t)}</p></div>${m.kaputt ? '<span class="leise">Fehler</span>' : m.fest ? '<span class="leise">Immer dabei</span>' : m.an && m.fehlt.length ? '<span style="color:var(--siegel)">Läuft nicht</span>' : schalter('schalte:' + m.i, m.an, m.n)}</li>`,
      )
      .join('') + holbar(q) || '<li class="nix leise">Kein Mod gefunden. Mehr gibt es unter „Neue Mods holen“.</li>'
  );
};
const modstaende = s =>
  s.modstaende.map(m => (m.z === 1 ? `ein Spielstand von ${m.n}` : `${m.z} Spielstände von ${m.n}`)).join(', ');
const sicherungen = () => {
  const l = Z.sich,
    o = l.find(x => x.datei === Z.haken.datei);
  if (o)
    return `<div class="zeil"><h2>Was soll zurück?</h2><button class="link" data-tu="sicher:">Zurück</button></div><p class="leise" style="margin-bottom:.5rem">Gesichert am ${datum(o.zeit)}, ${esc(o.art)}${o.fremd ? '. Aus ' + esc(o.fremd) : ''}</p><ul class="liste rolle" ${o.staende.length || o.truhe ? '' : 'hidden'}>${[...o.staende.map(s => [s.id || s.datei, s.held ? `${esc(s.held)}, Stufe ${s.stufe}` : 'Nicht lesbar', esc(s.datei) + (s.wo ? ', ' + esc(s.wo) : '') + (s.name && !s.name.startsWith('<') ? ', „' + esc(s.name) + '“' : '')]), ...(o.truhe ? [[TRUHE, 'Gemeinsame Truhe', 'Darin lag damals etwas anderes als jetzt. Sie gehört allen Helden.']] : [])].map(([d, n, t]) => `<li class="questz" style="cursor:pointer;pointer-events:auto" data-tu="haken:${d}"><div><h3>${n}</h3><p>${t}</p></div>${schalter('haken:' + d, !!Z.haken[d], n)}</li>`).join('')}</ul>${o.modstaende.length ? `<p class="leise" id="modstaende" style="margin:.5rem 0">Auch dabei: ${esc(modstaende(o))}. Das kann das Buch nicht zurückholen, du findest es in der ZIP-Datei im Ordner „mods“. <button class="link klein" data-tu="oeffnen:sicherungen">Ordner öffnen</button></p>` : ''}${o.staende.length || o.truhe ? '<div class="tun"><span class="leise" style="max-width:20rem">Der heutige Stand wird vorher auch gesichert.</span><button class="siegel" data-tu="zurueckholen" style="font-size:1.1rem">Zurückholen</button></div>' : ''}`;
  const zeile = s =>
      `<li class="handlung" data-tu="sicher:${s.datei}"><span><b>${datum(s.zeit)}</b>${esc(s.art)}${s.notiz ? ', ' + esc(s.notiz) : ''}: ${esc([...[...new Set(s.staende.map(x => x.held).filter(x => x))].slice(0, 4), ...(s.modstaende.length ? [modstaende(s)] : [])].join(', '))}</span></li>`,
    hier = l.filter(s => !s.fremd),
    fremd = l.filter(s => s.fremd),
    n = Z.sichalle ? hier.length : 40,
    orte = [...new Set(fremd.map(s => s.fremd))];
  return `<div class="zeil"><h2>Sicherungen</h2><button class="link" data-tu="sichzu">Zurück</button></div><ul class="liste rolle" style="margin-top:.5rem">${hier.slice(0, n).map(zeile).join('') || `<li class="nix leise">${fremd.length ? 'Zu diesem Spielordner gibt es noch keine Sicherung.' : 'Noch keine Sicherung da.'}</li>`}${hier.length > n ? `<li class="mehrsich"><button class="link" data-tu="sichalle">${hier.length - n} ältere zeigen</button></li>` : ''}${
    !fremd.length
      ? ''
      : Z.sichfremd || !hier.length
        ? orte
            .map(
              x =>
                `<li class="mehrsich"><h3>Aus einem anderen Spielordner</h3><p class="leise">${esc(x)}</p></li>${fremd
                  .filter(s => s.fremd === x)
                  .map(zeile)
                  .join('')}`,
            )
            .join('')
        : `<li class="mehrsich"><button class="link" data-tu="sichfremd">${fremd.length === 1 ? 'Eine' : fremd.length} aus einem anderen Spielordner zeigen</button></li>`
  }</ul><div class="fuss"><button class="link" data-tu="sichern">Jetzt sichern</button><button class="link" data-tu="oeffnen:sicherungen">Ordner öffnen</button></div>`;
};

const aendertext = n =>
  n && S().laden && n === 1
    ? '<span class="leise">Fertig, aber noch nicht im Spiel.</span>'
    : n
      ? `<button class="link" data-tu="verwerfen">${n} ${n === 1 ? 'Änderung' : 'Änderungen'} verwerfen</button>`
      : '<span class="leise">Noch nichts geändert.</span>';
const speichern = (extra = '') => {
  const n = offen();
  return `<div class="tun">${extra || `<span id="aender">${aendertext(n)}</span>`}<button class="siegel" data-tu="speichern" ${n ? '' : 'disabled'}>${imLauf() ? 'Ins Spiel' : 'Speichern'}</button></div>`;
};
function knopf() {
  const n = S() ? offen() : 0,
    b = $('#rechts [data-tu="speichern"]'),
    a = $('#aender'),
    k = $('#links .kopf>div');
  if (b) b.disabled = !n;
  if (a) a.innerHTML = aendertext(n);
  if (k) k.innerHTML = kopftext();
}
const zeile = (n, k, v) =>
  `<li><span>${n}</span><button class="pm" data-tu="plus:${k}:-1" aria-label="${n} senken">−</button><input class="zahl" inputmode="numeric" value="${nf.format(v)}" data-feld="${k}" aria-label="${n}"><button class="pm" data-tu="plus:${k}:1" aria-label="${n} erhöhen">+</button></li>`;
const E = {
  werte: () => {
    const s = S();
    return `<div class="zwei"><div><h3>Werte</h3><ul class="werte">${zeile('Stufe', 'st', s.st)}${ATTR.map((n, i) => zeile(n, 'a' + i, s.a[i])).join('')}${zeile('Gold', 'gold', s.gold)}</ul></div><div><h3>Fertigkeiten</h3><ul class="werte">${s.f.map(([id, v], i) => zeile(FAEH[id] || 'Nr. ' + id, 'f' + i, v)).join('') || '<li class="leise">Noch keine gelernt.</li>'}</ul></div></div><p class="leise" style="margin-top:.9rem">Die Erfahrung passt sich der Stufe an. Fertigkeiten gehen bis 255.</p>${speichern(`<button class="stempel" data-tu="op">Bis zum Anschlag</button>`)}`;
  },
  quests: () => {
    const s = S();
    if (s.quests === undefined || s.quests === null) {
      holeQuests();
      return '<p class="nix leise">Die Quests werden gelesen …</p>';
    }
    const q = Z.qsuch.trim().toLowerCase(),
      n = {};
    s.quests.forEach(x => (n[x.lage] = (n[x.lage] || 0) + 1));
    const l = s.quests.filter(x => (q ? (x.n + ' ' + x.z).toLowerCase().includes(q) : x.lage === Z.qlage));
    return `<div class="werkzeug"><input class="suche" id="qsuch" value="${esc(Z.qsuch)}" placeholder="Quest suchen" aria-label="Quest suchen"></div><div class="arten">${Object.entries(
      QLAGE,
    )
      .map(([k, t]) => wort('qlage:' + k, `${t} <span class="zahl">${n[k] || 0}</span>`, !q && Z.qlage === k))
      .join(
        '',
      )}</div><ul class="liste rolle" id="questliste">${l.slice(0, 160).map(questzeile).join('') || '<li class="nix leise">Hier ist nichts.</li>'}</ul>${speichern()}`;
  },
  portale: () => {
    const s = S(),
      n = PORTAL.filter((p, i) => (s.por >> i) & 1).length;
    return `<div class="zeil"><h3>${n} von 13 Portalen offen</h3><button class="link" data-tu="portale:${n < 13 ? 8191 : 0}">${n < 13 ? 'Alle öffnen' : 'Alle schließen'}</button></div><div id="karte">${PORTAL.map((p, i) => ortspunkt(p, 'portal:' + i, (s.por >> i) & 1)).join('')}</div>${speichern()}`;
  },
};
const ortspunkt = (p, tu, an) =>
  `<button class="${NAMELINKS.has(p.n) ? 'li' : ''}" style="left:${p.x}%;top:${p.y}%;transform:translate(${NAMELINKS.has(p.n) ? 'calc(-100% + .85rem)' : '-.85rem'},-50%)" data-tu="${tu}" aria-pressed="${!!an}"><i></i><span${NAMERUECK[p.n] ? ` style="transform:translate(${NAMERUECK[p.n]})"` : ''}>${p.n}</span></button>`;
const speichernKlein = () => {
  const n = offen();
  return `<div class="tun"><button class="stempel" data-tu="op">Bis zum Anschlag</button><button class="siegel" data-tu="speichern" ${n ? '' : 'disabled'}>${imLauf() ? 'Ins Spiel' : 'Speichern'}</button></div>`;
};
const questzeile = x => {
  const s = S(),
    neu = s.q[x.nr] || (s.starten.includes(x.nr) ? 'starten' : ''),
    jetzt = neu || x.lage,
    o = x.buch
      ? [
          ['laeuft', 'Läuft'],
          ['erledigt', 'Geschafft'],
          ['gescheitert', 'Gescheitert'],
          ['neu', 'Von vorn'],
        ]
      : [
          [x.lage === 'erledigt' ? 'erledigt' : 'wartet', x.lage === 'erledigt' ? 'Geschafft' : 'Noch offen'],
          ...(x.lage === 'erledigt'
            ? [['neu', 'Von vorn']]
            : [
                ['starten', 'Beim Spielen'],
                ['erledigt', 'Geschafft'],
              ]),
        ];
  return `<li class="questz ${neu ? 'neu' : ''}"><h3>${esc(x.n)}${x.haupt ? ' <small>Hauptquest</small>' : ''}</h3><select data-quest="${x.nr}" aria-label="Stand von ${esc(x.n)}" style="pointer-events:auto">${o.map(([k, t]) => `<option value="${k}" ${k === jetzt ? 'selected' : ''}>${t}</option>`).join('')}</select><p>${esc(x.z)}${x.rat ? ` <span style="color:var(--siegel)">${esc(x.rat)}</span>` : ''}</p></li>`;
};
async function holeQuests() {
  const f = Z.datei,
    s = HE[f];
  if (s.holt) return;
  s.holt = 1;
  try {
    s.quests = await ruf('quests', { datei: f });
  } catch (e) {
    s.quests = [];
    sag(e.message, true);
  }
  s.holt = 0;
  if (Z.datei === f && Z.t === 'quests') rechts();
}
const leucht = () => {
  const s = S(),
    d = s && D(s.t.waffe);
  if (!d || !s.el[d.i]) return null;
  const e = el(d),
    m = [1, 2, 3, 0].sort((a, b) => e[b] - e[a])[0];
  return e[m] > 400 ? EL[m][2] : null;
};
function szene(sofort) {
  B.licht(LICHT.hoehle);
  B.rahmen = { h: 0.85, b: 0.86, fuss: 0.94 };
  B.zeige('');
  B.dreheZu(0.22);
  B.wnick = 0.06;
  B.passe(sofort);
}
function pose(k, einmal) {
  Z.pose = einmal ? 'ruhe' : k;
  B.spiel({ ruhe: B.ruhepose(), laufen: 'laufen', angriff: B.angriff(), zauber: 'zauber', pose: 'pose' }[k], einmal);
}
function heldAuf() {
  const s = S();
  $('#tafel').style.visibility = s ? '' : 'hidden';
  if (!s) return;
  B.setHeld(s.h, s.t);
  B.gluehen(leucht());
  szene(true);
}

function links() {
  const e = $('#wlinks'),
    o = e ? e.scrollTop : 0;
  const fig = figurda();
  document.body.classList.toggle('figur', fig);
  if (B) B.laeuft = fig;
  $('#links').innerHTML = (wz() || { links: L[Z.k] }).links();
  const n = $('#wlinks');
  if (n) n.scrollTop = o;
  const w = n && !e && n.querySelector('.stand[aria-selected=true]');
  if (w && w.offsetTop + w.offsetHeight > n.clientHeight) n.scrollTop = w.offsetTop - n.clientHeight / 2;
}
function rechts() {
  const oben = {};
  for (const i of ['modliste', 'questliste', 'lager', 'wliste']) {
    const e = document.getElementById(i);
    if (e) oben[i] = e.scrollTop;
  }
  const li = $('#rechts .liste.rolle'),
    lo = li && !li.id ? li.scrollTop : 0,
    fokus = document.activeElement && document.activeElement.id,
    zeile = document.activeElement && document.activeElement.matches('#rechts li[data-tu]') && document.activeElement.dataset.tu;
  $('#rechts').innerHTML = (
    wz() || { rechts: LAGE.spiel || ['spielen', 'einst', 'modden'].includes(Z.k) ? R[Z.k] : ohneSpiel }
  ).rechts();
  for (const i in oben) {
    const e = document.getElementById(i);
    if (e && i !== 'lager') e.scrollTop = oben[i];
  }
  const ln = $('#rechts .liste.rolle');
  if (ln && !ln.id) ln.scrollTop = lo;
  const l = $('#lager');
  if (l) {
    let w;
    l.addEventListener('scroll', () => {
      if (!w)
        w = requestAnimationFrame(() => {
          w = 0;
          lager();
        });
    });
    lager(true);
  }
  if (zeile) {
    const e = [...document.querySelectorAll('#rechts li[data-tu]')].find(x => x.dataset.tu === zeile);
    if (e) e.focus({ preventScroll: true });
  }
  if (fokus) {
    const e = document.getElementById(fokus);
    if (e && e.matches('#rechts input:not([type=range]):not([type=checkbox]),#rechts textarea')) {
      e.focus();
      e.setSelectionRange(e.value.length, e.value.length);
    }
  }
  if (wz() && wz().gemalt) wz().gemalt();
  if (typeof Handbuch !== 'undefined') Handbuch.rand();
}
function reiter() {
  const da = NAV.findIndex(x => x[0] === Z.k);
  $('#reiter').innerHTML = NAV.map(
    ([k, n], i) =>
      `<button data-tu="k:${k}" class="${i < da ? 'l' : 'r'}" style="--i:${i}" aria-current="${k === Z.k}"><span>${n}</span></button>`,
  ).join('');
  document.documentElement.style.setProperty('--fort', (da / (NAV.length - 1)).toFixed(3));
  const s = $('#losknopf');
  s.hidden = (Z.k === 'spielen' && !Z.w) || !LAGE.spiel;
  s.disabled = LAGE.laeuft;
  s.textContent = LAGE.laeuft ? 'Sacred läuft' : 'Spielen';
  FORM.umriss();
}
function male() {
  document.body.dataset.k = Z.k;
  document.body.classList.toggle('wz', !!wz());
  reiter();
  links();
  rechts();
}
const blaettern = (vor, tu) =>
  FORM.blatt(vor, tu, () => {
    if (S() && B) B.bild(0);
  });
let wahlnr = 0;
async function waehle(datei) {
  if (!datei) return;
  const nr = ++wahlnr;
  try {
    await hole(datei);
  } catch (e) {
    if (nr === wahlnr) sag(e.message, true);
    return;
  }
  if (nr !== wahlnr) return;
  Z.datei = datei;
  if (datei !== LAUF) localStorage.stand = datei;
  Z.zuletzt[stand() && stand().held ? 'helden' : 'stand'] = datei;
  Z.art = -1;
  Z.pose = 'ruhe';
  Z.stueck = null;
  Z.such = '';
  if (!plaetze().includes(Z.platz)) Z.platz = 'waffe';
  heldAuf();
  male();
}
const erster = will => {
  const l = [...spielbar(), ...lesbar()].map(s => s.datei);
  return l.includes(will) && (will !== LAUF || geholt()) ? will : l.find(x => x !== LAUF) || l[0];
};
async function nachSpiel() {
  const weg = [];
  for (const [f, s] of Object.entries(HE)) {
    if (offen(s)) {
      const j = await ruf('held', { datei: f }).catch(() => null);
      if (j && j.abdruck === s.j.abdruck) continue;
      weg.push(werdas(f));
    }
    delete HE[f];
  }
  await lageNeu();
  const f = erster(Z.datei);
  if (!f) male();
  else if (Z.w) {
    await hole(f).catch(() => {});
    Z.datei = f;
    heldAuf();
  } else await waehle(f);
  if (weg.length)
    sag(
      `Du hast weitergespielt. Was hier geändert, aber nicht gespeichert war, gilt deshalb nicht mehr: ${aufzaehlen(weg)}.`,
      true,
    );
}
async function lageNeu(j) {
  const nm = LAGE.neueMods,
    art = (LAGE.spielart || {}).id;
  LAGE = j || (await ruf('lage'));
  const neueart = art && LAGE.spielart && LAGE.spielart.id !== art;
  LAGE.neueMods = nm;
  Z.holbar = null;
  LAGE.mods = LAGE.mods || [];
  LAGE.staende = LAGE.staende || [];
  LAGE.weisen = LAGE.weisen || [];
  LAGE.mods = ordne();
  if (LAGE.grafik && LAGE.grafik.lauf != null) sacraTakt();
  if (!M(Z.mod)) Z.mod = (LAGE.mods.find(m => m.i === 'ancaria-arena') || LAGE.mods[0] || {}).i;
  if (neueart) await Spielarten.gewechselt();
}
function ereignis(m) {
  if (m.bleibt) Z.startsatz = m.text;
  if (m.ereignis === 'start' || m.ereignis === 'hinweis') sag(m.text, m.ereignis === 'hinweis');
  if (m.ereignis === 'kapitel') TU.k(m.k);
  if (m.ereignis === 'zu') FORM.schliessen(m);
  if (m.ereignis === 'fallen')
    (async () => {
      if (/\.ancaria$/i.test(m.pfad)) return Codes.oeffne({ pfad: m.pfad });
      if (wz() && wz().faellt && !['mods', 'erhalten'].includes(Z.w)) return wz().faellt(m.pfad);
      if (Z.w !== 'mods') {
        if (Z.k !== 'mods') TU.k('mods');
        await new Promise(r => setTimeout(r, 700));
        await TU.wz('mods', 'eigene');
      }
      W.mods.faellt(m.pfad);
    })();
  if (m.ereignis === 'imspiel') lauf(true);
  if (m.ereignis === 'zurueck' || m.ereignis === 'neu')
    nachSpiel()
      .then(() => {
        vorgemerkt();
        vorfall();
      })
      .catch(e => sag(e.message, true));
}

async function vorgemerkt() {
  if (LAGE.laeuft || !LAGE.spiel) return;
  try {
    const l = await ruf('vorgemerkt');
    if (!l || !l.length) return;
    const ja = await frage('Im Spiel vorgemerkt', l.join('\n'), 'Jetzt machen', 'Verwerfen');
    await arbeite('Deine Vormerkungen werden erledigt …', async () => {
      const t = await ruf('vormerktun', { ja });
      await lageNeu();
      male();
      if (t) {
        sag(t.text);
        await modhinweis(t);
      }
    });
  } catch (e) {
    sag(e.message, true);
  }
}
function setze(k, v) {
  const s = S(),
    g = (a, b) => Math.max(a, Math.min(b, Math.round(v) || 0));
  if (k === 'st') s.st = g(1, 216);
  else if (k === 'gold') s.gold = g(0, 2000000000);
  else if (k[0] === 'a') s.a[+k[1]] = g(0, 9999);
  else if (k[0] === 'f') s.f[+k.slice(1)][1] = g(1, 255);
}
const lies = k => {
  const s = S();
  return k === 'st' ? s.st : k === 'gold' ? s.gold : k[0] === 'a' ? s.a[+k[1]] : s.f[+k.slice(1)][1];
};
const ordne = () =>
  LAGE.mods
    .map(m => ((m.n = m.n.replace(/^Ancaria: /, '')), m))
    .sort((a, b) => (b.g === 'werkstatt') - (a.g === 'werkstatt') || a.n.localeCompare(b.n, 'de'));
const modhinweis = async r => {
  if (r.hinweis) await wahl({ titel: 'Achtung bei deinen Gegenständen', text: r.hinweis, knoepfe: ['Alles klar'] });
};
const neuMods = r => {
  LAGE.mods = r.mods || r;
  LAGE.mods = ordne();
  Z.weise = 'jetzt';
};
const TU = {
  k: async (v, dann) => {
    if (typeof Baukarte !== 'undefined') Baukarte.zu();
    if (v === Z.k) {
      if (Z.w) {
        Z.wvon = null;
        TU.wzzu();
      }
      return;
    }
    if (wz() && wz().bleibt && (await wz().bleibt())) return;
    let neu = null;
    const lauf = (TU.kruf = (TU.kruf || 0) + 1);
    if (HREITER[v]) {
      const l = sorte(v),
        f = l.find(x => x.datei === Z.zuletzt[v]) || l.find(x => !x.netz && x.datei !== LAUF) || l[0];
      if (f && f.datei !== Z.datei) {
        if (!HE[f.datei])
          try {
            await hole(f.datei);
          } catch (e) {
            sag(e.message, true);
          }
        if (HE[f.datei]) neu = f.datei;
      }
    }
    if (lauf !== TU.kruf) return;
    if (wz() && wz().zu) wz().zu();
    const vor = NAV.findIndex(x => x[0] === v) > NAV.findIndex(x => x[0] === Z.k);
    zettelWeg();
    blaettern(vor, () => {
      Z.k = v;
      Z.sich = null;
      Z.sacra = null;
      Z.w = Z.wvon = null;
      if (HREITER[v]) Z.t = Z.tt[v];
      if (typeof dann === 'function') dann();
      if (neu) {
        Z.datei = Z.zuletzt[v] = neu;
        Z.stueck = null;
        Z.art = -1;
        if (!plaetze().includes(Z.platz)) Z.platz = 'waffe';
        heldAuf();
      }
      male();
      wtakt();
      if (S()) szene(true);
    });
  },
  t: v => {
    Z.t = Z.tt[Z.k] = v;
    Z.stueck = null;
    zettelWeg();
    links();
    rechts();
    if (figurda()) szene(true);
  },
  stand: v => waehle(v),
  weise: v => {
    Z.weise = v;
    rechts();
  },
  zeigmods: () => {
    Z.grp = 'an';
    TU.k('mods');
  },
  naechster: r => {
    const l = sorte(Z.k),
      i = l.findIndex(s => s.datei === Z.datei);
    if (l.length) waehle(l[(i + +r + l.length) % l.length].datei);
  },
  platz: v => {
    const n = v !== Z.platz;
    Z.platz = v;
    Z.t = Z.tt[Z.k] = 'dinge';
    Z.sets = false;
    if (n) {
      Z.such = '';
      Z.art = -1;
    }
    B.zeige(v === 'waffe' || v === 'schild' ? '' : v);
    if (v !== 'fluegel') B.dreheZu(0.22);
    links();
    rechts();
  },
  pose: v => {
    pose(v, v === 'angriff' || v === 'zauber');
    links();
  },
  plus: (k, r) => {
    setze(k, lies(k) + r * (k === 'gold' ? 10000 : k === 'st' || k[0] === 'f' ? 1 : 5));
    rechts();
    links();
  },
  op: () => {
    const s = S();
    s.st = 216;
    s.a = s.a.map(() => 9999);
    s.f = s.f.map(x => [x[0], 255]);
    for (const i of Object.values(s.t)) if (i && D(i)) s.el[i] = istW(D(i)) ? [MAX, MAX, MAX, MAX] : [MAX, MAX, MAX, MAX];
    B.gluehen(leucht());
    B.zeige('');
    pose(s.h.bew.pose ? 'pose' : 'angriff', true);
    links();
    rechts();
    sag('Alles auf Maximum. Mit Speichern kommt es in deinen Spielstand.');
  },
  qlage: v => {
    Z.qlage = v;
    Z.qsuch = '';
    rechts();
    $('#questliste').scrollTop = 0;
  },
  portal: v => {
    S().por ^= 1 << +v;
    rechts();
  },
  portale: v => {
    S().por = (S().por & ~8191) | +v;
    rechts();
  },
  verwerfen: async () => {
    const s = S();
    if (!(await frage('Änderungen verwerfen?', 'Der Spielstand bleibt dann, wie er ist.', 'Verwerfen'))) return;
    Object.assign(aufnehmen(Z.datei, s.j), { quests: s.quests, laden: s.laden });
    heldAuf();
    male();
  },
  speichern: async () => {
    const w = wunsch(),
      datei = Z.datei,
      live = imLauf();
    if (!offen()) {
      sag('Du hast noch nichts geändert.');
      return;
    }
    if (LAGE.laeuft && !live) {
      sag(
        stand().held
          ? 'Sacred läuft gerade. Beende es, dann kannst du exportierte Helden speichern.'
          : 'Sacred läuft gerade. Hol dir im Überblick das laufende Spiel, dann gelten die Änderungen sofort.',
        true,
      );
      return;
    }
    if (
      live &&
      !Z.geholt &&
      !(await frage(
        'Alte Partie ins Spiel bringen?',
        `Das ist nicht die Partie, die du gerade spielst. ${S().h.name}, Stufe ${stand().stufe}, wurde zuletzt am ${datum(stand().zeit)} geholt. Sacred spielt dann mit dieser alten Partie weiter, und alles seit deinem letzten Speichern im Spiel ist weg.\n\nDie laufende Partie bekommst du mit „Laufendes Spiel holen“.`,
        'Alte Partie laden',
      ))
    )
      return;
    if (
      live &&
      Z.geholt &&
      Date.now() - Z.geholt > 60000 &&
      !(await frage(
        'Ins Spiel bringen?',
        `Du hast diese Partie vor ${Math.max(1, Math.round((Date.now() - Z.geholt) / 6e4))} ${Math.round((Date.now() - Z.geholt) / 6e4) > 1 ? 'Minuten' : 'Minute'} geholt. Sacred macht dort weiter, was du seitdem gespielt hast, ist dann weg.`,
        'Trotzdem',
      ))
    )
      return;
    return arbeite(live ? 'Sacred lädt deine Partie …' : 'Wird gespeichert …', async () => {
      let s = S(),
        j = s.j;
      const n = nachNeu(s) && nach(s),
        fertig = async (j, laden) => {
          j.nach = j.nach || s.j.nach;
          const v = LAGE.staende.find(x => x.datei === datei) || {},
            quests = s.quests;
          aufnehmen(datei, j).quests = null;
          if (laden) HE[datei].laden = true;
          Object.assign(v, { stufe: j.stufe, gold: j.gold });
          Z.stueck = null;
          s = HE[datei];
        };
      if (zahl(w)) {
        j = await ruf('speichern', { datei, wunsch: { ...w, Abdruck: s.j.abdruck } });
        if (j.veraltet) {
          await fertig(j);
          await lageNeu();
          heldAuf();
          male();
          sag(
            'Dieser Spielstand hat sich inzwischen geändert, wohl weil du weitergespielt hast. Gespeichert ist nichts. Jetzt siehst du den neuen Stand, mach deine Änderung bitte noch einmal.',
            true,
          );
          return;
        }
        await fertig(j, live);
      }
      if (n) {
        s.starten = [...n.quests];
        s.ort = n.ort.length === 2 ? [...n.ort] : null;
        try {
          s.j.nach = await ruf('nachladen', { datei, ...n });
        } catch (e) {
          heldAuf();
          male();
          sag(
            `${zahl(w) ? 'Deine anderen Änderungen sind gespeichert. ' : ''}${s.ort ? (s.starten.length ? 'Der neue Ort und die Quest fehlen noch.' : 'Der neue Ort fehlt noch.') : 'Die Quest fehlt noch.'} ${satzzu(e)}`,
            true,
          );
          return;
        }
        if (live) s.laden = true;
      }
      if (!live) {
        heldAuf();
        male();
        sag('Gespeichert. Die alte Fassung findest du unter Hilfe.');
        return;
      }
      let gut = false,
        warum = '';
      try {
        gut = await gang('laufendladen');
      } catch (e) {
        warum = /speichern/.test(e.message) ? '' : ' ' + e.message;
      }
      if (!gut) {
        heldAuf();
        male();
        sag(
          'Deine Änderungen sind bereit, aber Sacred hat sie noch nicht geladen.' +
            (warum || ' Schließ im Spiel alle Fenster und klick noch einmal auf „Ins Spiel“.'),
          true,
        );
        return;
      }
      s.j.nach = { quests: [], ort: [] };
      s.starten = [];
      s.ort = null;
      s.laden = false;
      Z.geholt = Date.now();
      s.quests = null;
      heldAuf();
      male();
      sag('Fertig. Sacred spielt mit deinen Änderungen weiter.');
    });
  },
  start: async v => {
    if (LAGE.laeuft) {
      sag('Sacred läuft schon.', true);
      return;
    }
    if (wz() && wz().bleibt && (await wz().bleibt())) return;
    const s = stand(),
      direkt = v === 'direkt' && s && !s.held,
      neu = ungesp();
    if (
      neu.length &&
      !(await frage(
        'Noch nicht gespeichert',
        `Du hast ${aufzaehlen(neu)} geändert, aber nicht gespeichert. Ohne Speichern spielst du mit der alten Fassung.`,
        'Trotzdem spielen',
      ))
    )
      return;
    const exe = await welches();
    if (exe === null) return;
    Z.startsatz = '';
    await arbeite(sichert() ? 'Spielstände werden gesichert, Sacred startet …' : 'Sacred startet …', async () => {
      const da = await starten({ weise: Z.weise, stand: direkt ? s.nr : -1, exe });
      if (!da) return;
      neuMods(da);
      LAGE.laeuft = true;
      Z.geholt = 0;
      for (const k in HE) if (!offen(HE[k])) delete HE[k];
      if (Z.datei) await hole(Z.datei).catch(() => {});
      reiter();
      links();
      rechts();
      sag(
        direkt
          ? 'Sacred startet. Du landest gleich in der Welt.'
          : exe
            ? `ReBorn HD startet. ${Z.startsatz || 'Viel Spaß!'}`
            : 'Sacred startet. Viel Spaß!',
      );
    });
  },
  mod: v => {
    Z.mod = v;
    links();
    rechts();
  },
  holzeig: v => TU.wz('mods', 'entdecken', v),
  schalte: async v => {
    const an = !M(v).an;
    Z.mod = v;
    if (M(v).eigenstaende === 'buch' && !(await Spielarten.offene())) return;
    return arbeite('Einen Moment …', async () => {
      let r = await ruf('mod', { id: v, an });
      if (r.frage) {
        if (!(await frage(r.frage, r.text, r.ja))) return;
        r = await ruf('mod', { id: v, an, ja: true });
      }
      neuMods(r);
      if (r.artneu) await lageNeu();
      links();
      rechts();
      const t = [
        r.eigenstaende && EIGENSTAENDE[r.eigenstaende].replace(/\.$/, ''),
        r.auch.length && `${an ? 'Mit an' : 'Auch aus'}: ${r.auch.join(', ')}`,
        r.weg.length && `Dafür aus: ${r.weg.join(', ')}`,
      ]
        .filter(Boolean)
        .join('. ');
      if (r.stuecke || t) sag(r.stuecke || t);
      await modhinweis(r);
    });
  },
  modweg: v =>
    tue('holenweg', { id: v }, async () => {
      await lageNeu();
      male();
    }),
  grp: v => {
    Z.grp = v;
    rechts();
    $('#modliste').scrollTop = 0;
  },
  bildholen: async () => {
    const f = (LAGE.grafik || {}).fremd;
    if (
      f &&
      !(await frage(
        'SacredBild einbauen?',
        `Im Spielordner liegt schon eine andere Grafik (${f}). SacredBild kommt an ihre Stelle, die alte Datei hebe ich auf.`,
        'Einbauen',
      ))
    )
      return;
    await tue('holenein', { ids: ['sacred-bild'] }, async () => {
      await lageNeu();
      male();
    });
  },
  gearholen: () =>
    tue('holenein', { ids: ['sacred-gear'] }, async () => {
      await lageNeu();
      male();
    }),
  fehltholen: v =>
    tue('holenein', { ids: M(v).fehlt }, async () => {
      await lageNeu();
      male();
    }),
  allesan: () =>
    arbeite('Einen Moment …', async () => {
      const r = await ruf('alleszurueck', { ids: Z.vorher });
      neuMods(r);
      Z.vorher = null;
      links();
      rechts();
      sag('Deine Mods sind wieder an.' + (r.stuecke ? ' ' + r.stuecke : ''));
      await modhinweis(r);
    }),
  allesaus: async () => {
    if (
      !(await frage(
        'Alle Mods ausschalten?',
        'Sie bleiben im Spielordner und lassen sich jederzeit wieder einschalten. Deine Helden und Spielstände bleiben, wie sie sind.',
        'Alle aus',
      ))
    )
      return;
    await arbeite('Einen Moment …', async () => {
      const r = await ruf('allesaus');
      neuMods(r.mods);
      Z.vorher = r.vorher.length ? r.vorher : null;
      links();
      rechts();
      sag(r.stuecke || 'Alle Mods sind aus.');
      await modhinweis(r);
    });
  },
  bugfix: async () => {
    const m = M('ancaria-bugfix');
    if (!m) {
      await TU.wz('mods', 'entdecken');
      await TU.hmod('ancaria-bugfix');
      sag('Das Bugfix-Paket fehlt noch. Klick links auf „Holen“.');
      return;
    }
    if (m.an) {
      sag('Das Bugfix-Paket ist schon an.');
      return;
    }
    return TU.schalte('ancaria-bugfix');
  },
  questhilfe: () => {
    Z.tt.stand = 'quests';
    if (Z.k === 'stand') TU.t('quests');
    else return TU.k('stand');
  },
  grafikwechsel: async v => {
    const g = LAGE.grafik || {},
      fremdweg = !!g.fremd && !g.aktiv;
    if (
      (fremdweg &&
        !(await frage(
          'Die fremde Grafik ablösen?',
          `Im Spielordner liegt eine Grafikdatei von „${g.fremd}“. Ich lege sie in den Ordner Ancaria-Beiseite, gelöscht wird nichts. Zurücklegen kannst du sie unter Hilfe bei „Sacred startet nicht“.`,
          'Umschalten',
        ))) ||
      !(await Spielarten.offene())
    )
      return;
    return arbeite('Grafik wird umgestellt …', async () => {
      LAGE.grafik = await ruf('grafikwechsel', { art: v, fremdweg });
      await lageNeu();
      if (Z.sacra) Z.sacra = await ruf('sacra');
      links();
      rechts();
      Spielarten.satz('Umgestellt. Beim nächsten Start ist es zu sehen.');
    });
  },
  bild: v => bildSetzen(v, !LAGE.grafik[v]),
  sacra: () =>
    arbeite('Einen Moment …', async () => {
      const s = await ruf('sacra');
      blaettern(true, () => sacraNeu(s));
      if (s.lage !== 'laeuft')
        ruf('sacranetz')
          .then(n => {
            if (Z.sacra && Z.sacra.lage !== 'laeuft' && !beschaeftigt) {
              Z.sacra = n;
              if (sacraOffen()) {
                links();
                rechts();
              }
            }
          })
          .catch(() => {});
    }),
  sacrazu: () =>
    blaettern(false, () => {
      Z.sacra = null;
      links();
      rechts();
    }),
  sacratun: async was => {
    const s = Z.sacra,
      f = SFRAGE[was],
      stop = was !== 'Entfernen' && s.punkte.filter(p => p.s === 'stopp');
    if (stop && stop.length) {
      sag(stop.map(p => p.t).join(' '), true);
      return;
    }
    if (
      !(s.lage === 'halb' && (was === 'Einbauen' || s.entfernt)) &&
      !(await (async () => {
        if (was !== 'Aktualisieren' && was !== 'Einbauen') return frage(...f);
        let m = null;
        await arbeite('Ich sehe nach, wie viel zu laden ist …', async () => {
          m = await ruf('sacramenge', { was });
        });
        return (
          m &&
          frage(
            f[0],
            f[1] +
              (m.gb
                ? `\n\nZu laden: rund ${m.gb}.` + (m.minuten > 2 ? ` Bei 100 MBit/s dauert das ${dauer(m.minuten)}.` : '')
                : ''),
            ...f.slice(2),
          )
        );
      })())
    )
      return;
    await arbeite(was === 'Entfernen' ? 'Wird vorbereitet …' : 'Der Einrichter wird geholt und geprüft …', async () => {
      sacraNeu(await ruf('sacratun', { was }));
    });
  },
  sacrahalt: () =>
    ruf('sacrahalt')
      .then(() => sag('Ich halte an …'))
      .catch(e => sag(e.message, true)),
  sacraok: () =>
    ruf('sacraok')
      .then(sacraNeu)
      .catch(e => sag(e.message, true)),
  sacrafenster: async () => {
    if (
      !(await frage(
        'Programm des Autors öffnen?',
        'Sacra Ancaria hat ein eigenes Fenster mit Neuigkeiten, Hilfe und weiteren Einstellungen. Ich hole es von GitHub, prüfe es und öffne es dann.\n\nWindows warnt vielleicht davor, weil es keine bezahlte Signatur hat.',
        'Öffnen',
      ))
    )
      return;
    await arbeite('Wird geholt und geprüft …', async () => sacraNeu(await ruf('sacrafenster')));
  },
  sicherungen: () =>
    arbeite('Sicherungen werden gelesen …', async () => {
      Z.sich = await ruf('sicherungen');
      Z.haken = {};
      Z.sichalle = Z.sichfremd = false;
      rechts();
    }),
  sichalle: () => {
    Z.sichalle = true;
    rechts();
  },
  sichfremd: () => {
    Z.sichfremd = true;
    rechts();
  },
  sichzu: () => {
    Z.sich = null;
    rechts();
  },
  sicher: v => {
    Z.haken = v ? { datei: v } : {};
    rechts();
  },
  haken: v => {
    Z.haken[v] = !Z.haken[v];
    rechts();
  },
  sichern: () =>
    arbeite('Wird gesichert …', async () => {
      Z.sich = await ruf('sichern', {});
      rechts();
      sag('Alles gesichert.');
    }),
  zurueckholen: async () => {
    const l = Object.keys(Z.haken).filter(k => k !== 'datei' && Z.haken[k]),
      kurz = x => x.split('/').pop();
    if (!l.length) {
      sag('Schalte erst an, welche Spielstände zurück sollen.', true);
      return;
    }
    if (
      !(await frage(
        'Spielstände zurückholen?',
        `${l.map(x => (x === TRUHE ? 'Die gemeinsame Truhe' : kurz(x))).join(', ')} ${l.length > 1 ? 'werden' : 'wird'} durch die Fassung aus der Sicherung ersetzt.`,
        'Zurückholen',
      ))
    )
      return;
    await arbeite('Wird zurückgeholt …', async () => {
      LAGE.staende = await ruf('zurueckholen', { datei: Z.haken.datei, staende: l });
      LAGE.zurueckoffen = null;
      for (const f of l) delete HE[kurz(f)];
      Z.sich = null;
      const f = erster(LAGE.staende.some(s => s.datei === Z.datei) ? Z.datei : kurz(l.find(x => x !== TRUHE) || ''));
      if (f) await waehle(f);
      if (Z.sich === null) male();
      sag('Zurückgeholt.');
    });
  },
  werkzeug: v => ruf('werkzeug', { seite: v }).catch(e => sag(e.message, true)),
  oeffnen: v => ruf('oeffnen', { was: v }).catch(e => sag(e.message, true)),
  ordner: async () => {
    const neu = ungesp();
    if (
      neu.length &&
      !(await frage(
        'Noch nicht gespeichert',
        `Du hast ${aufzaehlen(neu)} geändert, aber nicht gespeichert. Mit einem anderen Spielordner gehen die Änderungen verloren.`,
        'Trotzdem wechseln',
      ))
    )
      return;
    return ruf('ordner')
      .then(neuesSpiel)
      .catch(e => sag(e.message, true));
  },
  dasnehmen: () => arbeite('Einen Moment …', async () => neuesSpiel(await ruf('ordnernehmen'))),
};
async function neuesSpiel(j) {
  if (!j) return;
  for (const k in HE) delete HE[k];
  await lageNeu(j);
  Z.datei = null;
  const f = (spielbar()[0] || {}).datei;
  if (f) await waehle(f);
  else {
    heldAuf();
    male();
  }
}
const bildSetzen = (feld, wert) =>
  arbeite('Einen Moment …', async () => {
    try {
      LAGE.grafik = await ruf('bild', { feld, wert });
    } finally {
      rechts();
    }
  });
document.addEventListener('click', e => {
  const b = e.target.closest('[data-tu]');
  if (!b) return;
  const [k, ...v] = b.dataset.tu.split(':');
  TU[k].call(b, ...v);
});
document.addEventListener('input', e => {
  const t = e.target;
  if (t.id === 'msuch') {
    Z.msuch = t.value;
    $('#modliste').innerHTML = modliste();
  } else if (t.id === 'qsuch') {
    Z.qsuch = t.value;
    rechts();
  } else if (t.dataset.el) {
    const d = D(S().t[Z.platz]),
      v = wert(+t.value);
    (S().el[d.i] = [...el(d)])[+t.dataset.el] = v;
    const l = t.closest('label');
    l.classList.toggle('null', !v);
    l.querySelector('b').textContent = nf.format(v);
    const s = t.parentElement;
    s.style.setProperty('--w', t.value + '%');
    s.style.setProperty('--n', t.value / 100);
    if (istW(d)) B.gluehen(leucht());
    knopf();
  } else if (t.dataset.feld) {
    setze(t.dataset.feld, +t.value.replace(/[^\d]/g, ''));
    knopf();
  }
});
document.addEventListener('change', e => {
  const t = e.target,
    k = t.dataset.feld;
  if (k) {
    setze(k, +t.value.replace(/[^\d]/g, ''));
    t.value = nf.format(lies(k));
    knopf();
  } else if (t.id === 'welcher') waehle(t.value);
  else if (t.dataset.bild) bildSetzen(t.dataset.bild, t.dataset.bild === 'rate' ? +t.value : t.value);
  else if (t.dataset.el) knopf();
  else if (t.dataset.quest) {
    const s = S(),
      nr = +t.dataset.quest,
      x = s.quests.find(q => q.nr === nr);
    delete s.q[nr];
    s.starten = s.starten.filter(n => n !== nr);
    if (t.value === 'starten') {
      s.starten.push(nr);
      sag('Diese Quest beginnt, wenn du den Spielstand das nächste Mal lädst.');
    } else if (t.value !== x.lage) s.q[nr] = t.value;
    rechts();
  }
});
document.addEventListener('keydown', e => {
  if ($('#frage').classList.contains('da')) {
    if (e.key === 'Escape') $('#frage [data-antwort="0"]').click();
    return;
  }
  if (e.target.matches('input,select,textarea')) {
    if (e.key === 'Enter' && !e.target.matches('textarea')) e.target.blur();
    return;
  }
  if ((e.key === 'Enter' || e.key === ' ') && e.target.matches('li[data-tu]')) {
    e.preventDefault();
    e.target.click();
    return;
  }
  const i = +e.key;
  if (i >= 1 && i <= NAV.length) TU.k(NAV[i - 1][0]);
});
document.addEventListener(
  'error',
  e => {
    const t = e.target;
    if (t.tagName !== 'IMG') return;
    if (t.dataset.mod && !t.dataset.zwei) {
      t.dataset.zwei = 1;
      ruf('holenbild', { id: t.dataset.mod })
        .then(u => {
          t.src = u || 'data:,';
        })
        .catch(() => {
          t.src = 'data:,';
        });
      return;
    }
    if (t.closest('.foto,.wahlbild') && !t.dataset.ersatz) {
      t.dataset.ersatz = 1;
      delete t.dataset.mod;
      t.src = 'mods/ancaria-platzieren.webp';
      return;
    }
    if (t.closest('.modreihe,.hbbild')) {
      (t.closest('.hbbild') || t).remove();
      return;
    }
    const z = t.closest('.modz');
    const s = document.createElement('span');
    s.className = 'ohne';
    s.textContent = z ? z.querySelector('h3').textContent[0] : '?';
    t.replaceWith(s);
  },
  true,
);
addEventListener('resize', () => {
  lager();
  B && B.passe(true);
});

Object.assign(TU, WTU);
const alleda =
  document.readyState === 'loading'
    ? new Promise(r => document.addEventListener('DOMContentLoaded', r, { once: true }))
    : Promise.resolve();
(async () => {
  ruf('gangweg').catch(() => {});
  await Promise.all([ladeDaten(), alleda.then(() => lageNeu())]);
  await document.fonts.ready;
  B = new Buehne($('#buehne'));
  const f = erster(localStorage.stand);
  if (f) await waehle(f);
  if (!S()) {
    heldAuf();
    male();
  }
  setTimeout(() => Spielarten.satz(), 1500);
  setTimeout(vorgemerkt, 1200);
  setTimeout(
    () =>
      modwacht()
        .then(w => {
          if (w && w.satz) sag(w.satz);
        })
        .catch(() => {}),
    2500,
  );
  setTimeout(vorfall, 700);
  setTimeout(async () => {
    $('#laden').remove();
    await FORM.auf();
    window.fertig = 1;
  }, 250);
})().catch(e => {
  $('#laden').textContent = 'Das Buch klemmt: ' + e.message;
  $('#laden').classList.add('fehl');
  console.error(e);
  FORM.auf().then(() => {
    window.fertig = 1;
  });
});
