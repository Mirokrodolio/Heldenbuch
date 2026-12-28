'use strict';
const WEGFELD = ['wegart', 'gang', 'pause'],
  wegpunkte = t =>
    (t || '')
      .split(',')
      .map(p => p.trim())
      .filter(Boolean),
  wegtext = t => {
    const n = wegpunkte(t).length;
    return n === 1 ? 'Route with one point' : `Route with ${n} points`;
  };
const PLATZART = { figur: 'Figure', gegner: 'Enemy', haendler: 'Merchant', schmied: 'Blacksmith', kampfkunst: 'Combo Master' };

const Spielort = (() => {
  let uhr,
    feld = null,
    bis = 0;
  const ende = () => {
    clearInterval(uhr);
    feld = null;
  };
  const starte = async (tu, d) => {
    let r = await ruf(tu, d);
    if (r && r.frage === 'sichern')
      r = (await frage('Play anyway?', `Your saves could not be backed up first.\n\n${r.text}`, 'Play anyway'))
        ? await ruf(tu, { ...d, ohnesichern: true })
        : null;
    if (r && r.mods) {
      neuMods(r.mods);
      LAGE.laeuft = true;
    }
    if (r && r.nichtda) {
      await wahl({
        titel: 'Quit the game first',
        text: '“Place figures” is not in the game yet. Quit Sacred and press here again. Then I install it and start the game again.',
        knoepfe: ['Got it'],
      });
      return null;
    }
    return r;
  };
  const heldenwahl = () =>
    spielbar()
      .slice()
      .sort((a, b) => b.zeit - a.zeit);
  return {
    starte,
    heldenwahl,
    wartet: wo => feld === wo,
    ende,
    hole: async (wo, d, nimm) => {
      const l = heldenwahl(),
        r = await starte('platzort', { ...d, stand: l.length ? l[0].nr : -1 });
      if (!r) return false;
      ende();
      feld = wo;
      bis = Date.now() + 18e5;
      let alt = 0;
      uhr = setInterval(async () => {
        if (Date.now() > bis) return ende();
        try {
          const x = await ruf('platzortda', { nr: r.nr });
          if (x && x.stand !== alt && feld === wo) {
            alt = x.stand;
            if (nimm(x.ort) === false) ende();
            else sag('The place from the game has arrived.');
          }
        } catch {}
      }, 1000);
      sag(r.laeuft ? 'Go into the game and click the spot.' : 'Sacred is starting. Click the spot there.');
      return true;
    },
  };
})();

