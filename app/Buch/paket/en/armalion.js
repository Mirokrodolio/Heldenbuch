'use strict';
const ARMA = { s: null };
{
  const BILD = {
    markt: 'bilder/armalion_markt_b_1024_q_84.webp',
    dorf: 'bilder/armalion_dorf_b_1024_q_84.webp',
    gruft: 'bilder/armalion_gruft_b_760_q_84.webp',
    logo: 'bilder/armalion_logo_b_1000_q_90.webp',
    sep: 'bilder/armalion_september_b_480_q_82.webp',
    dez: 'bilder/armalion_dezember_b_480_q_82.webp',
  };
  const ORTE = [
    ['Ilvenheim', 1, 'bilder/armalion_ilvenheim_b_520_q_82.webp'],
    ['New Ilvenheim', 2, 'bilder/armalion_dorf_b_520_q_82.webp'],
    ['Heckenstadt', 3, 'bilder/armalion_stadt_b_520_q_82.webp'],
    ['Monolith', 64, 'bilder/armalion_monolith_b_520_q_82.webp'],
    ['Mage Cave', 66, 'bilder/armalion_magier_b_520_q_82.webp'],
    ['Skeleton Crypt', 74, 'bilder/armalion_gruft_b_520_q_82.webp'],
  ];
  const BESSER = [
    'All twelve heroes fight properly. Eleven of them used to just stand there.',
    'Bow and crossbow work without crashing the game.',
    'Saving and loading no longer breaks your saves.',
    'Loading no longer gets stuck, and every menu has a way back.',
    'No more error windows in the Skeleton Crypt.',
    'The game no longer hangs when you quit.',
    'Full screen and a large window, even in 4K.',
    'Riding works. Before, nobody holding a weapon could get on a horse.',
  ];
  const OFFEN = [
    'There is only the beginning of the story. Many quests and texts are missing.',
    'You cannot fight on horseback.',
    'Nobody has ever played it all the way through. Save often.',
  ];
  const TASTEN = [
    ['Left click', 'Walk, attack, pick up'],
    ['Click horse', 'Mount'],
    ['Shift, click', 'Dismount'],
    ['J', 'Strike on the spot'],
    ['Z', 'Quick save'],
    ['X', 'Quick load'],
    ['V', 'Zoom out, zoom in'],
    ['Hold Tab', 'Large map'],
    ['Esc', 'Menu, one step back'],
    ['O', 'Rain'],
    ['P', 'Snow'],
    ['U', 'Fog'],
  ];
  const TEXTE = [
    ['heal', 'Full health'],
    ['idkfa', 'All bars full'],
    ['setherolevel(20)', 'Set level, 20 at most'],
  ];
  const FASSUNG = {
    sep: ['20 September 2001', 'The older one, but it runs better.', BILD.sep],
    dez: ['11 December 2001', 'Has more in it but crashes often. Do not use a bow and do not save.', BILD.dez],
  };

  const GBILD = {
    arma1: 'bilder/armalion_gruft_b_520_q_82.webp',
    arma2: 'bilder/armalion_monolith_b_520_q_82.webp',
    arma3: 'bilder/armalion_menue_b_520_q_82.webp',
    archiv: 'bilder/armalion_stadt_b_520_q_82.webp',
  };

  let reiter = 'einst',
    fehler = null,
    uhr = 0,
    blog = [];
  const s = () => ARMA.s,
    da = () => s().repariert.da,
    orig = id => s().originale.find(o => o.id === id) || {},
    welche = () => ['sep', 'dez'].filter(id => orig(id).da),
    nimm = w => {
      if (w) ARMA.s = w;
      return w;
    };
  const lies = async (tu = 'armalion', d) => nimm(await ruf(tu, d)),
    fertig = () => s().baubar && !da();
  const hinweis = (art, n, t, knopf = '') =>
      `<li class="neues ${art}"><i></i><div><b>${n}</b>${t ? `<p>${t}</p>` : ''}</div>${knopf}</li>`,
    knopf = (tu, n, aus) => `<button class="stempel klein" data-tu="${tu}" ${aus ? 'disabled' : ''}>${n}</button>`;
  const mb = b => Math.round(b / 1048576),
    holbar = () => !!s().holen && !da() && !s().baubar;
  const punkte = l => `<ul class="merk">${l.map(t => `<li>${t}</li>`).join('')}</ul>`;

  const tafel = (bild, inhalt) =>
    `<div class="foto armabild"><img src="${bild}" alt=""></div><img class="armalogo" src="${BILD.logo}" alt="Armalion"><div class="armafeld">${inhalt}</div>`;
  const gross = (tu, n, aus) => `<button class="siegel gross" data-tu="${tu}" ${aus ? 'disabled' : ''}>${n}</button>`;
  const was =
    '<p class="t">Armalion was in the works until 2001 but never finished. Some of the team carried on at Ascaron, and that became Sacred. You will recognize a lot.</p><button class="link klein" data-tu="armareiter:geschichte">The story behind it</button>';

  const strich = () => {
    const r = s().repariert,
      l = [];
    if (s().laeuft) l.push(hinweis('gut', 'Armalion is running', 'What you change here works from the next start on.'));
    if (r.da && r.neuer)
      l.push(
        s().baubar
          ? hinweis('neu', 'There is a better repair', 'Your saves stay.', knopf('armabau', 'Update', s().laeuft))
          : hinweis(
              'achtung',
              'There is a better repair',
              `But something is missing for the update. ${s().fehlt.map(esc).join(' ')}`,
              knopf('armaordner', 'Choose folder'),
            ),
      );
    if (fehler) l.push(hinweis('stopp', fehler.titel, esc(fehler.text), knopf(fehler.tu, fehler.knopf)));
    return l.length ? `<ul class="armahinweis">${l.join('')}</ul>` : '';
  };
  const originale = () =>
    `<ul class="liste armaliste" style="flex:none">${welche()
      .map(id => {
        const [n, t, b] = FASSUNG[id];
        return `<li class="wahlbild"><img src="${b}" alt=""><div><h3>${n}</h3><p>${t}</p></div><button class="link" data-tu="armastart:${id}" ${s().laeuft ? 'disabled' : ''}>Start</button></li>`;
      })
      .join('')}</ul>`;
  const zeile = (n, t, k) => `<li class="einstz"><div><h3>${n}</h3><p>${t}</p></div>${k}</li>`;
  const TEIL = {
    geschichte: () =>
      `<ul class="liste armageschichte">${blog.map(x => `<li class="wahlbild"><img src="${GBILD[x.id]}" alt=""><div><h3>${esc(x.n)}</h3><b>${esc(x.von)}</b><p>${esc(x.t)}</p></div>${netzknopf(x.s, 'webseite:' + x.id)}</li>`).join('')}</ul><p class="armaklein">The blog is written by the people behind Sacred Tribute. Without them you could not play Armalion today.</p>`,
    einst: () => {
      const e = s().einst;
      return `<ul class="liste" style="flex:none">${zeile('Full screen', 'Off: Armalion runs in a window.', schalter('armaeinst:bild', e.bild === 'voll', 'Full screen'))}${zeile('Show the intro', 'Esc skips it.', schalter('armaeinst:film', e.film, 'Show the intro'))}${zeile('Sound', 'Music, voices and sound effects.', schalter('armaeinst:ton', e.ton, 'Sound'))}${zeile('Language', 'Texts and voices.', `<span class="armawahl">${wort('armaeinst:de', 'Deutsch', e.sprache !== 'en')}${wort('armaeinst:en', 'English', e.sprache === 'en')}</span>`)}</ul><h3 class="armakopf">What does not work yet</h3>${punkte(OFFEN)}`;
    },
    staende: () => {
      const l = s().staende,
        k = s().sicherungen;
      return `<ul class="liste rolle" id="wliste">${l.map(x => `<li class="stand armastand">${x.bild ? `<img src="${x.bild}" alt="">` : `<span class="ohne">${x.platz}</span>`}<h3>${datum(x.zeit)}</h3><p>Slot ${x.platz}</p></li>`).join('') || '<li class="nix leise">No saves yet. In the game, press Esc and then Save, or just the Z key.</li>'}${k.length ? `<li class="gruppe"><h2>Backups</h2></li>${k.map((x, i) => `<li class="einstz"><div><h3>${datum(x.zeit)}</h3><p>${x.zahl === 1 ? 'One save' : `${x.zahl} saves`}</p></div><button class="link" data-tu="armazurueck:${i}" ${s().laeuft ? 'disabled' : ''}>Restore</button></li>`).join('')}` : ''}</ul><div class="fuss"><span class="leise">${s().laeuft && k.length ? 'Close Armalion before you restore a save.' : l.length ? 'They belong to Armalion only, not to Sacred.' : ''}</span>${l.length ? knopf('armatun:sichern', 'Back up now') : ''}</div>`;
    },
    tasten: () =>
      `<div class="rolle" id="wliste"><dl class="armatasten">${TASTEN.map(([k, t]) => `<div><dt>${k}</dt><dd>${t}</dd></div>`).join('')}</dl><p class="armaklein">Shift and the same key make rain, snow or fog go away again.</p><h3 class="armakopf">Cheats</h3><p class="armaklein">The ^ key, left of the 1, opens a line to type in. Enter sends it. For “(” press Shift and 9 here, for “)” Shift and 0.</p><dl class="armatasten breit">${TEXTE.map(([k, t]) => `<div><dt>${k}</dt><dd>${t}</dd></div>`).join('')}</dl><h3 class="armakopf">Jump to a place</h3><p class="armaklein">You type this into the same line.</p><ul class="armaorte">${ORTE.map(([n, nr, b]) => `<li><img src="${b}" alt=""><b>${n}</b><span>teleport(${nr})</span></li>`).join('')}</ul></div>`,
    originale: () =>
      `<p class="armaklein">This is how Armalion ran before the repair. I never change anything in these two folders.${s().einst.film ? ' Do not click outside the window during the intro, or it freezes.' : ''}</p>${originale()}${
        welche().length < 2
          ? `<ul class="armahinweis">${s()
              .fehlt.map(t => hinweis('achtung', esc(t), ''))
              .join('')}</ul>`
          : ''
      }<h3 class="armakopf">What is better now</h3>${punkte(BESSER)}<div class="fuss armafuss"><button class="link" data-tu="armatun:oeffnen">Open folder</button><button class="link" data-tu="armaordner">Other folder</button>${s().baubar ? `<button class="link" data-tu="armabau" ${s().laeuft ? 'disabled' : ''}>Repair again</button>` : '<button class="link" data-tu="armatun:quelle">Web page</button>'}</div>`,
  };
  const eigen =
      '<p class="leise armarecht">No game files are included here. Armalion is not ours, so I download it straight from there.</p>',
    holen = () =>
      `<ol class="schritte"><li><b>Download</b><p>The game comes from Sacred Tribute, a fan archive. It is about 1 GB and usually takes a few minutes.</p><button class="link klein" data-tu="armatun:quelle">Open web page</button></li><li><b>Unpack and repair</b><p>The way it was left in 2001 it crashes a lot. I build a version from it that runs. After that you can play right away.</p></li></ol>`;
  const wohin = fest => {
    const h = s().holen;
    return `${h.eng ? `<ul class="armahinweis">${hinweis('stopp', 'There is not enough space on the drive', `I need ${Math.ceil(h.braucht / 1e9)} GB to set it up.`)}</ul>` : ''}<ul class="liste armawohin">${zeile('It goes here', `${esc(h.ort)}<br>When finished it takes about 3 GB.`, fest ? '' : '<button class="link" data-tu="armaort">Another place</button>')}${h.da ? zeile('Already downloaded', `${mb(h.da)} of ${mb(h.ganz)} MB`, '<button class="link" data-tu="armaweg">Delete</button>') : ''}${zeile('Do you already have it?', 'Show me the folder with the game or the downloads.', '<button class="link" data-tu="armaordner">Choose folder</button>')}</ul>`;
  };

  W.armalion = {
    auf: async () => {
      fehler = null;
      await lies();
      blog = (await ruf('links')).geschichte;
      if (!da() || reiter === 'geschichte') reiter = 'einst';
    },
    takt: async () => {
      if (++uhr % 3 || !s()) return;
      try {
        const alt = JSON.stringify(s());
        await lies();
        if (Z.w === 'armalion' && alt !== JSON.stringify(s())) wneu();
      } catch {}
    },
    links: () => {
      const l = s().laeuft;
      if (da())
        return tafel(
          BILD.markt,
          `${gross('armastart:repariert', l ? 'Running' : 'Play', l)}<p class="leise">${l ? 'Have fun!' : 'Starts in the main menu. Click “New Campaign” there.'}</p>${was}`,
        );
      if (fertig())
        return tafel(
          BILD.gruft,
          `${gross('armabau', 'Repair', l)}<p class="leise">${l ? 'Close Armalion first.' : 'You only have to do this once.'}</p>${was}`,
        );
      if (holbar()) {
        const h = s().holen;
        return tafel(
          BILD.dorf,
          `${gross('armaholen', h.da ? 'Continue' : !h.ganz ? 'Set up Armalion' : s().ordner ? 'Get what is missing' : 'Get Armalion', l || h.eng)}<p class="leise">${l ? 'Close Armalion first.' : !h.ganz ? 'It is already there.' : 'I download everything and set it up.'}</p>${was}`,
        );
      }
      return tafel(
        BILD.dorf,
        `${gross('armaordner', 'Choose folder')}<p class="leise">${s().ordner ? 'If it is all somewhere else already.' : 'If you already have Armalion.'}</p>${was}`,
      );
    },
    rechts: () => {
      if (reiter === 'geschichte') return `${wkopf('The story behind it', 'armareiter:einst')}${TEIL.geschichte()}`;
      if (da()) {
        const u = [
          ['einst', 'Settings'],
          ['staende', 'Saves'],
          ['tasten', 'Keys'],
          ['originale', 'Originals'],
        ];
        return `${wkopf('The predecessor of Sacred')}${strich()}<div class="kapitel" role="tablist">${u.map(([k, n]) => `<button class="wort" role="tab" data-tu="armareiter:${k}" aria-selected="${reiter === k}">${n}</button>`).join('')}</div>${TEIL[reiter]()}`;
      }
      if (fertig())
        return `${wkopf('Repair first, then play')}${strich()}<p class="armatext">Your two versions from 2001 are here. As they are, they crash a lot. I build a third one from them that works. The other two stay as they are.</p>${fehler ? '' : `<h3 class="armakopf">What gets better</h3>${punkte(BESSER)}`}<h3 class="armakopf">Or see the originals first</h3>${originale()}<div class="fuss armafuss"><button class="link" data-tu="armatun:oeffnen">Open folder</button><button class="link" data-tu="armaordner">Other folder</button></div>`;
      if (!s().ordner) return `${wkopf('How to get Armalion')}${strich()}${holen()}${s().holen ? wohin() : ''}${eigen}`;
      const luecke = welche().length < 2 || s().fehlt.some(t => /missing/i.test(t));
      return `${wkopf(luecke ? 'Something is still missing' : 'Not possible yet')}${strich()}<ul class="armahinweis">${s()
        .fehlt.map(t => hinweis('stopp', esc(t), ''))
        .join(
          '',
        )}</ul><p class="armatext">${holbar() ? 'I can get it for you. Your folders stay as they are.' : luecke ? 'Get it at Sacred Tribute, put it with the others, then check again.' : 'Clear this up first, then check again.'}</p>${holbar() ? wohin(true) : ''}<div class="ktun" style="padding:0">${luecke ? knopf('armatun:quelle', 'Open web page') : ''}${knopf('armaneu', 'Check again')}<button class="link" data-tu="armatun:oeffnen">Open folder</button></div>${welche().length ? `<h3 class="armakopf">This already works</h3>${originale()}` : ''}${luecke ? eigen : ''}`;
    },
  };

  const tun = (text, titel, tu, knopf, arbeit) =>
    arbeite(text, async () => {
      fehler = null;
      try {
        await arbeit();
      } catch (e) {
        fehler = { titel, text: e.message, tu, knopf };
        await lies().catch(() => {});
      }
      if (Z.w === 'armalion') wneu();
    });
  Object.assign(WTU, {
    armalos: () =>
      arbeite('Armalion is starting …', async () => {
        fehler = null;
        try {
          if (await lies('armalionstart', { art: 'repariert' })) sag('Armalion is starting. Have fun!');
          if (Z.k === 'spielen' && !Z.w) rechts();
        } catch (e) {
          fehler = { titel: 'Armalion does not start', text: e.message, tu: 'armastart:repariert', knopf: 'Try again' };
          await lies().catch(() => {});
          reiter = 'einst';
          blaettern(true, () => {
            Z.wvon = Z.w;
            Z.w = 'armalion';
            male();
            wtakt();
          });
        }
      }),
    armareiter: k => {
      reiter = k;
      rechts();
    },
    armaneu: () =>
      tun('Checking …', 'That did not work', 'armaneu', 'Try again', async () => {
        await lies();
        if (!s().baubar && !da()) sag('Something is still missing, see the right page.');
      }),
    armaordner: () =>
      tun('One moment …', 'This is not the right folder', 'armaordner', 'Other folder', async () => {
        const w = await lies('armalionordner');
        if (w)
          sag(
            !w.ordner
              ? 'I will use your downloads. Now click the big button on the left.'
              : w.repariert.da
                ? 'Found it. You can play right away.'
                : w.baubar
                  ? 'Found it. Now it only needs the repair.'
                  : 'Noted. But something is still missing.',
          );
      }),
    armabau: async () => {
      if (
        da() &&
        !s().repariert.neuer &&
        !(await frage(
          'Repair again?',
          'The repaired version is built again from the two originals. This helps if something in it is broken. Your saves stay.',
          'Repair again',
        ))
      )
        return;
      return tun('One moment …', 'The repair did not work', 'armabau', 'Try again', async () => {
        if (!nimm(await gang('armalionbauen'))) sag('Canceled. Nothing has changed.');
      });
    },
    armaholen: () =>
      tun('One moment …', 'That did not work', 'armaholen', 'Continue', async () => {
        if (!nimm(await gang('armalionholen'))) {
          await lies();
          sag('Paused. What is already here stays.');
        }
      }),
    armaort: () =>
      tun('One moment …', 'It cannot go there', 'armaort', 'Another place', async () => {
        await lies('armalionort');
      }),
    armaweg: async () => {
      if (
        await frage(
          'Delete the download?',
          `The ${mb(s().holen.da)} MB that are already here will be deleted. After that, getting it starts from the beginning.`,
          'Delete',
        )
      )
        return tun('One moment …', 'That did not work', 'armaweg', 'Try again', async () => {
          await lies('armalionweg');
        });
    },
    armastart: art =>
      tun('Armalion is starting …', 'Armalion does not start', 'armastart:' + art, 'Try again', async () => {
        if (await lies('armalionstart', { art }))
          sag(art === 'repariert' ? 'Armalion is starting. Have fun!' : `The original from ${FASSUNG[art][0]} is starting.`);
      }),
    armaeinst: f => {
      const e = s().einst,
        [feld, wert] =
          f === 'bild'
            ? ['bild', e.bild === 'voll' ? 'fenster' : 'voll']
            : f === 'de' || f === 'en'
              ? ['sprache', f]
              : [f, !e[f]];
      return arbeite('One moment …', async () => {
        try {
          await lies('armalioneinst', { feld, wert });
        } finally {
          rechts();
        }
      });
    },
    armatun: was =>
      tun(
        was === 'sichern' ? 'Backing up …' : 'One moment …',
        was === 'sichern' ? 'The backup did not work' : 'That did not work',
        'armatun:' + was,
        'Try again',
        async () => {
          if ((await lies('armaliontun', { was })) && was === 'sichern') sag('Everything is backed up.');
        },
      ),
    armazurueck: async i => {
      const x = s().sicherungen[i];
      if (
        !(await frage(
          'Restore saves?',
          `${x.zahl === 1 ? 'The save' : `The ${x.zahl} saves`} (${datum(x.zeit)}) will be restored. I back up what is there now first.`,
          'Restore',
        ))
      )
        return;
      return tun('Restoring …', 'Restoring did not work', 'armazurueck:' + i, 'Try again', async () => {
        if (await lies('armaliontun', { was: 'zurueck', datei: x.datei })) sag('Restored.');
      });
    },
  });
  ARMA.tafel = () => {
    const bereit = s() && da(),
      l = bereit && s().laeuft;
    return `<button class="zweitbild" data-tu="wz:armalion" aria-label="To the Armalion page"><img src="${BILD.markt}" alt=""></button><img class="zweitlogo" src="${BILD.logo}" alt="Armalion"><div class="zweitfeld">${bereit ? `<button class="siegel" data-tu="armalos" ${l ? 'disabled' : ''}>${l ? 'Running' : 'Play Armalion'}</button><div><p>The predecessor of Sacred, from 2001.</p><button class="link klein" data-tu="wz:armalion">Settings and more</button></div>` : '<button class="siegel" data-tu="wz:armalion">Set up Armalion</button><div><p>The predecessor of Sacred. I will get it for you.</p></div>'}</div>`;
  };
  setInterval(async () => {
    if (document.hidden || beschaeftigt || Z.k !== 'spielen' || Z.w || !s() || !s().laeuft) return;
    try {
      await lies();
      if (!s().laeuft && Z.k === 'spielen' && !Z.w) rechts();
    } catch {}
  }, 3000);
}
