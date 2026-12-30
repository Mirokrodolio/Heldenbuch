'use strict';

{
  const weise = () => LAGE.weisen.find(w => w.id === Z.weise),
    dabei = () =>
      (weise() ? weise().mods : LAGE.mods.filter(m => m.an).map(m => m.i))
        .filter(i => i !== 'ancaria-start')
        .map(M)
        .filter(Boolean);
  const zeile = (art, n, t, knopf = '') => `<li class="neues ${art}"><i></i><div><b>${n}</b><p>${t}</p></div>${knopf}</li>`,
    knopf = (tu, n) => `<button class="stempel klein" data-tu="${tu}">${n}</button>`;
  const vorhin = ms => {
    const d = new Date(ms),
      h = new Date();
    h.setHours(0, 0, 0, 0);
    const t = Math.floor((h - new Date(ms).setHours(0, 0, 0, 0)) / 864e5),
      u = d.toLocaleTimeString('en-GB', { hour: '2-digit', minute: '2-digit' });
    return t <= 0
      ? `Today at ${u}`
      : t === 1
        ? `Yesterday at ${u}`
        : `${d.toLocaleDateString('en-GB', { day: 'numeric', month: 'long' })} at ${u}`;
  };
  const lang = m =>
    m < 1 ? 'less than a minute' : m < 60 ? `${m} ${m === 1 ? 'minute' : 'minutes'}` : `${Math.floor(m / 60)} h ${m % 60} min`;
  const GN = { SacraAncaria: 'Sacra Ancaria', SacredBild: 'SacredBild', Original: 'Original' };
  function neues() {
    const l = [],
      v = LAGE.vorsorge || {},
      g = LAGE.grafik || {},
      offen = v.offen || [];
    const aus = modsaus();
    if (LAGE.schutz)
      l.push(
        zeile(
          'stopp',
          'Windows protects your game folder',
          'So I cannot change mods, graphics or saves. If you allow it, I restart and then I can.',
          knopf('alsadmin', 'Allow'),
        ),
      );
    if ((LAGE.spielart || {}).leer)
      l.push(
        zeile(
          'stopp',
          'Your saves cannot be reached',
          esc(LAGE.spielart.warnung),
          LAGE.spielart.woanders ? knopf('k:grafik', 'View') : '',
        ),
      );
    if (LAGE.modkaputt) l.push(zeile('stopp', 'Your mod list is damaged', esc(LAGE.modkaputt), knopf('modretten', 'Repair')));
    if (LAGE.zurueckoffen && !LAGE.laeuft) l.push(Halbzurueck.zeile(LAGE.zurueckoffen));
    if (aus) l.push(zeile('stopp', aus[0], aus[1], knopf(aus[2][0], aus[2][1])));
    if (LAGE.spiel && !g.aktiv && g.fremd)
      l.push(zeile('achtung', 'Other graphics are installed', esc(g.fremd), knopf('k:grafik', 'View')));
    if (g.sacraFehlt && g.lauf == null && g.aktiv !== 'SacredBild' && !(g.fremd && !g.aktiv))
      l.push(
        zeile(
          'stopp',
          'Files of Sacra Ancaria are missing',
          g.lader
            ? 'Maybe the virus scanner took them. You see other saves right now, yours are still there.'
            : 'Maybe the virus scanner took them.',
          knopf('zusacra', 'Repair'),
        ),
      );
    if (Z.haengt && LAGE.laeuft)
      l.push(
        zeile(
          'stopp',
          'Sacred shows no window',
          'It is running, but nothing appears. I can quit it and find out why.',
          knopf('skweg', 'Quit'),
        ),
      );
    if (Z.vorfall && !LAGE.laeuft)
      l.push(
        zeile(
          'stopp',
          { haenger: 'Sacred stopped responding', mod: 'A mod had an error', sofortweg: 'Sacred closed again right away' }[
            Z.vorfall.art
          ] || 'Sacred crashed',
          esc(Z.vorfall.satz) + (Z.vorfall.schritt === 'richten' && Z.vorfall.rat ? ' ' + esc(Z.vorfall.rat) : ''),
          Z.vorfall.schritt === 'richten'
            ? knopf('skricht', 'Fix and play')
            : Z.vorfall.schritt === 'seite'
              ? knopf('wz:startklar', 'Take a look')
              : knopf('wz:rettung', 'Find the cause'),
        ),
      );
    if (offen.includes('speicher') && ((v.frei !== null && v.frei < 200) || g.aktiv === 'SacraAncaria'))
      l.push(
        zeile(
          'achtung',
          'Memory is running low',
          v.selbst
            ? 'Sacred only uses 2 GB. I will change it to 4 GB at the next start.'
            : 'Sacred only uses 2 GB. It can be changed to 4 GB.',
          knopf('beheben:speicher', 'Fix now'),
        ),
      );
    if (offen.includes('zeiger'))
      l.push(
        zeile(
          'achtung',
          'The mouse pointer may be missing',
          'With these graphics Windows draws it. It is better if the game does that again.',
          knopf('beheben:zeiger', 'Fix'),
        ),
      );
    if (LAGE.einrichten && !LAGE.laeuft && !g.fremd)
      l.push(
        zeile('achtung', LAGE.fehlt ? esc(LAGE.fehlt) : 'Sacred is not set up yet', 'Click “Play Sacred” and I take care of it.'),
      );
    else if (offen.includes('farben') && !v.selbst)
      l.push(
        zeile(
          'achtung',
          'Sacred starts with too few colors',
          'It often gets stuck while loading this way.',
          knopf('beheben:farben', 'Fix'),
        ),
      );
    if (LAGE.buchneu)
      l.push(zeile('neu', `Heldenbuch ${esc(LAGE.buchneu)} is here`, 'A new version of this book.', knopf('buchneu', 'View')));
    if (LAGE.neueMods)
      l.push(
        zeile(
          'neu',
          LAGE.neueMods === 1 ? 'A mod has a new version' : `${LAGE.neueMods} mods have new versions`,
          'One click updates everything.',
          knopf('wz:mods:neu', 'View'),
        ),
      );
    if (g.sacraNeu && g.lauf == null)
      l.push(
        zeile(
          'neu',
          `Sacra Ancaria ${esc(g.sacraNeu)} is out`,
          `You have ${esc(g.sacraVersion)}. Only what changed is downloaded.`,
          knopf('zusacra', 'View'),
        ),
      );
    if (ARMA.s && ARMA.s.repariert.da && ARMA.s.repariert.neuer && ARMA.s.baubar)
      l.push(zeile('neu', 'There is a better repair for Armalion', 'Your saves stay.', knopf('wz:armalion', 'View')));
    if (g.lauf != null)
      l.push(
        zeile('neu', 'Sacra Ancaria is downloading', `${Math.floor(g.lauf * 100)}% is here already.`, knopf('kgrafik', 'View')),
      );
    if (v.start)
      l.push(
        zeile(
          'gut',
          `Played: ${vorhin(v.start)}`,
          v.ende
            ? `${lang(Math.round((v.ende - v.start) / 6e4))}${v.gut === false ? ', with an error at the end' : ''}`
            : LAGE.laeuft
              ? 'Still running.'
              : '',
        ),
      );
    return l;
  }
  window.Halbzurueck = {
    satz: o =>
      o.da && o.n === 1
        ? `The save from the backup of ${datum(o.zeit)} may not be fully restored yet.`
        : o.da
          ? `So some of your saves are from the backup of ${datum(o.zeit)}, and the rest are from today.`
          : 'So some of your saves are from an old backup, and the rest are from today. That backup no longer exists.',
    zeile: o =>
      zeile(
        'stopp',
        'Restoring your saves stopped halfway',
        `${Halbzurueck.satz(o)} <button class="link klein" data-tu="zurueckso">Leave it as it is</button>`,
        o.da ? knopf('zurueckende', 'Finish it') : knopf('kfrueher', 'Find another'),
      ),
    fertig: async ja => {
      try {
        LAGE.zurueckoffen = null;
        await ruf('zurueckfertig', { ja });
      } finally {
        for (const f in HE) if (!offen(HE[f])) delete HE[f];
        await lageNeu();
        const f = erster(Z.datei);
        if (f && !HE[f]) await waehle(f);
        else male();
      }
    },
    fragen: async () => {
      const o = await ruf('zurueckoffen');
      if (!o) return true;
      const l = o.da ? ['Cancel', 'Leave it as it is', 'Finish it'] : ['Cancel', 'Leave it as it is'],
        a = await wahl({
          titel: 'Restoring your saves stopped halfway',
          text: Halbzurueck.satz(o) + (o.da ? ' Should I finish it before you play?' : ' Do you want to play like this anyway?'),
          knoepfe: l,
        });
      if (!a.knopf) return false;
      await Halbzurueck.fertig(a.knopf === 2);
      return true;
    },
  };
  L.spielen = () => {
    const d = dabei(),
      w = weise(),
      ohne = !LAGE.spiel;
    return `<div class="hauptbild"><img src="${UNTER}" alt=""></div><img class="logo" src="bilder/logo_b_1000_q_90.webp" alt="Sacred Gold"><div class="startfeld">${
      ohne
        ? `${LAGE.gefunden ? '<button class="siegel gross" data-tu="dasnehmen">Use this one</button>' : '<button class="siegel gross" data-tu="ordner">Find Sacred</button>'}<p class="leise">${suchsatz()}</p>${LAGE.gefunden ? '<button class="link klein" style="align-self:flex-start;margin-top:.6rem" data-tu="ordner">Choose another folder</button>' : ''}`
        : `<button class="siegel gross" data-tu="start:menue" ${LAGE.laeuft ? 'disabled' : ''}>${LAGE.laeuft ? 'Sacred is running' : 'Play Sacred'}</button>
      <div class="mitwas"><label><span>Mods</span> <select id="weise" aria-label="Which mods to use">${[{ id: 'jetzt', n: 'My selection' }, ...LAGE.weisen].map(x => `<option value="${x.id}" ${x.id === Z.weise ? 'selected' : ''}>${esc(x.n)}</option>`).join('')}</select></label><button class="link klein" data-tu="wz:weisen:drin">Manage mod selections</button></div>
      <button class="modreihe" data-tu="${w ? 'wz:weisen:drin' : 'zeigmods'}" title="${esc(d.map(m => m.n).join(', '))}">${d
        .slice(0, 7)
        .map(m => `<img src="mods/${m.i}.webp" data-mod="${esc(m.i)}" alt="">`)
        .join(
          '',
        )}<span>${d.length ? (d.length > 7 ? `and ${d.length - 7} more` : d.length === 1 ? 'One mod is included' : `${d.length} mods are included`) : 'No mod is included'}</span></button>
      <div class="mitwas"><span>Graphics</span><b>${GN[(LAGE.grafik || {}).aktiv] || 'Unknown'}</b><button class="link klein" data-tu="k:grafik">Change</button></div><div class="nebenbei"><button class="link klein" data-tu="wz:einladen">Play with friends</button><button class="link klein" data-tu="wz:handykarte">Map on your phone</button></div>`
    }</div>`;
  };
  ruf('armalion')
    .then(s => {
      ARMA.s = s;
      (function zeig() {
        if (!window.fertig) setTimeout(zeig, 150);
        else if (Z.k === 'spielen' && !Z.w) rechts();
      })();
    })
    .catch(() => {});
  R.spielen = () => {
    const l = neues();
    return `${ARMA.tafel()}<div class="startfeld"><h2>News${l.length > 3 ? ` <small>${l.length} notes</small>` : ''}</h2><ul class="rolle">${l.join('') || `<li class="leise">${LAGE.spiel ? 'Everything is fine.' : 'Something will show up here once I know your Sacred.'}</li>`}</ul></div>`;
  };
  Object.assign(TU, {
    zurueckende: () =>
      arbeite('Restoring …', async () => {
        await Halbzurueck.fertig(true);
        sag('Done. What you wanted back is there again.');
      }),
    zurueckso: () =>
      arbeite('One moment …', async () => {
        await Halbzurueck.fertig(false);
        sag('Everything stays as it is now.');
      }),
    alsadmin: async () => {
      if (
        await frage(
          'Restart?',
          'Windows will ask you if the program may make changes to your device. Then the book opens again.\n\nWhile it runs like this, Sacred and your mods have these rights too if you play from here. So only change what you need. Then close the book and open it again the normal way.',
          'Restart',
        )
      )
        await arbeite('One moment …', () => ruf('alsadmin'));
    },
    beheben: was =>
      arbeite('One moment …', async () => {
        LAGE.vorsorge = await ruf('beheben', { was });
        LAGE.einst = await ruf('einst');
        links();
        rechts();
        sag(
          was === 'speicher'
            ? 'Fixed. From the next start on, Sacred may use 4 GB.'
            : was === 'farben'
              ? 'Fixed. Sacred now starts with full colors.'
              : 'Fixed. The game draws the mouse pointer again.',
        );
      }),
    kgrafik: async () => {
      TU.k('grafik');
      await new Promise(r => setTimeout(r, 800));
      TU.sacra();
    },
  });
}

