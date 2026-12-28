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
    kochbuch: ['npc-example', 'Kochbuch', 'Rezepte zum Abschreiben, jedes mit Erklärung.'],
    nachschlagewerk: ['item-compare', 'Nachschlagewerk', 'Gegenstände, Sets, Gegner und Künste mit ihren Zahlen.'],
    baustelle: ['sprite-browser', 'Freie Nummern', 'Welche Nummern für Gegenstände und Quests noch frei sind.'],
    karte: ['minimap', 'Weltkarte', 'Einen Ort finden, mit Kartenfeldern.'],
  };
  const LUPE = {
    bei: 'Zeigt im Spiel Nummer und Name von allem unter der Maus. Hier einbauen.',
    aus: 'Zeigt im Spiel Nummer und Name von allem unter der Maus. Ist gerade aus.',
  };
  const SEITE = {
    bauen: () =>
      kachel(
        'ancaria-platzieren',
        'wz:platzieren',
        'Im Spiel bauen',
        'Der einfachste Weg: Figuren, Gegner und Händler mit der Maus hinstellen.',
      ) +
      kachel(
        '../bilder/bau_boss',
        'wz:baukasten:neu',
        'Im Buch bauen',
        'Quest, Händler, Boss, Waffe und mehr: aussuchen, ausfüllen, ausprobieren.',
      ),
    nachsehen: () =>
      (c && c.lupe
        ? kachel(
            'ancaria-lupe',
            'mlupe',
            'Modder-Lupe',
            LUPE[c.lupe] || 'Zeigt im Spiel Nummer und Name von allem unter der Maus. So benutzt du sie.',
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
    `<h3 class="abschnitt">Für Fortgeschrittene</h3>${tat('wz:live', 'Live-Werkstatt', 'Du schreibst selbst Code. Beim Speichern ist die Änderung sofort im Spiel.')}${tat('wz:packer', 'Spieldateien packen', 'Macht aus geänderten Dateien einen kleinen Mod, etwa nach dem Karteneditor.')}${tat('wz:teilen', 'Mod ins Netz stellen', 'Prüft und packt ihn. Spieler bekommen deine Updates angezeigt.')}${tat('wz:konflikte', 'Streiten sich zwei Mods?', 'Zeigt, welche Mods dasselbe ändern.')}`;
  L.modden = () => {
    erstlies();
    return wlinks(
      'mods/ancaria-questreihe.webp',
      erst ? esc(erst.t.titel) : 'Dein erster Mod',
      '',
      `<p class="t">${erst ? erstsatz() : ''}</p><p class="t">${erst ? esc(erst.t.auch) : ''}</p>`,
      '<button class="stempel" data-tu="wz:erstermod">' +
        (erst ? esc(erst.neu ? erst.t.anfangen : erst.t.weitermachen) : 'Ersten Mod bauen') +
        '</button><button class="link" data-tu="wz:baukasten:meine">Deine Mods</button><button class="link" data-tu="wz:erhalten">Code einfügen</button>',
    ).replace(
      '</h1>',
      h => h + (Handbuch.da() ? '<button class="link hbneben" data-tu="wz:handbuch">Handbuch lesen</button>' : ''),
    );
  };
  R.modden = () => {
    if (!c) lies();
    return `<div class="zeil"><h2>Werkzeuge</h2></div><div class="kapitel" role="tablist">${[
      ['bauen', 'Bauen'],
      ['nachsehen', 'Nachschlagen'],
      ['andere', 'Von anderen'],
    ]
      .map(([i, n]) => `<button class="wort" role="tab" data-tu="mblatt:${i}" aria-selected="${blatt === i}">${n}</button>`)
      .join(
        '',
      )}</div>${blatt === 'andere' ? `<p class="leise" style="padding:.2rem 0 .3rem">Das Buch öffnet nur die Webseite. Herunterladen und starten entscheidest du selbst.</p><div class="rolle" id="wliste">${c ? c.fremde.map(fremdzeile).join('') : ''}</div>` : `<div class="kacheln">${SEITE[blatt]()}</div>${blatt === 'bauen' ? PROFI() : ''}`}`;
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
