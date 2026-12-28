'use strict';
const Handbuch = (() => {
  const SEITEN = Object.keys({
      'anfang,mods,probleme,erstermod,imspiel,baukasten,weitergeben,einfuegen,vorlagen,fragen,woerter': 0,
    })[0]
      .split(',')
      .filter(x => /^[\w-]+$/.test(x)),
    rem = () => parseFloat(getComputedStyle(document.documentElement).fontSize);
  let teile = null,
    l = [],
    da = 0,
    such = '',
    ziel = null,
    her = null,
    heim = 'modden',
    unterwegs = false,
    uhr = 0,
    sicher = 0,
    netz = {};

  const merk = (() => {
    try {
      const m = JSON.parse(localStorage.handbuch);
      return { s: m.s, y: +m.y || 0, g: m.g.filter(i => SEITEN.includes(i)) };
    } catch {
      return { s: null, y: 0, g: [] };
    }
  })();
  const merke = () => {
    clearTimeout(sicher);
    sicher = 0;
    localStorage.handbuch = JSON.stringify(merk);
  };
  const gelesen = i => {
    if (merk.g.includes(i)) return;
    merk.g.push(i);
    merke();
    const k = $(`#hbliste [data-hb="${i}"] small`);
    if (k) k.textContent = 'gelesen';
  };

  async function lade() {
    if (teile) return;
    const j = await fetch(`handbuch/${document.documentElement.lang}.json`).then(r => r.json());
    l = j.flatMap(t => t.s);
    teile = j;
    ruf('links')
      .then(x => {
        for (const s of [...x.geschichte, ...x.danke.flatMap(g => g.l)]) netz[s.id] = s.s;
      })
      .catch(() => {});
  }

  const lauf = r =>
      r
        .map(x => (typeof x === 'string' ? esc(x) : LAUF_ART[x[0]](x)))
        .join('')
        .replace(/(<button[^>]*>[^<]*<\/button>)([.,:;!?)]+)/g, '<span class="hbfest">$1$2</span>'),
    klar = r => r.map(x => (typeof x === 'string' ? x : x[1])).join('');
  const LAUF_ART = {
    b: x => `<b>${esc(x[1])}</b>`,
    tu: x => `<button class="link klein" data-tu="hbgeh:${esc(x[2])}">${esc(x[1])}</button>`,
    s: x => `<button class="hbsiehe" data-tu="hbseite:${x[2]}:${x[3]}">${esc(x[1])}</button>`,
    w: x =>
      `<button class="link klein" data-tu="webseite:${x[2]}" title="${esc((netz[x[2]] || {}).a || '')}">${esc(x[1])}</button>`,
  };
  const reihe = r =>
    r.some(x => x[0] === 'tu' || x[0] === 'w') && r.every(x => (typeof x === 'string' ? !x.trim() : x[0] !== 'b'));
  const ART = {
    p: b =>
      reihe(b[1])
        ? `<p class="hbreihe">${lauf(b[1]).replace('class="link klein" data-tu="hbgeh', 'class="stempel klein" data-tu="hbgeh')}</p>`
        : `<p>${lauf(b[1])}</p>`,
    ul: b => `<ul>${b[1].map(x => `<li>${lauf(x)}</li>`).join('')}</ul>`,
    ol: b => `<ol style="counter-reset:s ${b[1] - 1}">${b[2].map(x => `<li>${lauf(x)}</li>`).join('')}</ol>`,
    b: b =>
      `<figure class="hbbild"><button data-tu="hbbild:${b[1]}" title="Größer zeigen"><img src="handbuch/${document.documentElement.lang}/${b[1]}.webp" alt="${esc(b[2])}" style="width:${Math.min(b[3] / 21.43, (34 * b[3]) / b[4]).toFixed(2)}rem;aspect-ratio:${b[3]}/${b[4]}"></button>${b[2] ? `<figcaption>${esc(b[2])}</figcaption>` : ''}</figure>`,
    k: b =>
      `<div class="hbkasten ${b[1]}"><b class="hbk">${b[1] === 'tipp' ? 'Tipp' : 'Achtung'}</b>${b[2].map(x => ART[x[0]](x)).join('')}</div>`,
    dl: b => `<dl>${b[1].map(([w, t]) => `<dt>${lauf(w)}</dt><dd>${lauf(t)}</dd>`).join('')}</dl>`,
  };
  const text = s => {
    let h = -1;
    return s.b
      .map((b, i) =>
        b[0] === 'h'
          ? `<h3 data-b="${i}" data-h="${++h}">${esc(b[1])}</h3>`
          : ART[b[0]](b).replace(/^<(\w+)/, `<$1 data-b="${i}"`),
      )
      .join('');
  };

  const falte = s =>
    s.toLowerCase().replace(/[äàâ]/g, 'a').replace(/[öô]/g, 'o').replace(/[üùû]/g, 'u').replace(/[éèê]/g, 'e').replace(/ß/g, 's');
  const woerter = () =>
      falte(such)
        .split(/[^a-z0-9]+/)
        .filter(Boolean),
    wo = (t, w) => {
      const i = t.indexOf(w);
      return i >= 0 || !w.includes('ss') ? [i, w.length] : [t.indexOf(w.replace(/ss/g, 's')), w.length - 1];
    },
    hat = (t, w) => wo(t, w)[0] >= 0;
  const stellen = s => {
    let kopf = '';
    const aus = [[-1, '', s.satz, false]];
    const rein = (b, i) => {
      if (b[0] === 'h') aus.push([i, (kopf = b[1]), b[1], true]);
      else if (b[0] === 'p') aus.push([i, kopf, klar(b[1]), false]);
      else if (b[0] === 'ul' || b[0] === 'ol') b[b.length - 1].forEach(x => aus.push([i, kopf, klar(x), false]));
      else if (b[0] === 'dl') b[1].forEach(([w, t]) => aus.push([i, kopf, klar(w) + ': ' + klar(t), false]));
      else if (b[0] === 'k') b[2].forEach(x => rein(x, i));
      else if (b[0] === 'b' && b[2]) aus.push([i, kopf, b[2], false]);
    };
    s.b.forEach(rein);
    return aus;
  };
  function suche() {
    const w = woerter(),
      aus = [];
    if (!w.length) return aus;
    for (const s of l) {
      const t = falte(s.t),
        imtitel = w.every(x => hat(t, x)),
        hier = [];
      if (imtitel) hier.push({ s, b: -1, kopf: '', text: s.satz, rang: 0 });
      for (const [b, kopf, tx, ist] of stellen(s)) {
        const f = falte(tx),
          um = t + ' ' + falte(kopf) + ' ' + f;
        if (!w.some(x => hat(f, x)) || !w.every(x => hat(um, x)) || hier.some(y => y.b === b && b >= 0) || (imtitel && b < 0))
          continue;
        hier.push({ s, b, kopf: ist ? '' : kopf, text: tx, rang: ist ? 1 : w.every(x => hat(f, x)) ? 2 : 3 });
      }
      if (!hier.length) {
        const e = stellen(s),
          alles = t + ' ' + e.map(x => falte(x[2])).join(' '),
          x = w.every(y => hat(alles, y)) && e.find(x => w.some(y => hat(falte(x[2]), y)));
        if (x) hier.push({ s, b: x[0], kopf: x[3] ? '' : x[1], text: x[2], rang: 4 });
      }
      hier.sort((a, b) => a.rang - b.rang);
      aus.push(...hier.slice(0, 4));
    }
    return aus.sort((a, b) => a.rang - b.rang).slice(0, 40);
  }
  function mitmarken(t, a = 0, e = t.length) {
    const f = falte(t),
      an = Array(e - a).fill(false);
    for (const x of woerter()) {
      const [i, n] = wo(f, x);
      if (i >= 0)
        for (let y = f.substr(i, n), k = f.indexOf(y, a); k >= 0 && k < e; k = f.indexOf(y, k + n))
          an.fill(true, k - a, Math.min(k - a + n, an.length));
    }
    return [...an, false]
      .map((m, i) => (m && !an[i - 1] ? '<mark>' : !m && an[i - 1] ? '</mark>' : '') + (i < e - a ? esc(t[a + i]) : ''))
      .join('');
  }
  function ausschnitt(t) {
    const f = falte(t),
      erst = Math.min(
        ...woerter()
          .map(x => wo(f, x)[0])
          .filter(i => i >= 0),
        t.length,
      ),
      a = erst < 70 || erst === t.length ? 0 : t.lastIndexOf(' ', erst - 45) + 1;
    let e = Math.min(t.length, a + 150);
    if (e < t.length) e = Math.max(t.lastIndexOf(' ', e), a + 60);
    return (a ? '… ' : '') + mitmarken(t, a, e) + (e < t.length ? ' …' : '');
  }
  function anstrich() {
    if (!window.Highlight) return;
    CSS.highlights.delete('hbfund');
    const w = woerter().filter(x => x.length > 1),
      r = [];
    if (!w.length) return;
    for (const e of document.querySelectorAll('.hbkopf,.hbtext'))
      for (let g = document.createTreeWalker(e, NodeFilter.SHOW_TEXT), n = g.nextNode(); n; n = g.nextNode()) {
        const f = falte(n.data);
        for (const x of w)
          for (const y of new Set([x, x.replace(/ss/g, 's')]))
            for (let i = f.indexOf(y); i >= 0; i = f.indexOf(y, i + y.length)) {
              const q = document.createRange();
              q.setStart(n, i);
              q.setEnd(n, i + y.length);
              r.push(q);
            }
      }
    CSS.highlights.set('hbfund', new Highlight(...r));
  }

  const inhalt = () => {
    let n = 0;
    return teile
      .map(
        t =>
          `<h3>${esc(t.n)}</h3>${t.s.map(s => `<button class="hbzeile" data-hb="${s.id}" data-tu="hbseite:${s.id}" aria-current="${s === l[da]}"><b>${esc(s.t)}</b><i></i><small>${merk.g.includes(s.id) ? 'gelesen' : ''}</small><span class="zahl">${++n}</span></button>`).join('')}`,
      )
      .join('');
  };
  const funde = () => {
    const f = suche();
    return `<div class="hbzahl"><span class="leise">${!f.length ? 'Dazu steht hier nichts. Versuch ein kürzeres Wort.' : f.length === 1 ? 'Eine Stelle' : f.length + ' Stellen'}</span><button class="link klein" data-tu="hbleer">Zum Inhalt</button></div>${f.map(x => `<button class="hbfund" data-tu="hbseite:${x.s.id}:b${x.b}" aria-current="${x.s === l[da]}"><b>${mitmarken(x.s.t)}${x.kopf ? ` <small>${mitmarken(x.kopf)}</small>` : ''}</b><span>${ausschnitt(x.text)}</span></button>`).join('')}`;
  };
  const liste = () => (woerter().length ? funde() : inhalt());

  function gemalt() {
    const e = $('.hbtext');
    if (!e) return;
    if (ziel) {
      const x = e.querySelector(ziel);
      merk.y = x ? (x.offsetTop - e.offsetTop) / rem() - 1.5 : 0;
      ziel = null;
    }
    e.scrollTop = merk.y * rem();
    anstrich();
    clearTimeout(uhr);
    uhr = 0;
    const sieh = () => {
      if (!uhr && e.isConnected && e.scrollTop + e.clientHeight > e.scrollHeight - 2 * rem()) {
        const i = l[da].id;
        uhr = setTimeout(() => {
          if (Z.w === 'handbuch' && l[da].id === i) gelesen(i);
        }, 2500);
      }
    };
    e.addEventListener(
      'scroll',
      () => {
        if (!e.isConnected) return;
        merk.y = e.scrollTop / rem();
        if (!sicher) sicher = setTimeout(merke, 300);
        sieh();
      },
      { passive: true },
    );
    sieh();
  }
  const stelle = h =>
    h === undefined || h === '-1' || h === 'b-1' ? null : h[0] === 'b' ? `[data-b="${h.slice(1)}"]` : `[data-h="${h}"]`;
  function schlag(i, h) {
    const w = stelle(h);
    if (i === da) {
      const e = $('.hbtext'),
        x = w && e.querySelector(w);
      e.scrollTo({ top: x ? x.offsetTop - e.offsetTop - 1.5 * rem() : 0, behavior: 'smooth' });
      return;
    }
    blaettern(i > da, () => {
      da = i;
      merk.s = l[i].id;
      merk.y = 0;
      ziel = w;
      merke();
      const e = $('#hbliste'),
        o = e.scrollTop;
      links();
      $('#hbliste').scrollTop = o;
      rechts();
    });
  }

  W.handbuch = {
    auf: async (id, h) => {
      if (!SEITEN.length) {
        sag('Das Handbuch ist noch nicht geschrieben.', true);
        return false;
      }
      await lade();
      if (Z.w !== 'handbuch') {
        her = Z.w;
        heim = Z.k;
      }
      const i = l.findIndex(s => s.id === (id || merk.s)),
        neu = i < 0 ? 0 : i;
      if (h && h[0] === '~') {
        const k = l[neu].b.filter(b => b[0] === 'h').findIndex(b => falte(b[1]).startsWith(falte(h.slice(1))));
        h = String(k);
      }
      if (l[neu].id !== merk.s || h) {
        merk.s = l[neu].id;
        merk.y = 0;
        ziel = stelle(h);
        merke();
      }
      da = neu;
      if (id) such = '';
    },
    links: () => {
      unterwegs = false;
      Z.wvon = Z.wvon || her;
      return `<div class="modtext hbinhalt"><div class="zeil"><h1>Handbuch</h1><button class="link" data-tu="wzzu">Handbuch schließen</button></div><input class="suche" id="hbsuch" data-we="hbsuche" value="${esc(such)}" placeholder="Im Handbuch suchen" aria-label="Im Handbuch suchen" autocomplete="off" spellcheck="false"><div class="rolle" id="hbliste">${liste()}</div></div>`;
    },
    rechts: () => {
      const s = l[da],
        v = l[da - 1],
        n = l[da + 1];
      return `<div class="hbkopf"><h2>${esc(s.t)}</h2><p class="leise">${esc(s.satz)}</p></div><div class="rolle lesen hbtext" tabindex="0">${text(s)}</div><div class="fuss">${v ? `<button class="link" data-tu="hbseite:${v.id}" title="${esc(v.t)}">Zurück</button>` : '<span></span>'}${n ? `<button class="stempel klein hbweiter" data-tu="hbweiter">Weiter: ${esc(n.t)}</button>` : ''}</div>`;
    },
    tippt: (f, w) => {
      such = w;
      const e = $('#hbliste');
      e.innerHTML = liste();
      e.scrollTop = 0;
      anstrich();
    },
    zu: () => {
      clearTimeout(uhr);
      uhr = 0;
      if (sicher) merke();
      bildzu();
    },
    gemalt,
  };

  const bildzu = () => {
    const g = $('#hbgross');
    if (g) g.remove();
    return !!g;
  };
  function bildauf(knopf) {
    const i = knopf.querySelector('img'),
      g = document.createElement('button');
    g.id = 'hbgross';
    g.dataset.tu = 'hbbildzu';
    g.title = 'Wieder klein';
    g.innerHTML = `<img src="${i.getAttribute('src')}" alt="${esc(i.alt)}">`;
    $('#buch').append(g);
  }
  document.addEventListener(
    'keydown',
    e => {
      if (e.key === 'Escape' && bildzu()) e.stopPropagation();
    },
    true,
  );

  const WIE = {
    baukasten: () =>
      W.baukasten.stufe() === 4
        ? ['weitergeben']
        : W.baukasten.stufe() === 2
          ? ['vorlagen:~' + W.baukasten.vorlage(), 'baukasten']
          : ['baukasten'],
    platzieren: () => ['imspiel'],
    erstermod: () => ['erstermod'],
    mods: () => ['mods'],
    erhalten: () => ['einfuegen'],
    teilen: () => ['weitergeben'],
    startklar: () => ['probleme'],
  };
  function rand() {
    const i = WIE[Z.w] && WIE[Z.w]().find(x => SEITEN.includes(x.split(':')[0])),
      k =
        Z.w === 'handbuch'
          ? null
          : unterwegs
            ? ['hbheim', 'Zurück zum Handbuch']
            : i
              ? ['wz:handbuch:' + i, 'Wie geht das?']
              : null;
    if (!k) return;
    const b = document.createElement('button');
    b.className = 'hbrand';
    b.dataset.tu = k[0];
    b.textContent = k[1];
    $('#rechts').append(b);
  }

  const HEIM = { sicherungen: 'hilfe', sacra: 'grafik', mblatt: 'modden', questhilfe: 'stand' },
    kapitel = TU.k;
  TU.k = (...a) => {
    unterwegs = false;
    return kapitel(...a);
  };
  const ruhig = async () => {
    for (let i = 0; i < 60 && (beschaeftigt || document.documentElement.dataset.blatt); i++)
      await new Promise(r => setTimeout(r, 50));
  };
  Object.assign(TU, {
    hbseite: (id, h) =>
      schlag(
        l.findIndex(s => s.id === id),
        h,
      ),
    hbweiter: () => {
      gelesen(l[da].id);
      schlag(da + 1);
    },
    hbleer: () => {
      such = '';
      links();
      anstrich();
    },
    hbbild() {
      bildzu();
      bildauf(this);
    },
    hbbildzu: bildzu,
    hbgeh: async (name, ...x) => {
      bildzu();
      if (name in HEIM) {
        if (Z.k !== HEIM[name] || Z.w) {
          await TU.k(HEIM[name]);
          await ruhig();
        }
      }
      await TU[name](...x);
      if (Z.w === 'handbuch') return;
      unterwegs = true;
      const e = $('.hbrand');
      if (e) e.remove();
      rand();
    },
    hbheim: async () => {
      const auf = () => {
        Z.w = 'handbuch';
        Z.wvon = her;
      };
      if (Z.k !== heim) return kapitel(heim, auf);
      if (wz() && wz().bleibt && (await wz().bleibt())) return;
      const w = wz();
      if (w && w.zu) w.zu();
      zettelWeg();
      blaettern(false, () => {
        Z.sich = Z.sacra = null;
        auf();
        male();
        wtakt();
      });
    },
  });
  return { rand, da: id => (id ? SEITEN.includes(id) : !!SEITEN.length) };
})();
