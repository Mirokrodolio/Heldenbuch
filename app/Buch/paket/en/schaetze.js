'use strict';
{
  let c = null,
    datei = null,
    wahlQ = 'laeuft',
    such = '',
    nr = null,
    offen = {};
  const LG = {
    laeuft: 'Active',
    achtung: 'Attention',
    wartet: 'Waiting for you',
    erledigt: 'Done',
    gescheitert: 'Failed',
    alle: 'All',
  };
  const drin = (w, q) => w === 'alle' || (w === 'achtung' ? q.ernst : q.lage === w),
    treffer = () => {
      const s = such.trim().toLowerCase();
      return c.quests.filter(q =>
        s ? (q.n + ' ' + q.z + ' ' + q.nr + ' ' + q.buch.join(' ')).toLowerCase().includes(s) : drin(wahlQ, q),
      );
    };
  const liste = () => {
    const l = treffer();
    return (
      l
        .slice(0, 250)
        .map(
          q =>
            `<li class="handlung ${q.nr === nr ? 'offen' : ''}" data-tu="dquest:${q.nr}"><span><b>${esc(q.n)}${q.ernst ? ' <i class="ruf">!</i>' : ''}</b>${esc(such || wahlQ === 'alle' || wahlQ === 'achtung' ? q.lt : q.haupt ? 'Main quest' : q.folgt ? 'tracked' : q.z.slice(0, 70))}</span></li>`,
        )
        .join('') || leerseite(such ? 'No quest matches your search.' : 'There is no such quest in this save.')
    );
  };
  const lies = async f => {
    c = await ruf('questdoktor', { datei: f });
    datei = f;
    offen = {};
    const z = k => c.quests.some(q => drin(k, q));
    if (!z(wahlQ)) wahlQ = z('laeuft') ? 'laeuft' : 'wartet';
    if (!c.quests.some(q => q.nr === nr)) nr = (treffer()[0] || {}).nr;
  };
  W.quests = {
    auf: async () => {
      const l = spielbar();
      if (!l.length) {
        c = null;
        return;
      }
      await lies(l.some(s => s.datei === (datei || Z.datei)) ? datei || Z.datei : l[0].datei);
    },
    links: () =>
      !c
        ? wlinks(
            'mods/ancaria-bugfix.webp',
            'Quest doctor',
            '',
            'Play a bit and save. Then you can see here how your quests are doing.',
          )
        : `<div class="modtext" style="top:3.4rem"><h1>Quest doctor</h1><div class="wahl" style="margin:.4rem 0 .6rem"><select data-we="stand" aria-label="Which save">${spielbar()
            .map(
              s =>
                `<option value="${s.datei}" ${s.datei === datei ? 'selected' : ''}>${esc(s.titel)}: ${esc(s.name)}, level ${s.stufe}</option>`,
            )
            .join(
              '',
            )}</select></div><div class="werkzeug"><input class="suche" id="dsuch" data-we="such" value="${esc(such)}" placeholder="Search quests" aria-label="Search quests"></div><div class="arten">${Object.entries(
            LG,
          )
            .map(([k, n]) => [k, n, c.quests.filter(q => drin(k, q)).length])
            .filter(([k, , z]) => z || k === 'laeuft')
            .map(([k, n, z]) => wort('dlage:' + k, `${n} <span class="zahl">${z}</span>`, !such && wahlQ === k))
            .join('')}</div><ul class="liste rolle" id="wlinks">${liste()}</ul></div>`,
    rechts: () => {
      if (!c) return wkopf('No quests yet') + leerseite('There is no save yet.');
      const q = c.quests.find(x => x.nr === nr),
        kopf = `${c.warnung ? `<div class="ergebnis schlecht"><p>${esc(c.warnung)}</p></div>` : ''}${c.eng ? `<div class="ergebnis schlecht"><p><b>${esc(c.eng.n)}</b> ${offen.eng ? esc(c.eng.t) : '<button class="link klein" data-tu="dauf:eng">What does that mean?</button>'}</p></div>` : ''}`;
      if (!q) return wkopf('Quests') + kopf + leerseite('Pick a quest on the left.');
      const p = q.p,
        absatz = (n, t) => (t ? `<h3>${n}</h3><p>${esc(t)}</p>` : '');
      return `${wkopf(esc(q.n))}<p class="leise">${esc([q.lt, q.haupt && 'main quest', q.folgt && 'tracked in the game'].filter(Boolean).join(', '))}</p>${kopf}<div class="rolle lesen klein" id="wliste">${q.z ? `<p>${esc(q.z)}</p>` : q.imbuch ? '' : `<p class="leise">${q.lage === 'wartet' ? 'The person who gives you the quest will tell you what it is about.' : 'Comes later in the game.'}</p>`}${p ? `<div class="ergebnis ${q.ernst ? 'schlecht' : ''}"><h2>${esc(p.n)}</h2>${q.befund ? `<p>${esc(q.befund)}</p>` : ''}${absatz('What happens', p.was)}${absatz('What you can do', p.rat)}${absatz(esc(p.fix), p.fixt)}${p.tipp ? (offen.tipp ? absatz('Hint', p.tipp) : '<button class="link klein" data-tu="dauf:tipp">Show a hint</button>') : ''}<p class="leise" style="margin-top:.6rem">How we know this: ${esc(p.woher)}</p></div>` : q.befund ? `<div class="ergebnis schlecht"><p>${esc(q.befund)}</p></div>` : ''}${q.buch.length ? `<h3>In your quest book</h3>${q.buch.map(t => `<p>${esc(t)}</p>`).join('')}` : ''}${q.mehr.length ? (offen.mehr ? `<h3>All texts of this quest</h3>${q.mehr.map(t => `<p>${esc(t)}</p>`).join('')}` : `<button class="link klein" data-tu="dauf:mehr" style="margin-top:.8rem">${q.lage === 'erledigt' ? 'Show the other texts of this quest' : 'Show all texts of this quest (spoilers)'}</button>`) : ''}</div><div class="fuss"><button class="link" data-tu="daendern">Reset or finish this quest</button></div>`;
    },
    tippt: (f, w) => {
      if (f !== 'such') return;
      such = w;
      $('#wlinks').innerHTML = liste();
    },
    setzt: (f, w) =>
      f === 'stand' &&
      arbeite('One moment …', async () => {
        await lies(w);
        wneu();
      }),
  };
  Object.assign(WTU, {
    dlage: v => {
      wahlQ = v;
      such = '';
      nr = (treffer()[0] || {}).nr;
      offen = {};
      wneu();
    },
    dquest: v => {
      nr = +v;
      offen = {};
      wneu();
      anfang();
    },
    dauf: v => {
      offen[v] = true;
      rechts();
    },
    daendern: async () => {
      const q = c.quests.find(x => x.nr === nr);
      if (Z.datei !== datei) await waehle(datei);
      Z.t = Z.tt.stand = 'quests';
      Z.qlage = q.lage === 'fern' ? 'wartet' : q.lage;
      Z.qsuch = q.n;
      TU.k('stand');
    },
  });
}

