'use strict';
const Spielarten = (() => {
  const a = () => LAGE.spielart || { anderswo: [] };
  const zeile = () => {
    const x = a();
    if (x.leer)
      return `<p class="leise artzeile">${esc(x.warnung)}${x.woanders && !LAGE.laeuft ? ' <button class="link klein" data-tu="weltheim">Use the ones in my game folder</button>' : ''}</p>`;
    return !x.wo && !x.anderswo.length
      ? ''
      : `<p class="leise artzeile">${esc(x.wo || '')}${x.anderswo.map(o => ` ${esc(o.satz)}${LAGE.laeuft ? '' : ` <button class="link klein" data-tu="staendeholen:${o.von}">Bring here</button>`}`).join('')}</p>`;
  };
  const karte = (tiere, n, t) =>
    `<li class="einstz"><div><h3>${n}</h3><p>${t}</p></div>${a().tiere === tiere ? '<span class="an" style="color:var(--patina);font:700 1.25rem Texturina,serif">Is on</span>' : `<button class="stempel klein" data-tu="welt:${tiere ? 'tiere' : 'alt'}">Choose</button>`}</li>`;
  const wahl = () => {
    const x = a();
    return `${!x.leer && x.woanders && !x.tiere ? `<p class="leise" style="margin-top:1rem">Sacra Ancaria is using saves from another folder right now: ${esc(x.woanders)}. <button class="link klein" data-tu="weltheim">Use the ones in my game folder</button></p>` : ''}${x.leer && x.woanders ? `<div class="ergebnis schlecht" style="margin-top:1rem"><p>${esc(x.warnung)}</p><div class="ktun"><button class="stempel klein" data-tu="weltheim">Use the ones in my game folder</button></div></div>` : x.warnung ? `<div class="ergebnis schlecht" style="margin-top:1rem"><p>${esc(x.warnung)}</p>${!x.leer && (LAGE.grafik || {}).bildDa ? '<div class="ktun"><button class="stempel klein" data-tu="grafikwechsel:SacredBild">Switch on SacredBild</button></div>' : ''}</div>` : ''}${x.wahl && !x.leer && LAGE.grafik.aktiv === 'SacraAncaria' ? `<h2 style="margin-top:1.3rem;font-size:2.1rem">Which world?</h2><ul class="liste" style="flex:none;margin-top:.3rem">${karte(false, 'As it used to be', 'The world as you know it, newly painted. With your usual saves.')}${karte(true, 'With new animals and fuller towns', 'Has saves of its own. I bring copies of your present ones.')}</ul>${x.merktnicht ? '<p class="leise" style="margin-top:.5rem">Some mods, for example companions and achievements, remember nothing for a single save in this world.</p>' : ''}` : ''}`;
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
        'Not saved yet',
        `You changed ${aufzaehlen(l)} but did not save. Other saves may apply afterwards, and then the change is gone.`,
        'Change anyway',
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
        sag('Quit Sacred first, then you can change this.', true);
        return;
      }
      if (!(await offene())) return;
      await arbeite('Getting the saves ready …', async () => {
        await lageNeu(await ruf('spielartwahl', { tiere: w === 'tiere' }));
        links();
        rechts();
        satz('Changed. It applies from the next start.');
      });
    },
    weltheim: async () => {
      if (LAGE.laeuft) {
        sag('Quit Sacred first, then you can change this.', true);
        return;
      }
      if (
        !(await offene()) ||
        !(await frage(
          'Use the saves in your game folder?',
          `Then the saves in the folder save of your Sacred apply again. I change nothing in ${a().woanders}.`,
          'Choose',
        ))
      )
        return;
      await arbeite('Getting the saves ready …', async () => {
        await lageNeu(await ruf('spielartheim'));
        await gewechselt();
        links();
        rechts();
        satz('Changed. It applies from the next start.');
      });
    },
    staendeholen: von =>
      arbeite('Copying the saves …', async () => {
        await lageNeu(await ruf('staendeholen', { von, spielart: a().id }));
        if (!Z.datei) {
          const f = erster();
          if (f) await waehle(f);
        }
        links();
        rechts();
        satz('Done.');
      }),
  });
  return { zeile, wahl, gewechselt, offene, satz };
})();
