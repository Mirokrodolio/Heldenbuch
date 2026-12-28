'use strict';
const Stueckbau = (() => {
  let b = null,
    wahl = 0,
    suchen = false,
    gruppe = 'waffe',
    art = 0,
    wer = 0,
    such = '',
    ruhe = null,
    bilder = null,
    belegt = new Set();
  const ELE = ['Körper', 'Feuer', 'Magie', 'Gift'],
    FARBE = { 0: ['Weiß', 'normal'], 8: ['Blau', 'magisch'], 12: ['Gelb', 'selten'], 15: ['Gold', 'einzigartig'] },
    RUEST = [
      ['Rüstungen', [13]],
      ['Helme', [16]],
      ['Schultern', [20]],
      ['Arme', [17]],
      ['Handschuhe', [27]],
      ['Gürtel', [19]],
      ['Beine', [18]],
      ['Stiefel', [26]],
      ['Flügel', [28]],
      ['Schilde', [7]],
    ],
    SCHMUCK = [
      ['Ringe', [14]],
      ['Amulette', [15]],
    ];
  const T = () => b.w.listen.teile,
    z = () => T()[wahl],
    wo = f => `teile#${wahl + 1}.${f}`,
    n = (r, f) => parseInt(r[f], 10) || 0,
    da = r => (r && +r.ding ? D(+r.ding) : null),
    waffe = d => d.p === 'waffe',
    schmuck = d => d.c === 14 || d.c === 15,
    amKoerper = d => !waffe(d) && !schmuck(d) && d.c !== 7,
    sippe = d => (waffe(d) ? 'waffe' : schmuck(d) ? 'schmuck' : 'ruest'),
    arten = () => (gruppe === 'waffe' ? ARTW : gruppe === 'ruest' ? RUEST : SCHMUCK),
    nenn = r => (r.name || r.name_en || '').trim();
  const mitSchaden = (r, d) => waffe(d) || [0, 1, 2, 3].some(e => n(r, 'bis' + e)),
    mitSchutz = (r, d) => !waffe(d) || [0, 1, 2, 3].some(e => n(r, 'schutz' + e));
  const kraft = r => {
      let von = 0,
        bis = 0,
        s = 0;
      for (let e = 0; e < 4; e++) {
        von += n(r, 'von' + e);
        bis += n(r, 'bis' + e);
        s += n(r, 'schutz' + e);
      }
      return (bis ? (von + bis) / 2 : von) + s;
    },
    stufe = r => Math.max(1, Math.min(255, Math.floor(Math.max(1, Math.max(1, kraft(r)) - 25) * 0.4 + 0.5))),
    ab = r => Math.max(1, Math.floor((stufe(r) + 9) * 0.800000011920929 - 8.5));
  const FELDER = [0, 1, 2, 3].flatMap(e => ['von' + e, 'bis' + e, 'schutz' + e]);
  const strecke = (r, d, soll) => {
    const jetzt = FELDER.map(f => r[f]).join();
    if (!ruhe || ruhe.r !== r || ruhe.jetzt !== jetzt) ruhe = { r, alt: Object.fromEntries(FELDER.map(f => [f, n(r, f)])) };
    const alt = ruhe.alt,
      k = kraft(alt);
    let l = 1;
    while (l < 255 && Math.max(1, Math.floor((l + 9) * 0.800000011920929 - 8.5)) < soll) l++;
    const ziel = l < 2 ? 26 : 25 + l * 2.5;
    if (k < 1) {
      if (waffe(d)) {
        r.von0 = String(Math.round(ziel * 0.7));
        r.bis0 = String(Math.round(ziel * 1.3));
      } else r.schutz0 = String(Math.round(ziel));
    } else for (const f of FELDER) r[f] = String(alt[f] ? Math.max(1, Math.round((alt[f] * ziel) / k)) : 0);
    const g = FELDER.filter(f => f[0] !== 'v' && n(r, f)).sort((x, y) => n(r, y) - n(r, x))[0];
    for (let i = 0; g && i < 60 && ab(r) !== soll; i++) r[g] = String(Math.max(1, n(r, g) + (ab(r) < soll ? 1 : -1)));
    ruhe.jetzt = FELDER.map(f => r[f]).join();
  };
  const boni = r =>
      (r.boni || '')
        .split(';')
        .filter(Boolean)
        .map(x => {
          const [id, v] = x.split('=');
          return { id, v: +v, b: b.boni.find(q => q.id === id) };
        })
        .filter(x => x.b),
    schreib = (r, l) => {
      r.boni = l.map(x => `${x.id}=${x.v}`).join(';');
    },
    plus = x => `${x.b.n} +${x.v}${x.b.e ? ' ' + x.b.e : ''}`,
    setwert = s => {
      const q = b.setboni.find(x => x.id === s.was) || b.setboni[0];
      return `${q.n} +${n(s, 'wert')}${q.e ? ' ' + q.e : ''}`;
    };
  const klassen = r => {
    const k = n(r, 'klassen') || 255,
      l = Daten.helden.filter(h => k & h.bit);
    return k === 255 || l.length === Daten.helden.length
      ? ''
      : l.length > 4
        ? 'Nicht für: ' +
          Daten.helden
            .filter(h => !(k & h.bit))
            .map(h => h.klasse)
            .join(', ')
        : l.map(h => h.klasse).join(', ');
  };
  const info = () => {
    const r = z(),
      d = da(r);
    if (!d) return '<p class="kleer">Such dir rechts ein Bild aus.</p>';
    const x = b.schau && b.schau.stuecke && b.schau.stuecke[wahl],
      von = n(r, 'fassungen'),
      zeile = (c, t) => (t ? `<li${c ? ` class="${c}"` : ''}>${t}</li>` : '');
    return `<span class="kbild">${bild(d)}</span><ul><li class="kname g${n(r, 'guete')}">${esc(nenn(r) || 'Noch ohne Namen')}${von ? ` <small>(0/${von})</small>` : ''}</li>${zeile('kkl', esc(klassen(r)))}${zeile('', `Stufe ${stufe(r)}, tragbar ab Stufe ${ab(r)}`)}${zeile('', x ? `Preis: ${nf.format(window.stueckpreis ? stueckpreis(x.wert) : x.wert)}${stand() ? ` <small>bei ${esc(stand().name)}</small>` : ''}` : '')}${ELE.map((e, i) => zeile('e' + i, n(r, 'bis' + i) ? `${i ? e : 'Physisch'}: ${n(r, 'von' + i)}–${n(r, 'bis' + i)}` : '')).join('')}${zeile('', n(r, 'angriff') ? 'Angriff: ' + n(r, 'angriff') : '')}${zeile('', n(r, 'verteidigung') ? 'Verteidigung: ' + n(r, 'verteidigung') : '')}${
      ELE.some((e, i) => n(r, 'schutz' + i))
        ? `<li>Schutz: ${ELE.map((e, i) => (n(r, 'schutz' + i) ? `<span class="e${i}">${e} ${n(r, 'schutz' + i)}</span>` : ''))
            .filter(Boolean)
            .join(' ')}</li>`
        : ''
    }${boni(r)
      .map(q => zeile('kbon', esc(plus(q))))
      .join('')}</ul>`;
  };
  const setinfo = () => {
    const e = b.w.einzeln,
      l = b.w.listen.setboni || [];
    return `<ul class="ksetz"><li class="kname g15">${esc(e.setname || e.setname_en || 'Dein Set')} <small>(0/${T().length})</small></li>${T()
      .map(r => `<li>${esc(nenn(r) || 'Noch ohne Namen')}</li>`)
      .join('')}${l
      .slice()
      .sort((x, y) => n(x, 'ab') - n(y, 'ab'))
      .map(s => `<li class="kbon">${n(s, 'ab')} Teile: ${esc(setwert(s))}</li>`)
      .join('')}</ul>`;
  };
  const regler = r => {
    const a = ab(r);
    return `<div class="ststark"><b class="fn">Tragbar ab Stufe <span id="stab">${a}</span></b><input type="range" min="1" max="200" value="${Math.min(200, a)}" data-we="st:stark" aria-label="Tragbar ab Stufe"><p class="fh">Je höher die Stufe, desto stärker wird das Stück.</p></div>`;
  };
  const titel = () =>
    wahl === 'set'
      ? b.w.einzeln.setname || 'Dein Set'
      : nenn(z()) ||
        { waffe: 'Eigene Waffe', ruest: 'Eigene Rüstung', schmuck: 'Eigener Schmuck' }[da(z()) ? sippe(da(z())) : gruppe];
  const links = () => {
    const l = T(),
      set = wahl === 'set',
      r = set ? null : z();
    return `<div class="modtext bauseite stseite"><h1>${esc(titel())}</h1><div class="stteile">${l.map((x, i) => `<button class="fach${b.fehler.alle && b.schau && b.schau.fehlt.some(f => f.feld.startsWith(`teile#${i + 1}.`)) ? ' stfehl' : ''}" data-tu="stwahl:${i}" aria-pressed="${wahl === i}" title="${esc(nenn(x) || 'Noch ohne Namen')}">${da(x) ? bild(da(x)) : '?'}</button>`).join('')}${l.length < 8 ? '<button class="fach stplus" data-tu="stneu" title="Noch ein Teil" aria-label="Noch ein Teil">+</button>' : ''}${l.length > 1 ? `<button class="link klein" data-tu="stwahl:set" aria-pressed="${set}">${b.w.einzeln.set === '1' ? 'Set' : 'Ein Set daraus machen'}</button>` : ''}</div>
<div class="rolle" id="wlinks"><div class="kinfo" id="kinfo">${set ? setinfo() : info()}</div>${r && da(r) ? regler(r) : ''}</div>${r && da(r) ? `<div class="modtun"><button class="link" data-tu="stbild">Anderes Bild</button>${l.length > 1 ? '<button class="link" data-tu="stweg">Teil entfernen</button>' : ''}</div>` : r && l.length > 1 ? '<div class="modtun"><button class="link" data-tu="stweg">Teil entfernen</button></div>' : r && b.beispiele.length ? `<div class="modtun">${b.beispiele.map(x => `<button class="link" data-tu="bbeispiel:${x.id}">Beispiel: ${esc(x.n)}</button>`).join('')}</div>` : ''}</div>`;
  };
  const alle = () =>
    bilder ||
    (bilder = [
      ...Daten.alle
        .filter(
          d =>
            d.b !== undefined &&
            !d.g &&
            !belegt.has(d.i) &&
            d.p !== 'sonst' &&
            d.c !== 32 &&
            [...ARTW, ...RUEST, ...SCHMUCK].some(a => a[1].includes(d.c)) &&
            (d.p === 'waffe') === ARTW.some(a => a[1].includes(d.c)),
        )
        .sort((x, y) => (x.u || 0) - (y.u || 0) || (x.q || 0) - (y.q || 0))
        .reduce((m, d) => {
          const k = d.c + ':' + d.b + ':' + (amKoerper(d) ? d.k : '');
          return m.has(k) ? m : m.set(k, d);
        }, new Map())
        .values(),
    ]);
  const treffer = () => {
      const q = such.trim().toLowerCase(),
        a = arten()[art] || arten()[0];
      return alle().filter(
        d => (q ? dname(d).toLowerCase().includes(q) : a[1].includes(d.c)) && (!amKoerper(d) || !wer || d.k & wer),
      );
    },
    raster = () =>
      treffer()
        .slice(0, 400)
        .map(
          d =>
            `<button class="fach" data-tu="stnimm:${d.i}" title="${esc(dname(d))}" aria-label="${esc(dname(d))}" aria-pressed="${!!z() && +z().ding === d.i}">${bild(d)}</button>`,
        )
        .join('') || '<p class="nix leise">Nichts gefunden.</p>';
  const koepfe = (tu, an) =>
    `<span class="stkoepfe">${Daten.helden.map(h => `<button data-tu="${tu}:${h.bit}" aria-pressed="${!!an(h.bit)}" title="${esc(h.klasse)}" aria-label="${esc(h.klasse)}"><img src="${MALEREI[h.key]}" alt=""></button>`).join('')}</span>`;
  const aussuchen = () => {
    const ruest = gruppe === 'ruest' && !such.trim() && (arten()[art] || [])[0] !== 'Schilde';
    return `<div class="arten stgr">${[
      ['waffe', 'Waffen'],
      ['ruest', 'Rüstung'],
      ['schmuck', 'Schmuck'],
    ]
      .map(([k, t]) => wort('stgr:' + k, t, k === gruppe))
      .join(
        '',
      )}<input class="suche" data-we="st:such" value="${esc(such)}" placeholder="Name" aria-label="Bild suchen"></div><div class="arten">${arten()
      .map((a, i) => wort('stsorte:' + i, a[0], i === art && !such.trim()))
      .join('')}</div>${ruest ? koepfe('stwer', k => wer === k) : ''}<div class="rolle stbilder" id="wliste">${raster()}</div>`;
  };
  const zahl = (f, was) =>
      `<input data-we="b:${wo(f)}" value="${esc(z()[f])}" inputmode="numeric" maxlength="5" aria-label="${was}">`,
    hin = f => `<p class="fh" data-hin="${wo(f)}"></p>`;
  const bonuswahl = (l, tu, text) => {
    const g = [...new Set(l.map(x => x.g))];
    return `<select data-we="${tu}" aria-label="${text}" class="stdazu"><option value="">${text} …</option>${g
      .map(
        k =>
          `<optgroup label="${esc(k || '')}">${l
            .filter(x => x.g === k)
            .map(x => `<option value="${esc(x.id)}">${esc(x.n)}</option>`)
            .join('')}</optgroup>`,
      )
      .join('')}</select>`;
  };
  const zeile = (tu, i, name, v, e, weg) =>
    `<div class="stbon"><span>${esc(name)}</span><span class="stell"><button data-tu="${tu}:${i}:-1" aria-label="Weniger">−</button><input data-we="${tu === 'stbz' ? 'st:bw:' : 'st:sw:'}${i}" value="${v}" inputmode="numeric" maxlength="4" aria-label="${esc(name)}"><button data-tu="${tu}:${i}:1" aria-label="Mehr">+</button><i>${esc(e || '')}</i></span><button class="stx" data-tu="${weg}:${i}" aria-label="${esc(name)} entfernen">✕</button></div>`;
  const setform = () => {
    const F = id => b.v.felder.find(f => f.id === id),
      an = b.w.einzeln.set === '1',
      l = b.w.listen.setboni;
    return `<div class="rolle formular" id="wliste">${b.feld(F('set'), 'set')}${
      an
        ? `${b.feld(F('setname'), 'setname')}${b.feld({ ...F('setname_en'), n: 'Name auf Englisch' }, 'setname_en')}<div class="feld"><b class="fn">Was bringt das Set?</b>${l
            .map((s, i) => {
              const q = b.setboni.find(x => x.id === s.was) || b.setboni[0];
              return `<div class="stsetz"><select data-we="b:setboni#${i + 1}.ab" aria-label="Ab wie vielen Teilen">${T()
                .map((x, k) =>
                  k ? `<option value="${k + 1}" ${n(s, 'ab') === k + 1 ? 'selected' : ''}>${k + 1} Teile</option>` : '',
                )
                .join('')}</select>${zeile('stsz', i, q.n, n(s, 'wert'), q.e, 'stsw')}</div>`;
            })
            .join('')}${
            l.length < 12
              ? bonuswahl(
                  b.setboni.map(x => ({ ...x, g: '' })),
                  'st:setdazu',
                  'Bonus dazu',
                )
              : ''
          }<p class="fh" data-hin="setboni"></p></div>`
        : '<p class="fh">Trägt dein Held mehrere Teile zugleich, bekommt er einen Bonus dazu.</p><p class="fh" data-hin="set"></p>'
    }</div>`;
  };
  const form = () => {
    if (wahl === 'set') return setform();
    const r = z(),
      d = da(r);
    if (!d || suchen) return aussuchen();
    const F = id => b.v.felder.find(f => f.id === id),
      l = boni(r),
      k = n(r, 'klassen') || 255;
    return `<div class="rolle formular" id="wliste"><div class="feld stname"><label><b class="fn">Name</b><input class="suche" data-we="b:${wo('name')}" maxlength="40" value="${esc(r.name)}" placeholder="Zum Beispiel Funkenklinge"></label><label><b class="fn">Auf Englisch</b><input class="suche" data-we="b:${wo('name_en')}" maxlength="40" value="${esc(r.name_en)}" placeholder="${esc(r.name || 'Kann leer bleiben')}"></label>${hin('name')}</div>
<div class="feld quer"><b class="fn">Für wen?</b>${amKoerper(d) ? `<span>${esc(klassen(r) || 'Alle')}</span>` : koepfe('stkl', x => k & x)}</div>
${mitSchaden(r, d) ? `<div class="feld"><b class="fn">Schaden</b><div class="stel">${ELE.map((e, i) => `<label class="e${i}"><i></i>${e}</label><span>${zahl('von' + i, e + ' von')} bis ${zahl('bis' + i, e + ' bis')}</span>`).join('')}</div>${[0, 1, 2, 3].map(i => hin('von' + i)).join('')}</div>` : ''}${mitSchutz(r, d) ? `<div class="feld"><b class="fn">Schutz</b><div class="stel">${ELE.map((e, i) => `<label class="e${i}"><i></i>${e}</label><span>${zahl('schutz' + i, 'Schutz ' + e)}</span>`).join('')}</div></div>` : ''}
<div class="feld"><b class="fn">Boni</b>${l.map((x, i) => zeile('stbz', i, x.b.n, x.v, x.b.e, 'stbw')).join('')}${
      l.length < 8
        ? bonuswahl(
            b.boni.filter(x => !l.some(y => y.id === x.id)),
            'st:dazu',
            'Bonus dazu',
          )
        : '<p class="fh">Mehr als acht passen nicht.</p>'
    }${hin('boni')}</div>
<div class="feld quer"><b class="fn">Angriff</b><span class="stel eins">${zahl('angriff', 'Angriff')}</span></div><div class="feld quer"><b class="fn">Verteidigung</b><span class="stel eins">${zahl('verteidigung', 'Verteidigung')}</span></div>
<div class="feld quer"><b class="fn">Farbe des Namens</b><span class="stfarb">${Object.entries(FARBE)
      .map(
        ([q, [t, s]]) =>
          `<button class="g${q}" data-tu="stguete:${q}" aria-pressed="${n(r, 'guete') === +q}" title="${s}">${t}</button>`,
      )
      .join('')}</span></div>
<div class="feld quer"><b class="fn">Steckplätze</b><span class="stfass">${[0, 1, 2, 3, 4].map(i => `<button data-tu="stfass:${i}" aria-pressed="${n(r, 'fassungen') === i}">${i}</button>`).join('')}</span></div>
<details class="bmehr" ${b.mehr ? 'open' : ''}><summary>Mehr einstellen</summary>${b.feld(F('bekommen'), 'bekommen')}${b.feld(F('modname'), 'modname')}${b.feld(F('autor'), 'autor')}</details></div>`;
  };
  const grund = x => {
    const bit = x.klasse <= 6 ? 1 << (x.klasse - 1) : 1 << (x.klasse - 2),
      l = T().filter(r => da(r)),
      m = l.filter(r => (n(r, 'klassen') || 255) & bit),
      nr = Math.min(...m.map(ab));
    return !l.length || m.some(r => ab(r) <= x.stufe)
      ? ''
      : m.length
        ? `${x.name} braucht dafür Stufe ${nr}.`
        : `${x.name} kann das nicht tragen. Es ist für: ${klassen(l[0])}.`;
  };
  const frisch = () => {
    const k = $('#kinfo');
    if (!k) return;
    k.innerHTML = wahl === 'set' ? setinfo() : info();
    const r = wahl === 'set' ? null : z(),
      h = document.querySelector('.stseite h1'),
      s = document.querySelector('[data-we="st:stark"]');
    if (h) h.textContent = titel();
    if (r && $('#stab')) {
      $('#stab').textContent = ab(r);
      if (s && document.activeElement !== s) s.value = Math.min(200, ab(r));
    }
  };
  const zahlen = () => {
      for (const e of document.querySelectorAll(`#wliste [data-we^="b:teile#${wahl + 1}."]`)) {
        const f = e.dataset.we.split('.')[1];
        if (FELDER.includes(f)) e.value = z()[f];
      }
    },
    neu = () => {
      b.gemacht();
      b.malen();
    },
    stelle = (l, i, v) => {
      const x = l[i];
      x.v = Math.max(x.b.min, Math.min(x.b.max, v));
      schreib(z(), l);
    };
  Object.assign(WTU, {
    stwahl: i => {
      wahl = i === 'set' ? 'set' : +i;
      suchen = false;
      if (wahl === 'set' && b.w.einzeln.set !== '1') {
        b.w.einzeln.set = '1';
        b.gemacht();
      }
      b.schliesse();
      b.malen(true);
    },
    stbild: () => {
      const d = da(z());
      if (d) {
        gruppe = sippe(d);
        art = Math.max(
          0,
          arten().findIndex(a => a[1].includes(d.c)),
        );
        wer = amKoerper(d) ? d.k : wer;
      }
      such = '';
      suchen = true;
      b.schliesse();
      b.malen(true);
    },
    stgr: k => {
      gruppe = k;
      art = 0;
      such = '';
      b.malen(true);
    },
    stsorte: i => {
      art = +i;
      such = '';
      b.malen(true);
    },
    stwer: k => {
      wer = wer === +k ? 0 : +k;
      b.malen(true);
    },
    stneu: () =>
      arbeite('', async () => {
        T().push(await ruf('bauzeile', { vorlage: 'gegenstand', feld: 'teile' }));
        wahl = T().length - 1;
        suchen = true;
        such = '';
        b.schliesse();
        b.gemacht();
        b.malen(true);
      }),
    stweg: () => {
      T().splice(wahl, 1);
      wahl = Math.max(0, wahl - 1);
      if (T().length < 2) b.w.einzeln.set = '0';
      for (const s of b.w.listen.setboni || []) s.ab = String(Math.min(n(s, 'ab'), Math.max(2, T().length)));
      neu();
    },
    stnimm: id =>
      arbeite('', async () => {
        const r = z(),
          alt = da(r),
          d = D(+id),
          v = await ruf('stueckvorbild', { ding: id });
        if (alt && sippe(alt) === sippe(d) && (alt.c === 7) === (d.c === 7)) {
          r.ding = id;
          if (amKoerper(d) || amKoerper(alt)) r.klassen = v.klassen;
        } else Object.assign(r, v, { name: r.name, name_en: r.name_en, nr: r.nr });
        suchen = false;
        neu();
        const e = document.querySelector(`[data-we="b:${wo('name')}"]`);
        if (e && !r.name) e.focus();
      }),
    stkl: k => {
      const r = z(),
        x = (n(r, 'klassen') || 255) === 255 ? +k : n(r, 'klassen') ^ +k;
      r.klassen = String(x || 255);
      neu();
    },
    stguete: q => {
      z().guete = q;
      neu();
    },
    stfass: i => {
      z().fassungen = i;
      neu();
    },
    stbz: (i, r) => {
      const l = boni(z()),
        s = l[+i].b.max > 60 ? 5 : 1;
      stelle(l, +i, l[+i].v + r * s);
      document.querySelector(`[data-we="st:bw:${i}"]`).value = l[+i].v;
      b.gemacht();
      frisch();
    },
    stbw: i => {
      const l = boni(z());
      l.splice(+i, 1);
      schreib(z(), l);
      neu();
    },
    stsz: (i, r) => {
      const s = b.w.listen.setboni[+i],
        q = b.setboni.find(x => x.id === s.was);
      s.wert = String(Math.max(1, Math.min(q.max, n(s, 'wert') + r * 5)));
      document.querySelector(`[data-we="st:sw:${i}"]`).value = s.wert;
      b.gemacht();
      frisch();
    },
    stsw: i => {
      b.w.listen.setboni.splice(+i, 1);
      neu();
    },
  });
  return {
    links: x => {
      b = x;
      if (wahl !== 'set' && !T()[wahl]) wahl = 0;
      return links();
    },
    form: x => {
      b = x;
      if (wahl !== 'set' && !T()[wahl]) wahl = 0;
      return form();
    },
    frisch: x => {
      b = x;
      frisch();
    },
    wahl: () => String(wahl),
    grund: (x, h) => {
      b = x;
      return grund(h);
    },
    fertig: x => {
      b = x;
      if (wahl !== 'set' && !T()[wahl]) wahl = 0;
      const set = b.w.einzeln.set === '1' && T().length > 1;
      if ((T().length > 1 && !set) || (wahl === 'set' && !set)) wahl = 0;
      return `${
        T().length > 1
          ? `<div class="stteile">${T()
              .map(r => `<span class="fach" title="${esc(nenn(r))}">${bild(da(r))}</span>`)
              .join('')}</div>`
          : ''
      }<div class="kinfo">${set ? setinfo() : info()}</div>`;
    },
    lade: async () => {
      belegt = new Set(
        await ruf('bauuntauglich', { ids: Daten.alle.filter(d => d.b !== undefined && !d.g && d.p !== 'sonst').map(d => d.i) }),
      );
      bilder = null;
    },
    anfang: (g, x) => {
      b = x;
      wahl = 0;
      suchen = false;
      such = '';
      gruppe = g || 'waffe';
      art = 0;
      ruhe = null;
      const s = typeof S === 'function' && S();
      wer = s && s.h ? s.h.bit : 0;
    },
    zeige: f => {
      const m = f.match(/^teile#(\d+)\.(.+)/);
      wahl = m ? m[1] - 1 : /^set/.test(f) ? 'set' : 0;
      suchen = !!m && m[2] === 'ding';
    },
    tippt: (k, x) => {
      if (k === 'such') {
        such = x;
        const e = $('#wliste');
        if (e) {
          e.innerHTML = raster();
          e.scrollTop = 0;
        }
        return;
      }
      if (k === 'stark') {
        strecke(z(), da(z()), +x);
        zahlen();
        b.gemacht();
        frisch();
        return;
      }
      const m = k.match(/^([bs])w:(\d+)$/);
      if (!m) return;
      const v = parseInt(x, 10);
      if (isNaN(v)) return;
      if (m[1] === 'b') stelle(boni(z()), +m[2], v);
      else {
        const s = b.w.listen.setboni[+m[2]];
        s.wert = String(v);
      }
      b.gemacht();
      frisch();
    },
    setzt: (k, x) => {
      if (k === 'dazu' && x) {
        const q = b.boni.find(y => y.id === x),
          l = boni(z());
        l.push({ id: x, v: q.vor, b: q });
        schreib(z(), l);
        return neu();
      }
      if (k === 'setdazu' && x) {
        const q = b.setboni.find(y => y.id === x);
        b.w.listen.setboni.push({ ab: String(T().length), was: x, wert: String(q.vor) });
        return neu();
      }
      const m = k.match(/^([bs])w:(\d+)$/);
      if (m) b.malen();
    },
  };
})();