const laufkarte = () =>
  !LAGE.laeuft
    ? ''
    : `<div class="laufkarte"><div><b>Sacred is running</b><p>${Z.datei === LAUF && HE[LAUF] && Z.geholt ? `Fetched at ${new Date(Z.geholt).toLocaleTimeString('en-GB', { hour: '2-digit', minute: '2-digit' })}. “Into the game” puts your changes in right away.` : 'Fetch your running game, change it and play on with it.'}</p></div><button class="stempel" data-tu="holen">${Z.datei === LAUF && Z.geholt ? 'Fetch again' : 'Fetch the running game'}</button></div>`;
function lauf(an) {
  if (LAGE.laeuft === an) return;
  LAGE.laeuft = an;
  if (!an) Z.geholt = 0;
  reiter();
  if (!Z.w && ['spielen', 'stand', 'helden', 'hilfe'].includes(Z.k)) {
    links();
    rechts();
  }
}
setInterval(async () => {
  if (document.hidden || beschaeftigt || !LAGE.spiel) return;
  try {
    const an = await ruf('laeuft');
    if (an !== LAGE.laeuft) {
      lauf(an);
      if (!an) {
        await nachSpiel();
        await vorfall();
      }
    }
    await Startklar.haengt();
  } catch {}
}, 4000);
document.addEventListener('visibilitychange', async () => {
  if (document.hidden || beschaeftigt || !S()) return;
  try {
    const f = Z.datei,
      j = await ruf('held', { datei: f });
    if (HE[f] && j.abdruck !== HE[f].j.abdruck) await nachSpiel();
  } catch {}
});
{
  const tatb = (tu, n, t) =>
    `<button class="liste handlung" style="flex:none;display:grid;align-items:center;border-bottom:.08rem solid var(--linie)" data-tu="${tu}"><span><b>${n}</b>${t}</span></button>`;
  const zeilen = l => l.map(standzeile).join(''),
    staende = () =>
      sorte('stand').sort((a, b) => (b.datei === LAUF && geholt()) - (a.datei === LAUF && geholt()) || b.zeit - a.zeit);
  const kaputt = held => LAGE.staende.filter(s => s.fehler && !!s.held === held),
    kaputte = held =>
      kaputt(held)
        .map(
          s =>
            `<li class="kaputt"><div><h3>${esc(s.titel)} cannot be read</h3><p>${esc(s.fehler)}</p></div><button class="link" data-tu="frueher:${esc(s.datei)}">Restore an earlier version</button></li>`,
        )
        .join('');
  const eigenmod = () => {
    const m = LAGE.mods.find(x => x.an && x.eigenstaende === 'spiel');
    return m
      ? `<p class="leise" id="eigenmod">The mod “${esc(m.n)}” is on and has its own saves. You only see them in the game, not here.</p>`
      : '';
  };
  const standliste = () =>
    `<div class="standseite"><h1>Saves</h1>${Spielarten.zeile()}${laufkarte()}${eigenmod()}<ul class="liste rolle" id="wlinks" role="listbox" aria-label="Saves">${kaputte(false)}${zeilen(staende()) || (kaputt(false).length || (LAGE.spielart || {}).leer ? '' : '<li class="nix leise">No saves yet. Start a new game and save once.</li>')}</ul><div class="fuss"><button class="link" data-tu="kfrueher">Restore an earlier version</button><button class="link" data-tu="wz:schatzkammer">Treasury</button></div></div>`;
  const heldenliste = () =>
    `<div class="standseite"><h1>Exported heroes</h1>${Spielarten.zeile()}<ul class="liste rolle" id="wlinks" role="listbox" aria-label="Exported heroes">${kaputte(true)}${zeilen(sorte('helden').sort((a, b) => a.datei.localeCompare(b.datei, 'en', { sensitivity: 'base' })))}</ul><div class="fuss"><button class="link" data-tu="k:stand">Go to the saves</button></div></div>`;
  const keinHeld = () =>
    `<div class="foto"><img src="${THRON}" alt=""></div><div class="modtext"><h1>Exported heroes</h1><p class="t">You can take an exported hero into a new game. In Sacred, look for “Export” in the options menu.</p></div>`;
  const seite = liste => () =>
    hierda()
      ? figurda()
        ? figurlinks()
        : Z.t === 'tasche'
          ? taschenseite()
          : liste()
      : Z.k === 'helden' && !sorte('helden').length && !kaputt(true).length
        ? keinHeld()
        : liste();
  L.stand = seite(standliste);
  L.helden = seite(heldenliste);
  const rechtsheld = () => {
    if (!HREITER[Z.k].some(x => x[0] === Z.t)) Z.t = 'info';
    return wessen() + E[Z.t]();
  };
  R.stand = () =>
    hierda()
      ? rechtsheld()
      : `<p class="nix leise">${staende().length ? 'Pick a save on the left.' : kaputt(false).length ? 'Restore an earlier version on the left, then you can go on here.' : 'There is no save on the left yet.'}</p>`;
  R.helden = () =>
    hierda()
      ? rechtsheld()
      : sorte('helden').length
        ? '<p class="nix leise">Pick a hero on the left.</p>'
        : `<h2>No hero exported yet</h2><p style="margin:.6rem 0 1rem">Here you only change exported heroes. You find the ones from your saves in the chapter Saves.</p><div><button class="stempel" data-tu="k:stand">Go to the saves</button></div>${
            staende().length
              ? `<h3 style="margin-top:1.6rem">Your saves</h3><ul class="liste rolle">${staende()
                  .map(s =>
                    standzeile(s)
                      .replace('data-tu="stand:', 'data-tu="zumstand:')
                      .replace('aria-selected="true"', 'aria-selected="false"'),
                  )
                  .join('')}</ul>`
              : ''
          }`;
  E.info = () => {
    const s = S(),
      v = stand(),
      n = s.quests ? s.quests.filter(q => q.lage === 'laeuft').length : null;
    if (!s.quests && !s.j.held) holeQuests();
    return `<div class="uebersicht ${v.bild ? '' : 'ohnebild'}">${v.bild ? `<img src="${v.bild}" alt="">` : '<span></span>'}<ul class="daten"><li><span>Class</span><b>${esc(s.h.klasse)}</b></li><li><span>Saved</span><b>${datum(v.zeit)}</b></li>${v.spielzeit ? `<li><span>In-game date</span><b>${esc(v.spielzeit)}</b></li>` : ''}<li><span>File</span><b>${esc(v.datei)}</b></li>${s.j.held ? '' : `<li><span>Active quests</span><b class="zahl">${n === null ? '…' : n}</b></li>`}</ul></div>
      <ul class="werte breit" style="margin-top:.7rem">${zeile('Level', 'st', s.st)}${zeile('Gold', 'gold', s.gold)}</ul><div style="margin-top:.3rem">${tatb('t:dinge', 'Edit hero', 'Equipment, whole sets, stats and skills.')}${s.j.held ? '<p class="leise" style="margin-top:.8rem">Your changes count once you import the hero into a new game. Saves that already have this hero do not change.</p>' : tatb('wz:quests', 'Quest doctor', 'Tells you why a quest is stuck, and repairs it.') + tatb('wz:chronik', "Hero's Chronicle", 'The story of this hero to read.')}</div>
      <div class="ktun" style="padding:0;gap:.5rem .8rem">${LAGE.laeuft || s.j.held ? '' : '<button class="link" data-tu="start:direkt">Play on right here</button>'}${s.j.held ? '' : '<button class="link" data-tu="standkopie">Make a copy</button>'}<button class="link" data-tu="standweg">Delete</button></div>${speichern()}`;
  };
  E.ort = () => {
    const s = S(),
      da = p => s.ort && s.ort[0] === p.wx && s.ort[1] === p.wy,
      p = PORTAL.find(da);
    return `<div class="zeil"><h3>${p ? `You will arrive here: ${p.n}` : 'Where should your hero go?'}</h3>${s.ort ? '<button class="link" data-tu="ort:-1">Never mind</button>' : ''}</div><div id="karte" class="orte">${PORTAL.map((p, i) => ortspunkt(p, 'ort:' + i, da(p))).join('')}</div>${speichern(offen() ? '' : `<span class="leise" style="max-width:22rem">${imLauf() ? 'Click a place, then “Into the game”.' : 'Your hero will be there the next time you load this save.'}</span>`)}`;
  };
  Object.assign(TU, {
    frueher: async f => {
      const l = await arbeite('Reading the backups …', () => ruf('sicherungen'));
      if (!l) return;
      const art = (LAGE.spielart || {}).id,
        hat = x =>
          x.staende.find(
            y => y.datei.toLowerCase() === f.toLowerCase() && y.held && y.stufe > 0 && (!art || !y.art || y.art === art),
          ),
        s = l.find(x => !x.fremd && hat(x)) || l.find(hat);
      if (!s) return sag(`There is no readable backup of ${f}.`, true);
      s.staende = [hat(s), ...s.staende.filter(x => x !== hat(s))];
      return TU.k('hilfe', () => {
        Z.sich = l;
        Z.haken = { datei: s.datei, [hat(s).id || hat(s).datei]: true };
      });
    },
    zumstand: v => {
      Z.zuletzt.stand = v;
      return TU.k('stand');
    },
    ort: i => {
      S().ort = +i < 0 ? null : [PORTAL[i].wx, PORTAL[i].wy];
      rechts();
    },
    kfrueher: async () => {
      TU.k('hilfe');
      await new Promise(r => setTimeout(r, 700));
      TU.sicherungen();
    },
    holen: async () => {
      if (
        HE[LAUF] &&
        Z.geholt &&
        offen(HE[LAUF]) &&
        !(await frage(
          'Fetch again?',
          'Your changes to the running game are not in the game yet. They will be lost.',
          'Fetch again',
        ))
      )
        return;
      return arbeite('Sacred is saving your game …', async () => {
        const w = await gang('laufendholen');
        if (!w) return;
        LAGE.staende = w.staende;
        delete HE[LAUF];
        Z.geholt = w.zeit;
        await waehle(LAUF);
        sag('Here it is. Change what you like and click “Into the game”.');
      });
    },
    standkopie: () =>
      arbeite('One moment …', async () => {
        const w = await ruf('standkopie', { datei: Z.datei });
        LAGE.staende = w.staende;
        await waehle(w.datei);
        sag(`Copied to ${w.datei}.`);
      }),
    standweg: async () => {
      const f = Z.datei;
      if (LAGE.laeuft) {
        sag('Close Sacred first, then you can delete saves.', true);
        return;
      }
      if (
        !(await frage(
          stand().held ? 'Delete the exported hero?' : 'Delete this save?',
          `${f} of ${S().h.name} will be gone from the game. I make a backup first, so you can restore it.`,
          'Delete',
        ))
      )
        return;
      await arbeite('One moment …', async () => {
        LAGE.staende = await ruf('standweg', { datei: f });
        delete HE[f];
        const n = ((HREITER[Z.k] ? sorte(Z.k) : lesbar())[0] || {}).datei;
        Z.datei = null;
        if (n) await waehle(n);
        else {
          heldAuf();
          male();
        }
        sag('Deleted. You can restore it under Help.');
      });
    },
  });
}

