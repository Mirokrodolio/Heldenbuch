'use strict';
const Startklar = (() => {
  let c = null,
    erg = null,
    auf = {};
  const richten = async (fuer, tu = 'startrichten') => {
    const w = await gang(tu, { fuer, test: fuer === 'test' });
    if (w === undefined || (w && w.neustart)) return null;
    await lageNeu();
    erg = w;
    ruf('vorfall')
      .then(v => {
        Z.vorfall = v;
      })
      .catch(() => {});
    return w.gut !== false;
  };
  const zeigen = async () => {
    c = await ruf('startklar');
    if (Z.w === 'startklar') return wneu();
    blaettern(true, () => {
      Z.wvon = Z.w;
      Z.w = 'startklar';
      male();
      wtakt();
    });
  };
  const klaeren = async r => {
    if (r.frage === 'startklar') {
      const l = r.kann ? ['Cancel', 'Start it as it is', 'Set up and play'] : ['Cancel', 'Start anyway'],
        a = await wahl({ titel: r.titel, text: r.text, punkte: r.tut, unten: r.unten, knoepfe: l });
      if (a.knopf === 0) return null;
      if (a.knopf === 1) return { so: true };
    }
    const gut = await richten('spielen', r.frage === 'startprobe' ? 'startprobe' : 'startrichten');
    if (gut) return { gerichtet: true };
    if (gut === false) await zeigen();
    return null;
  };

  const KN = {
    bild: () => ((LAGE.grafik || {}).bildDa || (LAGE.grafik || {}).sacraDa ? 'Switch on' : 'Install'),
    reste: () => 'Set aside',
    farben: () => 'Switch',
    kompat: () => 'Switch off',
    sprache: () => 'Switch',
    speicher: () => 'Switch',
    umleitung: () => 'Get',
    vorspann: () => 'Skip it',
    rechte: () => 'Allow',
  };
  const zeile = p =>
    `<li class="${p.s === 'info' ? 'ruhig' : p.s} mitknopf"><i></i><div><b>${esc(p.n)}</b><p>${esc(p.t)}</p>${p.mehr ? (auf[p.id] ? `<p class="skmehr">${esc(p.mehr)}</p>` : `<button class="wort skauf" data-tu="skauf:${p.id}">Details</button>`) : ''}${p.seite ? `<button class="wort skauf" data-tu="webseite:${p.seite}">Open the page by ${p.seite === 'sacra' ? 'Bardur' : 'kirides'}</button>` : ''}</div>${p.kann && KN[p.id] ? `<button class="stempel klein" data-tu="${p.id === 'rechte' ? 'alsadmin' : 'skpunkt:' + p.id}">${KN[p.id]()}</button>` : p.hin ? `<button class="stempel klein" data-tu="${p.hin}">View</button>` : p.id === 'stand' ? '<button class="stempel klein" data-tu="skstand">Restore</button>' : ''}</li>`;
  const ORDNUNG = ['stopp', 'achtung', 'info', 'gut'];
  const ergebnis = () =>
    !erg
      ? ''
      : erg.gut === false
        ? `<div class="ergebnis schlecht"><p><b>It did not work.</b> ${esc(erg.satz)} Pack a report next, then someone can help you.</p><div><button class="link" data-tu="skso">Play anyway</button><button class="stempel klein" data-tu="wz:hilfe">Pack a report</button></div></div>`
        : `<div class="ergebnis gut"><p><b>${erg.gut ? 'It works.' : 'All set up.'}</b> ${esc(erg.satz || 'I have not tried it out.')}</p><div><button class="stempel klein" data-tu="skspielen">Play Sacred</button></div></div>`;
  W.startklar = {
    auf: async () => {
      c = await ruf('startklar');
      erg = null;
      auf = {};
    },
    zu: () => {
      erg = null;
    },
    links: () => {
      const o = c.punkte.filter(p => p.s === 'stopp' || p.s === 'achtung'),
        k = o.filter(p => p.kann).length;
      return wlinks(
        UNTER,
        'Sacred does not start?',
        '',
        `<p class="t">${c.laeuft ? 'Sacred is running. Quit it, then I can change things.' : !o.length ? (c.lief || !c.testbar ? 'Everything is fine here.' : 'I see nothing in the way. The test shows whether Sacred really starts.') : !k && c.testbar ? 'The test can try once more. The right page says what else helps.' : k === o.length ? `I can fix ${k === 1 ? 'one thing' : `${k} things`} for you.` : k ? 'I can fix some of this for you.' : 'I cannot fix this myself. The right page says what helps.'}</p>${c.testbar ? '<p class="leise" style="margin-top:.7rem">The test starts Sacred briefly, without you seeing or hearing anything. I try up to three settings until it works.</p>' : ''}${k || c.testbar ? '<p class="leise" style="margin-top:.7rem">I back up your saves first.</p>' : ''}`,
        c.laeuft || (!k && !c.testbar)
          ? ''
          : `<button class="stempel" data-tu="skalles">${c.testbar ? 'Fix everything and test' : 'Fix everything'}</button>`,
      );
    },
    rechts: () =>
      `${wkopf('What I found')}${ergebnis()}<ul class="liste rolle punkte skliste" id="wliste">${ORDNUNG.flatMap(s =>
        c.punkte.filter(p => p.s === s),
      )
        .map(zeile)
        .join(
          '',
        )}${c.zurueck.length ? `<li class="bereich"><h2>What I changed</h2></li>${c.zurueck.map(z => `<li class="gut mitknopf"><i></i><div><b>${esc(z.n)}</b><p>${esc(z.t)}</p></div><button class="link klein" data-tu="skzurueck:${esc(z.id)}">${z.id.startsWith('beiseite') ? 'Put back' : 'Undo'}</button></li>`).join('')}` : ''}</ul>`,
  };
  const neu = async j => {
    await lageNeu();
    c = j || (await ruf('startklar'));
  };
  Object.assign(TU, {
    skauf: id => {
      auf[id] = 1;
      const e = $('#wliste'),
        y = e ? e.scrollTop : 0;
      rechts();
      $('#wliste').scrollTop = y;
    },
    skalles: () =>
      arbeite('One moment …', async () => {
        if ((await richten('test')) !== null) {
          await neu();
          wneu();
        }
      }),
    skpunkt: id =>
      arbeite('One moment …', async () => {
        const w = await gang('startpunkt', { id });
        if (w === undefined || w.neustart) return;
        erg = null;
        await neu(w);
        wneu();
        sag('Done.');
      }),
    skzurueck: async was => {
      const g = (LAGE.grafik || {}).aktiv;
      if (
        was.startsWith('beiseite') &&
        ['SacredBild', 'SacraAncaria'].includes(g) &&
        !(await frage(
          'Put the old files back?',
          g === 'SacredBild'
            ? 'The old graphics are used again. SacredBild is switched off for that and stays there. Mods do not run this way.'
            : 'Then the old graphics apply again. Sacra Ancaria is switched off for that and stays there. Mods do not run this way.',
          'Put back',
        ))
      )
        return;
      await arbeite('One moment …', async () => {
        erg = null;
        await neu(await ruf('startzurueck', { was }));
        wneu();
        sag('Everything is as it was before.');
      });
    },
    skstand: () => {
      TU.wzzu();
      TU.k('hilfe');
      return TU.kfrueher ? TU.kfrueher() : TU.sicherungen();
    },
    skspielen: () => TU.start('menue'),
    skso: async () => {
      if (
        await frage(
          'Play anyway?',
          'In the test Sacred did not reach the main menu. If the screen stays black, press Alt+F4.',
          'Play anyway',
        )
      )
        await TU.start('menue');
    },
    skricht: () =>
      arbeite('One moment …', async () => {
        const gut = await richten('spielen');
        if (gut === null) return;
        if (!gut) return zeigen();
        const exe = await welches();
        if (exe === null) return;
        const da = await starten({ weise: Z.weise, stand: -1, gerichtet: true, exe });
        if (!da) return;
        neuMods(da);
        LAGE.laeuft = true;
        male();
        sag('Sacred is starting. Have fun!');
      }),
    skweg: () =>
      arbeite('Quitting Sacred …', async () => {
        await ruf('startabraeumen');
        Z.haengt = false;
        LAGE.laeuft = false;
        await lageNeu();
        await zeigen();
      }),
  });
  (function weiter() {
    if (!window.fertig) return void setTimeout(weiter, 150);
    const w = LAGE.weiter;
    if (!w) return;
    if (LAGE.schutz) return void sag('Windows still does not let me change the game folder.', true);
    if (w === 'spielen') TU.skricht();
    else TU.wz('startklar').then(() => w === 'test' && TU.skalles());
  })();
  return {
    klaeren,
    haengt: async () => {
      const h = !!LAGE.laeuft && (await ruf('starthaengt'));
      if (h !== !!Z.haengt) {
        Z.haengt = h;
        if (Z.k === 'spielen' && !Z.w) rechts();
      }
    },
  };
})();
