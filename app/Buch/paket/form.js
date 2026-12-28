const FORM = (() => {
  const H = document.documentElement,
    frei = new URLSearchParams(location.search).has('frei'),
    wv = window.chrome && chrome.webview,
    W = document.querySelector.bind(document),
    alle = s => [...document.querySelectorAll(s)];
  H.classList.add(frei ? 'frei' : 'kasten', 'zu');
  const melde = d => {
      if (wv) wv.postMessage(d);
    },
    rem = () => parseFloat(getComputedStyle(H).fontSize),
    FALZ = 56,
    MITTE = 31,
    ZU = 23.2,
    KLEIN = 0.95,
    TIEFE = 420;
  const ruhig = () => {
    const r =
      matchMedia('(prefers-reduced-motion:reduce)').matches ||
      (typeof LAGE !== 'undefined' && !!LAGE.einst && !LAGE.einst.blaettern);
    H.classList.toggle('ruhig', r);
    return r;
  };

  let klappt = null;
  function klappe(auf) {
    if (klappt) klappt.sofort();
    if (auf !== H.classList.contains('zu')) return Promise.resolve();
    if (ruhig()) {
      H.classList.toggle('zu', !auf);
      umriss();
      return Promise.resolve();
    }
    if (lauf) lauf.ende();
    H.classList.add('klappt');
    H.classList.remove('zu');
    const r = rem(),
      o = { duration: auf ? 640 : 760, easing: auf ? 'cubic-bezier(.45,.03,.25,1)' : 'cubic-bezier(.4,.02,.3,1)', fill: 'both' },
      liste = [];
    const drehe = (e, von, bis, hell) => {
      const fest = getComputedStyle(e).transform,
        t = fest === 'none' ? '' : ' ' + fest,
        w = [von, bis],
        h = hell;
      if (!auf) {
        w.reverse();
        h.reverse();
      }
      e.style.transformOrigin = `${FALZ * r - e.offsetLeft}px ${MITTE * r - e.offsetTop}px`;
      liste.push(
        e.animate(
          w.map((g, i) => ({ transform: `perspective(${TIEFE * 1.4}rem) rotateY(${g}deg)${t}`, filter: `brightness(${h[i]})` })),
          o,
        ),
      );
    };
    for (const e of alle('.einband.l,.stapel.l,#hl,#reiter .l')) drehe(e, 180, 0, [0.35, 1]);
    drehe(W('.deckel'), 0, -180, [1, 0.5]);
    const m = ['translate(-50%,-50%) scale(1)', `translate(calc(-50% - ${ZU}rem),-50%) scale(${KLEIN})`];
    liste.push(
      W('#buch').animate(
        (auf ? m.reverse() : m).map(transform => ({ transform })),
        o,
      ),
    );
    return new Promise(fertig => {
      let aus = false;
      const ende = () => {
        if (aus) return;
        aus = true;
        klappt = null;
        H.classList.remove('klappt');
        H.classList.toggle('zu', !auf);
        for (const a of liste) a.cancel();
        for (const e of alle('.einband.l,.stapel.l,#hl,#reiter .l,.deckel')) e.style.transformOrigin = '';
        umriss();
        fertig();
      };
      klappt = { sofort: ende, liste };
      Promise.all(liste.map(a => a.finished)).then(ende, () => {});
      setTimeout(ende, o.duration + 500);
    });
  }
  addEventListener(
    'pointerdown',
    () => {
      if (klappt) klappt.sofort();
    },
    true,
  );

  const N = 9,
    BR = 45.2 / N,
    DAUER = 460;
  let lauf = null,
    kleid = null,
    text = null;
  addEventListener('load', () =>
    fetch('buch.css')
      .then(r => (r.ok ? r.text() : null))
      .then(t => {
        text = t;
      })
      .catch(() => {}),
  );
  function regeln() {
    if (kleid) return kleid;
    const t = (
      text ||
      [...document.styleSheets]
        .flatMap(s => [...s.cssRules])
        .filter(r => r.type !== CSSRule.FONT_FACE_RULE && !/^html/.test(r.selectorText || ''))
        .map(r => r.cssText)
        .join('\n')
    ).replace(/(^|[\s,}])body(?=[\s.:[{,])/g, '$1.leib');
    kleid = new CSSStyleSheet();
    kleid.replaceSync(
      t +
        `
      .leib{position:absolute!important;top:0;width:112rem;height:62rem!important;overflow:visible!important;background:none!important;isolation:isolate}#buch{position:absolute;left:0;top:0;transform:none}*,*::before,*::after{transition:none!important;animation:none!important}
      .raum{position:absolute;inset:0;z-index:1;perspective:${TIEFE}rem;perspective-origin:${FALZ}rem ${MITTE}rem}.s{position:absolute;top:0;height:62rem;transform-style:preserve-3d;will-change:transform}.f{position:absolute;inset:0;overflow:hidden;backface-visibility:hidden;will-change:filter}.f.hin{transform:rotateY(180deg)}
      .sch{position:absolute;top:3.4rem;height:53.6rem;width:45.2rem;opacity:0}`,
    );
    return kleid;
  }
  const zunge = () => alle('#reiter button').findIndex(b => b.getAttribute('aria-current') === 'true');
  function abzug(wo, zungen) {
    const e = W(wo),
      k = document.createElement('div');
    k.className = 'leib ' + document.body.className;
    k.dataset.k = document.body.dataset.k;
    const b = document.createElement('div');
    b.id = 'buch';
    k.append(b);
    const n = document.createElement('nav');
    n.id = 'reiter';
    n.append(
      ...alle('#reiter button')
        .filter((x, i) => zungen(i))
        .map(x => x.cloneNode(true)),
    );
    b.append(n, e.cloneNode(true));
    if (wo === '#hr') b.append(W('.band').cloneNode());
    const echt = [...e.querySelectorAll('.rolle')],
      nach = b.querySelectorAll('.rolle');
    echt.forEach((x, i) => {
      if (x.children.length < 9) return;
      const o = x.getBoundingClientRect(),
        hoehen = [...x.children].map(y => y.getBoundingClientRect());
      [...nach[i].children].forEach((y, z) => {
        const g = hoehen[z];
        if (g.height && (g.bottom < o.top || g.top > o.bottom) && getComputedStyle(x.children[z]).position !== 'absolute') {
          y.replaceChildren();
          y.style.cssText += `;display:block;height:${g.height}px`;
        }
      });
    });
    const rollen = echt.map((x, i) => [i, x.scrollTop]).filter(x => x[1]),
      werte = [...e.querySelectorAll('input,select,textarea')].map(x => [x.value, x.checked]),
      c = e.querySelector('canvas');
    let bild = null;
    if (c && c.width && getComputedStyle(c).visibility !== 'hidden') {
      bild = document.createElement('canvas');
      bild.width = c.width;
      bild.height = c.height;
      bild.getContext('2d').drawImage(c, 0, 0);
    }
    return {
      neu: () => k.cloneNode(true),
      setze: x => {
        const h = x.querySelector('.halb'),
          l = h.querySelectorAll('.rolle');
        for (const [i, t] of rollen) if (l[i]) l[i].scrollTop = t;
        h.querySelectorAll('input,select,textarea').forEach((y, i) => {
          y.value = werte[i][0];
          y.checked = werte[i][1];
        });
        const y = h.querySelector('canvas');
        if (y && bild) {
          y.width = bild.width;
          y.height = bild.height;
          y.getContext('2d').drawImage(bild, 0, 0);
        }
      },
    };
  }
  const weich = p => (1 - Math.cos(Math.PI * Math.max(0, Math.min(1, p)))) / 2,
    winkel = (t, k) => 180 * weich(t * 1.32 - 0.32 * (1 - (k + 1) / N));
  function blatt(vor, tu, malen) {
    if (lauf) lauf.ende();
    if (ruhig() || H.classList.contains('zu') || klappt || document.hidden) return tu();
    const i = zunge(),
      v = vor ? 1 : -1;
    malen();
    const auf0 = x => false;
    let vorn,
      unten,
      alt = abzug('#hl', auf0),
      altr = abzug('#hr', auf0),
      a0 = null;
    const merk = document.createElement('div');
    const alteZ = alle('#reiter button').map(x => x.cloneNode(true));
    tu();
    malen();
    const j = zunge(),
      mit = x => (vor ? x >= i && x < j : x >= j && x < i);
    const dazu = (o, l) => ({
      neu: () => {
        const x = o.neu();
        x.querySelector('#reiter').append(...l.map(z => z.cloneNode(true)));
        return x;
      },
      setze: o.setze,
    });
    vorn = dazu(
      vor ? altr : alt,
      alteZ.filter((z, x) => mit(x)),
    );
    unten = dazu(vor ? alt : altr, vor || i === j ? [] : [alteZ[i]]);
    const hinten = abzug(vor ? '#hl' : '#hr', mit),
      weg = alle('#reiter button').filter((z, x) => mit(x));
    for (const z of weg) z.style.visibility = 'hidden';
    const wirt = document.createElement('div');
    wirt.id = 'blatt';
    const w = wirt.attachShadow({ mode: 'open' });
    w.adoptedStyleSheets = [regeln()];
    const setzen = [],
      anim = [],
      stufen = 16,
      zeit = [...Array(stufen + 1).keys()].map(x => x / stufen),
      o = { duration: DAUER, fill: 'both', easing: 'linear' };
    const flach = unten.neu();
    flach.style.left = '0';
    w.append(flach);
    setzen.push([unten, flach]);
    for (const z of flach.querySelectorAll('#reiter button'))
      anim.push([z, zeit.map(t => ({ opacity: 1 - Math.max(0, Math.min(1, (t - 0.4) / 0.35)) }))]);
    for (const [s, li] of [
      [1, vor ? FALZ : FALZ - 45.2],
      [-1, vor ? FALZ - 45.2 : FALZ],
    ]) {
      const q = document.createElement('div');
      q.className = 'sch';
      q.style.cssText = `left:${li}rem;background:linear-gradient(to ${li === FALZ ? 'right' : 'left'},#0d0502c0,#0d050290 60%,#0d050200)`;
      q.style.transformOrigin = li === FALZ ? '0 50%' : '100% 50%';
      w.append(q);
      anim.push([
        q,
        zeit.map(t => {
          const c = Math.cos((winkel(t, N * 0.6) * Math.PI) / 180) * s;
          return {
            opacity: c > 0 ? 0.62 * Math.min(1, 2.4 * (1 - c)) * (s > 0 ? 1 : 1) : 0,
            transform: `scaleX(${Math.max(0.02, Math.min(1, c * 1.12)).toFixed(4)})`,
          };
        }),
      ]);
    }
    const raum = document.createElement('div');
    raum.className = 'raum';
    w.append(raum);
    let eltern = raum;
    for (let k = 0; k < N; k++) {
      const letzter = k === N - 1,
        b = letzter ? FALZ - BR * k : BR,
        s = document.createElement('div');
      s.className = 's';
      s.style.cssText = `width:${b}rem;left:${k ? (vor ? BR : letzter ? -b : -BR) : vor ? FALZ : FALZ - b}rem;transform-origin:${vor ? '0' : '100%'} 50%`;
      for (const [q, hin] of [
        [vorn, 0],
        [hinten, 1],
      ]) {
        const f = document.createElement('div'),
          x = q.neu(),
          rechts = vor ? !hin : hin;
        f.className = hin ? 'f hin' : 'f';
        const ueber = letzter ? 0 : 0.16;
        if (rechts) {
          f.style[hin ? 'left' : 'right'] = -ueber + 'rem';
          x.style.left = -(FALZ + BR * k) + 'rem';
        } else {
          f.style[hin ? 'right' : 'left'] = -ueber + 'rem';
          x.style.left = -(FALZ - BR * k - b) + ueber + 'rem';
        }
        f.append(x);
        s.append(f);
        setzen.push([q, x]);
        anim.push([
          f,
          zeit.map(t => {
            const g = (winkel(t, k) * Math.PI) / 180,
              licht = hin
                ? 0.58 - 0.42 * Math.cos(g) * (g > Math.PI / 2 ? 1 : 0)
                : 1 - (vor ? 0.22 : 0.42) * Math.sin(g) ** 2 + (vor ? 0.05 : 0) * Math.sin(2 * g);
            return { filter: `brightness(${licht.toFixed(3)})` };
          }),
        ]);
      }
      anim.push([
        s,
        zeit.map(t => ({ transform: `rotateY(${(-v * (winkel(t, k) - (k ? winkel(t, k - 1) : 0))).toFixed(3)}deg)` })),
      ]);
      eltern.append(s);
      eltern = s;
    }
    W('#buch').append(wirt);
    for (const [q, x] of setzen) q.setze(x);
    H.dataset.blatt = vor ? 'vor' : 'zur';
    const l = anim.map(([e, k]) => e.animate(k, o));
    const ich = (lauf = {
      liste: l,
      ende: () => {
        if (lauf !== ich) return;
        lauf = null;
        wirt.remove();
        for (const z of weg) z.style.visibility = '';
        delete H.dataset.blatt;
      },
    });
    l[l.length - 1].finished.then(ich.ende, () => {});
    setTimeout(ich.ende, DAUER + 600);
  }

  function umriss() {
    if (!frei || !wv) return;
    const r = rem(),
      zu = H.classList.contains('zu'),
      b = innerWidth,
      h = innerHeight,
      l = zu
        ? [[53.4 - ZU, 0.8, 104.9 - ZU, 59.7]]
        : [
            [7.2, 0.7, 104.8, 59.7],
            ...alle('#reiter button').map((x, i) =>
              x.classList.contains('l')
                ? [0.9, 5.7 + 5.1 * i, 11.4, 10.2 + 5.1 * i]
                : [100.6, 5.7 + 5.1 * i, 111.1, 10.2 + 5.1 * i],
            ),
          ];
    if (!zu && !W('#losknopf').hidden) l.push([100.6, 47, 111.1, 51.5]);
    melde({
      fenster: 'umriss',
      r: l.map(([x, y, X, Y]) => [
        (b / 2 + (x - FALZ) * r) / b,
        (h / 2 + (y - MITTE) * r) / h,
        (b / 2 + (X - FALZ) * r) / b,
        (h / 2 + (Y - MITTE) * r) / h,
      ]),
    });
  }
  if (frei) {
    addEventListener('DOMContentLoaded', umriss);
    addEventListener('keydown', e => {
      if (e.altKey && e.key === 'F4') {
        e.preventDefault();
        melde({ fenster: 'zu' });
      }
    });
    let griff = null;
    const fass = e => e.target.closest && e.target.closest('.einband,.deckel');
    addEventListener('pointerdown', e => {
      if (e.button) return;
      const k = e.target.closest && e.target.closest('[data-eck]');
      if (k) {
        melde({ fenster: 'groesse', ecke: +k.dataset.eck });
        return;
      }
      griff = fass(e) ? [e.screenX, e.screenY] : null;
    });
    addEventListener('pointermove', e => {
      if (!griff) return;
      if (!(e.buttons & 1)) {
        griff = null;
        return;
      }
      if (Math.hypot(e.screenX - griff[0], e.screenY - griff[1]) > 4) {
        griff = null;
        melde({ fenster: 'ziehen' });
      }
    });
    addEventListener('pointerup', () => {
      griff = null;
    });
    addEventListener('dblclick', e => {
      if (fass(e)) melde({ fenster: 'gross' });
    });
    addEventListener('resize', () => umriss());
    addEventListener('click', e => {
      const b = e.target.closest && e.target.closest('[data-fenster]');
      if (b) melde({ fenster: b.dataset.fenster });
    });
  }
  let fragend = false;
  async function schliessen(m) {
    melde({ fenster: 'gehoert' });
    if (fragend) return;
    fragend = true;
    try {
      const neu = ungesp();
      const sorge = wz() && wz().ungesichert && wz().ungesichert();
      if (m.leise && (neu.length || sorge)) {
        melde({ fenster: 'klein' });
        return void (await ruf('dochnicht'));
      }
      if (m.verbunden || m.einladung || m.karte || neu.length || sorge) melde({ fenster: 'zeigen' });
      if (
        m.verbunden &&
        !(await frage(
          'Programm schließen?',
          'Ihr seid gerade verbunden. Ohne dieses Programm bricht euer gemeinsames Spiel ab.',
          'Trotzdem schließen',
          'Offen lassen',
        ))
      )
        return void (await ruf('dochnicht'));
      if (
        !m.verbunden &&
        (m.einladung || m.karte) &&
        !(await frage(
          'Programm schließen?',
          m.einladung
            ? 'Deine Partie mit Freunden ist noch offen. Ohne dieses Programm kommt niemand mehr dazu.'
            : 'Die Karte auf deinem Handy geht dann aus.',
          'Trotzdem schließen',
          'Offen lassen',
        ))
      )
        return void (await ruf('dochnicht'));
      if (
        neu.length &&
        !(await frage(
          'Noch nicht gespeichert',
          `Du hast ${aufzaehlen(neu)} geändert, aber nicht gespeichert. Beim Schließen gehen die Änderungen verloren.`,
          'Trotzdem schließen',
          'Offen lassen',
        ))
      )
        return void (await ruf('dochnicht'));
      if (sorge && (await wz().bleibt())) return void (await ruf('dochnicht'));
      const ruhe = ruhig();
      await klappe(false);
      if (!ruhe) {
        await new Promise(r => setTimeout(r, 420));
        if (frei) {
          const weg = document.body.animate([{ opacity: 1 }, { opacity: 0 }], {
            duration: 260,
            easing: 'ease-in',
            fill: 'forwards',
          });
          await weg.finished;
          setTimeout(() => weg.cancel(), 2500);
        }
      }
      await ruf('zumachen');
    } catch (e) {
      console.error(e);
    } finally {
      fragend = false;
    }
  }
  return {
    frei,
    auf: () => klappe(true).then(() => melde({ fenster: 'bereit' })),
    zu: () => klappe(false),
    blatt,
    umriss,
    schliessen,
    get lauf() {
      return lauf || klappt;
    },
  };
})();