{
  let gesucht = null;
  const neueSacra = () => LAGE.grafik && LAGE.grafik.sacraNeu;
  const an = (f, n, t) =>
    `<li class="einstz"><div><h3>${n}</h3><p>${t}</p></div>${schalter('einst:' + f, !!LAGE.einst[f], n)}</li>`;
  L.einst = () => {
    const e = LAGE.einst || {};
    return `<div class="foto"><img src="${THRON}" alt=""></div><div class="status"><h1>Settings</h1><ul><li><span>Game folder</span><b class="pfad">${esc(LAGE.spiel || 'not found')}</b></li><li><span>Sacred</span><b>${esc(LAGE.version || '?')}, ${esc(LAGE.sprache || '')}</b></li><li><span>SacredBild</span><b>${esc(bildstand())}</b></li><li><span>Sacred Gear</span><b>${esc(LAGE.gear || 'not installed')}</b></li><li><span>This program</span><b>${esc(e.fassung || '')}</b></li></ul><div class="ktun" style="padding:0"><button class="stempel klein" data-tu="ordner">Choose another folder</button><button class="link" data-tu="oeffnen:spiel">Open</button><button class="link" data-tu="oeffnen:sicherungen">Backups</button></div></div>`;
  };
  R.einst = () => {
    const e = LAGE.einst;
    if (!e) return '<p class="nix leise">One moment …</p>';
    return `<ul class="liste rolle" id="einstliste"><li class="gruppe"><h2>Updates</h2></li>${an('beimstart', 'Look for updates when the program starts', 'For this book, your mods, SacredBild, Sacred Gear and Sacra Ancaria.')}${an('gleichan', 'Switch new mods on right away', 'Otherwise they are added switched off.')}<li class="einstz"><div><h3>Check now</h3><p>${gesucht === null ? 'Looks for updates right now.' : gesucht ? esc(gesucht) : LAGE.buchneu || LAGE.neueMods || neueSacra() ? 'There is something new:' : 'Everything is up to date.'}</p></div><button class="stempel klein" data-tu="einstsuchen">Search</button></li>${LAGE.buchneu ? `<li class="einstz"><div><h3>Heldenbuch ${esc(LAGE.buchneu)}</h3><p>You have ${esc(e.fassung)}.</p></div><button class="stempel klein" data-tu="buchneu">View</button></li>` : ''}${LAGE.neueMods ? `<li class="einstz"><div><h3>${LAGE.neueMods === 1 ? 'One mod' : `${LAGE.neueMods} mods`}</h3><p>${LAGE.neueMods === 1 ? 'A new version is out.' : 'New versions are out.'}</p></div><button class="stempel klein" data-tu="wz:mods:neu">View</button></li>` : ''}${neueSacra() ? `<li class="einstz"><div><h3>Sacra Ancaria ${esc(neueSacra())}</h3><p>You have ${esc(LAGE.grafik.sacraVersion)}.</p></div><button class="stempel klein" data-tu="zusacra">View</button></li>` : ''}
      <li class="gruppe"><h2>When you play</h2></li>${an('sichern', 'Back up saves every time before you play', 'You can restore them under Help.')}${an('vorsorge', 'Fix known problems by itself', 'Low memory and a missing mouse pointer, before you play.')}${an('film', 'Skip the intro', 'Sacred gets to the main menu faster.')}<li class="einstz"><div><h3>When Sacred is running</h3><p>What this window does then.</p></div><select id="nachstart" aria-label="When Sacred is running">${[
        ['offen', 'Stay open'],
        ['klein', 'Minimize'],
        ['zu', 'Close'],
      ]
        .map(([k, n]) => `<option value="${k}" ${e.nachstart === k ? 'selected' : ''}>${n}</option>`)
        .join('')}</select></li>
      <li class="gruppe"><h2>Technical</h2></li>${e.vierGb === null ? '' : an('vierGb', 'Sacred may use 4 GB of memory', 'Without it: 2 GB, not enough for Sacra Ancaria.')}${e.zeiger === null ? '' : an('zeiger', 'Let the game draw the mouse pointer', 'Only switch this off if the pointer stutters.')}${an('blaettern', 'Turn the pages', 'Off: pages change at once.')}${an('freibuch', 'Show only the book, without a window', 'Off: a normal window with a frame. Works from the next start on.')}</ul>`;
  };
  const setzen = (feld, wert) =>
    arbeite('One moment …', async () => {
      try {
        LAGE.einst = await ruf('einstsetzen', { feld, wert });
        LAGE.vorsorge = await ruf('beheben', { was: '-' });
      } finally {
        rechts();
      }
    });
  Object.assign(TU, {
    einst: f => setzen(f, !LAGE.einst[f]),
    buchneu: () => {
      if (ungesp().length) return sag('Save your changes first, then you can continue.', true);
      return arbeite('One moment …', () => gang('buchneu'));
    },
    zusacra: () =>
      arbeite('One moment …', async () => {
        const s = await ruf('sacra');
        blaettern(true, () => {
          Z.k = 'grafik';
          Z.w = Z.wvon = null;
          Z.sich = null;
          male();
          sacraNeu(s);
        });
      }),
    einstsuchen: () =>
      arbeite('Checking …', async () => {
        const w = await modwacht({ jetzt: true });
        gesucht = (w && w.warum) || '';
        rechts();
        sag(
          (w && w.satz) ||
            (gesucht
              ? 'I could not check everywhere.'
              : LAGE.buchneu || LAGE.neueMods || neueSacra()
                ? 'There is something new.'
                : 'Everything is up to date.'),
          !!gesucht,
        );
      }),
  });
  document.addEventListener('change', e => {
    if (e.target.id === 'nachstart') setzen('nachstart', e.target.value);
    if (e.target.id === 'weise') {
      Z.weise = e.target.value;
      links();
    }
  });
}

{
  let l = [];
  W.danke = {
    auf: async () => {
      l = (await ruf('links')).danke;
    },
    links: () =>
      wlinks(
        'mods/ancaria-platzieren.webp',
        'Thanks to',
        '',
        '<p class="t">This book is built on the work of many others. Without them there would be no mods for Sacred, no sharp picture and no Armalion.</p><p class="t">They are all on the right. A click opens their page in your browser.</p>',
      ),
    rechts: () =>
      `${wkopf('Who is behind it')}<ul class="liste rolle" id="wliste" style="margin-top:.5rem">${l.map(g => `<li class="gruppe"><h2>${esc(g.n)}</h2></li>${g.l.map(x => `<li class="einstz"><div><h3>${esc(x.n)} <small>${esc(x.von)}</small></h3><p>${esc(x.t)}</p></div>${netzknopf(x.s, 'webseite:' + x.id)}</li>`).join('')}`).join('')}</ul>`,
  };
}
