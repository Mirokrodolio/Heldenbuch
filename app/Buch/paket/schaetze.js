'use strict';
{
  let c = null,
    datei = null,
    wahlQ = 'laeuft',
    such = '',
    nr = null,
    offen = {};
  const LG = {
    laeuft: 'Läuft',
    achtung: 'Achtung',
    wartet: 'Wartet auf dich',
    erledigt: 'Erledigt',
    gescheitert: 'Gescheitert',
    alle: 'Alle',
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
            `<li class="handlung ${q.nr === nr ? 'offen' : ''}" data-tu="dquest:${q.nr}"><span><b>${esc(q.n)}${q.ernst ? ' <i class="ruf">!</i>' : ''}</b>${esc(such || wahlQ === 'alle' || wahlQ === 'achtung' ? q.lt : q.haupt ? 'Hauptquest' : q.folgt ? 'wird verfolgt' : q.z.slice(0, 70))}</span></li>`,
        )
        .join('') || leerseite(such ? 'Keine Quest passt zu deiner Suche.' : 'In diesem Spielstand gibt es dazu keine Quest.')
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
            'Quest-Doktor',
            '',
            'Spiel ein Stück und speichere. Dann siehst du hier, wie es um deine Quests steht.',
          )
        : `<div class="modtext" style="top:3.4rem"><h1>Quest-Doktor</h1><div class="wahl" style="margin:.4rem 0 .6rem"><select data-we="stand" aria-label="Welcher Spielstand">${spielbar()
            .map(
              s =>
                `<option value="${s.datei}" ${s.datei === datei ? 'selected' : ''}>${esc(s.titel)}: ${esc(s.name)}, Stufe ${s.stufe}</option>`,
            )
            .join(
              '',
            )}</select></div><div class="werkzeug"><input class="suche" id="dsuch" data-we="such" value="${esc(such)}" placeholder="Quest suchen" aria-label="Quest suchen"></div><div class="arten">${Object.entries(
            LG,
          )
            .map(([k, n]) => [k, n, c.quests.filter(q => drin(k, q)).length])
            .filter(([k, , z]) => z || k === 'laeuft')
            .map(([k, n, z]) => wort('dlage:' + k, `${n} <span class="zahl">${z}</span>`, !such && wahlQ === k))
            .join('')}</div><ul class="liste rolle" id="wlinks">${liste()}</ul></div>`,
    rechts: () => {
      if (!c) return wkopf('Noch keine Quests') + leerseite('Es gibt noch keinen Spielstand.');
      const q = c.quests.find(x => x.nr === nr),
        kopf = `${c.warnung ? `<div class="ergebnis schlecht"><p>${esc(c.warnung)}</p></div>` : ''}${c.eng ? `<div class="ergebnis schlecht"><p><b>${esc(c.eng.n)}</b> ${offen.eng ? esc(c.eng.t) : '<button class="link klein" data-tu="dauf:eng">Was heißt das?</button>'}</p></div>` : ''}`;
      if (!q) return wkopf('Quests') + kopf + leerseite('Such dir links eine Quest aus.');
      const p = q.p,
        absatz = (n, t) => (t ? `<h3>${n}</h3><p>${esc(t)}</p>` : '');
      return `${wkopf(esc(q.n))}<p class="leise">${esc([q.lt, q.haupt && 'Hauptquest', q.folgt && 'wird im Spiel verfolgt'].filter(Boolean).join(', '))}</p>${kopf}<div class="rolle lesen klein" id="wliste">${q.z ? `<p>${esc(q.z)}</p>` : q.imbuch ? '' : `<p class="leise">${q.lage === 'wartet' ? 'Worum es geht, erfährst du von der Person, die dir den Auftrag gibt.' : 'Kommt später im Spiel.'}</p>`}${p ? `<div class="ergebnis ${q.ernst ? 'schlecht' : ''}"><h2>${esc(p.n)}</h2>${q.befund ? `<p>${esc(q.befund)}</p>` : ''}${absatz('Was passiert', p.was)}${absatz('Was du tun kannst', p.rat)}${absatz(esc(p.fix), p.fixt)}${p.tipp ? (offen.tipp ? absatz('Tipp zur Lösung', p.tipp) : '<button class="link klein" data-tu="dauf:tipp">Tipp zur Lösung zeigen</button>') : ''}<p class="leise" style="margin-top:.6rem">Woher wir das wissen: ${esc(p.woher)}</p></div>` : q.befund ? `<div class="ergebnis schlecht"><p>${esc(q.befund)}</p></div>` : ''}${q.buch.length ? `<h3>Steht in deinem Questbuch</h3>${q.buch.map(t => `<p>${esc(t)}</p>`).join('')}` : ''}${q.mehr.length ? (offen.mehr ? `<h3>Alle Texte dieser Quest</h3>${q.mehr.map(t => `<p>${esc(t)}</p>`).join('')}` : `<button class="link klein" data-tu="dauf:mehr" style="margin-top:.8rem">${q.lage === 'erledigt' ? 'Die übrigen Texte dieser Quest zeigen' : 'Alle Texte dieser Quest zeigen (verrät die Handlung)'}</button>`) : ''}</div><div class="fuss"><button class="link" data-tu="daendern">Diese Quest zurücksetzen oder abschließen</button></div>`;
    },
    tippt: (f, w) => {
      if (f !== 'such') return;
      such = w;
      $('#wlinks').innerHTML = liste();
    },
    setzt: (f, w) =>
      f === 'stand' &&
      arbeite('Einen Moment …', async () => {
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
    ['', 'Alle'],
    ['Waffe', 'Waffen'],
    ['Ruestung', 'Rüstung'],
    ['Schmuck', 'Schmuck'],
    ['Sonstiges', 'Sonstiges'],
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
        ? `<li class="nix"><button class="link" data-tu="smehr">${e.zahl - e.zeilen.length} weitere zeigen</button></li>`
        : '') ||
    leerseite(
      f.ansicht === 'doppelt' && !f.such ? 'Kein Set-Teil und kein Einzelstück ist doppelt.' : 'Nichts passt zu dieser Auswahl.',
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
            'Schatzkammer',
            '',
            k.leer
              ? 'Spiel ein Stück und speichere. Dann siehst du hier alles, was deine Helden tragen und in ihren Truhen haben.'
              : 'Such rechts nach einem Namen und sieh, welcher deiner Helden das Stück hat.',
          )
        : `<div class="modtext" style="top:3.6rem"><div class="skopf"><span class="sbild gross">${ding1(d.t)}</span><div><h1 class="g${d.g}">${esc(d.n)}</h1><p class="leise">${esc(d.schild)}</p></div></div><div class="rolle lesen klein" id="wlinks">${(d.angaben || []).map(([n, t]) => `<div class="regel"><span>${esc(n)}</span><b>${esc(t)}</b></div>`).join('')}${d.wo ? `<h3>${d.wo.length > 1 ? 'Wer es hat' : 'Wo es ist'}</h3>${d.wo.map(w => `<p><b>${esc(w.n)}</b>${w.t ? `<br><span class="leise">${esc(w.t)}</span>` : ''}${w.stand ? ` <button class="link klein" data-tu="sheld:${w.stand}">Zum Helden</button>` : ''}</p>`).join('')}` : ''}${d.set ? `<h3>Gehört zum Set ${esc(d.set.n)}, ${d.set.da} von ${d.set.alle} Teilen da</h3>${teile(d.set.teile)}` : ''}${d.teile ? teile(d.teile) : ''}</div></div>`,
    rechts: () =>
      k.leer
        ? wkopf('Schatzkammer') + leerseite(k.fehler.map(esc).join('<br>') || 'Noch keine Schätze.')
        : `${wkopf('Schatzkammer')}<div class="werkzeug"><input class="suche" id="ssuch" data-we="such" value="${esc(f.such)}" placeholder="Name, Set, Klasse oder Art, zum Beispiel „Ring Zwerg“" aria-label="Schätze suchen"><select data-we="held" aria-label="Held"><option value="">Alle Helden</option>${k.helden.map(h => `<option value="${esc(h.k)}" ${h.k === f.held ? 'selected' : ''}>${esc(h.n)}</option>`).join('')}</select></div><div class="kapitel" role="tablist">${[
            ['alles', 'Alles'],
            ['doppelt', 'Doppelt'],
            ['sets', 'Sets'],
          ]
            .map(
              ([i, n]) =>
                `<button class="wort" role="tab" data-tu="sansicht:${i}" aria-selected="${f.ansicht === i}">${n} <span class="zahl">${e[i]}</span></button>`,
            )
            .join(
              '',
            )}</div>${f.ansicht === 'sets' ? '' : `<div class="arten">${ART.map(([i, n]) => wort('sart:' + i, n, f.gruppe === i)).join('')}</div>`}<ul class="liste rolle" id="wliste">${zeilen()}</ul><div class="fuss"><span class="leise">${esc(e.satz)}${k.fehler.length ? `. <button class="link klein" data-tu="sfehler">${k.fehler.length === 1 ? 'Eine Datei ist' : k.fehler.length + ' Dateien sind'} nicht ganz lesbar</button>` : ''}</span>${f.ansicht === 'sets' ? `<span class="leise">Auch ganz fehlende ${schalter('salle', f.alle, 'Auch ganz fehlende Sets')}</span>` : k.aeltere ? `<span class="leise">Auch ältere Stände ${schalter('salt', f.alt, 'Auch ältere Spielstände')}</span>` : ''}</div>`,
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
    arbeite('Einen Moment …', async () => {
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
    sfehler: () => wahl({ titel: 'Nicht ganz lesbar', text: k.fehler.join('\n'), knoepfe: ['Alles klar'] }),
    sheld: async v => {
      const s = lesbar().find(x => x.datei === v);
      if (!s) return sag('Diesen Spielstand gibt es nicht mehr.', true);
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
