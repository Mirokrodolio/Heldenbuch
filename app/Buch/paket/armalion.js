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
    ['Neu-Ilvenheim', 2, 'bilder/armalion_dorf_b_520_q_82.webp'],
    ['Heckenstadt', 3, 'bilder/armalion_stadt_b_520_q_82.webp'],
    ['Monolith', 64, 'bilder/armalion_monolith_b_520_q_82.webp'],
    ['Magierhöhle', 66, 'bilder/armalion_magier_b_520_q_82.webp'],
    ['Skelettgruft', 74, 'bilder/armalion_gruft_b_520_q_82.webp'],
  ];
  const BESSER = [
    'Alle zwölf Helden kämpfen richtig. Elf standen dabei nur still.',
    'Bogen und Armbrust gehen, ohne dass das Spiel abstürzt.',
    'Speichern und Laden macht keine Spielstände mehr kaputt.',
    'Laden bleibt nicht mehr hängen, und aus jedem Menü geht es zurück.',
    'In der Skelettgruft kommen keine Fehlerfenster mehr.',
    'Beim Beenden bleibt das Spiel nicht mehr hängen.',
    'Vollbild und ein großes Fenster, auch auf 4K.',
    'Reiten geht. Vorher stieg mit Waffe niemand aufs Pferd.',
  ];
  const OFFEN = [
    'Es gibt nur den Anfang der Geschichte. Viele Aufgaben und Texte fehlen.',
    'Vom Pferd aus kannst du nicht kämpfen.',
    'Ganz durchgespielt wurde es noch nie. Speichere öfter.',
  ];
  const TASTEN = [
    ['Linksklick', 'Laufen, angreifen, aufheben'],
    ['Pferd anklicken', 'Aufsteigen'],
    ['Umschalt, Klick', 'Absteigen'],
    ['J', 'Auf der Stelle zuschlagen'],
    ['Z', 'Schnell speichern'],
    ['X', 'Wieder laden'],
    ['V', 'Weiter weg, näher heran'],
    ['Tab halten', 'Große Karte'],
    ['Esc', 'Menü, eine Stufe zurück'],
    ['O', 'Regen'],
    ['P', 'Schnee'],
    ['U', 'Nebel'],
  ];
  const TEXTE = [
    ['heal', 'Volles Leben'],
    ['idkfa', 'Alle Balken voll'],
    ['setherolevel(20)', 'Stufe setzen, höchstens 20'],
  ];
  const FASSUNG = {
    sep: ['20. September 2001', 'Die ältere Fassung. Von den beiden läuft sie besser.', BILD.sep],
    dez: ['11. Dezember 2001', 'Hat mehr Inhalt, stürzt aber oft ab. Nimm keinen Bogen und speichere nicht.', BILD.dez],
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
    '<p class="t">An Armalion wurde bis 2001 gearbeitet, fertig wurde es nie. Ein Teil der Leute machte bei Ascaron weiter, und daraus wurde Sacred. Vieles erkennst du wieder.</p><button class="link klein" data-tu="armareiter:geschichte">Die Geschichte dahinter</button>';

  const strich = () => {
    const r = s().repariert,
      l = [];
    if (s().laeuft) l.push(hinweis('gut', 'Armalion läuft gerade', 'Was du hier änderst, gilt ab dem nächsten Start.'));
    if (r.da && r.neuer)
      l.push(
        s().baubar
          ? hinweis(
              'neu',
              'Es gibt eine bessere Reparatur',
              'Deine Spielstände bleiben.',
              knopf('armabau', 'Erneuern', s().laeuft),
            )
          : hinweis(
              'achtung',
              'Es gibt eine bessere Reparatur',
              'Zum Erneuern fehlt aber etwas. ' + s().fehlt.map(esc).join(' '),
              knopf('armaordner', 'Ordner zeigen'),
            ),
      );
    if (fehler) l.push(hinweis('stopp', fehler.titel, esc(fehler.text), knopf(fehler.tu, fehler.knopf)));
    return l.length ? `<ul class="armahinweis">${l.join('')}</ul>` : '';
  };
  const originale = () =>
    `<ul class="liste armaliste" style="flex:none">${welche()
      .map(id => {
        const [n, t, b] = FASSUNG[id];
        return `<li class="wahlbild"><img src="${b}" alt=""><div><h3>${n}</h3><p>${t}</p></div><button class="link" data-tu="armastart:${id}" ${s().laeuft ? 'disabled' : ''}>Starten</button></li>`;
      })
      .join('')}</ul>`;
  const zeile = (n, t, k) => `<li class="einstz"><div><h3>${n}</h3><p>${t}</p></div>${k}</li>`;
  const TEIL = {
    geschichte: () =>
      `<ul class="liste armageschichte">${blog.map(x => `<li class="wahlbild"><img src="${GBILD[x.id]}" alt=""><div><h3>${esc(x.n)}</h3><b>${esc(x.von)}</b><p>${esc(x.t)}</p></div>${netzknopf(x.s, 'webseite:' + x.id)}</li>`).join('')}</ul><p class="armaklein">Den Blog schreiben die Leute hinter Sacred Tribute. Ohne sie könntest du Armalion heute nicht spielen.</p>`,
    einst: () => {
      const e = s().einst;
      return `<ul class="liste" style="flex:none">${zeile('Im ganzen Bildschirm', 'Aus: Armalion läuft in einem Fenster.', schalter('armaeinst:bild', e.bild === 'voll', 'Im ganzen Bildschirm'))}${zeile('Vorspann zeigen', 'Esc bricht ihn ab.', schalter('armaeinst:film', e.film, 'Vorspann zeigen'))}${zeile('Ton', 'Musik, Stimmen und Geräusche.', schalter('armaeinst:ton', e.ton, 'Ton'))}${zeile('Sprache', 'Texte und Stimmen.', `<span class="armawahl">${wort('armaeinst:de', 'Deutsch', e.sprache !== 'en')}${wort('armaeinst:en', 'Englisch', e.sprache === 'en')}</span>`)}</ul><h3 class="armakopf">Das geht noch nicht</h3>${punkte(OFFEN)}`;
    },
    staende: () => {
      const l = s().staende,
        k = s().sicherungen;
      return `<ul class="liste rolle" id="wliste">${l.map(x => `<li class="stand armastand">${x.bild ? `<img src="${x.bild}" alt="">` : `<span class="ohne">${x.platz}</span>`}<h3>${datum(x.zeit)}</h3><p>Platz ${x.platz}</p></li>`).join('') || '<li class="nix leise">Noch kein Spielstand. Drück im Spiel Esc und dann Speichern, oder einfach die Taste Z.</li>'}${k.length ? `<li class="gruppe"><h2>Gesichert</h2></li>${k.map((x, i) => `<li class="einstz"><div><h3>${datum(x.zeit)}</h3><p>${x.zahl === 1 ? 'Ein Spielstand' : x.zahl + ' Spielstände'}</p></div><button class="link" data-tu="armazurueck:${i}" ${s().laeuft ? 'disabled' : ''}>Zurückholen</button></li>`).join('')}` : ''}</ul><div class="fuss"><span class="leise">${s().laeuft && k.length ? 'Zurückholen geht erst, wenn Armalion beendet ist.' : l.length ? 'Sie gehören nur zu Armalion, nicht zu Sacred.' : ''}</span>${l.length ? knopf('armatun:sichern', 'Jetzt sichern') : ''}</div>`;
    },
    tasten: () =>
      `<div class="rolle" id="wliste"><dl class="armatasten">${TASTEN.map(([k, t]) => `<div><dt>${k}</dt><dd>${t}</dd></div>`).join('')}</dl><p class="armaklein">Regen, Schnee und Nebel gehen mit der Umschalttaste wieder weg.</p><h3 class="armakopf">Schummeln</h3><p class="armaklein">Die Taste ^ öffnet eine Zeile zum Tippen, Enter schickt sie ab. Für „(“ drückst du hier Umschalt und 9, für „)“ Umschalt und 0.</p><dl class="armatasten breit">${TEXTE.map(([k, t]) => `<div><dt>${k}</dt><dd>${t}</dd></div>`).join('')}</dl><h3 class="armakopf">Hinspringen</h3><p class="armaklein">Auch das tippst du in diese Zeile.</p><ul class="armaorte">${ORTE.map(([n, nr, b]) => `<li><img src="${b}" alt=""><b>${n}</b><span>teleport(${nr})</span></li>`).join('')}</ul></div>`,
    originale: () =>
      `<p class="armaklein">So lief Armalion vor der Reparatur. An diesen beiden Ordnern ändere ich nie etwas.${s().einst.film ? ' Klick beim Vorspann nicht aus dem Fenster, sonst bleiben sie stehen.' : ''}</p>${originale()}${
        welche().length < 2
          ? `<ul class="armahinweis">${s()
              .fehlt.map(t => hinweis('achtung', esc(t), ''))
              .join('')}</ul>`
          : ''
      }<h3 class="armakopf">Das ist jetzt besser</h3>${punkte(BESSER)}<div class="fuss armafuss"><button class="link" data-tu="armatun:oeffnen">Ordner öffnen</button><button class="link" data-tu="armaordner">Anderer Ordner</button>${s().baubar ? `<button class="link" data-tu="armabau" ${s().laeuft ? 'disabled' : ''}>Neu reparieren</button>` : '<button class="link" data-tu="armatun:quelle">Webseite</button>'}</div>`,
  };
  const eigen =
      '<p class="leise armarecht">Hier sind keine Spieldateien dabei. Armalion gehört uns nicht, deshalb lade ich es direkt von dort.</p>',
    holen = () =>
      `<ol class="schritte"><li><b>Herunterladen</b><p>Das Spiel kommt von Sacred Tribute, einem Fan-Archiv. Es ist etwa 1 GB, das dauert meist ein paar Minuten.</p><button class="link klein" data-tu="armatun:quelle">Zur Webseite</button></li><li><b>Auspacken und reparieren</b><p>So wie es 2001 liegen blieb, stürzt es oft ab. Ich baue daraus eine Fassung, die läuft. Danach kannst du gleich spielen.</p></li></ol>`;
  const wohin = fest => {
    const h = s().holen;
    return `${h.eng ? `<ul class="armahinweis">${hinweis('stopp', 'Auf dem Laufwerk ist zu wenig Platz', `Zum Einrichten brauche ich ${Math.ceil(h.braucht / 1e9)} GB.`)}</ul>` : ''}<ul class="liste armawohin">${zeile('Hierhin kommt es', `${esc(h.ort)}<br>Fertig braucht es etwa 3 GB.`, fest ? '' : '<button class="link" data-tu="armaort">Anderer Ort</button>')}${h.da ? zeile('Schon geladen', `${mb(h.da)} von ${mb(h.ganz)} MB`, '<button class="link" data-tu="armaweg">Löschen</button>') : ''}${zeile('Hast du es schon?', 'Zeig mir den Ordner mit dem Spiel oder den Downloads.', '<button class="link" data-tu="armaordner">Ordner zeigen</button>')}</ul>`;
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
          `${gross('armastart:repariert', l ? 'Armalion läuft' : 'Spielen', l)}<p class="leise">${l ? 'Viel Spaß!' : 'Startet ins Hauptmenü. Klick dort auf „Neue Kampagne“.'}</p>${was}`,
        );
      if (fertig())
        return tafel(
          BILD.gruft,
          `${gross('armabau', 'Reparieren', l)}<p class="leise">${l ? 'Beende zuerst Armalion.' : 'Das musst du nur einmal machen.'}</p>${was}`,
        );
      if (holbar()) {
        const h = s().holen;
        return tafel(
          BILD.dorf,
          `${gross('armaholen', h.da ? 'Weitermachen' : !h.ganz ? 'Armalion einrichten' : s().ordner ? 'Fehlendes holen' : 'Armalion holen', l || h.eng)}<p class="leise">${l ? 'Beende zuerst Armalion.' : !h.ganz ? 'Es liegt schon bereit.' : 'Ich lade alles herunter und richte es ein.'}</p>${was}`,
        );
      }
      return tafel(
        BILD.dorf,
        `${gross('armaordner', 'Ordner zeigen')}<p class="leise">${s().ordner ? 'Falls alles schon woanders liegt.' : 'Falls du Armalion schon hast.'}</p>${was}`,
      );
    },
    rechts: () => {
      if (reiter === 'geschichte') return `${wkopf('Die Geschichte dahinter', 'armareiter:einst')}${TEIL.geschichte()}`;
      if (da()) {
        const u = [
          ['einst', 'Einstellungen'],
          ['staende', 'Spielstände'],
          ['tasten', 'Tasten'],
          ['originale', 'Originale'],
        ];
        return `${wkopf('Der Vorgänger von Sacred')}${strich()}<div class="kapitel" role="tablist">${u.map(([k, n]) => `<button class="wort" role="tab" data-tu="armareiter:${k}" aria-selected="${reiter === k}">${n}</button>`).join('')}</div>${TEIL[reiter]()}`;
      }
      if (fertig())
        return `${wkopf('Erst reparieren, dann spielen')}${strich()}<p class="armatext">Deine zwei Fassungen von 2001 sind da. So wie sie sind, stürzen sie oft ab. Ich baue daraus eine dritte, die läuft. Die beiden anderen bleiben, wie sie sind.</p>${fehler ? '' : `<h3 class="armakopf">Das wird besser</h3>${punkte(BESSER)}`}<h3 class="armakopf">Oder erst die Originale ansehen</h3>${originale()}<div class="fuss armafuss"><button class="link" data-tu="armatun:oeffnen">Ordner öffnen</button><button class="link" data-tu="armaordner">Anderer Ordner</button></div>`;
      if (!s().ordner) return `${wkopf('So kommst du an Armalion')}${strich()}${holen()}${s().holen ? wohin() : ''}${eigen}`;
      const luecke = welche().length < 2 || s().fehlt.some(t => /fehl/i.test(t));
      return `${wkopf(luecke ? 'Es fehlt noch etwas' : 'So geht es noch nicht')}${strich()}<ul class="armahinweis">${s()
        .fehlt.map(t => hinweis('stopp', esc(t), ''))
        .join(
          '',
        )}</ul><p class="armatext">${holbar() ? 'Ich kann es für dich holen. Deine Ordner bleiben dabei, wie sie sind.' : luecke ? 'Lade es bei Sacred Tribute, leg es zu den anderen und sieh dann noch einmal nach.' : 'Räum das zuerst aus dem Weg und sieh dann noch einmal nach.'}</p>${holbar() ? wohin(true) : ''}<div class="ktun" style="padding:0">${luecke ? knopf('armatun:quelle', 'Zur Webseite') : ''}${knopf('armaneu', 'Noch einmal nachsehen')}<button class="link" data-tu="armatun:oeffnen">Ordner öffnen</button></div>${welche().length ? `<h3 class="armakopf">Das läuft auch so schon</h3>${originale()}` : ''}${luecke ? eigen : ''}`;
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
      arbeite('Armalion startet …', async () => {
        fehler = null;
        try {
          if (await lies('armalionstart', { art: 'repariert' })) sag('Armalion startet. Viel Spaß!');
          if (Z.k === 'spielen' && !Z.w) rechts();
        } catch (e) {
          fehler = { titel: 'Armalion startet nicht', text: e.message, tu: 'armastart:repariert', knopf: 'Noch einmal' };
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
      tun('Ich sehe nach …', 'Das ging nicht', 'armaneu', 'Noch einmal', async () => {
        await lies();
        if (!s().baubar && !da()) sag('Es fehlt noch etwas, siehe rechts.');
      }),
    armaordner: () =>
      tun('Einen Moment …', 'Das ist nicht der richtige Ordner', 'armaordner', 'Anderer Ordner', async () => {
        const w = await lies('armalionordner');
        if (w)
          sag(
            !w.ordner
              ? 'Deine Downloads nehme ich. Klick jetzt links auf den großen Knopf.'
              : w.repariert.da
                ? 'Gefunden. Du kannst gleich spielen.'
                : w.baubar
                  ? 'Gefunden. Jetzt fehlt nur noch die Reparatur.'
                  : 'Gemerkt. Es fehlt aber noch etwas.',
          );
      }),
    armabau: async () => {
      if (
        da() &&
        !s().repariert.neuer &&
        !(await frage(
          'Neu reparieren?',
          'Die reparierte Fassung wird aus den zwei Originalen neu gebaut. Das hilft, wenn darin etwas kaputt ist. Deine Spielstände bleiben.',
          'Neu reparieren',
        ))
      )
        return;
      return tun('Einen Moment …', 'Die Reparatur hat nicht geklappt', 'armabau', 'Noch einmal', async () => {
        if (!nimm(await gang('armalionbauen'))) sag('Abgebrochen. Es hat sich nichts geändert.');
      });
    },
    armaholen: () =>
      tun('Einen Moment …', 'Das hat nicht geklappt', 'armaholen', 'Weitermachen', async () => {
        if (!nimm(await gang('armalionholen'))) {
          await lies();
          sag('Angehalten. Was schon da ist, bleibt.');
        }
      }),
    armaort: () =>
      tun('Einen Moment …', 'Dort geht es nicht', 'armaort', 'Anderer Ort', async () => {
        await lies('armalionort');
      }),
    armaweg: async () => {
      if (
        await frage(
          'Download löschen?',
          `Die ${mb(s().holen.da)} MB, die schon da sind, kommen weg. Danach fängt das Holen von vorn an.`,
          'Löschen',
        )
      )
        return tun('Einen Moment …', 'Das ging nicht', 'armaweg', 'Noch einmal', async () => {
          await lies('armalionweg');
        });
    },
    armastart: art =>
      tun('Armalion startet …', 'Armalion startet nicht', 'armastart:' + art, 'Noch einmal', async () => {
        if (await lies('armalionstart', { art }))
          sag(art === 'repariert' ? 'Armalion startet. Viel Spaß!' : `Das Original vom ${FASSUNG[art][0]} startet.`);
      }),
    armaeinst: f => {
      const e = s().einst,
        [feld, wert] =
          f === 'bild'
            ? ['bild', e.bild === 'voll' ? 'fenster' : 'voll']
            : f === 'de' || f === 'en'
              ? ['sprache', f]
              : [f, !e[f]];
      return arbeite('Einen Moment …', async () => {
        try {
          await lies('armalioneinst', { feld, wert });
        } finally {
          rechts();
        }
      });
    },
    armatun: was =>
      tun(
        was === 'sichern' ? 'Wird gesichert …' : 'Einen Moment …',
        was === 'sichern' ? 'Das Sichern hat nicht geklappt' : 'Das ging nicht',
        'armatun:' + was,
        'Noch einmal',
        async () => {
          if ((await lies('armaliontun', { was })) && was === 'sichern') sag('Alles gesichert.');
        },
      ),
    armazurueck: async i => {
      const x = s().sicherungen[i];
      if (
        !(await frage(
          'Spielstände zurückholen?',
          `${x.zahl === 1 ? 'Der Spielstand' : `Die ${x.zahl} Spielstände`} vom ${datum(x.zeit)} ${x.zahl === 1 ? 'kommt' : 'kommen'} zurück. Was jetzt da ist, sichere ich vorher.`,
          'Zurückholen',
        ))
      )
        return;
      return tun('Wird zurückgeholt …', 'Das Zurückholen hat nicht geklappt', 'armazurueck:' + i, 'Noch einmal', async () => {
        if (await lies('armaliontun', { was: 'zurueck', datei: x.datei })) sag('Zurückgeholt.');
      });
    },
  });
  ARMA.tafel = () => {
    const bereit = s() && da(),
      l = bereit && s().laeuft;
    return `<button class="zweitbild" data-tu="wz:armalion" aria-label="Zur Seite von Armalion"><img src="${BILD.markt}" alt=""></button><img class="zweitlogo" src="${BILD.logo}" alt="Armalion"><div class="zweitfeld">${bereit ? `<button class="siegel" data-tu="armalos" ${l ? 'disabled' : ''}>${l ? 'Armalion läuft' : 'Armalion spielen'}</button><div><p>Der Vorgänger von Sacred aus dem Jahr 2001.</p><button class="link klein" data-tu="wz:armalion">Einstellungen und mehr</button></div>` : '<button class="siegel" data-tu="wz:armalion">Armalion einrichten</button><div><p>Der Vorgänger von Sacred. Ich hole ihn dir.</p></div>'}</div>`;
  };
  setInterval(async () => {
    if (document.hidden || beschaeftigt || Z.k !== 'spielen' || Z.w || !s() || !s().laeuft) return;
    try {
      await lies();
      if (!s().laeuft && Z.k === 'spielen' && !Z.w) rechts();
    } catch {}
  }, 3000);
}
