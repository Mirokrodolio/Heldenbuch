'use strict';
{
  const GUETE = [
      ['Normal', ''],
      ['Magisch', 'gMagisch'],
      ['Selten', 'gSelten'],
      ['Einzigartig', 'gEinzelstueck'],
      ['Set', 'gSet'],
    ],
    guete = d => (d.q === undefined ? (d.g ? 4 : 0) : d.q);
  const abc = new Intl.Collator('de').compare;
  Object.assign(Z, {
    ordnung: { dinge: { nach: 'stark', auf: false, f: {} }, tasche: { nach: 'stark', auf: false, f: {} } },
    mehr: false,
    sets: false,
    setauf: 0,
    setnach: 'habe',
  });
  const ordnung = () => Z.ordnung[Z.t === 'tasche' ? 'tasche' : 'dinge'],
    inTasche = () => Z.t === 'tasche',
    suchwort = () => (inTasche() ? Z.tsuch : Z.such).trim().toLowerCase(),
    setsicht = () => (inTasche() ? Z.targ === 'sets' : Z.sets);

  const summe4 = (a, i = 0) => a[i] + a[i + 1] + a[i + 2] + a[i + 3],
    schadenVon = d => Math.min(summe4(d.s), summe4(d.s, 4)),
    schadenBis = d => summe4(d.s, 4),
    schutz = d => summe4(d.r),
    beidhaendig = d => !!d && d.p === 'waffe' && (d.h === undefined ? [4, 6, 8, 9, 21, 23, 24, 31].includes(d.c) : !!d.h);
  const markt = s => {
    const t = (s.f.find(x => x[0] === 21) || [0, 0])[1],
      L = s.st;
    return {
      teil: 1 / (1 + (t ? 1 / t : 10)) ** (Math.log(0.9) / Math.log(1 / 1.5)),
      grenze: 15 * L * (20 + t) + (0.4 * s.a[5] * L * L) / (L + 9),
    };
  };
  const preis = (d, m = markt(S())) => {
    const r = Math.trunc((d.w || 0) * m.teil);
    return r ? Math.trunc((r * m.grenze) / (r + m.grenze)) : 0;
  };
  window.stueckpreis = w => (S() ? preis({ w }) : w);
  const nrAn = (p, s = S()) => {
    const x = s.j.traegt[p];
    return x && x.i === s.t[p] ? x.nr : 0;
  };
  function stueckwert(typ, nr) {
    const d = D(typ),
      e = nr > 0 && S().j.eigen[nr];
    return !d || !e || (e[0] === d.w && e[1] === (d.u || 0))
      ? d
      : {
          ...d,
          w: e[0],
          u: e[1],
          l: e[2],
          s: istW(d) ? e.slice(3, 11) : d.s,
          r: istW(d) ? d.r : e.slice(11, 15),
          v: e[15],
          ei: null,
          eigen: true,
        };
  }
  const KLWORT = /^(Seraphim|Gladiator|Kampfmagier|Dunkelelf|Waldelfin|Vampirin|Zwerg|Dämonin) /,
    zeilen = d =>
      d.eigen
        ? []
        : d.z ||
          (d.x || []).map(([n, v]) => (/%$/.test(n) ? `${n.slice(0, -2)}: +${v}%` : `${n.replace('Fertigkeit ', '')}: +${v}`));
  function eigen(d) {
    if (d.ei) return d.ei;
    const m = (d.ei = new Map());
    for (const z of zeilen(d)) {
      if (/^Minimum/.test(z)) continue;
      const zahl = z.match(/([-+]?) ?(\d+(?:\.\d+)?)\s*(%?)/);
      if (!zahl) continue;
      const o = z.replace(KLWORT, ''),
        g = o.match(/^gegen (\S+)/),
        n = g
          ? 'Gegen ' + g[1]
          : /auf (Angriff|Verteidigung)$/.test(o)
            ? o.match(/(Angriff|Verteidigung)$/)[1]
            : o.includes(':')
              ? o.split(':')[0].trim()
              : o.replace(/^[-+]? ?[\d.]+\s*%?\s*/, '').trim(),
        w = +zahl[2] * (zahl[1] === '-' ? -1 : 1);
      if (n && (!m.has(n) || Math.abs(m.get(n)[0]) < Math.abs(w))) m.set(n, [w, zahl[3]]);
    }
    return m;
  }
  const OFT = [
    'Angriffstempo',
    'Geschwindigkeit',
    'Auf alle Fertigkeiten',
    'Auf alle Special Moves',
    'Auf alle Magiesprüche',
    'Kritische Treffer landen',
    'Pro Schlag Gegner Leben absaugen',
    'Besondere Gegenstände finden',
    'Erfahrung von Gegnern',
    'Regeneration Special Move',
    'Regeneration Zauber',
    'Auf alle Resistenzen',
  ];

  const IN = {
    quest: d => d.a === 'quest',
    rune: d => d.a === 'rune',
    schmuck: d => d.p === 'ring' || d.p === 'amulett',
    waffe: d => d.p === 'waffe',
    ruest: d => !['sonst', 'ring', 'amulett', 'waffe'].includes(d.p),
  };
  const ruestarten = [
    ['kopf', 'Helme'],
    ['brust', 'Rüstungen'],
    ['schultern', 'Schultern'],
    ['arme', 'Arme'],
    ['haende', 'Handschuhe'],
    ['guertel', 'Gürtel'],
    ['beine', 'Beine'],
    ['fuesse', 'Stiefel'],
    ['schild', 'Schilde'],
    ['fluegel', 'Flügel'],
    ['schultern2', 'Kanonen'],
  ];
  function moeglich() {
    const w = inTasche() ? (suchwort() ? '' : Z.targ) : Z.platz,
      lose = ['quest', 'rune'].includes(w),
      l = lose
        ? [
            ['name', 'Name'],
            ['preis', 'Preis'],
          ]
        : [
            ['stark', w === 'waffe' ? 'Schaden' : w ? 'Schutz' : 'Schaden, Schutz'],
            ['preis', 'Preis'],
            ['stufe', 'Stufe'],
            ['name', 'Name'],
            ['set', 'Set'],
          ];
    if (ordnung().f.eig) l.unshift(['eig', ordnung().f.eig]);
    return l;
  }
  const nachWas = () => {
    const l = moeglich(),
      n = ordnung().nach;
    return l.some(x => x[0] === n) ? n : l[0][0];
  };
  function passend(ohne) {
    const s = S(),
      ta = inTasche(),
      q = suchwort(),
      f = { ...ordnung().f, [ohne]: undefined },
      bit = f.kl === 'alle' ? 0 : +f.kl || s.h.bit,
      arten =
        !ta && Z.platz === 'waffe' && Z.art >= 0
          ? ARTW[Z.art][1]
          : ta && !q && Z.targ === 'waffe' && f.art !== undefined
            ? ARTW[+f.art][1]
            : null,
      t = ta ? 0 : s.t[Z.platz];
    return Daten.alle.filter(
      d =>
        (ta ? d.n && d.a !== 'weg' && (q || IN[Z.targ](d)) : d.p === Z.platz) &&
        (!bit || d.k & bit || (d.i === t && !f.kl)) &&
        (!arten || arten.includes(d.c)) &&
        (!(ta && !q && Z.targ === 'ruest' && f.art) || d.p === f.art) &&
        (f.q === undefined || guete(d) === +f.q) &&
        (!f.ab || d.u <= s.st) &&
        (f.el === undefined || (istW(d) ? d.s[4 + +f.el] : d.r[+f.el]) > 0) &&
        (f.e === undefined || (d.e || 0) >= +f.e) &&
        (!f.eig || eigen(d).has(f.eig)) &&
        (!q || (dname(d) + ' ' + d.g).toLowerCase().includes(q)),
    );
  }
  function liste() {
    const n = nachWas(),
      r = ordnung().auf ? 1 : -1,
      m = markt(S()),
      e = ordnung().f.eig,
      wert = {
        stark: d => (istW(d) ? schadenBis(d) + schadenVon(d) / 1e5 : schutz(d) + d.v / 1e5),
        preis: d => d.w || 0,
        stufe: d => d.u + d.l / 1e3,
        eig: d => (eigen(d).get(e) || [0])[0],
      }[n],
      l = passend();
    if (wert) {
      const w = new Map(l.map(d => [d, wert(d)]));
      return l.sort((x, y) => r * (w.get(x) - w.get(y)) || abc(dname(x), dname(y)));
    }
    if (n === 'set') return l.sort((x, y) => !x.g - !y.g || r * -abc(x.g, y.g) || abc(dname(x), dname(y)));
    return l.sort((x, y) => -r * abc(dname(x), dname(y)));
  }
  function schild(d, n, m) {
    if (n === 'stark') {
      const v = schadenVon(d),
        b = schadenBis(d);
      return istW(d) ? (v === b ? nf.format(b) : `${nf.format(v)}–${nf.format(b)}`) : schutz(d) ? nf.format(schutz(d)) : '–';
    }
    if (n === 'preis') return d.w ? nf.format(preis(d, m)) : '–';
    if (n === 'stufe') return `ab ${d.u || 1}`;
    if (n === 'eig') {
      const [w, p] = eigen(d).get(ordnung().f.eig) || [0, ''];
      return `${w > 0 ? '+' : ''}${nf.format(w)}${p ? '\u202f%' : ''}`;
    }
    return n === 'set' ? d.g || 'Kein Set' : dname(d);
  }

  let akt = [];
  function lager(neu) {
    const r = $('#lager');
    if (!r) return;
    if (neu) {
      akt = liste();
      r.scrollTop = 0;
      const a = $('#anzahl');
      if (a) a.textContent = `${nf.format(akt.length)} Stück`;
      const c = $('#marken');
      if (c) c.innerHTML = marken();
    }
    const em = parseFloat(getComputedStyle(document.documentElement).fontSize),
      n = nachWas(),
      lang = n === 'name' || n === 'set',
      g = 5.45 * em,
      hoch = (lang ? 7.7 : 6.6) * em,
      sp = 7,
      z0 = Math.max(0, Math.floor(r.scrollTop / hoch) - 1),
      z1 = Math.ceil((r.scrollTop + r.clientHeight) / hoch) + 1,
      ta = inTasche(),
      t = ta ? null : S().t[Z.platz],
      m = markt(S()),
      i = r.firstElementChild;
    i.style.height = Math.ceil(akt.length / sp) * hoch + 'px';
    i.innerHTML = akt.length
      ? akt
          .slice(z0 * sp, z1 * sp)
          .map((d, k) => {
            k += z0 * sp;
            return `<div class="stueck ${lang ? 'lang' : ''}" style="left:${(k % sp) * g}px;top:${Math.floor(k / sp) * hoch}px"><button class="fach ${d.g ? 'set' : ''}" data-tu="${ta ? 'hinein' : 'nimm'}:${d.i}" data-i="${d.i}" aria-pressed="${d.i === t}" aria-label="${esc(dname(d))}">${bild(d)}</button><span class="zahl">${esc(schild(d, n, m))}</span></div>`;
          })
          .join('')
      : `<p class="nix leise">Nichts gefunden. ${ordnung().f.kl ? '' : '<button class="link" data-tu="ffilter:kl:alle">Bei allen Klassen suchen</button>'}</p>`;
  }

  const feld = (id, l) => {
    const v = ordnung().f[id];
    return `<select data-filter="${id}" class="${v === undefined ? '' : 'an'}" aria-label="${esc(l[0][1])}">${l.map(([k, n], i) => `<option value="${i ? k : ''}" ${i && String(k) === String(v) ? 'selected' : ''}>${esc(n)}</option>`).join('')}</select>`;
  };
  const klassenwahl = () => [
      ['', 'Für ' + S().h.klasse],
      ['alle', 'Alle Klassen'],
      ...Daten.helden.filter(h => h.bit !== S().h.bit).map(h => [h.bit, 'Für ' + h.klasse]),
    ],
    ELW = [
      [0, 'Körper'],
      [1, 'Feuer'],
      [2, 'Magie'],
      [3, 'Gift'],
    ];
  function eigwahl() {
    const n = new Map();
    for (const d of passend('eig')) for (const k of eigen(d).keys()) n.set(k, (n.get(k) || 0) + 1);
    const v = ordnung().f.eig;
    if (v && !n.has(v)) n.set(v, 0);
    const o = k => `<option value="${esc(k)}" ${k === v ? 'selected' : ''}>${esc(k)} (${n.get(k)})</option>`,
      oft = OFT.filter(k => n.has(k)),
      rest = [...n.keys()].filter(k => !oft.includes(k)).sort(abc);
    return `<select data-filter="eig" class="${v ? 'an' : ''}" aria-label="Eigenschaft"><option value="">Eigenschaft</option>${oft.length ? `<optgroup label="Oft gesucht">${oft.map(o).join('')}</optgroup>` : ''}<optgroup label="Alle">${rest.map(o).join('')}</optgroup></select>`;
  }
  function leiste() {
    const ta = inTasche(),
      sets = setsicht(),
      o = ordnung(),
      n = nachWas(),
      l = sets
        ? [
            ['habe', 'Was du schon hast'],
            ['stufe', 'Stufe'],
            ['name', 'Name'],
          ]
        : moeglich(),
      abcs = ['name', 'set'].includes(n),
      lose = ta && !suchwort() && ['quest', 'rune'].includes(Z.targ),
      rei = `<select data-ordnen="1" aria-label="Sortieren nach">${l.map(([k, t]) => `<option value="${k}" ${k === (sets ? Z.setnach : n) ? 'selected' : ''}>${esc(t)}</option>`).join('')}</select>`;
    return (
      `<div class="werkzeug"><input class="suche" id="${ta ? 'tsuch' : 'such'}" value="${esc(ta ? Z.tsuch : Z.such)}" placeholder="${sets ? 'Set oder Teil suchen' : ta ? 'In allen Sachen suchen' : 'Name oder Set suchen'}" aria-label="Suchen"><label class="sortiert">Sortiert nach ${rei}</label>${sets ? '' : `<button class="link klein" data-tu="umdrehen">${abcs ? (o.auf ? 'Z bis A' : 'A bis Z') : o.auf ? 'Kleinste zuerst' : 'Größte zuerst'}</button>`}</div>` +
      `<div class="filterz">${sets || lose ? '' : feld('q', [['', 'Seltenheit'], ...GUETE.map((g, i) => [i, g[0]])])}${feld('kl', klassenwahl())}<button class="wort haken" data-tu="ffilter:ab:1" aria-pressed="${!!o.f.ab}">Bis Stufe ${S().st}</button>${sets || lose ? '' : `<button class="link klein" data-tu="fmehr">${Z.mehr ? 'Weniger Filter' : 'Mehr Filter'}</button>`}</div>` +
      (Z.mehr && !sets && !lose
        ? `<div class="filterz">${feld('el', [['', 'Element'], ...ELW])}${eigwahl()}${feld('e', [
            ['', 'Steckplätze'],
            [1, 'Ab 1 Steckplatz'],
            [2, 'Ab 2 Steckplätzen'],
            [3, 'Ab 3 Steckplätzen'],
            [4, 'Ab 4 Steckplätzen'],
          ])}${ta && !suchwort() && Z.targ === 'waffe' ? feld('art', [['', 'Waffenart'], ...ARTW.map((a, i) => [i, a[0]])]) : ta && !suchwort() && Z.targ === 'ruest' ? feld('art', [['', 'Rüstungsart'], ...ruestarten]) : ''}</div>`
        : '')
    );
  }
  function marken() {
    const f = ordnung().f,
      kl = Daten.helden.find(h => h.bit === +f.kl),
      l = [
        f.q !== undefined && ['q', GUETE[f.q][0]],
        f.kl && ['kl', kl ? 'Für ' + kl.klasse : 'Alle Klassen'],
        f.ab && ['ab', 'Bis Stufe ' + S().st],
        f.el !== undefined && [
          'el',
          ((Z.platz === 'waffe' && !inTasche()) || (Z.targ === 'waffe' && inTasche()) ? 'Schaden: ' : 'Schutz: ') + ELW[f.el][1],
        ],
        f.eig && ['eig', f.eig],
        f.e !== undefined && ['e', `Ab ${f.e} ${+f.e === 1 ? 'Steckplatz' : 'Steckplätzen'}`],
        f.art !== undefined && [
          'art',
          Z.targ === 'waffe' ? (ARTW[f.art] || [''])[0] : (ruestarten.find(a => a[0] === f.art) || ['', ''])[1],
        ],
      ].filter(x => x && x[1] && !(setsicht() && !['kl', 'ab'].includes(x[0])));
    return (
      l.map(([k, n]) => `<button class="marke" data-tu="fweg:${k}" title="Filter wegnehmen">${esc(n)}<i></i></button>`).join('') +
      (l.length > 1 ? '<button class="marke alle" data-tu="fweg:alle">Alle weg</button>' : '')
    );
  }

  const nurFuer = d =>
    d.k & S().h.bit
      ? ''
      : 'eigentlich für ' +
        (Daten.helden
          .filter(h => d.k & h.bit)
          .map(h => h.klasse)
          .join(', ') || 'Gegner');
  function zettel(d, voll = true) {
    const w = istW(d),
      a = w ? d.s : d.r,
      art = [
        d.g ? '' : GUETE[guete(d)][0] === 'Normal' ? '' : GUETE[guete(d)][0],
        CAT[d.c] || (d.a === 'rune' ? 'Rune' : ''),
        beidhaendig(d) ? 'beidhändig' : '',
      ]
        .filter(x => x && x !== dname(d))
        .join(', '),
      teile = EL.map((x, i) =>
        (w ? d.s[4 + i] : a[i])
          ? `${x[1]} ${w ? (d.s[i] === d.s[4 + i] ? d.s[i] : `${Math.min(d.s[i], d.s[4 + i])}–${d.s[4 + i]}`) : a[i]}`
          : '',
      ).filter(x => x),
      z = zeilen(d),
      rang = (n, t, u = '') => `<li><span>${n}</span><b class="zahl">${t}</b>${u ? `<small>${u}</small>` : ''}</li>`;
    return `<h3 class="${GUETE[guete(d)][1]}">${esc(dname(d))}</h3><p class="leise">${[art, d.g && `Set „${esc(d.g)}“`, nurFuer(d)].filter(x => x).join(', ')}</p><ul>${w ? rang('Schaden', schild(d, 'stark'), teile.length > 1 || !d.s[4] ? teile.join(', ') : '') : schutz(d) ? rang('Schutz', nf.format(schutz(d)), teile.length > 1 ? teile.join(', ') : '') : ''}${d.p === 'sonst' ? '' : rang('Ab Stufe', d.u || 1)}${d.w ? rang('Preis im Spiel', nf.format(preis(d)), 'Grundwert ' + nf.format(d.w)) : ''}${d.e ? rang('Steckplätze', d.e) : ''}</ul>${d.eigen ? '<p class="leise">Dein Stück hat eigene Werte. Seine Boni zeigt dir das Spiel.</p>' : ''}${voll && z.length ? `<ol>${z.map(x => `<li>${esc(x)}</li>`).join('')}</ol>` : ''}`;
  }
  {
    const k = document.createElement('div');
    k.id = 'zettel';
    document.body.append(k);
    let an = null;
    const weg = () => {
      an = null;
      k.classList.remove('da');
    };
    document.addEventListener('pointerover', e => {
      const b = e.target.closest && e.target.closest('[data-i]');
      if (b === an) return;
      if (!b || !S() || !D(+b.dataset.i)) return weg();
      an = b;
      k.innerHTML = zettel(stueckwert(+b.dataset.i, +b.dataset.n || 0));
      k.classList.add('da');
      const r = b.getBoundingClientRect(),
        z = k.getBoundingClientRect(),
        x = r.right + 12 + z.width < innerWidth ? r.right + 12 : r.left - 12 - z.width;
      k.style.left = Math.max(8, x) + 'px';
      k.style.top = Math.max(8, Math.min(innerHeight - z.height - 8, r.top - 10)) + 'px';
    });
    document.addEventListener('pointerleave', weg);
    document.addEventListener('scroll', weg, true);
    document.addEventListener('click', () =>
      setTimeout(() => {
        if (an && !an.isConnected) weg();
      }, 30),
    );
    window.zettelWeg = weg;
  }

  function ding() {
    const i = S().t[Z.platz],
      d = i && stueckwert(i, nrAn(Z.platz));
    if (!i)
      return `<div class="ding"><h3>${Zp(Z.platz)}: leer</h3><p class="leise">Klick oben auf etwas, um es anzuziehen.</p></div>`;
    if (!d)
      return `<div class="ding"><h3>Unbekanntes Stück</h3><p class="leise">Nummer ${i}, wohl aus einem Mod. Es bleibt, wie es ist.</p></div>`;
    const e = el(d);
    return `<div class="ding"><h3 data-i="${i}" data-n="${nrAn(Z.platz)}">${esc(dname(d))}</h3><p>${[d.g ? `<span class="set">Set „${esc(d.g)}“</span>` : CAT[d.c] !== dname(d) ? CAT[d.c] : 'Trägt dein Held', d.u > 1 ? 'ab Stufe ' + d.u : '', nurFuer(d), d.w ? `Preis ${nf.format(preis(d))}` : '', ...zeilen(d).map(esc)].filter(x => x).join(', ')}</p><div class="el">${EL.map(
      (x, i) => {
        const w = pos(e[i]);
        return `<label class="${e[i] ? '' : 'null'}" title="${istW(d) ? 'Schaden' : 'Schutz'}: ${x[1]}"><i style="--b:var(--${x[0]})"></i><span class="schieber" style="--w:${w}%;--n:${w / 100};--f:${x[3]}"><input type="range" min="0" max="100" step=".5" value="${w}" data-el="${i}" aria-label="${istW(d) ? 'Schaden' : 'Schutz'} ${x[1]}"></span><b class="zahl">${nf.format(e[i])}</b></label>`;
      },
    ).join('')}</div></div>`;
  }

  function abgelegt(s) {
    const alt = p => (s.j.traegt[p] ? s.j.traegt[p].i : 0),
      p = Object.keys(PLATZN).filter(x => (s.t[x] || 0) !== alt(x));
    return [...p.filter(x => !s.t[x]), ...p.filter(x => s.t[x])].filter(alt).map(x => [x, alt(x)]);
  }
  function tasche(s = S()) {
    const l = s.j.rucksack.filter(x => !s.weg.includes(x[0])).map(([nr, typ, x, y, b, h]) => ({ nr, typ, x, y, b, h })),
      voll = Array.from({ length: 8 }, () => Array(20).fill(0)),
      setz = o => {
        for (let j = 0; j < o.h; j++) for (let i = 0; i < o.b; i++) if (voll[o.y + j]) voll[o.y + j][o.x + i] = 1;
      };
    l.forEach(setz);
    s.voll = 0;
    const rein = (nr, typ, mehr) => {
      const [b, h] = (D(typ) || {}).f || [2, 2];
      for (let y = 0; y + h <= 8; y++)
        for (let x = 0; x + b <= 20; x++) {
          let frei = true;
          for (let j = 0; j < h && frei; j++) for (let i = 0; i < b && frei; i++) if (voll[y + j][x + i]) frei = false;
          if (frei) {
            const o = { nr, typ, x, y, b, h, neu: true, ...mehr };
            setz(o);
            l.push(o);
            return;
          }
        }
      s.voll++;
    };
    abgelegt(s).forEach(([p, typ], n) => rein(-1001 - n, typ, { von: p, war: s.j.traegt[p].nr }));
    s.dazu.forEach((typ, n) => rein(-1 - n, typ));
    return l;
  }
  const KEINPLATZ = 'Im Rucksack ist dafür kein Platz mehr. Nimm dort erst etwas heraus.';
  function probiere(tu) {
    const s = S(),
      t = { ...s.t },
      d = [...s.dazu];
    tasche(s);
    const war = s.voll;
    tu(s);
    tasche(s);
    if (s.voll <= war) return 0;
    const zuviel = s.voll - war;
    s.t = t;
    s.dazu = d;
    tasche(s);
    return zuviel;
  }
  function anlegen(s, p, i) {
    s.t[p] = i;
    if (p === 'waffe' && i && beidhaendig(D(i)) && s.t.schild) {
      const zwei = alsWaffe('schild', s.t.schild);
      s.t.schild = 0;
      return zwei
        ? 'Die Waffe braucht beide Hände, die zweite Waffe kommt in den Rucksack.'
        : 'Die Waffe braucht beide Hände, der Schild kommt in den Rucksack.';
    }
    if (p === 'schild' && i && beidhaendig(D(s.t.waffe))) {
      s.t.waffe = 0;
      return 'Die alte Waffe braucht beide Hände, sie kommt in den Rucksack.';
    }
    return '';
  }

  const setteile = w => w.t.map((t, i) => ({ i: t, d: D(t), n: w.tn[i] })),
    setklassen = w =>
      w.t
        .map(D)
        .filter(x => x)
        .reduce((k, d) => k & d.k, 255),
    setstufe = w =>
      Math.max(
        1,
        ...w.t
          .map(D)
          .filter(x => x)
          .map(d => d.u || 1),
      );
  function sethabe(w, s = S(), l = tasche(s)) {
    const an = new Set([...Object.values(s.t), ...s.j.schmuck]),
      drin = new Set(l.map(x => x.typ));
    return { an: w.t.filter(t => an.has(t)), drin: w.t.filter(t => !an.has(t) && drin.has(t)) };
  }
  function setliste() {
    const f = ordnung().f,
      s = S(),
      q = suchwort(),
      bit = f.kl === 'alle' ? 0 : +f.kl || s.h.bit,
      l = tasche(s),
      h = new Map(Daten.sets.map(w => [w, sethabe(w, s, l)])),
      n = w => h.get(w).an.length * 100 + h.get(w).drin.length;
    return Daten.sets
      .filter(
        w =>
          (!bit || setklassen(w) & bit) &&
          (!f.ab || setstufe(w) <= s.st) &&
          (!q || [w.n, ...w.tn].join(' ').toLowerCase().includes(q)),
      )
      .sort(
        (x, y) => (Z.setnach === 'habe' ? n(y) - n(x) : Z.setnach === 'stufe' ? setstufe(x) - setstufe(y) : 0) || abc(x.n, y.n),
      )
      .map(w => [w, h.get(w)]);
  }
  function setseite() {
    if (!Daten.sets.length) return '<p class="nix leise">Zu den Sets fehlen hier die Daten.</p>';
    const l = setliste(),
      s = S(),
      ta = inTasche();
    if (Z.setauf !== -1 && !l.some(([w]) => w.nr === Z.setauf)) Z.setauf = l.length ? l[0][0].nr : 0;
    return `<ul class="liste rolle sets">${
      l
        .map(([w, h]) => {
          const auf = w.nr === Z.setauf,
            k = setklassen(w),
            kl = Daten.helden.filter(x => k & x.bit),
            da =
              [h.an.length && `${h.an.length} von ${w.t.length} trägst du`, h.drin.length && `${h.drin.length} im Rucksack`]
                .filter(x => x)
                .join(', ') || `${w.t.length} Teile`;
          return `<li class="setz ${auf ? 'offen' : ''}"><button class="setkopf" data-tu="setauf:${w.nr}"><h3>${esc(w.n)}</h3><p>${kl.length > 7 ? 'Alle Klassen' : kl.map(x => x.klasse).join(', ') || 'Für keine Klasse'}, ab Stufe ${setstufe(w)}</p><small class="${h.an.length ? 'da' : ''}">${da}</small></button><div class="setteile">${setteile(
            w,
          )
            .map(
              x =>
                `<button class="fach ${h.an.includes(x.i) ? 'traegt' : h.drin.includes(x.i) ? 'drin' : ''}" ${x.d ? `data-i="${x.i}" data-tu="setteil:${x.i}"` : `disabled title="${esc(x.n)}: davon gibt es hier kein Bild"`} aria-label="${esc(x.n)}">${x.d ? bild(x.d) : '<span class="ohne">?</span>'}</button>`,
            )
            .join(
              '',
            )}</div>${auf ? `<div class="setmehr"><ul>${w.b.map(([n, z]) => `<li class="${h.an.length >= n ? 'da' : ''}"><b class="zahl">${n === w.t.length ? `Alle ${n} Teile` : `Ab ${n} Teilen`}</b><span>${z.map(esc).join(', ')}</span></li>`).join('') || '<li><span class="leise">Dieses Set hat keinen eigenen Bonus.</span></li>'}</ul><div class="ktun">${ta ? '' : `<button class="stempel klein" data-tu="setan:${w.nr}" ${w.t.some(t => D(t) && PLATZN[D(t).p]) ? '' : 'disabled'}>Ganzes Set anziehen</button>`}<button class="${ta ? 'stempel klein' : 'link'}" data-tu="setrein:${w.nr}">In den Rucksack legen</button></div></div>` : ''}</li>`;
        })
        .join('') ||
      `<li class="nix leise">Kein Set gefunden. ${ordnung().f.kl ? '' : '<button class="link" data-tu="ffilter:kl:alle">Bei allen Klassen suchen</button>'}</li>`
    }${l.length ? '<li class="setfuss leise">Die Boni gelten für Bronze. Auf höheren Schwierigkeiten sind viele davon größer.</li>' : ''}</ul>`;
  }

  const taschenreihe = () =>
    `<div class="arten">${[...TASCHE, ['sets', 'Sets']].map(([k, n]) => wort('targ:' + k, n, Z.targ === k && (k === 'sets' || !suchwort()))).join('')}</div>`;
  const fuss = () => `<div class="unten"><div id="ding">${ding()}</div>${speichernKlein()}</div>`;
  Object.assign(E, {
    dinge: () =>
      `<div class="zeil sicht"><h3>${Z.sets ? 'Sets' : Zp(Z.platz)}</h3><span class="leise" id="anzahl"></span><div class="arten">${wort('sicht:0', 'Einzelne Teile', !Z.sets)}${wort('sicht:1', 'Sets', Z.sets)}</div></div>${leiste()}<div id="marken">${marken()}</div>${
        Z.sets
          ? setseite() + speichern()
          : `${
              Z.platz === 'waffe'
                ? `<div class="sorten">${wort('art:-1', 'Alle', Z.art < 0)}${ARTW.map(([n, c], i) => {
                    const l = Daten.alle
                      .filter(d => d.p === 'waffe' && c.includes(d.c) && d.k & S().h.bit)
                      .sort((x, y) => schadenBis(y) - schadenBis(x));
                    return l.length
                      ? `<button class="fach" data-tu="art:${i}" aria-pressed="${Z.art === i}" aria-label="${n}" title="${n}">${bild(l[Math.min(l.length - 1, l.length >> 2)])}</button>`
                      : '';
                  }).join('')}</div>`
                : ''
            }<div id="lager" class="rolle"><div></div></div>${fuss()}`
      }`,
    tasche: () =>
      `${taschenreihe()}${leiste()}<div id="marken">${marken()}</div>${setsicht() ? '' : '<div class="zeil sicht"><h3>Hineinlegen</h3><span class="leise" id="anzahl"></span></div>'}${setsicht() ? setseite() : '<div id="lager" class="rolle"><div></div></div>'}${speichern()}`,
  });
  function taschenseite() {
    const l = tasche(),
      i = l.find(x => x.nr === Z.stueck),
      d = i && D(i.typ),
      dw = x => stueckwert(x.typ, x.war || x.nr),
      belegt = l.reduce((n, x) => n + x.b * x.h, 0),
      arten = new Map(),
      m = markt(S());
    for (const x of l) {
      const w = dw(x),
        k = x.typ + ' ' + (w ? w.w + ' ' + w.u : ''),
        a = arten.get(k);
      a ? a.push(x) : arten.set(k, [x]);
    }
    const reihen = [...arten.values()].sort((a, b) => (dw(b[0]) || {}).w - (dw(a[0]) || {}).w || 0);
    return (
      kopf() +
      `<div class="taschseite"><div id="tasche">${l.map(x => `<button class="${x.neu ? 'neu' : ''}" data-tu="stueck:${x.nr}" data-i="${x.typ}" data-n="${x.war || x.nr}" aria-pressed="${x.nr === Z.stueck}" aria-label="${esc(dname(D(x.typ)))}" style="left:${x.x * 1.82}rem;top:${x.y * 1.82}rem;width:${x.b * 1.82}rem;height:${x.h * 1.82}rem">${bild(D(x.typ))}</button>`).join('')}</div>
    <div class="zeil"><h3>${i ? esc(dname(d)) : l.length === 1 ? '1 Sache im Rucksack' : l.length + ' Sachen im Rucksack'}</h3>${i ? `<button class="stempel klein" data-tu="wegwerfen">${i.von ? 'Wieder anziehen' : i.neu ? 'Doch nicht' : 'Herausnehmen'}</button>` : `<span class="leise zahl">${belegt} von 160 Feldern belegt</span>`}</div>${i ? `<p class="leise">${i.von ? 'Trägt dein Held noch. Wandert beim Speichern hierher.' : i.neu ? 'Kommt beim Speichern dazu.' : 'Liegt in deinem Spielstand.'}</p>` : ''}
    <ul class="liste rolle inhalt">${
      reihen
        .map(a => {
          const x = a[0],
            e = dw(x),
            an = a.some(y => y.nr === Z.stueck);
          return `<li><button class="inh" data-tu="stueck:${an ? Z.stueck : x.nr}" data-i="${x.typ}" data-n="${x.war || x.nr}" aria-pressed="${an}"><span class="sbild">${bild(e)}</span><b>${a.length > 1 ? a.length + ' × ' : ''}${esc(dname(e))}</b><small>${a.some(y => y.neu) ? 'neu' : ''}</small><span class="zahl">${e && e.w ? 'Preis ' + nf.format(preis(e, m)) : ''}</span></button></li>`;
        })
        .join('') || '<li class="nix leise">Er ist leer. Rechts suchst du dir etwas aus.</li>'
    }</ul></div>`
    );
  }

  const unten = () => {
      const u = $('.unten');
      if (u) u.innerHTML = `<div id="ding">${ding()}</div>${speichernKlein()}`;
    },
    nachAnziehen = hau => {
      B.anziehen(S().t);
      B.gluehen(leucht());
      if (hau) pose('angriff', true);
    },
    neuListe = () => {
      rechts();
      if (inTasche()) links();
    };
  Object.assign(TU, {
    sicht: v => {
      Z.sets = v === '1';
      rechts();
    },
    targ: v => {
      Z.targ = v;
      Z.tsuch = '';
      delete ordnung().f.art;
      rechts();
    },
    umdrehen: () => {
      ordnung().auf = !ordnung().auf;
      rechts();
    },
    fmehr: () => {
      Z.mehr = !Z.mehr;
      rechts();
    },
    art: v => {
      Z.art = +v;
      rechts();
    },
    ffilter: (k, v) => {
      const f = ordnung().f;
      if (k === 'ab' ? f.ab : f[k] === v) delete f[k];
      else f[k] = v;
      rechts();
    },
    fweg: k => {
      const o = ordnung();
      if (k === 'alle') o.f = {};
      else delete o.f[k];
      rechts();
    },
    nimm: v => {
      const i = +v,
        p = Z.platz;
      let t = '';
      if (
        probiere(s => {
          t = anlegen(s, p, s.t[p] === i ? 0 : i);
        })
      )
        return sag(KEINPLATZ, true);
      nachAnziehen(p === 'waffe');
      links();
      lager();
      unten();
      if (t) sag(t);
    },
    hinein: v => {
      if (probiere(s => s.dazu.push(+v))) return sag(KEINPLATZ, true);
      const o = $('#lager'),
        y = o ? o.scrollTop : 0;
      rechts();
      links();
      if ($('#lager')) {
        $('#lager').scrollTop = y;
        lager();
      }
      sag(`${dname(D(+v))} liegt im Rucksack. Mit Speichern kommt es in deinen Spielstand.`);
    },
    stueck: v => {
      Z.stueck = Z.stueck === +v ? null : +v;
      links();
    },
    wegwerfen: () => {
      const s = S(),
        n = Z.stueck,
        x = tasche(s).find(o => o.nr === n);
      Z.stueck = null;
      if (x && x.von) {
        anlegen(s, x.von, x.typ);
        nachAnziehen();
      } else if (n < 0) s.dazu.splice(-1 - n, 1);
      else s.weg.push(n);
      links();
      rechts();
    },
    setauf: v => {
      Z.setauf = Z.setauf === +v ? -1 : +v;
      rechts();
      const e = $('.setz.offen');
      if (e) e.scrollIntoView({ block: 'nearest' });
    },
    setteil: v => {
      const d = D(+v);
      if (inTasche() || !PLATZN[d.p]) return TU.hinein(v);
      Z.platz = d.p;
      const s = S();
      if (s.t[d.p] === d.i) return sag(`${dname(d)} trägst du schon.`);
      let t = '';
      if (
        probiere(x => {
          t = anlegen(x, d.p, d.i);
        })
      )
        return sag(KEINPLATZ, true);
      nachAnziehen(d.p === 'waffe');
      links();
      rechts();
      sag(t || `${dname(d)} angezogen.`);
    },
    setan: v => {
      const w = Daten.sets.find(x => x.nr === +v),
        rest = [],
        an = [];
      let ohne = 0;
      const zuviel = probiere(s => {
        const hat = new Set([...Object.values(s.t), ...s.j.schmuck, ...tasche(s).map(x => x.typ)]),
          fest = new Set(
            w.t
              .map(D)
              .filter(d => d && s.t[d.p] === d.i)
              .map(d => d.p),
          );
        for (const { i, d } of setteile(w)) {
          if (!d) {
            ohne++;
            continue;
          }
          if (s.t[d.p] === i) continue;
          if (!PLATZN[d.p] || fest.has(d.p) || (d.p === 'schild' && fest.has('waffe') && beidhaendig(D(s.t.waffe)))) {
            if (!hat.has(i)) {
              s.dazu.push(i);
              rest.push(d);
            }
            continue;
          }
          anlegen(s, d.p, i);
          fest.add(d.p);
          an.push(d);
        }
      });
      if (zuviel)
        return sag(
          `Im Rucksack fehlt Platz für ${zuviel} ${zuviel === 1 ? 'Stück' : 'Stücke'}. Was du jetzt trägst, muss dort hinein. Nimm erst etwas heraus.`,
          true,
        );
      if (!an.length && !rest.length) return sag('Das ganze Set hast du schon.');
      nachAnziehen(true);
      links();
      rechts();
      sag(
        [
          an.length ? `${an.length} ${an.length === 1 ? 'Teil' : 'Teile'} angezogen` : '',
          rest.length ? `${rest.length} ${rest.length === 1 ? 'Teil liegt' : 'Teile liegen'} im Rucksack` : '',
        ]
          .filter(x => x)
          .join(', ') + `.${ohne ? ' Ein Teil gibt es hier nicht.' : ''} Noch nicht gespeichert.`,
      );
    },
    setrein: v => {
      const w = Daten.sets.find(x => x.nr === +v),
        h = sethabe(w),
        neu = w.t.filter(t => D(t) && !h.an.includes(t) && !h.drin.includes(t));
      if (!neu.length) return sag('Das ganze Set hast du schon.');
      const zuviel = probiere(s => s.dazu.push(...neu));
      if (zuviel)
        return sag(`Im Rucksack fehlt Platz für ${zuviel} von ${neu.length} Teilen. Nimm dort erst etwas heraus.`, true);
      rechts();
      links();
      sag(`${neu.length} ${neu.length === 1 ? 'Teil liegt' : 'Teile liegen'} im Rucksack. Noch nicht gespeichert.`);
    },
  });
  document.addEventListener('change', e => {
    const t = e.target;
    if (t.dataset.filter) {
      const f = ordnung().f;
      if (t.value === '') delete f[t.dataset.filter];
      else f[t.dataset.filter] = t.value;
      if (t.dataset.filter === 'eig') {
        ordnung().nach = t.value ? 'eig' : 'stark';
        ordnung().auf = false;
      }
      rechts();
    } else if (t.dataset.ordnen) {
      if (setsicht()) Z.setnach = t.value;
      else {
        ordnung().nach = t.value;
        ordnung().auf = false;
      }
      rechts();
    }
  });
  document.addEventListener('input', e => {
    if (['such', 'tsuch'].includes(e.target.id)) {
      Z[e.target.id] = e.target.value;
      if (setsicht()) rechts();
      else if (e.target.id === 'tsuch') rechts();
      else lager(true);
    }
  });
  Object.assign(window, {
    lager,
    tasche,
    taschenseite,
    nrAn,
    stueckwert,
    sachen: { OFT, zeilen, liste, preis, markt, schadenVon, schadenBis, schutz, eigen, beidhaendig, setliste, zettel, abgelegt },
  });
}