{
  let k = null,
    e = null,
    d = null,
    wahlS = 0,
    f = { ansicht: 'alles', gruppe: '', held: '', such: '', alt: false, alle: false, bis: 120 },
    uhr;
  const ART = [
    ['', 'All'],
    ['Waffe', 'Weapons'],
    ['Ruestung', 'Armor'],
    ['Schmuck', 'Jewelry'],
    ['Sonstiges', 'Other'],
  ];
  const ding1 = t => {
      const x = D(t);
      return x ? bild(x) : '';
    },
    stueck = async i => {
      wahlS = i;
      d = e.zeilen.length ? await ruf('schatzstueck', { nr: i }) : null;
    },
    such = async (i = 0) => {
      e = await ruf('schatz', f);
      await stueck(Math.min(i, Math.max(0, e.zeilen.length - 1)));
    };
  const zeilen = () =>
    e.zeilen
      .map(
        (z, i) =>
          `<li class="schatz ${i === wahlS ? 'offen' : ''}" data-tu="sstueck:${i}"><span class="sbild">${ding1(z.t)}</span><div><b class="g${z.g}">${esc(z.n)}</b><p>${esc(z.w)}</p></div><span class="leise">${esc(z.z)}</span></li>`,
      )
      .join('') +
      (e.zahl > e.zeilen.length
        ? `<li class="nix"><button class="link" data-tu="smehr">Show ${e.zahl - e.zeilen.length} more</button></li>`
        : '') ||
    leerseite(
      f.ansicht === 'doppelt' && !f.such ? 'You have no set piece and no unique item twice.' : 'Nothing matches this selection.',
    );
  const teile = l => `<ul class="punkte">${l.map(t => punkt(t.da ? 'gut' : 'aus', esc(t.n), esc(t.w))).join('')}</ul>`;
  W.schatzkammer = {
    auf: async () => {
      k = await gang('schatzlesen');
      if (!k.leer) await such();
    },
    links: () =>
      k.leer || !d
        ? wlinks(
            THRON,
            'Treasury',
            '',
            k.leer
              ? 'Play a bit and save. Then you can see here everything your heroes wear and keep in their chests.'
              : 'Search for a name on the right and see which of your heroes has the item.',
          )
        : `<div class="modtext" style="top:3.6rem"><div class="skopf"><span class="sbild gross">${ding1(d.t)}</span><div><h1 class="g${d.g}">${esc(d.n)}</h1><p class="leise">${esc(d.schild)}</p></div></div><div class="rolle lesen klein" id="wlinks">${(d.angaben || []).map(([n, t]) => `<div class="regel"><span>${esc(n)}</span><b>${esc(t)}</b></div>`).join('')}${d.wo ? `<h3>${d.wo.length > 1 ? 'Who has it' : 'Where it is'}</h3>${d.wo.map(w => `<p><b>${esc(w.n)}</b>${w.t ? `<br><span class="leise">${esc(w.t)}</span>` : ''}${w.stand ? ` <button class="link klein" data-tu="sheld:${w.stand}">Go to the hero</button>` : ''}</p>`).join('')}` : ''}${d.set ? `<h3>Part of the set ${esc(d.set.n)}, you have ${d.set.da} of ${d.set.alle} pieces</h3>${teile(d.set.teile)}` : ''}${d.teile ? teile(d.teile) : ''}</div></div>`,
    rechts: () =>
      k.leer
        ? wkopf('Treasury') + leerseite(k.fehler.map(esc).join('<br>') || 'No treasures yet.')
        : `${wkopf('Treasury')}<div class="werkzeug"><input class="suche" id="ssuch" data-we="such" value="${esc(f.such)}" placeholder="Name, set, class or type, for example “Ring Dwarf”" aria-label="Search treasures"><select data-we="held" aria-label="Hero"><option value="">All heroes</option>${k.helden.map(h => `<option value="${esc(h.k)}" ${h.k === f.held ? 'selected' : ''}>${esc(h.n)}</option>`).join('')}</select></div><div class="kapitel" role="tablist">${[
            ['alles', 'All'],
            ['doppelt', 'Duplicates'],
            ['sets', 'Sets'],
          ]
            .map(
              ([i, n]) =>
                `<button class="wort" role="tab" data-tu="sansicht:${i}" aria-selected="${f.ansicht === i}">${n} <span class="zahl">${e[i]}</span></button>`,
            )
            .join(
              '',
            )}</div>${f.ansicht === 'sets' ? '' : `<div class="arten">${ART.map(([i, n]) => wort('sart:' + i, n, f.gruppe === i)).join('')}</div>`}<ul class="liste rolle" id="wliste">${zeilen()}</ul><div class="fuss"><span class="leise">${esc(e.satz)}${k.fehler.length ? `. <button class="link klein" data-tu="sfehler">${k.fehler.length === 1 ? 'One file is' : `${k.fehler.length} files are`} not fully readable</button>` : ''}</span>${f.ansicht === 'sets' ? `<span class="leise">Fully missing ones too ${schalter('salle', f.alle, 'Show fully missing sets too')}</span>` : k.aeltere ? `<span class="leise">Older saves too ${schalter('salt', f.alt, 'Show older saves too')}</span>` : ''}</div>`,
    tippt: (n, w) => {
      if (n !== 'such') return;
      f.such = w;
      f.bis = 120;
      clearTimeout(uhr);
      uhr = setTimeout(async () => {
        try {
          await such();
          if (Z.w === 'schatzkammer') {
            wneu();
            anfang();
          }
        } catch (x) {
          sag(satzzu(x), true);
        }
      }, 180);
    },
    setzt: (n, w) => n === 'held' && neu({ held: w }),
  };
  const neu = x =>
    arbeite('One moment …', async () => {
      Object.assign(f, { bis: 120 }, x);
      await such();
      if (Z.w === 'schatzkammer') {
        wneu();
        anfang();
      }
    });
  Object.assign(WTU, {
    sstueck: i =>
      arbeite('', async () => {
        await stueck(+i);
        wneu();
      }),
    sansicht: v => neu({ ansicht: v }),
    sart: v => neu({ gruppe: v || '' }),
    salle: () => neu({ alle: !f.alle }),
    salt: () => neu({ alt: !f.alt }),
    smehr: () =>
      arbeite('', async () => {
        f.bis += 300;
        e = await ruf('schatz', f);
        wneu();
      }),
    sfehler: () => wahl({ titel: 'Not fully readable', text: k.fehler.join('\n'), knoepfe: ['All right'] }),
    sheld: async v => {
      const s = lesbar().find(x => x.datei === v);
      if (!s) return sag('This save no longer exists.', true);
      const kap = s.held ? 'helden' : 'stand';
      if (Z.k === kap) {
        await waehle(v);
        if (Z.datei !== v) return;
        Z.t = 'tasche';
      }
      Z.zuletzt[kap] = v;
      Z.tt[kap] = 'tasche';
      return TU.k(kap);
    },
  });
}
