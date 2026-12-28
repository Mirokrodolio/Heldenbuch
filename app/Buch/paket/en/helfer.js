'use strict';
{
  let c = null,
    stand = '',
    lang = false;
  const lies = async (tu = 'rettungstand', d) => {
    c = await ruf(tu, d);
    if (c.lage === 'bereit') Z.vorfall = c.vorfall;
  };
  const spiel = (d, satz) =>
    arbeite('Backing up your saves, Sacred is starting …', async () => {
      const da = await starten({ weise: 'jetzt', stand: -1, quests: [], ...d });
      if (!da) return;
      neuMods(da);
      LAGE.laeuft = true;
      await lies('rettung');
      wneu();
      sag(satz);
    });
  const punkte = f =>
    `<div class="ergebnis ${f.aus ? 'gut' : ['KeinFund', 'Abgebrochen'].includes(f.art) ? '' : 'schlecht'}"><h2>${esc(f.titel)}</h2><p>${esc(f.satz)}</p>${f.rat ? `<p class="leise">${esc(f.rat)}</p>` : ''}${f.aus ? `<p><b>Switched off: ${esc(f.aus.join(', '))}</b></p>` : ''}</div>`;
  W.rettung = {
    auf: () => lies('rettung'),
    takt: async () => {
      if (c && c.lage === 'bereit' && !!c.laeuft !== !!LAGE.laeuft) {
        await lies('rettung').catch(() => {});
        if (Z.w === 'rettung') wneu();
        return;
      }
      if (!c || c.lage !== 'sucht') return;
      try {
        const alt = JSON.stringify(c);
        await lies();
        if (Z.w === 'rettung' && alt !== JSON.stringify(c)) c.lage === 'sucht' && $('#rsatz') ? sucht() : wneu();
      } catch {}
    },
    links: () =>
      wlinks(
        UNTER,
        'My game crashes',
        '',
        '<p class="t">It crashes, freezes, or a mod causes errors? I start Sacred a few times, briefly and out of sight, each time with different mods. The one left over is the troublemaker.</p><p class="leise" style="margin-top:.7rem">Your saves and settings stay as they are. Everything runs in a copy.</p>',
        '<button class="link" data-tu="rohne">Play without mods</button><button class="link" data-tu="wz:hilfe">What happened?</button><button class="link" data-tu="rsicher">Restore a save</button>',
      ),
    rechts: () => {
      if (c.lage === 'sucht') {
        setTimeout(sucht);
        return `${wkopf('Searching')}<p class="prozent zahl" id="rzahl"></p><p class="leise" id="rvon" style="text-align:center"></p><div class="lade" role="progressbar" aria-label="Progress"><i id="rbalken"></i></div><p class="lagetext" id="rsatz"></p><p class="leise" id="rzeit"></p><div class="marken rolle" id="wliste"></div><div class="tun"><span class="leise">You can keep browsing or do something else on your PC.</span><button class="stempel" data-tu="rhalt">Cancel</button></div>`;
      }
      if (c.lage === 'fertig')
        return `${wkopf('What I found', 'rweg', 'Done')}<div class="rolle" id="wliste">${c.fehler ? `<div class="ergebnis schlecht"><h2>The search did not work</h2><p>${esc(c.fehler)}</p></div>` : ''}${c.funde.map((f, i) => punkte(f) + `<div class="ktun">${f.aus ? `<button class="stempel" data-tu="rspiel">Play now</button><button class="link" data-tu="ran:${i}">Switch on again</button>` : f.knoepfe.map((k, j) => `<button class="${j ? 'link' : 'stempel'}" data-tu="raus:${i}:${j}">${esc(k.t)}</button>`).join('')}${f.art === 'KeinFund' && !c.lang ? '<button class="stempel" data-tu="rlang">Search deeper</button>' : ''}${f.art === 'Spielstand' ? '<button class="stempel" data-tu="rsicher">Go to the backups</button>' : ''}</div>`).join('')}${(c.neben || []).length ? `<h3 style="margin-top:1rem">Also noticed</h3><ul class="merk">${c.neben.map(t => `<li>${esc(t)}</li>`).join('')}</ul>` : ''}</div><div class="fuss"><span class="leise">${esc(c.zeit || '')}${c.stelle ? `, crash at ${esc(c.stelle)}` : ''}</span>${c.log ? '<button class="link" data-tu="rlog">Open logs</button>' : ''}</div>`;
      const v = c.vorfall;
      return `${wkopf('Which mod is to blame?')}${v ? `<div class="ergebnis schlecht"><p><b>${esc(v.satz)}</b> ${esc(v.hinweis)}</p><div class="ktun">${v.schwer.length ? `<button class="stempel klein" data-tu="rschwer">${v.schwer.length === 1 ? `Switch off ${esc(v.schwername)}` : `Switch off ${v.schwer.length} mods`}</button>` : v.neu.length ? `<button class="stempel klein" data-tu="rneu">Play without ${v.neu.length === 1 ? esc(v.neuname) : `the ${v.neu.length} new mods`}</button>` : ''}<button class="link klein" data-tu="rok">Done</button></div></div>` : ''}<p class="leise" style="margin:.5rem 0 .8rem">The search usually takes one to three minutes. Pick a save where the problem shows up. It is only copied.</p><div class="einst" style="grid-template-columns:1fr"><label>With this save<select data-we="stand" style="max-width:29rem">${c.staende.map((s, i) => `<option value="${s.d}" ${s.d === stand ? 'selected' : ''}>${esc(s.n)}${i ? '' : ' (latest)'}</option>`).join('') || '<option value="">Only the main menu</option>'}</select></label><div>The problem only shows up after a while ${schalter('rlanger', lang, 'Watch longer')}</div><div>After each update, check briefly that the game runs ${schalter('rauto', c.auto, 'Short check after updates')}</div></div>${c.bildfehlt ? `<div class="ergebnis"><p>I start Sacred invisibly for this. That does not work with the original graphics, so I need SacredBild. Afterwards you can switch back to the original under Graphics.</p><div class="ktun"><button class="stempel klein" data-tu="bildholen">Get SacredBild</button></div></div>` : ''}<div class="tun"><span class="leise">${!c.kann ? 'No mods are running right now, so there is no culprit.' : c.laeuft ? 'Sacred is running. Close it, then I can search.' : ''}</span><button class="siegel" data-tu="rsuche" ${c.kann && !c.laeuft && !c.bildfehlt ? '' : 'disabled'}>Search</button></div>`;
    },
    setzt: (f, w) => {
      stand = w;
    },
  };
  const sucht = () => {
    if (!$('#rsatz') || c.lage !== 'sucht') return;
    $('#rzahl').textContent = c.zahl == null ? '…' : c.zahl;
    $('#rvon').textContent = c.zahl == null ? '' : `of ${c.von} mods under suspicion`;
    $('#rbalken').style.width = Math.max(2, c.anteil * 100) + '%';
    $('#rsatz').textContent = c.text;
    $('#rzeit').textContent = c.zeit;
    $('#wliste').innerHTML = c.mods.map(m => `<span class="${m.l}">${esc(m.n)}</span>`).join('');
  };
  const ruhig = (tu, d) =>
    arbeite('One moment …', async () => {
      await lies(tu, d);
      wneu();
    });
  const stuecksatz = async () => {
    if (c.stuecke) sag(c.stuecke);
    await modhinweis({ hinweis: c.achtung });
  };
  Object.assign(WTU, {
    rsuche: () => ruhig('rettungsuche', { stand, lang }),
    rhalt: () => ruhig('rettunghalt'),
    rweg: () => ruhig('rettungweg'),
    rlang: () => {
      lang = true;
      return arbeite('One moment …', async () => {
        await lies('rettungweg');
        await lies('rettungsuche', { stand, lang });
        wneu();
      });
    },
    rlanger: () => {
      lang = !lang;
      rechts();
    },
    rauto: () => ruhig('rettungauto', { wert: !c.auto }),
    rok: () => ruhig('rettungok'),
    rlog: () => ruf('rettunglog').catch(e => sag(e.message, true)),
    raus: (i, j) =>
      arbeite('One moment …', async () => {
        await lies('rettungaus', { fund: +i, ids: c.funde[i].knoepfe[j].ids });
        await lageNeu();
        wneu();
        await stuecksatz();
      }),
    ran: i =>
      arbeite('One moment …', async () => {
        await lies('rettungan', { fund: +i });
        await lageNeu();
        wneu();
        await stuecksatz();
      }),
    rschwer: () =>
      arbeite('One moment …', async () => {
        const n = c.vorfall.schwername;
        await lies('rettungaus', { ids: c.vorfall.schwer });
        await lageNeu();
        wneu();
        sag(`Switched off: ${n}`);
        await stuecksatz();
      }),
    rspiel: () => spiel({}, 'Sacred is starting. Have fun!'),
    rneu: () => {
      const v = c.vorfall;
      return arbeite('One moment …', () => lies('rettungok')).then(() =>
        spiel({ aus: v.neu }, `Sacred is starting without ${v.neuname}.`),
      );
    },
    rohne: async () => {
      if (
        await frage('Play without mods?', 'All mods go off, then Sacred starts. You can switch them on again under Mods.', 'Play')
      )
        await spiel({ weise: 'fest-ohne-mods' }, 'Sacred is starting without mods.');
    },
    rsicher: () =>
      arbeite('Reading the backups …', async () => {
        const s = await ruf('sicherungen');
        blaettern(false, () => {
          Z.k = 'hilfe';
          Z.w = Z.wvon = null;
          Z.sich = s;
          Z.haken = {};
          male();
          wtakt();
        });
      }),
  });
}