const Platzbau = (() => {
  const id = l => {
      let n;
      do n = 'b' + Math.floor(Math.random() * 36 ** 8).toString(36);
      while (l.some(z => z.id === n));
      return n;
    },
    nr = wo => (wo && wo.startsWith('figuren#') ? +wo.match(/#(\d+)/)[1] - 1 : -1);
  const name = (q, z, i) =>
      z.name || ((q.schau && q.schau.namen[`figuren#${i + 1}.kreatur`]) || {}).n || (z.kreatur ? '' : 'Nobody yet'),
    ort = (q, z, i) => (z.ort ? ((q.schau && q.schau.namen[`figuren#${i + 1}.ort`]) || {}).n || '' : 'Has no place yet');
  return {
    nr,
    name,
    feld: (q, f, wo) => {
      const l = (q.w.listen.figuren = q.w.listen.figuren || []),
        an = nr(wo);
      for (const z of l) if (!z.id) z.id = id(l);
      return `<div class="feld platzliste"><div class="zeil"><b class="fn">${esc(f.n)}</b><button class="link klein" data-tu="pbspiel">${l.length ? 'change' : 'place'} in the game</button></div><ol class="qliste">${l
        .map(
          (z, i) =>
            `<li class="${i === an ? 'an' : ''}"><button class="qz" data-tu="pbwahl:${i}"><span class="qbild">${z.kreatur ? kbild(z.kreatur) : ''}</span><span><b data-pbn="${i}">${esc(name(q, z, i))}</b><small>${PLATZART[z.art] || ''}${z.weg ? ' with a route' : ''}, <span data-pbo="${i}">${esc(ort(q, z, i))}</span></small></span></button><span class="qtun"><button data-tu="bweg:figuren:${i}" aria-label="Take away" title="Take away">✕</button></span></li>${
              i === an
                ? `<li class="offen">${f.unter
                    .filter(
                      u =>
                        u.id !== 'id' &&
                        u.id !== 'weg' &&
                        (z.weg || !WEGFELD.includes(u.id)) &&
                        (!u.bei || u.bei.includes(z.art)),
                    )
                    .map(u => q.feld(u, `figuren#${i + 1}.${u.id}`))
                    .join(
                      '',
                    )}${z.weg ? `<div class="zeil pweg"><input type="hidden" data-we="b:figuren#${i + 1}.weg" value="${esc(z.weg)}"><span>${wegtext(z.weg)}</span><button class="link klein" data-tu="pbweg:${i}">Remove the route</button></div>` : ''}</li>`
                : ''
            }`,
        )
        .join(
          '',
        )}</ol>${l.length < f.zeilen ? '<div class="qneu"><button class="link klein" data-tu="bdazu:figuren">Add a figure</button></div>' : ''}<p class="fh" data-hin="${f.id}"></p></div>`;
    },
    nach: q => {
      for (const e of document.querySelectorAll('[data-pbn]')) {
        const i = +e.dataset.pbn,
          z = q.w.listen.figuren[i];
        if (z) e.textContent = name(q, z, i);
      }
      for (const e of document.querySelectorAll('[data-pbo]')) {
        const i = +e.dataset.pbo,
          z = q.w.listen.figuren[i];
        if (z) e.textContent = ort(q, z, i);
      }
    },
    marken: (q, wo) =>
      q.w.listen.figuren
        .map((z, i) => ({
          ort: z.ort,
          n: name(q, z, i),
          bild: z.kreatur ? kbild(z.kreatur) : '',
          z: String(i + 1),
          tu: 'pbwahl:' + i,
          an: i === nr(wo),
        }))
        .concat(
          ...q.w.listen.figuren.map((z, i) =>
            i !== nr(wo)
              ? []
              : wegpunkte(z.weg).map((p, k) => ({
                  ort: p.replace(' ', ', ') + ', ' + ((z.ort || '').split(',')[2] || '0').trim(),
                  n: `Route, point ${k + 1}`,
                  klein: true,
                  bild: '',
                  z: '',
                  tu: '',
                  an: false,
                })),
          ),
        ),
  };
})();

{
  let c = null,
    held = null;
  const mal = n => (n === 1 ? 'One figure is placed' : `${n} figures are placed`),
    lies = async () => {
      c = await ruf('platz');
    },
    helden = () => Spielort.heldenwahl();
  const heldwahl = () => {
    const l = helden();
    if (held === null || (held >= 0 && !l.some(x => x.nr === held))) held = l.length ? l[0].nr : -1;
    return c.laeuft
      ? ''
      : `<div class="btest"><label><b>With</b><select data-we="held" aria-label="With which hero">${l.map(x => `<option value="${x.nr}" ${x.nr === held ? 'selected' : ''}>${esc(x.name)}, level ${x.stufe}</option>`).join('')}<option value="-1" ${held < 0 ? 'selected' : ''}>Pick in the main menu</option></select></label></div>`;
  };
  const los = d =>
    arbeite(c && c.laeuft ? 'One moment …' : 'Sacred is starting …', async () => {
      const r = await Spielort.starte('platzstart', { ...d, stand: held === null ? -1 : held });
      if (!r) return;
      await lies();
      if (Z.w === 'platzieren') wneu();
      sag(r.laeuft ? 'The window is open in the game.' : 'Sacred is starting. The window opens there by itself.');
    });
  const hole = d =>
    arbeite('One moment …', async () => {
      await gang('baulies');
      const p = await ruf('platzholen', d);
      if (await W.baukasten.uebernimm(p))
        blaettern(true, () => {
          Z.wvon = 'platzieren';
          Z.w = 'baukasten';
          male();
          wtakt();
        });
    });
  const zeile = f =>
    `<li><span class="qbild">${kbild(f.k)}</span><span><b>${esc(f.n)}</b>${PLATZART[f.a]}${f.weg ? ' with a route' : ''}, ${esc(f.o)}</span></li>`;
  W.platzieren = {
    auf: lies,
    links: () => {
      if (!c.spiel)
        return wlinks(
          'mods/ancaria-platzieren.webp',
          'Build in the game',
          '',
          '<p class="t">In the game, pick figures, enemies and merchants with the mouse and put them down. Then turn them into your mod here.</p>',
        );
      const n = c.figuren.length,
        spiel = `${c.laeuft ? 'Open in the game' : 'Play and place'}`;
      if (!c.gear)
        return wlinks(
          'mods/ancaria-platzieren.webp',
          'Build in the game',
          '',
          '<p class="t">Your game needs Sacred Gear for this. Without it, it loads no mods.</p>',
          '<button class="stempel" data-tu="gearholen">Get Sacred Gear</button>',
        );
      if (c.fehler === 'kaputt')
        return wlinks(
          'mods/ancaria-platzieren.webp',
          'The list is damaged',
          '',
          '<p class="t">What you placed in the game was not written down completely. Your mods are not affected.</p><p class="t">I put the old list aside, then you can start again.</p>',
          '<button class="stempel" data-tu="platzweg">Put aside</button>',
        );
      if (!n)
        return wlinks(
          'mods/ancaria-platzieren.webp',
          'Build in the game',
          '',
          `<p class="t">In the game, go where something should stand. Pick a figure, an enemy or a merchant with the mouse and click the ground. Then turn it into your mod here.</p>${heldwahl()}${c.laeuft ? '<p class="leise">In the game, the J key opens the window too.</p>' : ''}`,
          `<button class="stempel" data-tu="pspiel">${spiel}</button>`,
        );
      const ziel = c.in ? `Add to “${esc(c.inname)}”` : c.entwurf ? 'Add to your mod' : 'Turn it into a mod';
      return wlinks(
        'mods/ancaria-platzieren.webp',
        `${mal(n)} ready`,
        '',
        `<p class="t">${c.in ? `You moved things in “${esc(c.inname)}” in the game. Take another look at it in the Mod builder before you add it.` : 'In the Mod builder you give them names and words and build the mod.'}</p>${heldwahl()}`,
        `<button class="stempel" data-tu="pmod">${ziel}</button><button class="link" data-tu="pspiel">${c.laeuft ? 'Open in the game' : 'Place more'}</button>`,
      );
    },
    rechts: () => {
      if (!c.spiel) return wkopf('First your game') + ohneSpiel();
      const andere = c.projekte.filter(p => p.ordner !== c.in);
      if (!c.figuren.length)
        return `${wkopf(c.projekte.length ? 'Already placed' : 'This is how it looks')}${c.projekte.length ? `<div class="rolle platzmods" id="wliste">${c.projekte.map((p, i) => `<div class="liste projekt"><span><b>${esc(p.n)}</b>${p.zahl === 1 ? 'One figure' : `${p.zahl} figures`}, ${datum(p.zeit)}</span><button class="link klein" data-tu="paendern:${i}">Change</button></div>`).join('')}</div>` : '<div class="platzbild"><img src="bilder/platzieren.webp" alt="The window in the game"></div>'}`;
      return `${wkopf('Placed in the game')}<div class="rolle platzmods" id="wliste"><ul class="liste platzfund">${c.figuren.map(zeile).join('')}</ul>${andere.length && !c.in && !c.entwurf ? `<h3 class="abschnitt">Or add them to a mod</h3>${andere.map(p => `<div class="liste projekt"><span><b>${esc(p.n)}</b>${p.zahl === 1 ? 'One figure' : `${p.zahl} figures`}, ${datum(p.zeit)}</span><button class="link klein" data-tu="pdazu:${c.projekte.indexOf(p)}">Add</button></div>`).join('')}` : ''}</div><div class="fuss"><span></span><button class="link" data-tu="pfort">Discard</button></div>`;
    },
    setzt: (k, x) => {
      if (k === 'held') held = +x;
    },
    takt: async () => {
      if (document.activeElement && document.activeElement.tagName === 'SELECT') return;
      try {
        const alt = JSON.stringify(c);
        await lies();
        if (Z.w === 'platzieren' && alt !== JSON.stringify(c)) {
          const y = $('#wliste') ? $('#wliste').scrollTop : 0;
          wneu();
          if ($('#wliste')) $('#wliste').scrollTop = y;
        }
      } catch {}
    },
  };
  Object.assign(WTU, {
    pbweg: i => {
      const e = document.querySelector(`[data-we="b:figuren#${+i + 1}.weg"]`);
      if (!e) return;
      e.value = '';
      e.dispatchEvent(new Event('input', { bubbles: true }));
      wneu();
    },
    pspiel: () => los({}),
    pmod: () => hole(c.in ? { ordner: c.in } : { entwurf: c.entwurf }),
    pdazu: i => hole({ ordner: c.projekte[+i].ordner }),
    paendern: i =>
      arbeite('One moment …', async () => {
        if (await W.baukasten.oeffne(c.projekte[+i].ordner))
          blaettern(true, () => {
            Z.wvon = 'platzieren';
            Z.w = 'baukasten';
            male();
            wtakt();
          });
      }),
    platzweg: () =>
      arbeite('', async () => {
        await ruf('platzweg');
        await lies();
        wneu();
        sag('The old list is put aside now.');
      }),
    pfort: async () => {
      if (
        await frage('Discard these figures?', 'They also disappear in the game. Your finished mods stay as they are.', 'Discard')
      )
        arbeite('', async () => {
          await ruf('platzfertig', { nummer: c.nummer, stand: c.stand });
          await lies();
          wneu();
        });
    },
  });
}
