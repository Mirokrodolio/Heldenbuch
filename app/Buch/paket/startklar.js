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
      const l = r.kann ? ['Abbrechen', 'So starten, wie es ist', 'Einrichten und spielen'] : ['Abbrechen', 'Trotzdem starten'],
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
    bild: () => ((LAGE.grafik || {}).bildDa || (LAGE.grafik || {}).sacraDa ? 'Einschalten' : 'Einbauen'),
    reste: () => 'Beiseitelegen',
    farben: () => 'Umstellen',
    kompat: () => 'Ausschalten',
    sprache: () => 'Umstellen',
    speicher: () => 'Umstellen',
    umleitung: () => 'Holen',
    vorspann: () => 'Weglassen',
    rechte: () => 'Erlauben',
  };
  const zeile = p =>
    `<li class="${p.s === 'info' ? 'ruhig' : p.s} mitknopf"><i></i><div><b>${esc(p.n)}</b><p>${esc(p.t)}</p>${p.mehr ? (auf[p.id] ? `<p class="skmehr">${esc(p.mehr)}</p>` : `<button class="wort skauf" data-tu="skauf:${p.id}">Genauer</button>`) : ''}${p.seite ? `<button class="wort skauf" data-tu="webseite:${p.seite}">Seite von ${p.seite === 'sacra' ? 'Bardur' : 'kirides'} öffnen</button>` : ''}</div>${p.kann && KN[p.id] ? `<button class="stempel klein" data-tu="${p.id === 'rechte' ? 'alsadmin' : 'skpunkt:' + p.id}">${KN[p.id]()}</button>` : p.hin ? `<button class="stempel klein" data-tu="${p.hin}">Ansehen</button>` : p.id === 'stand' ? '<button class="stempel klein" data-tu="skstand">Zurückholen</button>' : ''}</li>`;
  const ORDNUNG = ['stopp', 'achtung', 'info', 'gut'];
  const ergebnis = () =>
    !erg
      ? ''
      : erg.gut === false
        ? `<div class="ergebnis schlecht"><p><b>Es hat nicht geklappt.</b> ${esc(erg.satz)} Pack als Nächstes einen Bericht, dann kann dir jemand helfen.</p><div><button class="link" data-tu="skso">Trotzdem spielen</button><button class="stempel klein" data-tu="wz:hilfe">Bericht packen</button></div></div>`
        : `<div class="ergebnis gut"><p><b>${erg.gut ? 'Es klappt.' : 'Eingerichtet.'}</b> ${esc(erg.satz || 'Ausprobiert habe ich es nicht.')}</p><div><button class="stempel klein" data-tu="skspielen">Sacred spielen</button></div></div>`;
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
        'Startet Sacred nicht?',
        '',
        `<p class="t">${c.laeuft ? 'Sacred läuft gerade. Beende es, dann kann ich etwas ändern.' : !o.length ? (c.lief || !c.testbar ? 'Hier ist alles in Ordnung.' : 'Ich sehe nichts, was stört. Ob Sacred wirklich startet, zeigt der Test.') : !k && c.testbar ? 'Der Test kann es noch einmal versuchen. Rechts steht, was sonst hilft.' : k === o.length ? `${k === 1 ? 'Eine Sache' : k + ' Dinge'} kann ich für dich richten.` : k ? 'Einiges davon kann ich für dich richten.' : 'Das kann ich nicht selbst richten. Rechts steht, was hilft.'}</p>${c.testbar ? '<p class="leise" style="margin-top:.7rem">Der Test startet Sacred kurz, ohne dass du etwas siehst oder hörst. Bis es klappt, versuche ich höchstens drei Einstellungen.</p>' : ''}${k || c.testbar ? '<p class="leise" style="margin-top:.7rem">Vorher sichere ich deine Spielstände.</p>' : ''}`,
        c.laeuft || (!k && !c.testbar)
          ? ''
          : `<button class="stempel" data-tu="skalles">${c.testbar ? 'Alles richten und testen' : 'Alles richten'}</button>`,
      );
    },
    rechts: () =>
      `${wkopf('Was ich gefunden habe')}${ergebnis()}<ul class="liste rolle punkte skliste" id="wliste">${ORDNUNG.flatMap(s =>
        c.punkte.filter(p => p.s === s),
      )
        .map(zeile)
        .join(
          '',
        )}${c.zurueck.length ? `<li class="bereich"><h2>Geändert habe ich</h2></li>${c.zurueck.map(z => `<li class="gut mitknopf"><i></i><div><b>${esc(z.n)}</b><p>${esc(z.t)}</p></div><button class="link klein" data-tu="skzurueck:${esc(z.id)}">${z.id.startsWith('beiseite') ? 'Zurücklegen' : 'Zurückstellen'}</button></li>`).join('')}` : ''}</ul>`,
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
      arbeite('Einen Moment …', async () => {
        if ((await richten('test')) !== null) {
          await neu();
          wneu();
        }
      }),
    skpunkt: id =>
      arbeite('Einen Moment …', async () => {
        const w = await gang('startpunkt', { id });
        if (w === undefined || w.neustart) return;
        erg = null;
        await neu(w);
        wneu();
        sag('Erledigt.');
      }),
    skzurueck: async was => {
      const g = (LAGE.grafik || {}).aktiv;
      if (
        was.startsWith('beiseite') &&
        ['SacredBild', 'SacraAncaria'].includes(g) &&
        !(await frage(
          'Alte Dateien zurücklegen?',
          g === 'SacredBild'
            ? 'Dann gilt wieder die alte Grafik. SacredBild geht dafür aus und bleibt liegen. Mods laufen so nicht.'
            : 'Dann gilt wieder die alte Grafik. Sacra Ancaria geht dafür aus und bleibt liegen. Mods laufen so nicht.',
          'Zurücklegen',
        ))
      )
        return;
      await arbeite('Einen Moment …', async () => {
        erg = null;
        await neu(await ruf('startzurueck', { was }));
        wneu();
        sag('Es ist wieder wie vorher.');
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
          'Trotzdem spielen?',
          'Im Test kam Sacred nicht ins Hauptmenü. Wenn der Bildschirm schwarz bleibt, drück Alt+F4.',
          'Trotzdem spielen',
        )
      )
        await TU.start('menue');
    },
    skricht: () =>
      arbeite('Einen Moment …', async () => {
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
        sag('Sacred startet. Viel Spaß!');
      }),
    skweg: () =>
      arbeite('Sacred wird beendet …', async () => {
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
    if (LAGE.schutz) return void sag('Windows lässt mich den Spielordner immer noch nicht ändern.', true);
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
