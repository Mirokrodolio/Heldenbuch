{
  let c = null,
    blatt = 'bauen',
    holt = false;
  const lies = async () => {
    if (holt) return;
    holt = true;
    try {
      c = await ruf('werkbank');
      if (Z.k === 'modden' && !Z.w) rechts();
    } catch (e) {
      console.error(e);
    } finally {
      holt = false;
    }
  };
  const kachel = (bild, tu, n, t) =>
    `<button class="kachel" data-tu="${tu}"><img src="mods/${bild}.webp" alt=""><b>${n}</b><span>${t}</span></button>`;
  const NETZ = {
    kochbuch: ['npc-example', 'Cookbook', 'Recipes to copy, each one explained.'],
    nachschlagewerk: ['item-compare', 'Reference', 'Items, sets, enemies and combat arts with their numbers.'],
    baustelle: ['sprite-browser', 'Free numbers', 'Which numbers are still free for items and quests.'],
    karte: ['minimap', 'World map', 'Find a place, with map sectors.'],
  };
  const LUPE = {
    bei: 'Point at anything in the game to see its number and name. Install it here.',
    aus: 'Point at anything in the game to see its number and name. Off now.',
  };
  const SEITE = {
    bauen: () =>
      kachel(
        'ancaria-platzieren',
        'wz:platzieren',
        'Build in the game',
        'The easiest way: place figures, enemies and merchants with the mouse.',
      ) +
      kachel(
        '../bilder/bau_boss',
        'wz:baukasten:neu',
        'Build in the book',
        'Quest, merchant, boss, weapon and more: choose, fill in, try it.',
      ),
    nachsehen: () =>
      (c && c.lupe
        ? kachel(
            'ancaria-lupe',
            'mlupe',
            "Modder's magnifier",
            LUPE[c.lupe] || 'Point at anything in the game to see its number and name. How to use it.',
          )
        : '') +
      (c
        ? c.netz
            .filter(n => NETZ[n])
            .map(n => kachel(NETZ[n][0], 'wbnetz:' + n, NETZ[n][1], NETZ[n][2]))
            .join('')
        : ''),
    andere: () => '',
  };
  let erst = null;
  const erstlies = () =>
    ruf('ersterkurz')
      .then(x => {
        const neu = JSON.stringify(x) !== JSON.stringify(erst);
        erst = x;
        if (neu && Z.k === 'modden' && !Z.w) links();
      })
      .catch(e => console.error(e));
  const erstsatz = () => {
    const t = erst.t;
    return esc(
      erst.neu
        ? t.werbung
        : erst.fertig && erst.blatt > 6
          ? t.fertigda.replace('{0}', erst.titel)
          : t.weiterda.replace('{0}', erst.blatt),
    );
  };
  const PROFI = () =>
    `<h3 class="abschnitt">Advanced</h3>${tat('wz:live', 'Live workshop', 'You write code yourself. Save, and the change is in the game at once.')}${tat('wz:packer', 'Pack game files', 'Turns changed files into a small mod, for example after using the map editor.')}${tat('wz:teilen', 'Put a mod online', 'Checks and packs it. Players get told about your updates.')}${tat('wz:konflikte', 'Do two mods clash?', 'Shows which mods change the same thing.')}`;
  L.modden = () => {
    erstlies();
    return wlinks(
      'mods/ancaria-questreihe.webp',
      erst ? esc(erst.t.titel) : 'Your first mod',
      '',
      `<p class="t">${erst ? erstsatz() : ''}</p><p class="t">${erst ? esc(erst.t.auch) : ''}</p>`,
      `<button class="stempel" data-tu="wz:erstermod">${erst ? esc(erst.neu ? erst.t.anfangen : erst.t.weitermachen) : 'Build your first mod'}</button><button class="link" data-tu="wz:baukasten:meine">Your mods</button><button class="link" data-tu="wz:erhalten">Paste code</button>`,
    ).replace(
      '</h1>',
      h => h + (Handbuch.da() ? '<button class="link hbneben" data-tu="wz:handbuch">Read handbook</button>' : ''),
    );
  };
  R.modden = () => {
    if (!c) lies();
    return `<div class="zeil"><h2>Tools</h2></div><div class="kapitel" role="tablist">${[
      ['bauen', 'Build'],
      ['nachsehen', 'Look up'],
      ['andere', 'By others'],
    ]
      .map(([i, n]) => `<button class="wort" role="tab" data-tu="mblatt:${i}" aria-selected="${blatt === i}">${n}</button>`)
      .join(
        '',
      )}</div>${blatt === 'andere' ? `<p class="leise" style="padding:.2rem 0 .3rem">The book only opens the web page. Downloading and starting is up to you.</p><div class="rolle" id="wliste">${c ? c.fremde.map(fremdzeile).join('') : ''}</div>` : `<div class="kacheln">${SEITE[blatt]()}</div>${blatt === 'bauen' ? PROFI() : ''}`}`;
  };
  TU.mlupe = async () => {
    await W.werkbank.auf();
    await TU.wblupe();
    c = null;
    if (Z.k === 'modden' && !Z.w) rechts();
  };
  TU.mblatt = v => {
    blatt = v;
    if (v === 'nachsehen') c = null;
    rechts();
  };
}
