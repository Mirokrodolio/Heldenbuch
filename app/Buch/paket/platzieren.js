'use strict';
const WEGFELD = ['wegart', 'gang', 'pause'],
  wegpunkte = t =>
    (t || '')
      .split(',')
      .map(p => p.trim())
      .filter(Boolean),
  wegtext = t => {
    const n = wegpunkte(t).length;
    return n === 1 ? 'Laufweg mit einem Punkt' : `Laufweg mit ${n} Punkten`;
  };
const PLATZART = { figur: 'Figur', gegner: 'Gegner', haendler: 'Händler', schmied: 'Schmied', kampfkunst: 'Kombomeister' };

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
      r = (await frage(
        'Trotzdem spielen?',
        'Deine Spielstände ließen sich vorher nicht sichern.\n\n' + r.text,
        'Trotzdem spielen',
      ))
        ? await ruf(tu, { ...d, ohnesichern: true })
        : null;
    if (r && r.mods) {
      neuMods(r.mods);
      LAGE.laeuft = true;
    }
    if (r && r.nichtda) {
      await wahl({
        titel: 'Beende zuerst das Spiel',
        text: '„Figuren aufstellen“ ist noch nicht im Spiel. Beende Sacred und drück hier noch einmal. Dann baue ich es ein und starte neu.',
        knoepfe: ['Verstanden'],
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
            else sag('Der Ort aus dem Spiel ist da.');
          }
        } catch {}
      }, 1000);
      sag(r.laeuft ? 'Geh ins Spiel und klick auf die Stelle.' : 'Sacred startet. Klick dort auf die Stelle.');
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
      z.name || ((q.schau && q.schau.namen[`figuren#${i + 1}.kreatur`]) || {}).n || (z.kreatur ? '' : 'Noch niemand'),
    ort = (q, z, i) => (z.ort ? ((q.schau && q.schau.namen[`figuren#${i + 1}.ort`]) || {}).n || '' : 'Hat noch keinen Platz');
  return {
    nr,
    name,
    feld: (q, f, wo) => {
      const l = (q.w.listen.figuren = q.w.listen.figuren || []),
        an = nr(wo);
      for (const z of l) if (!z.id) z.id = id(l);
      return `<div class="feld platzliste"><div class="zeil"><b class="fn">${esc(f.n)}</b><button class="link klein" data-tu="pbspiel">Im Spiel ${l.length ? 'ändern' : 'aufstellen'}</button></div><ol class="qliste">${l
        .map(
          (z, i) =>
            `<li class="${i === an ? 'an' : ''}"><button class="qz" data-tu="pbwahl:${i}"><span class="qbild">${z.kreatur ? kbild(z.kreatur) : ''}</span><span><b data-pbn="${i}">${esc(name(q, z, i))}</b><small>${PLATZART[z.art] || ''}${z.weg ? ' mit Laufweg' : ''}, <span data-pbo="${i}">${esc(ort(q, z, i))}</span></small></span></button><span class="qtun"><button data-tu="bweg:figuren:${i}" aria-label="Wegnehmen" title="Wegnehmen">✕</button></span></li>${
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
                    )}${z.weg ? `<div class="zeil pweg"><input type="hidden" data-we="b:figuren#${i + 1}.weg" value="${esc(z.weg)}"><span>${wegtext(z.weg)}</span><button class="link klein" data-tu="pbweg:${i}">Laufweg wegnehmen</button></div>` : ''}</li>`
                : ''
            }`,
        )
        .join(
          '',
        )}</ol>${l.length < f.zeilen ? '<div class="qneu"><button class="link klein" data-tu="bdazu:figuren">Figur hinzufügen</button></div>' : ''}<p class="fh" data-hin="${f.id}"></p></div>`;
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
                  n: 'Laufweg, Punkt ' + (k + 1),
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
  const mal = n => (n === 1 ? 'Eine Figur steht' : `${n} Figuren stehen`),
    lies = async () => {
      c = await ruf('platz');
    },
    helden = () => Spielort.heldenwahl();
  const heldwahl = () => {
    const l = helden();
    if (held === null || (held >= 0 && !l.some(x => x.nr === held))) held = l.length ? l[0].nr : -1;
    return c.laeuft
      ? ''
      : `<div class="btest"><label><b>Mit</b><select data-we="held" aria-label="Mit welchem Helden">${l.map(x => `<option value="${x.nr}" ${x.nr === held ? 'selected' : ''}>${esc(x.name)}, Stufe ${x.stufe}</option>`).join('')}<option value="-1" ${held < 0 ? 'selected' : ''}>Im Hauptmenü aussuchen</option></select></label></div>`;
  };
  const los = d =>
    arbeite(c && c.laeuft ? 'Einen Moment …' : 'Sacred startet …', async () => {
      const r = await Spielort.starte('platzstart', { ...d, stand: held === null ? -1 : held });
      if (!r) return;
      await lies();
      if (Z.w === 'platzieren') wneu();
      sag(r.laeuft ? 'Das Fenster ist im Spiel offen.' : 'Sacred startet. Das Fenster geht dort von selbst auf.');
    });
  const hole = d =>
    arbeite('Einen Moment …', async () => {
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
    `<li><span class="qbild">${kbild(f.k)}</span><span><b>${esc(f.n)}</b>${PLATZART[f.a]}${f.weg ? ' mit Laufweg' : ''}, ${esc(f.o)}</span></li>`;
  W.platzieren = {
    auf: lies,
    links: () => {
      if (!c.spiel)
        return wlinks(
          'mods/ancaria-platzieren.webp',
          'Im Spiel bauen',
          '',
          '<p class="t">Such dir im Spiel mit der Maus Figuren, Gegner und Händler aus und stell sie hin. Danach machst du hier daraus deinen Mod.</p>',
        );
      const n = c.figuren.length,
        spiel = `${c.laeuft ? 'Im Spiel öffnen' : 'Spielen und aufstellen'}`;
      if (!c.gear)
        return wlinks(
          'mods/ancaria-platzieren.webp',
          'Im Spiel bauen',
          '',
          '<p class="t">Dafür braucht dein Spiel Sacred Gear. Ohne das lädt es keine Mods.</p>',
          '<button class="stempel" data-tu="gearholen">Sacred Gear holen</button>',
        );
      if (c.fehler === 'kaputt')
        return wlinks(
          'mods/ancaria-platzieren.webp',
          'Die Liste ist beschädigt',
          '',
          '<p class="t">Was du im Spiel aufgestellt hast, wurde nicht ganz aufgeschrieben. Deine Mods sind davon nicht betroffen.</p><p class="t">Ich lege die alte Liste beiseite, dann kannst du neu anfangen.</p>',
          '<button class="stempel" data-tu="platzweg">Beiseite legen</button>',
        );
      if (!n)
        return wlinks(
          'mods/ancaria-platzieren.webp',
          'Im Spiel bauen',
          '',
          `<p class="t">Geh im Spiel dorthin, wo etwas stehen soll. Such dir mit der Maus eine Figur, einen Gegner oder einen Händler aus und klick auf den Boden. Danach machst du hier daraus deinen Mod.</p>${heldwahl()}${c.laeuft ? '<p class="leise">Im Spiel öffnet auch die Taste J das Fenster.</p>' : ''}`,
          `<button class="stempel" data-tu="pspiel">${spiel}</button>`,
        );
      const ziel = c.in ? `In „${esc(c.inname)}“ übernehmen` : c.entwurf ? 'In deinen Mod übernehmen' : 'Mod daraus machen';
      return wlinks(
        'mods/ancaria-platzieren.webp',
        `${mal(n)} bereit`,
        '',
        `<p class="t">${c.in ? `Du hast „${esc(c.inname)}“ im Spiel umgestellt. Schau es dir im Baukasten noch einmal an, bevor du es übernimmst.` : 'Im Baukasten gibst du ihnen Namen und Worte und baust den Mod.'}</p>${heldwahl()}`,
        `<button class="stempel" data-tu="pmod">${ziel}</button><button class="link" data-tu="pspiel">${c.laeuft ? 'Im Spiel öffnen' : 'Weiter aufstellen'}</button>`,
      );
    },
    rechts: () => {
      if (!c.spiel) return wkopf('Zuerst dein Spiel') + ohneSpiel();
      const andere = c.projekte.filter(p => p.ordner !== c.in);
      if (!c.figuren.length)
        return `${wkopf(c.projekte.length ? 'Schon aufgestellt' : 'So sieht das aus')}${c.projekte.length ? `<div class="rolle platzmods" id="wliste">${c.projekte.map((p, i) => `<div class="liste projekt"><span><b>${esc(p.n)}</b>${p.zahl === 1 ? 'Eine Figur' : p.zahl + ' Figuren'}, ${datum(p.zeit)}</span><button class="link klein" data-tu="paendern:${i}">Ändern</button></div>`).join('')}</div>` : '<div class="platzbild"><img src="bilder/platzieren.webp" alt="Das Fenster im Spiel"></div>'}`;
      return `${wkopf('Im Spiel aufgestellt')}<div class="rolle platzmods" id="wliste"><ul class="liste platzfund">${c.figuren.map(zeile).join('')}</ul>${andere.length && !c.in && !c.entwurf ? `<h3 class="abschnitt">Oder zu einem Mod dazustellen</h3>${andere.map(p => `<div class="liste projekt"><span><b>${esc(p.n)}</b>${p.zahl === 1 ? 'Eine Figur' : p.zahl + ' Figuren'}, ${datum(p.zeit)}</span><button class="link klein" data-tu="pdazu:${c.projekte.indexOf(p)}">Dazustellen</button></div>`).join('')}` : ''}</div><div class="fuss"><span></span><button class="link" data-tu="pfort">Verwerfen</button></div>`;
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
      arbeite('Einen Moment …', async () => {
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
        sag('Die alte Liste liegt jetzt beiseite.');
      }),
    pfort: async () => {
      if (
        await frage(
          'Diese Figuren verwerfen?',
          'Sie verschwinden auch im Spiel. Deine fertigen Mods bleiben, wie sie sind.',
          'Verwerfen',
        )
      )
        arbeite('', async () => {
          await ruf('platzfertig', { nummer: c.nummer, stand: c.stand });
          await lies();
          wneu();
        });
    },
  });
}
