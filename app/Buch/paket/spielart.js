'use strict';
const Spielarten = (() => {
  const a = () => LAGE.spielart || { anderswo: [] };
  const zeile = () => {
    const x = a();
    if (x.leer)
      return `<p class="leise artzeile">${esc(x.warnung)}${x.woanders && !LAGE.laeuft ? ' <button class="link klein" data-tu="weltheim">Die in meinem Spielordner nehmen</button>' : ''}</p>`;
    return !x.wo && !x.anderswo.length
      ? ''
      : `<p class="leise artzeile">${esc(x.wo || '')}${x.anderswo.map(o => ` ${esc(o.satz)}${LAGE.laeuft ? '' : ` <button class="link klein" data-tu="staendeholen:${o.von}">Herholen</button>`}`).join('')}</p>`;
  };
  const karte = (tiere, n, t) =>
    `<li class="einstz"><div><h3>${n}</h3><p>${t}</p></div>${a().tiere === tiere ? '<span class="an" style="color:var(--patina);font:700 1.25rem Texturina,serif">Ist an</span>' : `<button class="stempel klein" data-tu="welt:${tiere ? 'tiere' : 'alt'}">Nehmen</button>`}</li>`;
  const wahl = () => {
    const x = a();
    return `${!x.leer && x.woanders && !x.tiere ? `<p class="leise" style="margin-top:1rem">Sacra Ancaria nimmt gerade Spielstände aus einem anderen Ordner: ${esc(x.woanders)}. <button class="link klein" data-tu="weltheim">Die in meinem Spielordner nehmen</button></p>` : ''}${x.leer && x.woanders ? `<div class="ergebnis schlecht" style="margin-top:1rem"><p>${esc(x.warnung)}</p><div class="ktun"><button class="stempel klein" data-tu="weltheim">Die in meinem Spielordner nehmen</button></div></div>` : x.warnung ? `<div class="ergebnis schlecht" style="margin-top:1rem"><p>${esc(x.warnung)}</p>${!x.leer && (LAGE.grafik || {}).bildDa ? '<div class="ktun"><button class="stempel klein" data-tu="grafikwechsel:SacredBild">SacredBild einschalten</button></div>' : ''}</div>` : ''}${x.wahl && !x.leer && LAGE.grafik.aktiv === 'SacraAncaria' ? `<h2 style="margin-top:1.3rem;font-size:2.1rem">Welche Welt?</h2><ul class="liste" style="flex:none;margin-top:.3rem">${karte(false, 'Wie früher', 'Die Welt, wie du sie kennst, neu gemalt. Mit deinen gewohnten Spielständen.')}${karte(true, 'Mit neuen Tieren und volleren Städten', 'Hat eigene Spielstände. Deine bisherigen nehme ich als Kopie mit.')}</ul>${x.merktnicht ? '<p class="leise" style="margin-top:.5rem">Manche Mods, zum Beispiel Begleiter und Erfolge, merken sich in dieser Welt nichts zu einem einzelnen Spielstand.</p>' : ''}` : ''}`;
  };
  const gewechselt = async () => {
    for (const k in HE) delete HE[k];
    Z.datei = null;
    Z.zuletzt = {};
    Z.geholt = 0;
    const f = erster();
    if (f) {
      await hole(f).catch(() => {});
      if (HE[f]) Z.datei = f;
    }
    if (B) heldAuf();
  };
  const offene = async () => {
    const l = ungesp();
    return (
      !l.length ||
      (await frage(
        'Noch nicht gespeichert',
        `Du hast ${aufzaehlen(l)} geändert, aber nicht gespeichert. Danach können andere Spielstände gelten, dann ist die Änderung weg.`,
        'Trotzdem umstellen',
      ))
    );
  };
  const satz = sonst => {
    const t = a().satz || sonst;
    if (t) sag(t);
  };
  Object.assign(TU, {
    welt: async w => {
      if (LAGE.laeuft) {
        sag('Beende zuerst Sacred, dann kannst du umstellen.', true);
        return;
      }
      if (!(await offene())) return;
      await arbeite('Die Spielstände werden bereitgelegt …', async () => {
        await lageNeu(await ruf('spielartwahl', { tiere: w === 'tiere' }));
        links();
        rechts();
        satz('Umgestellt. Gilt ab dem nächsten Start.');
      });
    },
    weltheim: async () => {
      if (LAGE.laeuft) {
        sag('Beende zuerst Sacred, dann kannst du umstellen.', true);
        return;
      }
      if (
        !(await offene()) ||
        !(await frage(
          'Die Spielstände in deinem Spielordner nehmen?',
          `Dann gelten wieder die Spielstände, die bei deinem Sacred im Ordner save liegen. In ${a().woanders} ändere ich nichts.`,
          'Nehmen',
        ))
      )
        return;
      await arbeite('Die Spielstände werden bereitgelegt …', async () => {
        await lageNeu(await ruf('spielartheim'));
        await gewechselt();
        links();
        rechts();
        satz('Umgestellt. Gilt ab dem nächsten Start.');
      });
    },
    staendeholen: von =>
      arbeite('Die Spielstände werden kopiert …', async () => {
        await lageNeu(await ruf('staendeholen', { von, spielart: a().id }));
        if (!Z.datei) {
          const f = erster();
          if (f) await waehle(f);
        }
        links();
        rechts();
        satz('Fertig.');
      }),
  });
  return { zeile, wahl, gewechselt, offene, satz };
})();