{
  let c = null,
    bei = '',
    antw = {},
    auf = {};
  const lies = async (tu = 'partie', d) => {
    c = await ruf(tu, d);
  };
  const ohnePing = x => JSON.stringify(x, (k, v) => (k === 'ping' ? undefined : v)),
    lampe = (s, t) => `<i class="lampe ${s === 'wartet' ? 'aus' : s}"></i>${t}`;
  const HOST = [
      'Start Sacred. In the main menu: <b>Multiplayer</b>, then <b>Local Network</b>.',
      'Pick your hero, click <b>Next</b>, then <b>Create</b>.',
      'Open the “Free for All” list and pick <b>Campaign</b> or <b>Underworld Campaign</b>. That is the co-op mode.',
      'Pick the difficulty and click <b>Create</b>. Use <b>Load</b> to continue a campaign.',
    ],
    GAST = [
      'Start Sacred. In the main menu: <b>Multiplayer</b>, then <b>Local Network</b>.',
      'Pick your hero and click <b>Next</b>.',
      'Click the game at the top left, then <b>Join</b>.',
    ];
  const schritte = l => `<ol class="schritte klein">${l.map(t => `<li><p>${t}</p></li>`).join('')}</ol>`;
  const ab = (a, nr) =>
    !a
      ? ''
      : `<div class="vergleich"><h3>${lampe(a.s, esc(a.t))}</h3><ul class="punkte">${a.punkte
          .map((p, i) => {
            const k = nr + ':' + i,
              n = auf[k] || p.einzeln.length <= 4 ? p.einzeln.length : 3;
            return punkt(
              p.s,
              esc(p.n),
              `${esc(p.t)}${p.schritt ? ` <em>${esc(p.schritt)}</em>` : ''}${p.einzeln
                .slice(0, n)
                .map(e => `<br><u>${esc(e.n)}</u>: ${esc(e.t)}. <em>${esc(e.schritt)}</em>`)
                .join(
                  '',
                )}${p.einzeln.length > 4 ? `<br><button class="link klein" data-tu="pauf:${k}">${auf[k] ? 'Show fewer' : `Show all ${p.einzeln.length}`}</button>` : ''}`,
            );
          })
          .join(
            '',
          )}</ul>${`<div class="ktun">${a.s === 'gut' ? '' : c.art === 'freund' && !c.frei ? `<button class="stempel klein" data-tu="pfrei:${a.s}">Join anyway</button>` : ''}${a.paket ? '<button class="link klein" data-tu="ppaket">Match mods</button>' : ''}<button class="link klein" data-tu="pneu">Compare again</button></div>`}</div>`;
  const platz = (p, i) =>
    `<li class="platz"><h3>${lampe(p.s, c.art === 'freund' ? 'Host' : `Friend ${i + 1}`)} <small>${esc(p.kurz)}</small><small class="ping" data-ping="${p.nr}"></small></h3><p>${esc(p.lang)}</p>${c.art === 'gastgeber' && p.code && !p.da ? `<p class="code">${esc(p.code)}</p><div class="ktun"><button class="stempel klein" data-tu="pbrief:${i}">Copy invitation</button><button class="link klein" data-tu="pcode:${i}">Code only</button></div><div class="werkzeug" style="margin:.4rem 0 0"><textarea class="suche" rows="1" id="pa${p.nr}" data-we="antwort:${p.nr}" placeholder="Your friend's answer, if they send one" aria-label="Your friend's answer">${esc(antw[p.nr] || '')}</textarea><button class="link klein" data-tu="pantwort:${p.nr}">Enter</button></div>` : ''}${p.antwort ? `<p class="code">${esc(p.antwort)}</p><div class="ktun"><button class="stempel klein" data-tu="pschick:${i}">Copy answer</button></div>` : ''}${ab(p.ab, p.nr)}${c.art === 'gastgeber' ? `<div class="kleine"><button class="link klein" data-tu="pweg:${p.nr}:${p.da ? 1 : 0}">Take back invitation</button></div>` : ''}</li>`;
  const pings = () => {
      for (const p of c.plaetze || []) {
        const e = $(`[data-ping="${p.nr}"]`);
        if (e) e.textContent = p.ping >= 0 ? `${p.ping} ms` : '';
      }
    },
    da = () => (c.plaetze || []).some(p => p.da);
  W.einladen = {
    auf: async r => {
      await lies();
      if (!r) return;
      if (r.art === 'einladung') {
        if (c.art === 'keine') bei = r.text;
        else sag('You are already in a game. End it first, then paste the code again.', true);
      } else if (r.art === 'antwort') {
        const p = c.art === 'gastgeber' && (c.plaetze || []).find(x => !x.da && x.code);
        if (p) antw[p.nr] = r.text;
        else sag('This is the reply to an invitation. But you have none open right now.', true);
      }
    },
    takt: async () => {
      if (!c || c.art === 'keine') return;
      try {
        const alt = ohnePing(c);
        await lies();
        if (Z.w !== 'einladen') return;
        if (alt !== ohnePing(c)) wneu();
        pings();
      } catch {}
    },
    links: () =>
      c.art === 'keine'
        ? wlinks(
            'mods/ancaria-schatten.webp',
            'Play together',
            '',
            '<p class="t">Play the campaign with two, three or four people over the internet. One invites, the others paste the code. You do not need a VPN.</p><p class="leise" style="margin-top:.7rem">If you are in the same house, Sacred shows the game by itself under “Local Network”. If it is missing there, use a code anyway.</p>',
            '<button class="link" data-tu="wz:weisen:code">Match mods with a friend</button>',
          )
        : `<div class="modtext" style="top:3.4rem"><h1>Your game</h1><p class="t">${lampe(c.offen ? 'gut' : 'aus', '')} ${esc(c.satz)}</p><h3 style="margin-top:1rem">What to do in the game</h3>${schritte(c.art === 'freund' ? GAST : HOST)}<ul class="merk"><li>Keep the book open while you play. Turning pages is fine.</li><li>Everyone shares the same story. Whoever sent the invitation also does the saving.</li></ul>${c.art === 'freund' && c.hosts !== null && da() ? `<p class="leise" style="margin-top:.7rem">${c.hosts ? 'The game is now also listed in your SacredBild.ini (127.77.1.1, this PC only). Restart Sacred to make it work.' : 'The game is not in the list after a few seconds? Then I can tell SacredBild where to find it.'} <button class="link klein" data-tu="phosts">${c.hosts ? 'Remove entry' : 'Add entry'}</button></p>` : ''}<div class="modtun"><button class="link" data-tu="pverlauf">Not working?</button></div></div>`,
    rechts: () => {
      if (c.art === 'keine')
        return `${wkopf('You are the host')}<p>You get a code and send it to your friend. Up to three friends can join, each one gets their own.</p><div class="ktun"><button class="stempel" data-tu="pladen">Invite a friend</button></div><h2 style="margin-top:1.6rem">You got a code</h2><p>Paste it here. The whole message works too.</p><div class="werkzeug" style="margin-top:.6rem"><textarea class="suche" rows="2" id="pbei" data-we="bei" placeholder="Your friend's code" aria-label="Your friend's code">${esc(bei)}</textarea><button class="link" data-tu="pein">Paste</button></div><div class="ktun"><button class="stempel" data-tu="pbei">Connect</button></div><p class="leise" style="margin-top:auto;border-left:.2rem solid var(--siegel);padding-left:1rem">Only give your code to friends you trust. It contains the internet address of your PC. If Windows asks whether Ancaria or Sacred may use the network, choose “Allow”.</p>`;
      setTimeout(pings);
      const f = c.art === 'freund',
        fehler = f && (c.kaputt || (c.plaetze[0] || {}).fehler);
      return `${wkopf(f ? 'You are joining a friend' : 'Your invitation')}${c.kaputt ? `<div class="ergebnis schlecht"><p>${esc(c.kaputt)}</p></div>` : ''}<ul class="liste rolle" id="wliste">${c.plaetze.map(platz).join('') || leerseite('No invitation is open right now.')}</ul><p class="leise" style="margin:.4rem 0">${f ? 'Only send an answer to the host' : 'Give each code only to the friend it is for'}. It contains the internet address of your PC.</p><div class="fuss"><button class="link" data-tu="pende">${f ? (da() ? 'End connection' : 'Cancel') : 'End invitation'}</button>${fehler ? '<button class="stempel" data-tu="pnochmal">Try again</button>' : c.mehr ? '<button class="link" data-tu="pladen">Invite another friend</button>' : ''}</div>`;
    },
    tippt: (f, w) => {
      if (f === 'bei') bei = w;
      else antw[f.split(':')[1]] = w;
    },
  };
  const ruhig = (tu, d, satz) =>
      arbeite('One moment …', async () => {
        await lies(tu, d);
        wneu();
        if (satz) sag(satz);
      }),
    neu = w => {
      c = w;
    };
  Object.assign(WTU, {
    pladen: () => tue('partieladen', {}, neu),
    pbei: () =>
      Codes.fremd(bei, 'einladung')
        ? null
        : tue('partiebei', { code: bei }, w => {
            c = w;
            bei = '';
          }),
    pnochmal: () => tue('partienochmal', {}, neu),
    pneu: () => tue('partievergleich', {}, neu),
    pein: async () => {
      try {
        bei = (await ruf('einfuegen')).trim();
        if (!bei) sag('The clipboard is empty.', true);
        rechts();
      } catch (e) {
        sag(e.message, true);
      }
    },
    pbrief: i => kopiere(c.plaetze[i].brief, 'Invitation copied. Send it to your friend.'),
    pcode: i => kopiere(c.plaetze[i].code, 'Code copied.'),
    pschick: i => kopiere(c.plaetze[i].antwort, 'Answer copied. Send it to the host.'),
    pantwort: nr =>
      arbeite('One moment …', async () => {
        await lies('partieantwort', { text: antw[nr] || '' });
        delete antw[nr];
        wneu();
        sag('Answer accepted. I am looking for the way to your friend.');
      }),
    pauf: (a, b) => {
      auf[a + ':' + b] = !auf[a + ':' + b];
      rechts();
    },
    pweg: async (nr, d) => {
      if (
        !+d ||
        (await frage(
          'Take back invitation?',
          'This friend then drops out of the game, and their code stops working.',
          'Take back',
        ))
      )
        await ruhig('partieplatz', { nr: +nr });
    },
    pende: async () => {
      if (
        !da() ||
        (await frage(
          c.art === 'freund' ? 'End connection?' : 'End invitation?',
          c.art === 'freund'
            ? 'You then drop out of the game.'
            : 'Your friends then drop out of the game. Your codes stop working.',
          'End',
        ))
      )
        await ruhig('partieende');
    },
    pfrei: async s => {
      if (
        s !== 'stopp' ||
        (await frage(
          'Join anyway?',
          'Your games do not match yet. The game may crash, or you may see different things. Nothing gets broken, but back up your hero first.',
          'Join anyway',
        ))
      )
        await ruhig('partiefrei');
    },
    ppaket: () => {
      const p = c.plaetze.find(x => x.ab && x.ab.paket);
      return TU.wz('weisen', 'code', p.ab.paket);
    },
    phosts: async () => {
      if (
        c.hosts ||
        (await frage(
          'Change SacredBild.ini?',
          'I add the address 127.77.1.1 to Hosts under [Net]. It only leads to this book on your PC. I make a backup first. One click removes the entry again.',
          'Add entry',
        ))
      )
        await ruhig('partiehosts', { an: !c.hosts }, c.hosts ? 'The entry is gone again.' : 'Entry added. Now restart Sacred.');
    },
    pverlauf: async () => {
      const t = await ruf('partieverlauf');
      const w = await wahl({
        titel: 'What happened so far',
        text: `${t.split('\r\n').slice(-14).join('\n') || 'Nothing yet.'}\n\nThere are no codes and no addresses in it.`,
        knoepfe: ['Close', 'Copy all'],
      });
      if (w.knopf === 1) kopiere(t, 'History copied.');
    },
  });
}

