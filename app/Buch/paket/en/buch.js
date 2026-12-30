'use strict';
const $ = s => document.querySelector(s),
  nf = new Intl.NumberFormat('en-GB'),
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
  ['spielen', 'Home'],
  ['mods', 'Mods'],
  ['grafik', 'Graphics'],
  ['helden', 'Hero'],
  ['stand', 'Save'],
  ['modden', 'Modding'],
  ['hilfe', 'Help'],
  ['einst', 'Settings'],
];
const KLASSE = { 1: 'sera', 2: 'glad', 3: 'mage', 4: 'delf', 5: 'welf', 6: 'vamp', 8: 'dwa', 9: 'dae' };
const FAEH = {
  1: 'Heavenly Magic',
  2: 'Weapon Lore',
  3: 'Long-handled Weapons',
  4: 'Sword Lore',
  5: 'Axe Lore',
  6: 'Dual Wielding',
  7: 'Ranged Combat',
  8: 'Agility',
  9: 'Parrying',
  10: 'Constitution',
  11: 'Armor',
  12: 'Meditation',
  13: 'Blade Combat',
  14: 'Magic Lore',
  15: 'Fire Magic',
  16: 'Water Magic',
  17: 'Earth Magic',
  18: 'Air Magic',
  19: 'Moon Magic',
  20: 'Vampirism',
  21: 'Trading',
  22: 'Riding',
  23: 'Disarming',
  24: 'Unarmed Combat',
  25: 'Concentration',
  26: 'Ballistics',
  27: 'Trap Lore',
  28: 'Bloodlust',
  29: 'Weapon Technology',
  30: 'Two-handed Weapons',
  31: 'Dwarven Lore',
  32: 'Hellpower',
  33: 'Forge Lore',
};
const PLATZN = {
    kopf: 'Head',
    schultern: 'Shoulders',
    schultern2: 'Back',
    brust: 'Armor',
    arme: 'Arms',
    haende: 'Hands',
    waffe: 'Weapon',
    schild: 'Shield',
    fluegel: 'Wings',
    guertel: 'Belt',
    beine: 'Legs',
    fuesse: 'Feet',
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
const ATTR = ['Strength', 'Endurance', 'Dexterity', 'Phys. Regeneration', 'Ment. Regeneration', 'Charisma'],
  EL = [
    ['phys', 'Physical', '#ffd9a0', '#8a5a2a'],
    ['feuer', 'Fire', '#ff5a1c', '#b23a12'],
    ['magie', 'Magic', '#4c86ff', '#2c4f9c'],
    ['gift', 'Poison', '#4ed13c', '#3d7a22'],
  ];
const ARTW = [
  ['Swords', [0, 3]],
  ['Two-handed Swords', [4]],
  ['Daggers', [1]],
  ['Axes', [5, 6]],
  ['Hammers, Clubs', [11, 22]],
  ['Blades', [10]],
  ['Spears, Halberds', [21, 23]],
  ['Staves', [24]],
  ['Bows', [8]],
  ['Crossbows', [9]],
  ['Firearms', [30, 31]],
];
const CAT = {
  0: 'Sword',
  1: 'Dagger',
  3: 'Saber',
  4: 'Two-handed Sword',
  5: 'Axe',
  6: 'Two-handed Axe',
  7: 'Shield',
  8: 'Bow',
  9: 'Crossbow',
  10: 'Blade',
  11: 'Morning Star',
  13: 'Armor',
  14: 'Ring',
  15: 'Amulet',
  16: 'Helmet',
  17: 'Arm Guards',
  18: 'Leg Guards',
  19: 'Belt',
  20: 'Shoulder Armor',
  21: 'Spear',
  22: 'Hammer or Club',
  23: 'Halberd',
  24: 'Mage Staff',
  26: 'Boots',
  27: 'Gloves',
  28: 'Wings',
  30: 'Pistol',
  31: 'Rifle',
  32: 'Cannon',
};
const GRUPPE = {
  alle: 'All',
  an: 'On',
  werkstatt: 'By us',
  bequem: 'Comfort',
  spiel: 'Content',
  regeln: 'Rules',
  netz: 'Multiplayer',
  modder: 'Modders',
  sonst: 'Other',
};
const TASCHE = [
  ['quest', 'Quest and more'],
  ['rune', 'Runes'],
  ['schmuck', 'Jewelry'],
  ['waffe', 'Weapons'],
  ['ruest', 'Armor'],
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
const QLAGE = { laeuft: 'Active', erledigt: 'Done', gescheitert: 'Failed', wartet: 'Not started' };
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
const dname = d => (d ? d.n || CAT[d.c] || 'Item' : 'Unknown item'),
  datum = ms => new Date(ms).toLocaleString('en-GB', { day: 'numeric', month: 'long', hour: '2-digit', minute: '2-digit' }),
  bild = d => (d && d.b !== undefined ? `<img src="bildchen/${d.b}.webp" alt="" loading="lazy">` : ''),
  gleich = (a, b) => JSON.stringify(a) === JSON.stringify(b),
  alsWaffe = (p, i) => p === 'waffe' || (p === 'schild' && !!D(i) && istW(D(i))),
  Zp = n => (n === 'schild' && S() && alsWaffe(n, S().t.schild) ? 'Second weapon' : PLATZN[n]);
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
      ? `${l.slice(0, 2).join(', ')} and ${l.length - 2} more`
      : l.length === 3
        ? `${l[0]}, ${l[1]} and ${l[2]}`
        : l.join(' and '),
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
const frage = (titel, text, ja, nein = 'Cancel') => wahl({ titel, text, knoepfe: [nein, ja] }).then(a => a.knopf === 1);
const satzzu = e => {
  if (!(e instanceof TypeError || e instanceof ReferenceError || e instanceof RangeError)) return e.message;
  console.error(e);
  return 'That did not work. Please try again.';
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
    `<button class="schalter" role="switch" aria-checked="${an}" data-tu="${esc(tu)}" aria-label="${esc(was)}"><i></i><b>${an ? 'On' : 'Off'}</b></button>`;
const HREITER = {
  stand: [
    ['info', 'Overview'],
    ['dinge', 'Equipment'],
    ['werte', 'Stats'],
    ['tasche', 'Backpack'],
    ['quests', 'Quests'],
    ['portale', 'Portals'],
    ['ort', 'Place'],
  ],
  helden: [
    ['info', 'Overview'],
    ['dinge', 'Equipment'],
    ['werte', 'Stats'],
    ['tasche', 'Backpack'],
    ['portale', 'Portals'],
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
        ? 'running game'
        : `fetched on ${new Date(v.zeit).toLocaleDateString('en-GB', { day: 'numeric', month: 'short' })}`
      : v.held
        ? `exported as ${v.datei}`
        : v.titel;
const kopftext = () => {
  const s = S();
  return `<h1 ${s.h.name.length > 15 ? 'class="lang"' : ''} title="${esc(s.h.name)}">${esc(s.h.name)}</h1><p class="leise">${s.h.klasse}, level <span class="zahl">${s.st}</span>, ${esc(wovon(stand()))}</p>`;
};
const kopf = () => {
  const v = stand();
  return `<header class="kopf"><button class="pfeil" data-tu="naechster:-1" aria-label="${v && v.held ? 'Previous hero' : 'Previous save'}"></button><div>${kopftext()}</div><button class="pfeil re" data-tu="naechster:1" aria-label="${v && v.held ? 'Next hero' : 'Next save'}"></button></header>`;
};
const wessen = () =>
  `<div class="wahl wessen"><span>${Z.k === 'helden' ? 'Exported hero' : 'Hero in the save'}</span><select id="welcher" aria-label="Which hero to change">${sorte(
    Z.k,
  )
    .map(
      s =>
        `<option value="${s.datei}" ${s.datei === Z.datei ? 'selected' : ''}>${esc(s.name)}, level ${s.stufe} (${esc(s.held ? s.datei : wovon(s))})</option>`,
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
  return `<button class="fach ${i ? (d && d.g ? 'set' : '') : 'leer'}" ${i ? '' : ahnung(p)} data-tu="platz:${p}" ${i ? `data-i="${i}" data-n="${nrAn(p)}"` : ''} aria-pressed="${Z.platz === p && Z.t === 'dinge' && !Z.sets}" ${i ? `aria-label="${Zp(p)}: ${esc(dname(d))}"` : `title="${Zp(p)}: empty"`}>${i ? bild(d) : `<span class="was">${Zp(p)}</span>`}</button>`;
};
const posen = () =>
  `<div class="posen">${[['ruhe', 'Stand'], ['laufen', 'Run'], ['angriff', 'Strike'], ...(S().h.bew.zauber ? [['zauber', 'Cast']] : []), ...(S().h.bew.pose ? [['pose', 'Show off']] : [])].map(([k, n]) => wort('pose:' + k, n, Z.pose === k)).join('')}</div>`;
const vorschau = i => `<img src="mods/${i}.webp" data-mod="${esc(i)}" alt="">`;
const L = {
  mods: () => {
    const m = M(Z.mod);
    if (!m)
      return `<div class="modtext" style="top:16rem"><h1>No mods here</h1><p class="t">There are no mods in this game folder yet.</p></div>`;
    return `<div class="foto">${vorschau(m.i)}</div><div class="modtext"><h1>${esc(m.n)}</h1><div class="vonwem"><b>${esc(m.werzeile)}</b>${netzknopf(m.seite, 'hseite:' + m.i)}${m.v ? `<span>Version ${esc(m.v)}</span>` : ''}</div><p class="t">${esc(m.t)}</p>${m.kaputt ? `<p class="t" style="color:var(--siegel)">${esc(m.kaputt)}</p>` : m.fehlt.length ? `<p class="t" style="color:var(--siegel)">${m.an ? 'Not running, it needs' : 'Does not work yet, it needs'} ${esc(m.fehltn.join(' and '))}.</p>` : m.braucht.length ? `<p class="leise" style="margin-top:.5rem">Needs ${esc(m.braucht.join(', '))}. That is switched on with it.</p>` : ''}${!m.dreht && m.drehtmehr ? '<p class="leise" style="margin-top:.5rem">You change the settings of this mod in the game with F11.</p>' : ''}${m.original ? `<p class="leise" id="imoriginal" style="margin-top:.5rem">${esc(m.original)}</p>` : ''}${m.eigenstaende ? `<p class="leise" id="eigenstaende" style="margin-top:.5rem">${EIGENSTAENDE[m.eigenstaende]}</p>` : ''}<div class="modtun">${m.fest ? '<p class="leise">Always runs, so the book can fetch your running game. It changes nothing in the game.</p>' : `<button class="riegel" role="switch" aria-checked="${m.an}" data-tu="schalte:${m.i}"><i></i>${m.an ? 'On' : 'Off'}</button>`}${m.fehlt.length ? `<button class="stempel klein" data-tu="fehltholen:${m.i}">${m.fehlt.length > 1 ? 'Get all' : `Get ${esc(m.fehltn[0])}`}</button>` : ''}${m.dreht && !Z.w ? `<button class="link" data-tu="wz:modwerte:${m.i}">Settings</button>` : ''}${m.fest || Z.w ? '' : `<button class="link" data-tu="modweg:${m.i}">Remove</button>`}</div></div>`;
  },
  grafik: () => {
    if (Z.sacra) return sacraLinks();
    const g = LAGE.grafik || {},
      a = g.aktiv || 'Original';
    if (LAGE.spiel && !g.aktiv && g.fremd)
      return `<div class="foto"><img src="bilder/grafik_Original.webp" alt=""></div><div class="modtext"><h1>Other graphics</h1><p class="leise">${esc(g.fremd)}</p><p class="t">There is a graphics file (ddraw.dll) in the game folder that I do not know. I cannot tell what it does. Mods do not run with it.</p><p class="t">Choose on the right what you want instead. I keep the other file, it is not deleted.</p></div>`;
    const T = {
      Original: [
        'The original',
        'This is how Sacred looked in 2004: a fixed resolution and coarse pixels. On Windows 11 the game may stutter or stay black this way. Your mods run here too.',
      ],
      SacredBild: [
        'SacredBild',
        'Sacred fills your whole screen, runs smoothly and crashes less often. The pictures stay the old ones. Your mods run with it.',
        'By kirides',
        '<button class="link klein" data-tu="webseite:bild" title="github.com/kirides/sacred-bild">View on GitHub</button>',
      ],
      SacraAncaria: [
        'Sacra Ancaria',
        'A fan repainted the ground, houses and enemies, and added light, fog and shadows. Your mods run here too. Needs about 12 GB of space.',
        'By Bardur',
        '<button class="link klein" data-tu="webseite:sacra" title="github.com/byBardur/sacra-ancaria">View on GitHub</button>',
      ],
    }[a];
    return `<div class="foto"><img src="bilder/grafik_${a}.webp" data-mod="grafik_${a}" alt=""></div><div class="modtext"><h1>${T[0]}</h1><div class="vonwem">${T[2] ? `<b>${T[2]}</b>${T[3]}` : ''}<span>${LAGE.spiel ? 'Switched on right now' : ''}${a === 'SacredBild' && g.bildVersion ? `, version ${esc(g.bildVersion)}` : ''}</span></div><p class="t">${T[1]}</p>${g.fremd ? `<p class="t" style="color:var(--siegel)">There is a graphics file in the game folder that I do not know (${esc(g.fremd)}). SacredBild replaces it, and I keep the old file.</p>` : ''}</div>`;
  },
  hilfe: () =>
    `<div class="foto"><img src="${UNTER}" alt=""></div><div class="status"><h1>How is Sacred doing?</h1><ul style="margin-top:1rem"><li><span>Game</span><b>${esc(LAGE.version || '?')}, ${esc(LAGE.sprache || '')}</b></li><li><span>SacredBild</span><b>${esc(bildstand())}</b></li><li><span>Sacred Gear</span><b>${esc(LAGE.gear || 'not installed')}</b></li><li><span>Mods</span><b class="zahl">${LAGE.mods.filter(m => m.an && !m.fest).length} of ${LAGE.mods.filter(m => !m.fest).length} on</b></li><li><span>Saves</span><b class="zahl">${LAGE.staende.filter(s => !s.held).length}</b></li>${
      LAGE.staende.some(s => s.fehler)
        ? `<li><span>Cannot be read</span><b>${esc(
            LAGE.staende
              .filter(s => s.fehler)
              .map(s => s.titel)
              .join(', '),
          )}</b></li>`
        : `<li><span>Running now</span><b>${LAGE.laeuft ? 'Yes' : 'No'}</b></li>`
    }</ul><div class="ktun" style="padding:0"><button class="link" data-tu="wz:danke">Thanks to everyone who helped</button></div></div>`,
};

const suchsatz = () => {
  const l = LAGE;
  return !l.wegordner
    ? 'I cannot find Sacred. Please show me the folder with sacred.exe.'
    : `${l.wegda ? `The sacred.exe is missing in ${esc(l.wegordner)}. Maybe the virus scanner took it.` : `Your Sacred is no longer in ${esc(l.wegordner)}.`} ${l.gefunden ? `I found another one: ${esc(l.gefunden)}. Should I use this one?` : 'Show me where it is now.'}`;
};
const ohneSpiel = () =>
  `<div class="ergebnis schlecht" style="margin-top:3rem"><p>${suchsatz()}</p><div class="ktun">${LAGE.gefunden ? '<button class="stempel klein" data-tu="dasnehmen">Use this one</button><button class="link" data-tu="ordner">Choose another folder</button>' : '<button class="stempel klein" data-tu="ordner">Find Sacred</button>'}</div></div>`;
const modsaus = immer => {
  const g = LAGE.grafik || {};
  return !LAGE.modsaus || (!immer && !LAGE.mods.some(m => m.an && !m.fest))
    ? null
    : LAGE.modsaus === 'bild'
      ? [
          'Your mods are not running',
          'There is an unknown graphics file in the game folder that does not load mods.',
          g.sacraDa && !g.sacraFehlt
            ? ['grafikwechsel:SacraAncaria', 'Switch on Sacra Ancaria']
            : g.bildDa
              ? ['grafikwechsel:SacredBild', 'Switch on SacredBild']
              : g.sacraDa
                ? ['zusacra', 'Repair Sacra Ancaria']
                : ['bildholen', 'Get SacredBild'],
        ]
      : [
          'Your mods are not running',
          'Sacred Gear is missing. That is the program that brings mods into the game.',
          ['gearholen', 'Get Sacred Gear'],
        ];
};

const standzeile = s =>
  `<li class="stand" data-tu="stand:${s.datei}" aria-selected="${s.datei === Z.datei}" role="option" tabindex="0">${s.bild ? `<img src="${s.bild}" alt="">` : `<span class="ohne">${esc(VORB(s.klasse).klasse[0])}</span>`}<h3>${esc(s.name)}</h3><span class="zahl">Level ${s.stufe}</span><p>${esc(VORB(s.klasse).klasse)}, ${s.datei === LAUF ? esc(wovon(s)) : esc(s.titel) + (s.eigen ? ' “' + esc(s.eigen) + '”' : '')}</p><small>${datum(s.zeit)}</small></li>`;
const R = {
  mods: () => {
    const da = LAGE.mods.filter(m => !m.fest),
      an = da.filter(m => m.an).length,
      aus = modsaus();
    return `<div class="zeil"><h2>Mods</h2><span class="leise zahl">${an} on, ${da.length - an} off</span></div><div class="werkzeug"><input class="suche" id="msuch" value="${esc(Z.msuch)}" placeholder="Search mods" aria-label="Search mods"></div><div class="arten">${Object.entries(
      GRUPPE,
    )
      .filter(([k]) => k === 'alle' || k === 'an' || LAGE.mods.some(m => m.g === k))
      .map(([k, n]) => wort('grp:' + k, n, Z.grp === k))
      .join(
        '',
      )}</div>${LAGE.modkaputt ? `<div class="ergebnis schlecht"><p>${esc(LAGE.modkaputt)}</p><div class="ktun"><button class="stempel klein" data-tu="modretten">Repair</button></div></div>` : aus ? `<div class="ergebnis schlecht"><p><b>${aus[0]}.</b> ${aus[1]}</p><div class="ktun"><button class="stempel klein" data-tu="${aus[2][0]}">${aus[2][1]}</button></div></div>` : ''}<ul class="liste rolle" id="modliste">${modliste()}</ul><div class="fuss"><button class="link" data-tu="wz:mods">Get new mods${LAGE.neueMods ? `, ${LAGE.neueMods} ${LAGE.neueMods === 1 ? 'update' : 'updates'}` : ''}</button><button class="link" data-tu="wz:konflikte">Check for conflicts</button>${Z.vorher && !an ? '<button class="link" data-tu="allesan">Switch on again</button>' : '<button class="link" data-tu="allesaus">All off</button>'}</div>`;
  },
  grafik: () => {
    if (Z.sacra) return sacraRechts();
    const g = LAGE.grafik;
    if (!g) return '<p class="nix leise">One moment …</p>';
    const z = (art, n, t, da) =>
        `<li class="wahlbild"><img src="bilder/grafik_${art}.webp" data-mod="grafik_${art}" alt=""><div><h3>${n}</h3><p>${t}</p></div><span class="wtun">${g.aktiv === art ? '<span class="an">On</span>' : da ? `<button class="stempel" data-tu="grafikwechsel:${art}">Switch on</button>` : art === 'SacredBild' && !g.sacraDa && !g.halb ? '<button class="stempel" data-tu="bildholen">Get</button>' : ''}${art === 'SacraAncaria' ? `<button class="${g.sacraDa ? 'link klein' : 'link'}" data-tu="sacra" id="sacraknopf">${g.lauf != null ? `Loading, ${Math.floor(g.lauf * 100)}%` : g.halb ? 'Continue' : g.sacraNeu ? `New: ${esc(g.sacraNeu)}` : g.sacraDa ? 'Manage' : 'Set up'}</button>` : ''}</span></li>`,
      w = (id, n, l, v) =>
        `<label>${n}<select data-bild="${id}">${l.map(([k, t]) => `<option value="${k}" ${String(k) === String(v) ? 'selected' : ''}>${t}</option>`).join('')}</select></label>`,
      rate = [...new Set([60, 75, 100, 120, 144, 165, 240, g.takt, g.rate].filter(x => x > 0))].sort((a, b) => a - b);
    return `<h2>Graphics</h2><ul class="liste" style="flex:none;margin-top:.4rem">${z('SacredBild', 'SacredBild', g.bildDa || (!g.sacraDa && !g.halb) ? 'The old pictures, sharp and in full screen. With mods.' : 'I can only get it once Sacra Ancaria is removed.', g.bildDa)}${z('SacraAncaria', 'Sacra Ancaria', 'A repainted world with light and shadows, 12 GB. With mods.', g.sacraDa && !g.sacraFehlt)}${z('Original', 'Original', 'As in 2004, with a fixed resolution and coarse pixels. With mods.', true)}</ul>${g.sacraFehlt && g.lauf == null ? `<div class="ergebnis schlecht" style="margin-top:.8rem"><p>${g.fremd && !g.aktiv ? 'The other graphics program replaced a file of Sacra Ancaria.' : 'Files of Sacra Ancaria are missing. Maybe the virus scanner took them.'}${g.lader ? ' You see other saves right now. Yours are still there.' : ''}</p><div class="ktun"><button class="stempel klein" data-tu="zusacra">Repair</button></div></div>` : ''}${
      g.aktiv === 'SacredBild'
        ? `<h2 style="margin-top:1.3rem;font-size:2.1rem">How it should look</h2><div class="einst">${w('aufl', 'Resolution', [['0x0', 'Automatic'], ...g.aufl.map(([b, h]) => [b + 'x' + h, `${b} × ${h}`]), ...(g.breite > 0 && g.hoehe > 0 && !g.aufl.some(([b, h]) => b === g.breite && h === g.hoehe) ? [[g.breite + 'x' + g.hoehe, `${g.breite} × ${g.hoehe} (set by hand)`]] : [])], g.breite + 'x' + g.hoehe)}${w(
            'fenster',
            'Window',
            [
              ['Automatisch', 'Automatic'],
              ['OhneRahmen', 'Borderless'],
              ['MitRahmen', 'With a border'],
              ...(g.vollbild
                ? [
                    ['Vollbild', 'Full screen'],
                    ['Gestreckt', 'Full screen, stretched'],
                  ]
                : []),
            ],
            g.fenster,
          )}${w('rate', 'Frame rate', [...rate.map(x => [x, x]), [0, 'As high as possible']], g.rate)}${w(
            'schaerfe',
            'Sharpness',
            [
              ['Point', 'Clear pixels'],
              ['Sharp', 'Sharp'],
              ['Bilinear', 'Soft'],
            ],
            g.schaerfe,
          )}${w(
            'kanten',
            'Smooth edges',
            [
              ['Off', 'Off'],
              ['Low', 'Low'],
              ['Medium', 'Medium'],
              ['High', 'High'],
            ],
            g.kanten,
          )}${w('nah', 'Zoom in', [['0.5', 'As in the game'], ['0.35', 'Closer'], ['0.25', 'Very close'], ...(['0.5', '0.35', '0.25'].includes(g.nah) ? [] : [[g.nah, 'Set by hand']])], g.nah)}<div>No screen tearing ${schalter('bild:vsync', g.vsync, 'VSync')}</div><div>Ask me first ${schalter('bild:fragen', g.fragen, 'Settings window before the start')}</div></div>`
        : ''
    }${Spielarten.wahl()}<p class="leise" style="margin-top:auto">You can only change this while Sacred is closed. Nothing is deleted.</p>`;
  },
  hilfe: () =>
    Z.sich
      ? sicherungen()
      : `<h2>Repair</h2><p class="leise" style="margin:.4rem 0 .6rem">Is your game acting up? Pick what fits best.</p>${[
          ['wz:startklar', 'Sacred does not start', 'Finds out why, fixes it and tests it.'],
          [
            'sicherungen',
            'Restore a save',
            sichert() ? 'I back up your saves every time before you play.' : 'The backup before playing is off.',
          ],
          ['wz:rettung', 'My game crashes', 'Starts Sacred out of sight and finds the mod that causes trouble.'],
          ['questhilfe', 'A quest is stuck', 'Reset it, mark it as done or start it over.'],
          [
            'bugfix',
            'Fix known bugs',
            M('ancaria-bugfix') && M('ancaria-bugfix').an
              ? 'The bugfix package is already on.'
              : 'Switches on our bugfix package.',
          ],
          ['allesaus', 'All mods off', 'To test if a mod is to blame. Your heroes stay.'],
          ['wz:hilfe', 'What happened?', 'Reads the log, explains errors and packs a report for helpers.'],
        ]
          .map(
            ([t, n, s]) =>
              `<button class="liste handlung" style="flex:none;display:grid;align-items:center;border-bottom:.08rem solid var(--linie)" data-tu="${t}"><span><b>${n}</b>${s}</span></button>`,
          )
          .join(
            '',
          )}${Handbuch.da() ? `<h3 class="abschnitt">Read up</h3>${tat('wz:handbuch', 'Handbook', 'Explains step by step how everything works.')}` : ''}`,
};
const sacraLinks = () => {
  const s = Z.sacra;
  return `<div class="foto"><img src="bilder/grafik_SacraAncaria.webp" data-mod="grafik_SacraAncaria" alt=""></div><div class="modtext"><h1>Sacra Ancaria</h1><div class="vonwem"><b>By Bardur</b><button class="link klein" data-tu="oeffnen:sacra" title="github.com/byBardur/sacra-ancaria">View on GitHub</button><span>${s.version ? `Version ${esc(s.version)}` : s.neueste ? `Latest version ${esc(s.neueste)}` : ''}</span></div><p class="t">The whole world is repainted at double resolution. There are also sun, moon and lanterns with shadows, rain, fog and snow, new menus and movies in 4K. Rules and combat values stay as they are.</p><div class="modtun">${s.lage === 'laeuft' ? '' : '<button class="link" data-tu="sacrafenster">Open the author\'s program</button>'}</div></div>`;
};
const dauer = m => (m <= 1 ? 'about a minute' : m < 60 ? `about ${m} minutes` : `about ${Math.floor(m / 60)} h ${m % 60} min`);
const sacraZahl = l =>
  [
    l.text,
    l.gesamt
      ? `${l.getan} of about ${l.gesamt}${l.tempo ? `, ${nf.format(l.tempo)} MB per second` : ''}${l.rest ? `, ${dauer(l.rest)} left` : ''}`
      : '',
  ]
    .filter(Boolean)
    .join('\n');
const sacraWissen = da =>
  `<h3>Good to know</h3><ul class="merk">${['It is still a beta. On some graphics cards it has frozen before.', 'Nobody has tested it online yet.', 'You have the choice: the world as it used to be, or with new animals and fuller towns. You switch between them on the Graphics page.', da ? 'While it is installed, SacredBild cannot be updated.' : 'Windows may warn you about the installer because it has no paid signature.'].map(x => `<li>${x}</li>`).join('')}</ul>`;
const sacraPunkte = l =>
  l.length
    ? `<ul class="punkte">${l.map(p => `<li class="${p.s}"><i></i><div><b>${esc(p.n)}</b><p>${esc(p.t)}</p></div></li>`).join('')}</ul>`
    : '';
const sacraRechts = () => {
  const s = Z.sacra,
    l = s.lauf,
    kopf = t => `<div class="zeil"><h2>${t}</h2><button class="link" data-tu="sacrazu">Back</button></div>`,
    tat = (tu, n, t) =>
      `<button class="liste handlung" style="flex:none;display:grid;align-items:center;border-bottom:.08rem solid var(--linie)" data-tu="${tu}"><span><b>${n}</b>${t}</span></button>`;
  if (s.lage === 'laeuft') {
    const weg = l.was === 'Entfernen';
    return `${kopf(weg ? 'Removing' : 'Installing')}${weg ? '' : `<p class="prozent zahl" id="sproz">${Math.floor(l.anteil * 100)} %</p><div class="lade" role="progressbar" aria-label="Progress"><i id="sbalken" style="width:${l.anteil * 100}%"></i></div>`}<p class="lagetext" id="stext">${esc(sacraZahl(l))}</p>${weg ? '' : `<p class="leise" style="margin-top:1.4rem">You can close the book or keep playing, the download goes on by itself. Only at the very end Sacred has to be closed, and the PC must stay on.</p><div class="tun"><span class="leise" style="max-width:22rem">What is already there stays. You can go on later.</span><button class="stempel" data-tu="sacrahalt">Stop</button></div>`}`;
  }
  const erg = l
      ? `<div class="ergebnis ${l.gut ? 'gut' : 'schlecht'}"><p>${esc([l.text, ...l.hinweise].join('\n'))}</p><div>${l.protokoll ? '<button class="link" data-tu="oeffnen:sacralog">View log</button>' : ''}<button class="link" data-tu="sacraok">All right</button></div></div>`
      : '',
    netz = s.netz ? `<p class="leise">${esc(s.netz)}</p>` : '';
  if (s.lage === 'hand')
    return `${kopf('Already installed by hand')}${erg}${sacraPunkte(s.punkte.filter(p => p.id === 'hand' || p.id === 'notiz'))}`;
  if (s.lage === 'da')
    return `${kopf(s.aktiv ? 'Installed and on' : 'Installed')}${erg}${sacraPunkte(s.punkte)}<div style="margin:.3rem 0 1rem">${s.fehlt ? tat('sacratun:Reparieren', 'Repair', 'Some files are missing. They will be downloaded.') : s.aktiv ? tat('grafikwechsel:SacredBild', 'Back to SacredBild', 'Sacra Ancaria stays on your PC, you can switch back any time.') : tat('grafikwechsel:SacraAncaria', 'Switch on', 'Works from the next start on.')}${s.aelter ? tat('sacratun:Aktualisieren', `Update to ${esc(s.neueste)}`, 'Only what changed is downloaded.') : ''}${s.fehlt ? '' : tat('sacratun:Reparieren', 'Check and repair', 'Reads all files and downloads what is missing or broken.')}${tat('sacratun:Entfernen', 'Remove', 'Puts the game back as it was and frees about 12 GB.')}</div><p class="leise">Light on and off in the game: ${s.gear ? 'F10, snow with Shift+F10.' : 'F11, snow with Shift+F11.'}</p>${netz}<div style="margin-top:1rem">${sacraWissen(true)}</div>`;
  const stop = s.punkte.some(p => p.s === 'stopp'),
    halb = s.lage === 'halb';
  return `${kopf(halb ? 'Half installed' : 'Will it run on your PC?')}${erg}${halb ? `<p class="lagetext">${s.entfernt ? 'Removing it did not finish.' : 'What was downloaded is still there, it goes on from that point. Until then your game runs as before.'}</p>` : ''}${sacraPunkte(s.punkte)}<div style="margin-top:.8rem">${erg ? '' : sacraWissen(false)}</div>${netz}<div class="tun">${halb ? `<button class="link" data-tu="sacratun:Entfernen">${s.entfernt ? 'Finish removing' : 'Never mind, remove it'}</button>` : `<span class="leise" style="max-width:23rem">${stop ? 'Not possible yet. The red dot above tells you why.' : 'Downloads about 12 GB. At 100 Mbit/s that takes about 18 minutes.'}</span>`}${s.entfernt ? '' : `<button class="siegel" data-tu="sacratun:Einbauen" style="${halb ? 'font-size:1.14rem;' : ''}${stop ? 'filter:grayscale(.7) brightness(.95);opacity:.75' : ''}">${halb ? 'Continue' : 'Install'}</button>`}</div>`;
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
      if (k) k.textContent = `Loading, ${Math.floor(s.lauf.anteil * 100)}%`;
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
    'Install Sacra Ancaria?',
    "First I back up your saves. Then I get the author's installer from GitHub and check that it really comes from there. It downloads the new graphics into your game folder.\n\nWindows may warn you about the program because it has no paid signature. If you trust it, click “More info” and then “Run anyway”.\n\nLater, “Remove” puts everything back as it was.",
    'Install',
  ],
  Aktualisieren: ['Get the new version?', 'Your saves are backed up first. Only what changed is downloaded.', 'Get'],
  Reparieren: [
    'Check and repair?',
    'The installer reads all 12 GB and downloads what is missing or broken. That takes a few minutes.',
    'Go',
  ],
  Entfernen: [
    'Remove Sacra Ancaria?',
    'The downloaded files are deleted and the game is as it was before. If you want it back later, you have to download everything again.\n\nYou do not need this just to switch for a while: “Switch on” next to SacredBild is enough.',
    'Remove',
  ],
};
const bildstand = () => LAGE.bild || (LAGE.grafik && LAGE.grafik.bildDa ? 'ausgeschaltet' : 'not installed');
const TRUHE = 'mods/shared-stash/stash.json',
  sichert = () => !LAGE.einst || LAGE.einst.sichern !== false;
const EIGENSTAENDE = {
  spiel:
    'This mod has its own saves. While it is on, the game shows only those, and they are not listed here in the book. They are still backed up.',
  buch: 'While it is on, you only see its own saves. Your others come back as soon as it is off.',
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
    ? `<li class="nochnicht"><h3>Not installed yet</h3></li>${l.map(m => `<li class="modz" data-tu="holzeig:${m.i}" tabindex="0"><img src="mods/${m.i}.webp" data-mod="${esc(m.i)}" alt="" loading="lazy"><div><h3>${esc(m.n)}${m.wer ? ` <small>${esc(m.wer)}</small>` : ''}</h3><p>${esc(m.k)}</p></div><button class="stempel klein" data-tu="holzeig:${m.i}">View</button></li>`).join('')}`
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
          `<li class="modz ${m.an ? '' : 'aus'}" data-tu="mod:${m.i}" tabindex="0" aria-selected="${m.i === Z.mod}"><img src="mods/${m.i}.webp" data-mod="${esc(m.i)}" alt="" loading="lazy"><div><h3>${esc(m.n)}${m.wer ? ` <small>${esc(m.wer)}</small>` : ''}</h3><p>${esc(m.t)}</p></div>${m.kaputt ? '<span class="leise">Error</span>' : m.fest ? '<span class="leise">Always on</span>' : m.an && m.fehlt.length ? '<span style="color:var(--siegel)">Not running</span>' : schalter('schalte:' + m.i, m.an, m.n)}</li>`,
      )
      .join('') + holbar(q) || '<li class="nix leise">No mod found. There are more under “Get new mods”.</li>'
  );
};
const modstaende = s => s.modstaende.map(m => (m.z === 1 ? `one save of ${m.n}` : `${m.z} saves of ${m.n}`)).join(', ');
const sicherungen = () => {
  const l = Z.sich,
    o = l.find(x => x.datei === Z.haken.datei);
  if (o)
    return `<div class="zeil"><h2>What to restore?</h2><button class="link" data-tu="sicher:">Back</button></div><p class="leise" style="margin-bottom:.5rem">Backed up: ${datum(o.zeit)}, ${esc(o.art)}${o.fremd ? `. From ${esc(o.fremd)}` : ''}</p><ul class="liste rolle" ${o.staende.length || o.truhe ? '' : 'hidden'}>${[...o.staende.map(s => [s.id || s.datei, s.held ? `${esc(s.held)}, level ${s.stufe}` : 'Cannot be read', esc(s.datei) + (s.wo ? ', ' + esc(s.wo) : '') + (s.name && !s.name.startsWith('<') ? ', “' + esc(s.name) + '”' : '')]), ...(o.truhe ? [[TRUHE, 'Shared stash', 'Back then it held something else than now. It belongs to all heroes.']] : [])].map(([d, n, t]) => `<li class="questz" style="cursor:pointer;pointer-events:auto" data-tu="haken:${d}"><div><h3>${n}</h3><p>${t}</p></div>${schalter('haken:' + d, !!Z.haken[d], n)}</li>`).join('')}</ul>${o.modstaende.length ? `<p class="leise" id="modstaende" style="margin:.5rem 0">Also included: ${esc(modstaende(o))}. The book cannot restore this, you find it in the ZIP file, in the folder “mods”. <button class="link klein" data-tu="oeffnen:sicherungen">Open folder</button></p>` : ''}${o.staende.length || o.truhe ? '<div class="tun"><span class="leise" style="max-width:20rem">Your current saves are backed up first, too.</span><button class="siegel" data-tu="zurueckholen" style="font-size:1.1rem">Restore</button></div>' : ''}`;
  const zeile = s =>
      `<li class="handlung" data-tu="sicher:${s.datei}"><span><b>${datum(s.zeit)}</b>${esc(s.art)}${s.notiz ? ', ' + esc(s.notiz) : ''}: ${esc([...[...new Set(s.staende.map(x => x.held).filter(x => x))].slice(0, 4), ...(s.modstaende.length ? [modstaende(s)] : [])].join(', '))}</span></li>`,
    hier = l.filter(s => !s.fremd),
    fremd = l.filter(s => s.fremd),
    n = Z.sichalle ? hier.length : 40,
    orte = [...new Set(fremd.map(s => s.fremd))];
  return `<div class="zeil"><h2>Backups</h2><button class="link" data-tu="sichzu">Back</button></div><ul class="liste rolle" style="margin-top:.5rem">${hier.slice(0, n).map(zeile).join('') || `<li class="nix leise">${fremd.length ? 'There is no backup for this game folder yet.' : 'No backup yet.'}</li>`}${hier.length > n ? `<li class="mehrsich"><button class="link" data-tu="sichalle">Show ${hier.length - n} older</button></li>` : ''}${
    !fremd.length
      ? ''
      : Z.sichfremd || !hier.length
        ? orte
            .map(
              x =>
                `<li class="mehrsich"><h3>From another game folder</h3><p class="leise">${esc(x)}</p></li>${fremd
                  .filter(s => s.fremd === x)
                  .map(zeile)
                  .join('')}`,
            )
            .join('')
        : `<li class="mehrsich"><button class="link" data-tu="sichfremd">Show ${fremd.length === 1 ? 'one' : fremd.length} from another game folder</button></li>`
  }</ul><div class="fuss"><button class="link" data-tu="sichern">Back up now</button><button class="link" data-tu="oeffnen:sicherungen">Open folder</button></div>`;
};

const aendertext = n =>
  n && S().laden && n === 1
    ? '<span class="leise">Ready, but not in the game yet.</span>'
    : n
      ? `<button class="link" data-tu="verwerfen">Discard ${n} ${n === 1 ? 'change' : 'changes'}</button>`
      : '<span class="leise">Nothing changed yet.</span>';
const speichern = (extra = '') => {
  const n = offen();
  return `<div class="tun">${extra || `<span id="aender">${aendertext(n)}</span>`}<button class="siegel" data-tu="speichern" ${n ? '' : 'disabled'}>${imLauf() ? 'Into the game' : 'Save'}</button></div>`;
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
  `<li><span>${n}</span><button class="pm" data-tu="plus:${k}:-1" aria-label="Lower ${n}">−</button><input class="zahl" inputmode="numeric" value="${nf.format(v)}" data-feld="${k}" aria-label="${n}"><button class="pm" data-tu="plus:${k}:1" aria-label="Raise ${n}">+</button></li>`;
const E = {
  werte: () => {
    const s = S();
    return `<div class="zwei"><div><h3>Stats</h3><ul class="werte">${zeile('Level', 'st', s.st)}${ATTR.map((n, i) => zeile(n, 'a' + i, s.a[i])).join('')}${zeile('Gold', 'gold', s.gold)}</ul></div><div><h3>Skills</h3><ul class="werte">${s.f.map(([id, v], i) => zeile(FAEH[id] || `No. ${id}`, 'f' + i, v)).join('') || '<li class="leise">None learned yet.</li>'}</ul></div></div><p class="leise" style="margin-top:.9rem">Experience follows the level. Skills go up to 255.</p>${speichern(`<button class="stempel" data-tu="op">Max out</button>`)}`;
  },
  quests: () => {
    const s = S();
    if (s.quests === undefined || s.quests === null) {
      holeQuests();
      return '<p class="nix leise">Reading the quests …</p>';
    }
    const q = Z.qsuch.trim().toLowerCase(),
      n = {};
    s.quests.forEach(x => (n[x.lage] = (n[x.lage] || 0) + 1));
    const l = s.quests.filter(x => (q ? (x.n + ' ' + x.z).toLowerCase().includes(q) : x.lage === Z.qlage));
    return `<div class="werkzeug"><input class="suche" id="qsuch" value="${esc(Z.qsuch)}" placeholder="Search quests" aria-label="Search quests"></div><div class="arten">${Object.entries(
      QLAGE,
    )
      .map(([k, t]) => wort('qlage:' + k, `${t} <span class="zahl">${n[k] || 0}</span>`, !q && Z.qlage === k))
      .join(
        '',
      )}</div><ul class="liste rolle" id="questliste">${l.slice(0, 160).map(questzeile).join('') || '<li class="nix leise">Nothing here.</li>'}</ul>${speichern()}`;
  },
  portale: () => {
    const s = S(),
      n = PORTAL.filter((p, i) => (s.por >> i) & 1).length;
    return `<div class="zeil"><h3>${n} of 13 portals open</h3><button class="link" data-tu="portale:${n < 13 ? 8191 : 0}">${n < 13 ? 'Open all' : 'Close all'}</button></div><div id="karte">${PORTAL.map((p, i) => ortspunkt(p, 'portal:' + i, (s.por >> i) & 1)).join('')}</div>${speichern()}`;
  },
};
const ortspunkt = (p, tu, an) =>
  `<button class="${NAMELINKS.has(p.n) ? 'li' : ''}" style="left:${p.x}%;top:${p.y}%;transform:translate(${NAMELINKS.has(p.n) ? 'calc(-100% + .85rem)' : '-.85rem'},-50%)" data-tu="${tu}" aria-pressed="${!!an}"><i></i><span${NAMERUECK[p.n] ? ` style="transform:translate(${NAMERUECK[p.n]})"` : ''}>${p.n}</span></button>`;
const speichernKlein = () => {
  const n = offen();
  return `<div class="tun"><button class="stempel" data-tu="op">Max out</button><button class="siegel" data-tu="speichern" ${n ? '' : 'disabled'}>${imLauf() ? 'Into the game' : 'Save'}</button></div>`;
};
const questzeile = x => {
  const s = S(),
    neu = s.q[x.nr] || (s.starten.includes(x.nr) ? 'starten' : ''),
    jetzt = neu || x.lage,
    o = x.buch
      ? [
          ['laeuft', 'Active'],
          ['erledigt', 'Done'],
          ['gescheitert', 'Failed'],
          ['neu', 'Start over'],
        ]
      : [
          [x.lage === 'erledigt' ? 'erledigt' : 'wartet', x.lage === 'erledigt' ? 'Done' : 'Not started'],
          ...(x.lage === 'erledigt'
            ? [['neu', 'Start over']]
            : [
                ['starten', 'Start on load'],
                ['erledigt', 'Done'],
              ]),
        ];
  return `<li class="questz ${neu ? 'neu' : ''}"><h3>${esc(x.n)}${x.haupt ? ' <small>Main quest</small>' : ''}</h3><select data-quest="${x.nr}" aria-label="Status of ${esc(x.n)}" style="pointer-events:auto">${o.map(([k, t]) => `<option value="${k}" ${k === jetzt ? 'selected' : ''}>${t}</option>`).join('')}</select><p>${esc(x.z)}${x.rat ? ` <span style="color:var(--siegel)">${esc(x.rat)}</span>` : ''}</p></li>`;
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
  s.textContent = LAGE.laeuft ? 'Sacred is running' : 'Play';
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
  if (weg.length) sag(`You played on. Changes here that were not saved no longer count: ${aufzaehlen(weg)}.`, true);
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
    const ja = await frage('Marked in the game', l.join('\n'), 'Do it now', 'Discard');
    await arbeite('Doing what you marked …', async () => {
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
    .sort((a, b) => (b.g === 'werkstatt') - (a.g === 'werkstatt') || a.n.localeCompare(b.n, 'en'));
const modhinweis = async r => {
  if (r.hinweis) await wahl({ titel: 'Mind your items', text: r.hinweis, knoepfe: ['All right'] });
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
    sag('Everything is at maximum. Click “Save” to keep it.');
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
    if (!(await frage('Discard changes?', 'The save then stays as it is.', 'Discard'))) return;
    Object.assign(aufnehmen(Z.datei, s.j), { quests: s.quests, laden: s.laden });
    heldAuf();
    male();
  },
  speichern: async () => {
    const w = wunsch(),
      datei = Z.datei,
      live = imLauf();
    if (!offen()) {
      sag('You have not changed anything yet.');
      return;
    }
    if (LAGE.laeuft && !live) {
      sag(
        stand().held
          ? 'Sacred is running. Close it, then you can save exported heroes.'
          : 'Sacred is running. Fetch the running game under “Overview”, then your changes count right away.',
        true,
      );
      return;
    }
    if (
      live &&
      !Z.geholt &&
      !(await frage(
        'Put the old game into Sacred?',
        `This is not the game you are playing right now. ${S().h.name}, level ${stand().stufe}, was last fetched: ${datum(stand().zeit)}. Sacred then goes on with this old game, and everything since your last save in the game is gone.\n\nYou get the running game with “Fetch the running game”.`,
        'Load the old game',
      ))
    )
      return;
    if (
      live &&
      Z.geholt &&
      Date.now() - Z.geholt > 60000 &&
      !(await frage(
        'Put it into the game?',
        `You fetched this game ${Math.max(1, Math.round((Date.now() - Z.geholt) / 6e4))} ${Math.round((Date.now() - Z.geholt) / 6e4) > 1 ? 'minutes' : 'minute'} ago. Sacred goes on from there, and what you played since then is gone.`,
        'Do it anyway',
      ))
    )
      return;
    return arbeite(live ? 'Sacred is loading your game …' : 'Saving …', async () => {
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
            'This save has changed in the meantime, probably because you played on. Nothing was saved. You now see the new state, please make your change again.',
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
            `${zahl(w) ? 'Your other changes are saved. ' : ''}${s.ort ? (s.starten.length ? 'The new place and the quest are still missing.' : 'The new place is still missing.') : 'The quest is still missing.'} ${satzzu(e)}`,
            true,
          );
          return;
        }
        if (live) s.laden = true;
      }
      if (!live) {
        heldAuf();
        male();
        sag('Saved. You find the old version under Help.');
        return;
      }
      let gut = false,
        warum = '';
      try {
        gut = await gang('laufendladen');
      } catch (e) {
        warum = /cannot save/.test(e.message) ? '' : ' ' + e.message;
      }
      if (!gut) {
        heldAuf();
        male();
        sag(
          `Your changes are ready, but Sacred has not loaded them yet.${warum || ' Close all windows in the game and click “Into the game” again.'}`,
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
      sag('Done. Sacred goes on with your changes.');
    });
  },
  start: async v => {
    if (LAGE.laeuft) {
      sag('Sacred is already running.', true);
      return;
    }
    if (wz() && wz().bleibt && (await wz().bleibt())) return;
    const s = stand(),
      direkt = v === 'direkt' && s && !s.held,
      neu = ungesp();
    if (
      neu.length &&
      !(await frage(
        'Not saved yet',
        `You changed ${aufzaehlen(neu)} but did not save. If you do not save, you play the old version.`,
        'Play anyway',
      ))
    )
      return;
    const exe = await welches();
    if (exe === null) return;
    Z.startsatz = '';
    await arbeite(sichert() ? 'Backing up your saves, Sacred is starting …' : 'Sacred is starting …', async () => {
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
          ? 'Sacred is starting. You will be in the world in a moment.'
          : exe
            ? `ReBorn HD is starting. ${Z.startsatz || 'Have fun!'}`
            : 'Sacred is starting. Have fun!',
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
    return arbeite('One moment …', async () => {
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
        r.auch.length && `${an ? 'Also switched on' : 'Also switched off'}: ${r.auch.join(', ')}`,
        r.weg.length && `Turned off for it: ${r.weg.join(', ')}`,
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
        'Install SacredBild?',
        `There are already other graphics in the game folder (${f}). SacredBild takes their place, and I keep the old file.`,
        'Install',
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
    arbeite('One moment …', async () => {
      const r = await ruf('alleszurueck', { ids: Z.vorher });
      neuMods(r);
      Z.vorher = null;
      links();
      rechts();
      sag(`Your mods are on again.${r.stuecke ? ' ' + r.stuecke : ''}`);
      await modhinweis(r);
    }),
  allesaus: async () => {
    if (
      !(await frage(
        'Switch off all mods?',
        'They stay in the game folder, and you can switch them on again any time. Your heroes and saves stay as they are.',
        'All off',
      ))
    )
      return;
    await arbeite('One moment …', async () => {
      const r = await ruf('allesaus');
      neuMods(r.mods);
      Z.vorher = r.vorher.length ? r.vorher : null;
      links();
      rechts();
      sag(r.stuecke || 'All mods are off.');
      await modhinweis(r);
    });
  },
  bugfix: async () => {
    const m = M('ancaria-bugfix');
    if (!m) {
      await TU.wz('mods', 'entdecken');
      await TU.hmod('ancaria-bugfix');
      sag('The bugfix package is not here yet. Click “Get” on the left.');
      return;
    }
    if (m.an) {
      sag('The bugfix package is already on.');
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
          'Replace the other graphics program?',
          `The game folder has a graphics file from “${g.fremd}”. I put it into the folder Ancaria-Beiseite, nothing is deleted. You can put it back under Help at “Sacred does not start”.`,
          'Switch',
        ))) ||
      !(await Spielarten.offene())
    )
      return;
    return arbeite('Changing the graphics …', async () => {
      LAGE.grafik = await ruf('grafikwechsel', { art: v, fremdweg });
      await lageNeu();
      if (Z.sacra) Z.sacra = await ruf('sacra');
      links();
      rechts();
      Spielarten.satz('Changed. You will see it at the next start.');
    });
  },
  bild: v => bildSetzen(v, !LAGE.grafik[v]),
  sacra: () =>
    arbeite('One moment …', async () => {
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
        await arbeite('Checking how much there is to download …', async () => {
          m = await ruf('sacramenge', { was });
        });
        return (
          m &&
          frage(
            f[0],
            f[1] +
              (m.gb
                ? `\n\nTo download: about ${m.gb}.${m.minuten > 2 ? ` At 100 Mbit/s that takes ${dauer(m.minuten)}.` : ''}`
                : ''),
            ...f.slice(2),
          )
        );
      })())
    )
      return;
    await arbeite(was === 'Entfernen' ? 'Getting ready …' : 'Getting and checking the installer …', async () => {
      sacraNeu(await ruf('sacratun', { was }));
    });
  },
  sacrahalt: () =>
    ruf('sacrahalt')
      .then(() => sag('Stopping …'))
      .catch(e => sag(e.message, true)),
  sacraok: () =>
    ruf('sacraok')
      .then(sacraNeu)
      .catch(e => sag(e.message, true)),
  sacrafenster: async () => {
    if (
      !(await frage(
        "Open the author's program?",
        'Sacra Ancaria has a window of its own with news, help and more settings. I get it from GitHub, check it and then open it.\n\nWindows may warn about it because it has no paid signature.',
        'Open',
      ))
    )
      return;
    await arbeite('Getting and checking it …', async () => sacraNeu(await ruf('sacrafenster')));
  },
  sicherungen: () =>
    arbeite('Reading the backups …', async () => {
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
    arbeite('Backing up …', async () => {
      Z.sich = await ruf('sichern', {});
      rechts();
      sag('Everything is backed up.');
    }),
  zurueckholen: async () => {
    const l = Object.keys(Z.haken).filter(k => k !== 'datei' && Z.haken[k]),
      kurz = x => x.split('/').pop();
    if (!l.length) {
      sag('First switch on the saves you want to restore.', true);
      return;
    }
    if (
      !(await frage(
        'Restore saves?',
        `${l.map(x => (x === TRUHE ? 'The shared stash' : kurz(x))).join(', ')} ${l.length > 1 ? 'will be' : 'will be'} replaced by the version from the backup.`,
        'Restore',
      ))
    )
      return;
    await arbeite('Restoring …', async () => {
      LAGE.staende = await ruf('zurueckholen', { datei: Z.haken.datei, staende: l });
      LAGE.zurueckoffen = null;
      for (const f of l) delete HE[kurz(f)];
      Z.sich = null;
      const f = erster(LAGE.staende.some(s => s.datei === Z.datei) ? Z.datei : kurz(l.find(x => x !== TRUHE) || ''));
      if (f) await waehle(f);
      if (Z.sich === null) male();
      sag('Restored.');
    });
  },
  werkzeug: v => ruf('werkzeug', { seite: v }).catch(e => sag(e.message, true)),
  oeffnen: v => ruf('oeffnen', { was: v }).catch(e => sag(e.message, true)),
  ordner: async () => {
    const neu = ungesp();
    if (
      neu.length &&
      !(await frage(
        'Not saved yet',
        `You changed ${aufzaehlen(neu)} but did not save. If you choose another game folder, the changes are lost.`,
        'Change anyway',
      ))
    )
      return;
    return ruf('ordner')
      .then(neuesSpiel)
      .catch(e => sag(e.message, true));
  },
  dasnehmen: () => arbeite('One moment …', async () => neuesSpiel(await ruf('ordnernehmen'))),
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
  arbeite('One moment …', async () => {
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
      sag('This quest starts the next time you load the save.');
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
  $('#laden').textContent = `The book is stuck: ${e.message}`;
  $('#laden').classList.add('fehl');
  console.error(e);
  FORM.auf().then(() => {
    window.fertig = 1;
  });
});