{
  let l = null,
    id = null,
    reiter = 'drin',
    code = '',
    erg = null;
  const w = () => l.find(x => x.id === id) || l[0],
    lies = async () => {
      l = await ruf('weisen');
      if (!l.some(x => x.id === id)) id = (l.find(x => x.aktiv) || l[0]).id;
    },
    neu = async r => {
      l = r.w;
      id = r.id;
      await lageNeu();
    };
  const vergleiche = async () => {
    erg = code.trim() ? await ruf('modvergleich', { code }) : null;
  };
  W.weisen = {
    auf: async (r, c) => {
      if (r) reiter = r;
      await lies();
      if (Z.weise !== 'jetzt' && l.some(x => x.id === Z.weise)) id = Z.weise;
      if (c) {
        code = c;
        await vergleiche();
      }
    },
    links: () =>
      `<div class="modtext" style="top:3.4rem"><h1>Mod selection</h1><p class="leise">Each one remembers which mods are on and how they are set up.</p><ul class="liste rolle" id="wlinks" style="margin-top:.6rem">${l.map(x => `<li class="handlung ${x.id === w().id ? 'offen' : ''}" data-tu="wwahl:${x.id}"><span><b>${esc(x.n)}</b>${x.mods.length} ${x.mods.length === 1 ? 'mod' : 'mods'}${x.aktiv ? ', last played' : ''}</span></li>`).join('')}</ul><div class="modtun"><button class="link" data-tu="wmerken">Save current mod selection</button></div></div>`,
    rechts: () => {
      const x = w(),
        h = x.fehlt.filter(f => f.holbar);
      return `${wkopf(reiter === 'code' ? 'Match mods' : esc(x.n))}<div class="kapitel" role="tablist">${[
        ['drin', 'What is inside'],
        ['code', 'With a friend'],
      ]
        .map(([k, n]) => `<button class="wort" role="tab" data-tu="wreiter:${k}" aria-selected="${reiter === k}">${n}</button>`)
        .join('')}</div>${
        reiter === 'drin'
          ? `${x.t ? `<p>${esc(x.t)}</p>` : ''}<div class="rolle" id="wliste" style="margin-top:.5rem">${x.fehlt.length ? `<h3>Still missing</h3><p>${x.fehlt.map(f => esc(f.n)).join(', ')} ${h.length ? `<button class="link klein" data-tu="wholen">${h.length === 1 ? 'Get' : 'Get all'}</button>` : ''}</p>` : ''}<ul class="merk zwei">${x.mods.map(m => `<li>${esc(m)}</li>`).join('') || '<li>No mods, just the game.</li>'}</ul></div><div class="tun"><span><button class="link" data-tu="wcode">Copy code</button>${x.fest ? '' : ' <button class="link" data-tu="wname" style="margin-left:1.4rem">Rename</button> <button class="link" data-tu="wweg" style="margin-left:1.4rem">Delete</button>'}</span><button class="stempel" data-tu="wan">Apply</button></div>`
          : `<p>To play together you need the same mods. Send your friend your code or paste theirs here.</p><div class="ktun"><button class="stempel klein" data-tu="wmein">Copy my code</button></div><div class="werkzeug" style="margin-top:.6rem"><textarea class="suche" rows="1" id="wcodefeld" data-we="code" placeholder="Your friend's code" aria-label="Your friend's code">${esc(code)}</textarea><button class="link" data-tu="wein">Paste</button><button class="stempel klein" data-tu="wvergleich">Compare</button></div>${erg ? `<h3 style="margin-top:.6rem">${erg.gleich === erg.zeilen.length && !erg.mehr.length ? 'All the same. You both have the same mods.' : `${erg.gleich} of ${erg.zeilen.length} mods are the same`}</h3><ul class="liste rolle punkte" id="wliste">${erg.zeilen.map(z => punkt(z.s, esc(z.n), esc(z.t))).join('')}${erg.mehr.length ? `<li class="bereich"><h3>Only on for you</h3><p>${erg.mehr.map(esc).join(', ')}</p></li>` : ''}</ul><div class="fuss">${erg.zeilen.some(z => z.holen) ? '<button class="stempel klein" data-tu="wfehlt">Get missing ones</button>' : '<span></span>'}<button class="link" data-tu="wnehmen">Save mod selection</button></div>` : ''}`
      }`;
    },
    tippt: (f, v) => {
      code = v;
    },
  };
  const fragname = (t, v) =>
    wahl({ titel: t, text: 'The start page shows it under this name.', knoepfe: ['Cancel', 'Save'], eingabe: v }).then(
      r => (r.knopf === 1 && r.text.trim()) || null,
    );
  Object.assign(WTU, {
    wwahl: v => {
      id = v;
      reiter = 'drin';
      wneu();
    },
    wreiter: v => {
      reiter = v;
      rechts();
    },
    wmerken: async () => {
      const n = await fragname('Save mod selection', 'My mod selection');
      if (n)
        await arbeite('Saving …', async () => {
          const r = await ruf('weisemerken', { name: n });
          await neu(r);
          wneu();
          sag(`“${r.n}” is saved.`);
        });
    },
    wan: () =>
      arbeite('Setting up the mods …', async () => {
        const r = await ruf('weisean', { id: w().id });
        l = r.w;
        await lageNeu();
        Z.weise = 'jetzt';
        wneu();
        sag(`“${w().n}” is set up.${r.stuecke ? ' ' + r.stuecke : ''}`);
        await modhinweis(r);
      }),
    wname: async () => {
      const n = await fragname('Rename', w().n);
      if (n && n !== w().n)
        await arbeite('One moment …', async () => {
          await neu(await ruf('weisename', { id: w().id, name: n }));
          wneu();
        });
    },
    wweg: async () => {
      if (
        await frage(
          'Delete mod selection?',
          `“${w().n}” will be gone. The mods stay in the game, on or off as they are now.`,
          'Delete',
        )
      )
        await arbeite('One moment …', async () => {
          l = await ruf('weiseweg', { id: w().id });
          id = null;
          await lies();
          await lageNeu();
          if (!LAGE.weisen.some(x => x.id === Z.weise)) Z.weise = 'jetzt';
          wneu();
        });
    },
    wcode: async () => kopiere(await ruf('modcode', { id: w().id }), 'Code copied. Send it to your friend.'),
    wmein: async () => kopiere(await ruf('modcode'), 'Code copied. Send it to your friend.'),
    wholen: () =>
      tue(
        'holenein',
        {
          ids: w()
            .fehlt.filter(f => f.holbar)
            .map(f => f.i),
        },
        async () => {
          await lies();
          await lageNeu();
        },
      ),
    wfehlt: () =>
      tue('holenein', { ids: erg.zeilen.filter(z => z.holen).map(z => z.i) }, async () => {
        await vergleiche();
        await lageNeu();
      }),
    wein: async () => {
      try {
        code = (await ruf('einfuegen')).trim();
      } catch (e) {
        return sag(e.message, true);
      }
      return WTU.wvergleich();
    },
    wvergleich: () =>
      Codes.fremd(code, 'mods')
        ? null
        : code.trim()
          ? arbeite('One moment …', async () => {
              await vergleiche();
              rechts();
            })
          : sag("Paste your friend's code first.", true),
    wnehmen: async () => {
      const n = await fragname('Save mod selection', erg.n || 'Mods from a friend');
      if (n)
        await arbeite('Saving …', async () => {
          const r = await ruf('modcodemerken', { code, name: n });
          await neu(r);
          reiter = 'drin';
          wneu();
          sag(`“${r.n}” is saved.`);
        });
    },
  });
}
