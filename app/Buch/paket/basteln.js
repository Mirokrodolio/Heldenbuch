'use strict';
{
  let c = null,
    f = { name: '', kennung: '', autor: '', version: '0.1.0', text: '', nummern: true },
    selbst = false;
  const nimm = w => {
      if (!w) return;
      c = w;
      if (!f.name && c.vorschlag) return setze(c.vorschlag);
    },
    setze = async n => {
      f.name = n;
      if (!selbst) f.kennung = await ruf('packkennung', { name: n });
    };
  const feld = (k, n, breit = '') => `<label>${n}<input id="pf${k}" data-we="${k}" value="${esc(f[k])}" ${breit}></label>`,
    kurz = p => p.split('\\').slice(-2).join('\\'),
    wohin = () => (f.kennung ? 'Kommt nach ' + esc(kurz(c.ziel + '\\' + f.kennung)) : ''),
    ziel = () => {
      const e = $('#pziel');
      if (e) e.innerHTML = wohin();
    };
  W.packer = {
    auf: async () => {
      await nimm(await ruf('packer'));
    },
    links: () =>
      wlinks(
        'mods/ancaria-lupe.webp',
        'Mod packen',
        '',
        '<p class="t">Du hast Spieldateien geändert, zum Beispiel mit dem Karteneditor W77? Daraus mache ich einen kleinen Mod, in dem nur deine Änderungen stecken, dazu eine ZIP-Datei zum Weitergeben.</p><p class="leise" style="margin-top:.7rem">Dein Spiel wird dabei nur gelesen.</p>',
      ),
    rechts: () => {
      const e = c.ergebnis;
      if (e)
        return `${wkopf(e.fertig ? 'Fertig gepackt' : 'Nichts zu packen', 'packneu')}${e.fertig ? `<p>Im Mod: ${esc(e.inhalt.join(', '))}.</p>` : ''}<ul class="liste rolle punkte" id="wliste" style="margin-top:.5rem">${e.meldungen.map(m => punkt(m.s, '', '').replace('<b></b>', `<p>${esc(m.t)}</p>`)).join('')}</ul>${e.fertig ? `<p class="leise">${esc(e.ordner)}${e.zip ? `<br>ZIP dazu, ${esc(e.gross)}` : ''}</p><div class="fuss"><span><button class="link" data-tu="packzeigen">Ordner zeigen</button> <button class="link" data-tu="wz:konflikte" style="margin-left:1.3rem">Verträgt er sich?</button></span><button class="stempel" data-tu="packlegen">In mein Spiel legen</button></div>` : ''}`;
      const da = c.was.length;
      return `${wkopf('Aus Änderungen wird ein Mod')}<ol class="schritte"><li><b>Was hast du geändert?</b><p>${da ? (c.selbst ? 'Das Spiel selbst, verglichen mit den Sicherungen (.bak) des Editors.' : esc(c.was.slice(0, 3).map(kurz).join(', ')) + (da > 3 ? ` und ${da - 3} weitere` : '')) : 'Ein Ordner, einzelne Dateien, eine ZIP oder der Export des W77-Editors.'}</p><p><button class="link klein" data-tu="packwahl:ordner">Ordner</button> <button class="link klein" data-tu="packwahl:dateien" style="margin-left:1.1rem">Dateien oder ZIP</button> <button class="link klein" data-tu="packwahl:spiel" style="margin-left:1.1rem">Der Editor hat ins Spiel gespeichert</button></p></li><li><b>Womit vergleichen?</b><p>Mit ${c.gut ? 'dem unveränderten Spiel in' : '<span style="color:var(--siegel)">einem vollständigen Spiel, hier fehlen Dateien:</span>'} ${esc(kurz(c.original))}. <button class="link klein" data-tu="packwahl:original">Anderes nehmen</button></p></li><li><b>Wie heißt dein Mod?</b></li></ol><div class="einst felder" style="margin-top:.2rem">${feld('name', 'Name')}${feld('kennung', 'Ordnername')}${feld('autor', 'Von wem')}${feld('version', 'Version')}</div><div class="einst felder eins">${feld('text', 'Beschreibung')}<div>Freie Nummern vergeben, damit er sich mit anderen verträgt ${schalter('packnr', f.nummern, 'Freie Nummern vergeben')}</div></div><div class="tun"><span class="leise" id="pziel">${wohin()}</span><button class="stempel" data-tu="packen">Mod packen</button></div>`;
    },
    tippt: (k, w) => {
      if (k === 'kennung') selbst = !!w;
      if (k === 'name')
        setze(w).then(() => {
          const e = $('#pfkennung');
          if (e && !selbst) e.value = f.kennung;
          ziel();
        });
      else f[k] = w;
      ziel();
    },
    faellt: pfad => tue('packwahl', { art: 'pfad', pfad }, nimm),
  };
  Object.assign(WTU, {
    packwahl: art => tue('packwahl', { art }, nimm),
    packnr: () => {
      f.nummern = !f.nummern;
      rechts();
    },
    packen: () =>
      tue('packen', f, w => {
        c = w;
        sag(w.ergebnis.fertig ? 'Mod gepackt: ' + f.name : 'Keine Unterschiede gefunden.');
      }),
    packneu: () =>
      arbeite('Einen Moment …', async () => {
        c = await ruf('packneu');
        rechts();
      }),
    packlegen: () =>
      tue('packlegen', {}, async w => {
        c = w;
        await lageNeu();
      }),
    packzeigen: () => ruf('packzeigen').catch(e => sag(e.message, true)),
  });
}

{
  let c = null,
    blatt = 'bauen';
  const NETZ = {
    kochbuch: ['Rezepte zum Abschreiben', 'Kurze Beispiele mit Erklärung: ein Fenster, eine Taste, eine Person, die spricht.'],
    baustelle: [
      'Eigene Nummern aussuchen',
      'Gegenstände und Quests brauchen freie Nummern. Hier siehst du, was schon vergeben ist.',
    ],
    nachschlagewerk: ['Werte nachschlagen', 'Alle Gegenstände, Sets, Gegner und Künste mit ihren Zahlen.'],
    karte: ['Einen Ort finden', 'Die Weltkarte mit Kartenfeldern.'],
  };
  W.werkbank = {
    auf: async () => {
      c = await ruf('werkbank');
    },
    links: () =>
      wlinks(
        'mods/ancaria-werkbank.webp',
        'Werkbank',
        '',
        '<p class="t">Hier entstehen eigene Mods. Fang im Baukasten an, ganz ohne zu programmieren. Mit der Live-Werkstatt siehst du deine Änderungen sofort im Spiel, und am Ende packst du alles zum Weitergeben.</p>',
      ),
    rechts: () =>
      `${wkopf('Was möchtest du machen?')}<div class="kapitel" role="tablist">${[
        ['bauen', 'Bauen'],
        ['nachsehen', 'Nachsehen'],
        ['andere', 'Von anderen'],
      ]
        .map(([i, n]) => `<button class="wort" role="tab" data-tu="wbblatt:${i}" aria-selected="${blatt === i}">${n}</button>`)
        .join('')}</div><div class="rolle" id="wliste">${
        blatt === 'bauen'
          ? [
              ['wz:baukasten', 'Einen eigenen Mod anfangen', 'Vorlage aussuchen, ausfüllen, fertig. Ohne zu programmieren.'],
              [
                'wz:live',
                'Beim Basteln zusehen',
                'Speichern, und die Änderung ist im Spiel. Fehler siehst du mit Datei, Zeile und Erklärung.',
              ],
              [
                'wz:packer',
                'Geänderte Spieldateien packen',
                'Macht aus deinen Änderungen einen kleinen Mod. Das Spiel bleibt, wie es ist.',
              ],
              [
                'wz:teilen',
                'Meinen Mod ins Netz stellen',
                'Prüft und packt ihn. Du lädst ihn hoch, und Spieler bekommen jedes Update angezeigt.',
              ],
              ['wz:konflikte', 'Streiten sich zwei Mods?', 'Zeigt, welche Mods dasselbe ändern und wer am Ende gewinnt.'],
            ]
              .map(x => tat(...x))
              .join('')
          : blatt === 'nachsehen'
            ? (c.lupe
                ? tat(
                    'wblupe',
                    'Im Spiel nachsehen, was das ist',
                    c.lupe === 'bei'
                      ? 'Die Modder-Lupe zeigt Nummer, Name und Ort von allem unter der Maus. Hier einbauen.'
                      : 'Die Modder-Lupe zeigt Nummer, Name und Ort von allem unter der Maus. So benutzt du sie.',
                  )
                : '') +
              c.netz.map(n => tat('wbnetz:' + n, ...NETZ[n])).join('') +
              (c.netz.includes('karte')
                ? ''
                : tat('wz:handykarte', 'Wo steht mein Held?', 'Die Weltkarte mit deinem Helden, live auf dem Handy neben dir.'))
            : `<p class="leise" style="padding:.2rem 0 .3rem">Das Buch öffnet nur die Webseite. Herunterladen und starten entscheidest du selbst.</p>${c.fremde.map(fremdzeile).join('')}`
      }</div>`,
  };
  Object.assign(WTU, {
    wbblatt: v => {
      blatt = v;
      rechts();
    },
    wbnetz: v => ruf('webseite', { name: v }).catch(e => sag(e.message, true)),
    wbfremd: v => hinaus('fremdseite', { nr: +v }),
    wblupe: async () => {
      if (c.lupe === 'bei')
        return tue('beilegen', { id: 'ancaria-lupe' }, async w => {
          neuMods(w);
          c = await ruf('werkbank');
          sag('Die Modder-Lupe ist eingebaut und an.');
        });
      await wahl({
        titel: 'Modder-Lupe',
        text:
          (c.lupe === 'aus' ? 'Sie ist gerade aus. Schalte sie auf der Seite Mods ein.\n\n' : '') +
          'Lade im Spiel einen Spielstand und drück F4. Zeig dann mit der Maus auf etwas. Mit F4 geht die Lupe wieder zu.',
        knoepfe: ['Alles klar'],
      });
    },
  });
}

const bastelwahl = (l, tu) =>
  `<div class="rolle" id="wliste">${l.map((m, i) => tat(`${tu}:${i}`, `${esc(m.n)} <small>${esc(m.v)}</small>`, esc(m.ordner.split('\\').slice(-3).join('\\')))).join('') || leerseite('Hier liegt noch kein eigener Mod. Zeig mir den Ordner, an dem du bastelst.')}</div><div class="fuss"><span class="leise">Du kannst den Ordner auch hier hineinziehen.</span><button class="link" data-tu="${tu}:ordner">${l.length ? 'Anderen Ordner' : 'Mod-Ordner'} aussuchen</button></div>`;

{
  let l = [],
    c = null,
    z = [];
  const nimm = o =>
    arbeite('Einen Moment …', async () => {
      if (!o) return;
      c = await ruf('live', { ordner: o });
      z = [];
      dazu(c.neu);
      wneu();
    });
  const dazu = neu => {
    for (const x of neu) {
      const g = x.a === 'kopie' ? -1 : z.slice(0, 4).findIndex(y => y.a === x.a && y.t === x.t && y.d === x.d && y.nr === x.nr);
      if (g >= 0 && (x.a === 'fehler' || g === 0)) {
        x.mal = (z[g].mal || 1) + 1;
        z.splice(g, 1);
      }
      z.unshift(x);
    }
    z.length = Math.min(z.length, 200);
  };
  const lampe = () => `<span class="lampe ${c.lampe}"></span>${esc(c.satz)}`,
    mal = x => (x.mal ? ` (${x.mal} ×)` : ''),
    auftrag = (tu, d) =>
      ruf(tu, d)
        .then(w => {
          if (!w) return;
          if (w.helfer) return helfer(w.helfer);
          c = w;
          dazu(w.neu);
          wneu();
        })
        .catch(e => sag(e.message, true));
  const zeile = x =>
    x.a !== 'fehler'
      ? `<li class="lz ${x.a}"><time>${esc(x.z)}</time><p>${esc(x.t)}${mal(x)}</p></li>`
      : `<li class="lz fehler"><time>${esc(x.z)}</time><div>${x.d ? `<b>${esc(x.d)}, Zeile ${x.nr}${mal(x)}</b>` : ''}<p>${esc(x.k || x.t)}${x.d ? '' : mal(x)}</p>${x.q ? `<code>${esc(x.q)}</code>` : ''}${x.k ? `<p class="leise">Original: ${esc(x.t)}</p>` : ''}<button class="link klein" data-tu="lauf:${esc(x.d || '')}">Ordner öffnen</button></div></li>`;
  const meldungen = () =>
    z.map(zeile).join('') ||
    leerseite('Noch keine Meldungen. Was dein Mod mit print(…) schreibt und jeder Fehler erscheinen hier, das Neueste oben.');
  const helfer = async w => {
    if (w === 'aus') return sag('Der Live-Helfer ist im Spiel noch aus. Schalte ihn dort mit F11 ein.', true);
    if (w === 'fehlt')
      return void wahl({
        titel: 'Der Live-Helfer fehlt',
        text: 'Er liegt dem Programm nicht bei. Entpack die ZIP-Datei des Programms noch einmal. Bis dahin: im Spiel F11, Mod aus und wieder an.',
        knoepfe: ['Alles klar'],
      });
    if (w === 'laeuft')
      return void wahl({
        titel: 'Erst das Spiel beenden',
        text: 'Dafür kommt ein kleiner Mod ins Spiel. Das geht nur, wenn Sacred nicht läuft.',
        knoepfe: ['Alles klar'],
      });
    if (
      !(await frage(
        'Live-Helfer einbauen?',
        'Ein kleiner Mod, der deinen Mod im laufenden Spiel neu lädt. Nur im Einzelspieler. Du wirst ihn auf der Seite Mods jederzeit wieder los.',
        'Einbauen',
        'Abbrechen',
      ))
    )
      return;
    return tue('beilegen', { id: 'ancaria-werkbank' }, async m => {
      neuMods(m);
      c = await ruf('liveschalter', { was: 'laden', an: true });
      sag('Der Live-Helfer ist eingebaut und an.');
    });
  };
  W.live = {
    auf: async () => {
      l = await ruf('bastelmods');
      if (c) {
        const n = await ruf('livetakt');
        if (n) {
          c = n;
          dazu(n.neu);
        } else c = null;
      }
    },
    links: () =>
      !c
        ? wlinks(
            'mods/ancaria-werkbank.webp',
            'Live-Werkstatt',
            '',
            'Ich schaue deinem Ordner und dem Spiel zu. Nach dem Speichern siehst du hier, ob dein Mod läuft und wo es hakt.',
          )
        : `<div class="modtext" style="top:3.6rem"><h1>${esc(c.n)}</h1><p class="leise" style="word-break:break-all">${esc(c.ordner)}</p><p class="t lagesatz" id="lsatz">${lampe()}</p><div class="einst felder eins" style="margin-top:1rem;white-space:normal">${c.direkt ? '<p class="leise">Du arbeitest direkt im Ordner des Spiels. Kopieren ist nicht nötig.</p>' : `<div><span>Änderungen sofort ins Spiel kopieren<br><small class="leise">Eine andere Fassung dort hebe ich vorher auf.</small></span>${schalter('lkopie', c.kopieren, 'Änderungen sofort ins Spiel kopieren')}</div>`}<div><span>Danach im laufenden Spiel neu laden<br><small class="leise">Sonst machst du das selbst mit F11.</small></span>${schalter('lladen', c.laden, 'Danach im laufenden Spiel neu laden')}</div>${c.fenster === null ? '' : `<div><span>Fenster-Dateien (.rml, .rcss) ohne Neuladen<br><small class="leise">Gilt für alle Mods, ab dem nächsten Spielstart.</small></span>${schalter('lfenster', c.fenster, 'Fenster-Dateien ohne Neuladen zeigen')}</div>`}</div><div class="modtun">${c.starten ? '<button class="stempel" data-tu="lstart">Spiel starten</button>' : ''}<button class="link" data-tu="lauf:">Ordner öffnen</button></div></div>`,
    rechts: () =>
      !c
        ? `${wkopf('An welchem Mod bastelst du?')}${bastelwahl(l, 'lnimm')}`
        : `${wkopf('Was das Spiel dazu sagt', 'lweg', 'Anderer Mod')}<ul class="liste rolle" id="wliste">${meldungen()}</ul><div class="fuss"><span class="leise">Das Neueste steht oben.</span><button class="link" data-tu="wzzu">Zurück</button></div>`,
    takt: async () => {
      if (!c) return;
      let n;
      try {
        n = await ruf('livetakt');
      } catch {
        return;
      }
      if (!n || !c || Z.w !== 'live') return;
      const alt = [c.starten, c.kopieren, c.laden, c.fenster, c.n].join(),
        vorher = c;
      c = n;
      if (alt !== [c.starten, c.kopieren, c.laden, c.fenster, c.n].join()) links();
      else if (vorher.satz !== c.satz || vorher.lampe !== c.lampe) $('#lsatz').innerHTML = lampe();
      if (n.neu.length) {
        dazu(n.neu);
        const e = $('#wliste'),
          y = e.scrollTop;
        e.innerHTML = meldungen();
        e.scrollTop = y;
      }
    },
    faellt: async p => {
      try {
        nimm(await ruf('bastelordner', { pfad: p }));
      } catch (e) {
        sag(e.message, true);
      }
    },
  };
  Object.assign(WTU, {
    lnimm: async i => {
      try {
        nimm(i === 'ordner' ? await ruf('bastelordner') : l[+i].ordner);
      } catch (e) {
        sag(e.message, true);
      }
    },
    lweg: () => {
      c = null;
      ruf('liveende');
      wneu();
    },
    lauf: d => ruf('liveauf', { datei: d }).catch(e => sag(e.message, true)),
    lkopie: () => auftrag('liveschalter', { was: 'kopieren', an: !c.kopieren }),
    lladen: () => auftrag('liveschalter', { was: 'laden', an: !c.laden }),
    lfenster: () => {
      sag(c.fenster ? 'Ausgeschaltet.' : 'Gilt ab dem nächsten Spielstart.');
      return auftrag('liveschalter', { was: 'fenster', an: !c.fenster });
    },
    lstart: () =>
      arbeite('Spielstände werden gesichert, Sacred startet …', async () => {
        await ruf('livean');
        const da = await starten({ weise: 'jetzt', stand: -1, quests: [] });
        if (!da) return;
        neuMods(da);
        LAGE.laeuft = true;
        sag('Sacred startet. Lade einen Spielstand, dann lädt auch dein Mod.');
      }),
  });
}

{
  let l = [],
    c = null,
    r = null,
    s = 1,
    f = { netz: '', de: '', en: '' },
    link = '',
    mehr = {},
    vonbau = false;
  const SCHRITT = ['Aussuchen', 'Prüfen', 'Beschreiben', 'Hochladen'];
  const leiste = () =>
      `<ol class="gang4">${SCHRITT.map((n, i) => `<li class="${i + 1 === s ? 'hier' : i + 1 < s ? 'war' : ''}">${n}</li>`).join('')}</ol>`,
    nimm = o => {
      if (o)
        return tue('teilen', { ordner: o }, w => {
          c = w;
          r = null;
          s = 2;
          f = { netz: f.netz || w.heimat, de: '', en: '' };
          mehr = {};
          return linkneu();
        });
    },
    linkneu = async () => {
      const x = f.netz.trim();
      const w = x ? await ruf('teillink', { netz: x }) : '';
      if (x === f.netz.trim())
        link =
          x === ''
            ? ''
            : w
              ? `Link für Spieler: ${esc(w)}`
              : '<span style="color:var(--siegel)">Diese Adresse verstehe ich nicht. Sie beginnt mit https:// und zeigt auf dein Repo.</span>';
      const e = $('#tlink');
      if (e) e.innerHTML = link;
    };
  const befund = (b, i) =>
    `<li class="${b.s}"><i></i><div><b>${esc(b.n)}</b>${b.t ? `<p>${esc(b.t)}</p>` : ''}${
      b.stellen.length
        ? `<code>${b.stellen
            .slice(0, mehr[i] ? 999 : 4)
            .map(esc)
            .join(
              '<br>',
            )}</code>${b.stellen.length > 4 && !mehr[i] ? `<button class="link klein" data-tu="tmehr:${i}">${b.stellen.length - 4} weitere zeigen</button>` : ''}`
        : ''
    }${b.art === 'version-alt' ? `<p><button class="link klein" data-tu="tversion">Version ${esc(c.vorschlag)} eintragen</button>${c.gleich ? ' <button class="link klein" data-tu="tnochmal" style="margin-left:1.2rem">Noch nicht hochgeladen, neu packen</button>' : ''}</p>` : ''}</div></li>`;
  W.teilen = {
    auf: async o => {
      l = await ruf('bastelmods');
      vonbau = !!o;
      if (o) {
        const w = await gang('teilen', { ordner: o });
        if (w === undefined) return false;
        c = w;
        r = null;
        s = 2;
        f = { netz: f.netz || w.heimat, de: '', en: '' };
        mehr = {};
        await linkneu();
      }
    },
    links: () =>
      s === 1 || !c
        ? wlinks(
            'mods/ancaria-werkbank.webp',
            'Mod ins Netz stellen',
            '',
            '<p class="t">Ich prüfe deinen Mod und packe ihn so, dass Spieler jedes Update angezeigt bekommen.</p><p class="leise" style="margin-top:.7rem">Du brauchst dafür kein Konto. Hochladen tust du am Ende selbst.</p>',
          )
        : wlinks(
            'mods/ancaria-werkbank.webp',
            esc(c.n),
            esc(c.v),
            s === 2
              ? `<p class="t">${c.rot ? (c.rot === 1 ? 'Eine Sache musst du noch ändern.' : c.rot + ' Dinge musst du noch ändern.') : c.gelb ? (c.gelb === 1 ? 'Es geht. Schau dir vorher noch einen Punkt an.' : `Es geht. Schau dir vorher noch ${c.gelb} Punkte an.`) : 'Alles in Ordnung.'}</p>`
              : s === 3
                ? `<p class="t">Die fertigen Dateien kommen nach</p><p class="leise" style="word-break:break-all">${esc(c.ziel)}</p>`
                : `<p class="t">${esc(r.gross)}, ${r.fassungen === 1 ? 'die erste Fassung in deiner Liste.' : r.fassungen + ' Fassungen in deiner Liste. Ältere bleiben, damit Spieler zurück können.'}</p>`,
            s === 2
              ? '<button class="link" data-tu="tauf:mod">Ordner öffnen</button><button class="link" data-tu="tneu">Noch einmal prüfen</button>'
              : s === 3
                ? '<button class="link" data-tu="tziel">Anderer Ordner</button>'
                : '<button class="link" data-tu="ttext:de">Beitrag kopieren, deutsch</button><button class="link" data-tu="ttext:en">Englisch</button>',
          ),
    rechts: () => {
      if (s === 1 || !c) return `${wkopf('Welcher Mod soll es sein?')}${leiste()}${bastelwahl(l, 'tnimm')}`;
      if (s === 2)
        return `${wkopf('Ist alles in Ordnung?', vonbau ? 'wzzu' : 'tschritt:1')}${leiste()}<ul class="liste rolle punkte" id="wliste">${c.befunde.map(befund).join('')}</ul><div class="tun"><span></span>${c.geht ? '<button class="stempel" data-tu="tschritt:3">Weiter</button>' : '<span class="leise">Erst die roten Punkte beheben.</span>'}</div>`;
      if (s === 3)
        return `${wkopf(c.erste ? 'Die erste Fassung' : `Was ist neu in ${esc(c.v)}?`, 'tschritt:2')}${leiste()}<p class="leise">${c.erste ? 'Hier darfst du etwas dazu schreiben, musst aber nicht.' : 'Ein Satz je Zeile. Spieler sehen das vor dem Update. Eine Sprache reicht.'}</p><div class="zwei"><label>Deutsch<textarea class="suche" data-we="de" rows="4">${esc(f.de)}</textarea></label><label>English<textarea class="suche" data-we="en" rows="4">${esc(f.en)}</textarea></label></div><h3 style="margin-top:1rem">Wo liegt dein Mod im Netz?</h3><p class="leise">Die Adresse deines GitHub-Repos. Hast du noch keins, lass das Feld leer. Im nächsten Schritt steht, wie es geht.</p><input class="suche" data-we="netz" value="${esc(f.netz)}" placeholder="https://github.com/dein-name/sacred-mods" aria-label="Adresse des Repos"><p class="leise" id="tlink" style="word-break:break-all">${link}</p><div class="tun"><span class="leise">Hochgeladen wird nichts.</span><button class="stempel" data-tu="tbauen">Paket bauen</button></div>`;
      return `${wkopf('So lädst du ihn hoch', 'tschritt:3')}${leiste()}<div class="rolle" id="wliste">${r.link ? `<div class="ergebnis gut"><p><b>Dein Link für Spieler</b></p><p class="code" style="word-break:break-all">${esc(r.link)}</p><p><button class="link klein" data-tu="tlinkkopie">Kopieren</button></p><p class="leise">Er geht, sobald du hochgeladen hast. Spieler fügen ihn unter „Mods holen“ oder im Gear Mod Manager als Quelle ein.</p></div>` : ''}<ol class="schritte klein">${r.schritte.map(t => `<li><p>${esc(t)}</p></li>`).join('')}</ol><p class="leise" style="word-break:break-all;margin-top:.5rem">SHA-256 ${esc(r.sha)}</p></div><div class="fuss"><span><button class="link" data-tu="tauf:dateien">Dateien zeigen</button> <button class="link" data-tu="tauf:netz" style="margin-left:1.2rem">${r.repo ? 'Mein Repo öffnen' : 'GitHub öffnen'}</button></span><button class="link" data-tu="tweiter">Nächster Mod</button></div>`;
    },
    tippt: (k, w) => {
      f[k] = w;
      if (k === 'netz') linkneu().catch(() => {});
    },
    faellt: async p => {
      try {
        nimm(await ruf('bastelordner', { pfad: p }));
      } catch (e) {
        sag(e.message, true);
      }
    },
  };
  Object.assign(WTU, {
    tnimm: async i => {
      try {
        return nimm(i === 'ordner' ? await ruf('bastelordner') : l[+i].ordner);
      } catch (e) {
        sag(e.message, true);
      }
    },
    tschritt: v =>
      blaettern(+v > s, () => {
        s = +v;
        wneu();
      }),
    tmehr: i => {
      mehr[i] = true;
      rechts();
    },
    tneu: () =>
      tue('teilen', {}, w => {
        c = w;
      }),
    tnochmal: () =>
      tue('teilen', { ersetzen: true }, w => {
        c = w;
      }),
    tversion: () =>
      tue('teilversion', {}, w => {
        c = w;
      }),
    tziel: () =>
      arbeite('Einen Moment …', async () => {
        const w = await ruf('teilziel');
        if (!w) return;
        c = w;
        if (!f.netz) f.netz = w.heimat;
        await linkneu();
        if (!c.geht) s = 2;
        wneu();
      }),
    tbauen: () =>
      tue('teilbauen', f, w => {
        r = w;
        s = 4;
      }),
    tauf: w => ruf('teilauf', { was: w }).catch(e => sag(e.message, true)),
    ttext: async w => {
      try {
        kopiere(await ruf('teiltext', { s: w }), 'Der Beitrag ist kopiert, für Forum oder Discord.');
      } catch (e) {
        sag(e.message, true);
      }
    },
    tlinkkopie: () => kopiere(r.link, 'Der Link ist kopiert.'),
    tweiter: () =>
      arbeite('Einen Moment …', async () => {
        vonbau = false;
        l = await ruf('bastelmods');
        s = 1;
        c = r = null;
        wneu();
      }),
  });
}

{
  let c = null,
    s = 1,
    v = null,
    w = null,
    ordner = null,
    deutsch = true,
    schau = null,
    fehler = {},
    datei = 'main.lua',
    suche = null,
    treffer = [],
    stand = null,
    ort = null,
    angefangen = false,
    uhr,
    suhr,
    nummer = 0,
    seit = 0,
    sicht = 'code',
    ortwo = null,
    held = null,
    quelle = null,
    abgabe = null,
    mehrauf = false,
    meine = false,
    versetzen = false,
    zuletzt = null,
    gemerkt = 0,
    entwurfda = false,
    frisch = true,
    istbeispiel = false;
  const STUFEN = ['Aussuchen', 'Ausfüllen', 'Ausprobieren', 'Weitergeben'],
    GRUPPEN = [
      ['leute', 'Leute und Geschichten'],
      ['kampf', 'Gegner und Beute'],
      ['ding', 'Gegenstände'],
      ['profi', 'Für Fortgeschrittene'],
    ],
    DINGE = [
      ['waffe', 'Eigene Waffe', 7900],
      ['ruest', 'Eigene Rüstung', 2976],
      ['schmuck', 'Eigener Schmuck', 0],
    ];
  const ablauf = () =>
    `<ol class="bablauf" aria-label="Ablauf">${STUFEN.map((n, i) => `<li class="${i + 1 === s ? 'hier' : i + 1 < s ? 'war' : ''}"><button data-tu="bgeh:${i + 1}" ${i + 1 === s ? 'aria-current="step"' : i > 0 && !w ? 'disabled' : ''}><b>${i + 1}</b> ${n}</button></li>`).join('')}</ol>`;
  document.body.spellcheck = false;
  const kartenbild = id => `bilder/bau_${id}.webp`;
  const vorschau1 = async () => {
    schau = await ruf('bauschau', auftrag());
  };
  const V = id => c.vorlagen.find(x => x.id === id),
    quest = () => v && v.id === 'quest',
    ed = () => v && { quest: Questbau, gegenstand: Stueckbau }[v.id],
    feldZu = wo => {
      const [a, b] = wo.split('.');
      return b ? v.felder.find(f => f.id === a.split('#')[0]).unter.find(u => u.id === b) : v.felder.find(f => f.id === a);
    },
    lies = wo => {
      const m = wo.match(/^(.+)#(\d+)\.(.+)$/);
      return (m ? w.listen[m[1]][m[2] - 1][m[3]] : w.einzeln[wo]) || '';
    },
    setze = (wo, x) => {
      const m = wo.match(/^(.+)#(\d+)\.(.+)$/);
      if (m) w.listen[m[1]][m[2] - 1][m[3]] = x;
      else w.einzeln[wo] = x;
      angefangen = true;
    };
  const auftrag = () => ({ vorlage: v.id, werte: w, deutsch, ordner, sichern: !!quelle }),
    gilt = n =>
      !n ||
      n.split('|').some(o =>
        o.split('&').every(u => {
          const [a, z] = u.split(/[=>]/);
          return z === undefined
            ? !!w.einzeln[a] || (w.listen[a] || []).length > 0
            : u.includes('>')
              ? (parseFloat((w.einzeln[a] || '').replace(',', '.')) || 0) > +z
              : w.einzeln[a] === z;
        }),
      ),
    sichtbar = f => gilt(f.nur),
    zeigt = () =>
      v.felder
        .filter(sichtbar)
        .map(f => f.id)
        .join(),
    name = () =>
      (w &&
        (w.einzeln.modname ||
          w.einzeln.name ||
          w.einzeln.titel ||
          (w.listen.teile && w.listen.teile[0] && w.listen.teile[0].name))) ||
      v.n;
  const orte = () =>
    v.felder.flatMap(f =>
      f.art === 'Ort'
        ? [f.id]
        : f.art === 'Liste'
          ? (w.listen[f.id] || []).flatMap((z, i) => f.unter.filter(u => u.art === 'Ort').map(u => `${f.id}#${i + 1}.${u.id}`))
          : [],
    );
  const kannkarte = () => v.felder.some(f => f.art === 'Ort' || (f.art === 'Liste' && f.unter.some(u => u.art === 'Ort'))),
    ortliste = () => ({ reisepunkt: 'orte', aufstellen: 'figuren' })[v.id];
  const vorschau = async () => {
      const n = ++nummer;
      const x = await ruf('bauschau', auftrag());
      if (n !== nummer || s !== 2) return;
      schau = x;
      frisch = true;
      if (!schau.dateien.some(d => d.n === datei)) datei = 'main.lua';
      if (Z.w !== 'baukasten') return;
      if (ed()) ed().frisch ? ed().frisch(Q) : formular();
      if (!suche && sicht === 'code') rechts();
      if (!suche && sicht === 'schau') Bauschau.frisch(Q);
      hinweise();
    },
    bald = () => {
      frisch = false;
      merke();
      clearTimeout(uhr);
      uhr = setTimeout(() => vorschau().catch(e => sag(e.message, true)), 250);
    };
  const merke = () => {
      clearTimeout(gemerkt);
      gemerkt = setTimeout(() => {
        if (w && v && angefangen) ruf('bauentwurf', { entwurf: { vorlage: v.id, werte: w, ordner, deutsch } }).catch(() => {});
      }, 700);
    },
    vergissentwurf = () => {
      clearTimeout(gemerkt);
      ruf('bauentwurf', { weg: true }).catch(() => {});
    };
  const hinweise = () => {
    for (const e of document.querySelectorAll('[data-hin]')) {
      const wo = e.dataset.hin,
        n = schau && schau.namen[wo],
        f = schau && schau.fehlt.find(x => x.feld === wo);
      const zeigen = f && frisch && (fehler.alle || lies(wo) !== ''),
        leer = e.parentElement.querySelector('.kannleer');
      if (leer) leer.hidden = !!f || lies(wo) !== '';
      e.innerHTML = zeigen ? `<span class="rot">${esc(f.t)}</span>` : n && n.gut === false ? esc(n.n) : '';
    }
    for (const e of document.querySelectorAll('[data-nam]')) {
      const n = schau && schau.namen[e.dataset.nam];
      e.innerHTML = n
        ? `<b>${esc(n.n.replace(/\n/g, ' '))}</b>${n.t ? ` <small>${esc(n.t)}</small>` : ''}`
        : `<i>${!frisch && lies(e.dataset.nam) ? '…' : e.dataset.leer || 'Aussuchen'}</i>`;
    }
    const e = $('#bfehlt'),
      satz = fehlsatz();
    if (e && e.satz !== satz) {
      e.innerHTML = satz;
      e.satz = satz;
    }
    if (v && v.id === 'aufstellen') Platzbau.nach(Q);
    Baukarte.minis();
    tiefer();
  };
  const tiefer = () => {
    for (const [l, n] of [
      ['#wlinks', '#btiefer'],
      ['#wliste', '#btiefer2'],
    ]) {
      const r = $(l),
        k = $(n);
      if (r && k) k.hidden = r.scrollHeight - r.clientHeight - r.scrollTop < 8;
    }
  };
  document.addEventListener(
    'scroll',
    e => {
      if (e.target.id === 'wlinks' || e.target.id === 'wliste') tiefer();
    },
    true,
  );
  const fehltext = x => {
    if (x.satz) return x.satz;
    const m = x.feld.match(/^(.+)#(\d+)\.(.+)$/),
      l = m && w.listen[m[1]];
    if (m ? lies(x.feld) : w.einzeln[x.feld]) return v.id === 'gegenstand' ? x.t : `Schau noch einmal auf: ${x.n}`;
    if (x.feld.endsWith('ort'))
      return m ? `Zeig auf der Karte: Wo ist „${werist(x.feld)}“?` : 'Klick auf die Karte, wo die Figur stehen soll.';
    if (v.id === 'gegenstand' && m && m[3] === 'ding') return 'Such dir rechts ein Bild aus.';
    return `Es fehlt noch: ${l && l.length === 1 ? x.n.replace(/^[^:]*: /, '') : x.n}`;
  };
  const fehlsatz = () =>
    !schau
      ? ''
      : schau.fehlt.length
        ? `<button class="link klein" data-tu="bfehlt">${esc(fehltext(schau.fehlt[0]))}</button>`
        : `<label class="bmit"><b>Alles ausgefüllt.</b><span>Mit ${heldwahl()}</span></label>`;
  const komma = x => String(x).replace('.', nf.format(1.5)[1]),
    WERT = { gold: ['Wie viel Gold?', '100'], tempo: ['Wie viele Sekunden?', '30'], meldung: ['Welcher Text?', ''] };
  const feld = (f, wo, muster = '') => {
    if (f.beiwas) {
      const was = lies(wo.replace(/\.[^.]+$/, '.was'));
      if (!f.beiwas.includes(was)) return '';
      f = { ...f, n: WERT[was][0] };
      muster = WERT[was][1];
    }
    const x = lies(wo),
      a = `data-we="b:${wo}" aria-label="${esc(f.n)}"${muster ? ` placeholder="${esc(muster)}"` : ''}`,
      kopf = `<b class="fn">${esc(f.n)}${!f.pflicht && !f.selten && !f.beiwas && ['Text', 'Mehrzeilig', 'Gegenstand'].includes(f.art) && !ed() ? ' <small class="kannleer">kann leer bleiben</small>' : ''}</b>`,
      hilfe = f.h ? `<p class="fh">${esc(f.h)}</p>` : '',
      hin = `<p class="fh" data-hin="${wo}"></p>`;
    if (f.art === 'Schalter')
      return `<div class="feld quer"><b class="fn">${esc(f.n)}</b>${schalter('bschalt:' + wo, x === '1', f.n)}${hilfe}${hin}</div>`;
    if (f.art === 'Zahl')
      return `<div class="feld quer"><b class="fn">${esc(f.n)}</b><span class="stell"><button data-tu="bzahl:${wo}:-1" aria-label="Weniger">−</button><input ${a} value="${esc(komma(x))}" inputmode="decimal"><button data-tu="bzahl:${wo}:1" aria-label="Mehr">+</button> ${f.einheit === '×' ? 'mal' : esc(f.einheit)}</span>${hilfe}${hin}</div>`;
    if (f.art === 'Auswahl' || f.art === 'Taste')
      return `<div class="feld quer"><b class="fn">${esc(f.n)}</b><select ${a}>${f.auswahl.map(([k, n]) => `<option value="${esc(k)}" ${k === x ? 'selected' : ''}>${esc(n)}</option>`).join('')}</select>${hilfe}${hin}</div>`;
    if (f.art === 'Kreatur' || f.art === 'Gegenstand')
      return `<div class="feld">${kopf}<button class="aussuch mitbild" data-tu="bsuch:${wo}"><span class="qbild${f.art === 'Kreatur' ? '' : ' ding'}">${!x ? '' : f.art === 'Kreatur' ? kbild(x) : D(+x) ? bild(D(+x)) : ''}</span><span data-nam="${wo}"></span></button>${hilfe}${hin}</div>`;
    if (f.art === 'Spieltext')
      return `<div class="feld">${kopf}<button class="aussuch" data-tu="bsuch:${wo}" data-nam="${wo}"></button>${hilfe}${hin}</div>`;
    if (f.art === 'Ort')
      return `<div class="feld">${kopf}<button class="aussuch mitbild${ortwo === wo && sicht === 'karte' ? ' an' : ''}" data-tu="bkarte:${wo}"><span class="omini" data-mini="${esc(x)}"><span></span></span><span data-nam="${wo}" data-leer="Auf der Karte zeigen"></span></button>${hilfe}${hin}</div>`;
    if (f.id === 'figuren') return Platzbau.feld(Q, f, ortwo);
    if (f.art === 'Liste') {
      const l = (w.listen[f.id] = w.listen[f.id] || []);
      return `<div class="feld">${kopf}${hilfe}${l.map((z, i) => `<div class="zeilenkasten"><div class="zeil"><b>${esc(f.zeile)} ${i + 1}</b><button class="link klein" data-tu="bweg:${f.id}:${i}">Entfernen</button></div>${f.unter.map(u => feld(u, `${f.id}#${i + 1}.${u.id}`)).join('')}</div>`).join('')}${l.length < f.zeilen ? `<button class="link klein" data-tu="bdazu:${f.id}">${esc(f.zeile)} hinzufügen</button>` : ''}${hin}</div>`;
    }
    return `<div class="feld">${kopf}${f.art === 'Mehrzeilig' ? `<textarea class="suche" rows="${quest() ? 2 : 3}" maxlength="${f.laenge}" ${a}>${esc(x)}</textarea>` : `<input class="suche" maxlength="${f.laenge}" ${a} value="${esc(x)}">`}${hilfe}${hin}</div>`;
  };
  const LUA =
      /(--[^\n]*)|('(?:\\.|[^'\\\n])*'|"(?:\\.|[^"\\\n])*")|\b(local|function|end|if|then|else|elseif|return|for|in|do|while|not|and|or|nil|true|false)\b/g,
    farbig = d => {
      if (!d.n.endsWith('.lua')) return esc(d.t);
      let r = '',
        i = 0;
      for (const m of d.t.matchAll(LUA)) {
        r += esc(d.t.slice(i, m.index)) + `<span class="${m[1] ? 'ck' : m[2] ? 'cs' : 'cw'}">${esc(m[0])}</span>`;
        i = m.index + m[0].length;
      }
      return r + esc(d.t.slice(i));
    };
  const formular = () => {
      const e = $('#wlinks'),
        y = e ? e.scrollTop : 0;
      links();
      if ($('#wlinks')) $('#wlinks').scrollTop = y;
    },
    malen = oben => {
      formular();
      const e = $('#wliste'),
        y = e && !oben ? e.scrollTop : 0;
      rechts();
      if ($('#wliste')) $('#wliste').scrollTop = y;
      hinweise();
    };
  const heimweg = () =>
    Z.wvon === 'erstermod' ? '<button class="link klein" data-tu="wzzu">Zurück zu den sechs Fragen</button>' : '';
  const fuss = () => {
    const l = angefangen || ordner || istbeispiel ? [] : c.beispiele.filter(x => x.v === v.id).slice(0, 2);
    return `<div class="modtun bfuss"><span>${heimweg()}${l.map((x, i) => `<button class="link klein" data-tu="bbeispiel:${x.id}">${i ? '' : 'Beispiel: '}${esc(x.n)}</button>`).join('')}</span><button class="link klein" data-tu="btiefer" id="btiefer" hidden>Weiter unten</button></div>`;
  };
  const Q = {
    get w() {
      return w;
    },
    get v() {
      return v;
    },
    get schau() {
      return schau;
    },
    get fehler() {
      return fehler;
    },
    get beispiele() {
      return c.beispiele.filter(x => x.v === v.id);
    },
    get boni() {
      return c.boni;
    },
    get setboni() {
      return c.setboni;
    },
    get mehr() {
      return mehrauf;
    },
    fuss,
    feld,
    malen,
    gemacht: () => {
      angefangen = true;
      bald();
    },
    schliesse: () => {
      suche = null;
      if (sicht !== 'schau') sicht = 'form';
      if (Baukarte.offen()) Baukarte.zu();
      Bauschau.seite0();
    },
  };
  let gesucht = {};
  const SORTEN = [
      ['trank', 'Tränke'],
      ['waffe', 'Waffen'],
      ['ruest', 'Rüstung'],
      ['schmuck', 'Schmuck'],
      ['rest', 'Sonstiges'],
    ],
    sorten = f =>
      f.art === 'Gegenstand'
        ? `<div class="arten">${SORTEN.map(([k, n]) => wort('bsorte:' + k, n, k === suche.sorte && !suche.t.trim())).join('')}</div>`
        : '';
  const such = async () => {
    const f = feldZu(suche.wo),
      n = ++nummer;
    Object.assign(gesucht, { art: f.art, t: suche.t });
    const r = await ruf('bausuche', { art: f.art, gruppe: f.gruppe, such: suche.t, sorte: suche.sorte, vor: f.vor || [] });
    if (n === nummer && suche) {
      treffer = r;
      $('#wliste').innerHTML = liste();
      $('#wliste').scrollTop = 0;
    }
  };
  const liste = () => {
    const f = feldZu(suche.wo),
      k = f.art === 'Kreatur';
    return (
      (!f.pflicht && lies(suche.wo)
        ? '<li class="handlung" data-tu="bnimm:-1"><span><b>Nichts</b>Auswahl leeren</span></li>'
        : '') +
      (treffer
        .map(
          (e, i) =>
            `<li class="${k || (e.typ && D(e.typ)) ? 'schatz' : 'handlung'}" data-tu="bnimm:${i}">${k || (e.typ && D(e.typ)) ? `<span class="sbild${k ? ' krea' : ''}">${k ? kbild(e.w) : bild(D(e.typ))}</span><div><b>${esc(e.n)}</b><p>${esc(e.t)}</p></div>` : `<span><b>${esc(e.n)}</b>${esc(e.t)}</span>`}</li>`,
        )
        .join('') ||
        leerseite(
          suche.t.trim().length > 1
            ? 'Nichts gefunden. Versuch ein kürzeres Wort.'
            : f.art === 'Spieltext'
              ? 'Tippe ein Wort aus dem Text, zum Beispiel Silberwolf.'
              : k
                ? 'Tippe einen Namen, zum Beispiel Wolf.'
                : 'Tippe einen Namen, zum Beispiel Heiltrank.',
        ))
    );
  };
  const protokoll = () => {
    const l = stand.log;
    return !l
      ? leerseite('Noch kein Protokoll da. Es entsteht, sobald das Spiel mit Sacred Gear startet.')
      : !l.length
        ? leerseite('Im letzten Protokoll steht nichts über diesen Mod. Leg ihn ins Spiel und starte es.')
        : (l.some(x => x.a === 'stopp') ? '' : '<li class="lz gut"><time></time><p>Keine Fehler.</p></li>') +
          l
            .map(
              x =>
                `<li class="lz ${x.a === 'stopp' ? 'fehler' : x.a === 'gut' ? 'gut' : ''}"><time>${esc(x.z)}</time><div>${x.d ? `<b>${esc(x.d)}</b>` : ''}<p>${esc(x.e || x.t)}${x.n > 1 ? ` (${x.n} ×)` : ''}</p>${x.c ? `<code>${esc(x.c)}</code>` : ''}${x.e ? `<p class="leise">${esc(x.t)}</p>` : ''}</div></li>`,
            )
            .join('');
  };
  const offen = () => {
    Spielort.ende();
    for (const f of v.felder)
      if (f.art === 'Liste') w.listen[f.id] = w.listen[f.id] || [];
      else if (w.einzeln[f.id] === undefined) w.einzeln[f.id] = '';
    fehler = {};
    suche = null;
    schau = null;
    istbeispiel = false;
    datei = 'main.lua';
    mehrauf = versetzen = false;
    const l = orte();
    ortwo = ed() || ortliste() ? null : l[0] || null;
    sicht = heim();
    Baukarte.zu();
    Baukarte.vergiss();
    Bauschau.anfang();
    if (ed()) ed().anfang(dingart, Q);
  };
  let dingart = '';
  const heim = () => (ed() ? 'form' : kannkarte() ? 'karte' : 'schau');
  const beginne = async (id, p) => {
    quelle = null;
    v = V(id);
    held = null;
    if (p) {
      w = JSON.parse(JSON.stringify(p.werte));
      ordner = p.ordner;
      deutsch = p.deutsch;
      await gang('baulies');
    } else {
      w = await gang('bauanfang', { vorlage: id, ort });
      ordner = null;
      deutsch = true;
      const ich =
        c.ich ||
        c.projekte
          .filter(q => q.von === null)
          .map(q => q.werte.einzeln.autor)
          .find(Boolean);
      if (ich && !w.einzeln.autor) w.einzeln.autor = ich;
    }
    ort = null;
    angefangen = false;
    if (id === 'gegenstand') await Stueckbau.lade();
    offen();
  };
  const schritt = n => {
    const vor = n > s;
    s = n;
    suche = null;
    meine = false;
    Baukarte.zu();
    blaettern(vor, () => {
      wneu();
      if (s === 2) {
        vorschau().catch(e => sag(e.message, true));
      }
    });
  };
  const helden = () =>
      spielbar()
        .slice()
        .sort((a, b) => b.zeit - a.zeit),
    heldwahl = () => {
      const l = helden();
      if (held === null || (held >= 0 && !l.some(x => x.nr === held))) {
        const p = (v && v.id === 'gegenstand' && l.find(x => !Stueckbau.grund(Q, x))) || l[0];
        held = p ? p.nr : -1;
      }
      return `<select data-we="bheld" aria-label="Mit welchem Helden">${l.map(x => `<option value="${x.nr}" ${x.nr === held ? 'selected' : ''}>${esc(x.name)}, Stufe ${x.stufe}</option>`).join('')}<option value="-1" ${held < 0 ? 'selected' : ''}>Im Hauptmenü aussuchen</option></select>`;
    };
  let abschritt = '';
  const testseite = () => {
      const h = heldwahl(),
        x = v && v.id === 'gegenstand' && helden().find(y => y.nr === held),
        g = x ? Stueckbau.grund(Q, x) : '';
      return `<div class="btest"><label><b>Mit</b>${h}</label></div>${g ? `<p class="fh rot">${esc(g)}</p>` : ''}`;
    },
    testtasten = () =>
      `<button class="stempel" data-tu="bstart">${LAGE.laeuft ? 'Im Spiel neu laden' : stand && stand.probiert ? 'Noch einmal ausprobieren' : 'Ausprobieren'}</button><button class="link" data-tu="blegen">Nur ins Spiel legen</button>`;
  const questfertig = () =>
    `<div class="modtext bauseite"><h1>${esc(stand.n || 'Deine Quest')}</h1><p class="lagesatz" id="bstand"><span class="lampe ${stand.s}"></span>${esc(stand.t)}</p><h3 class="abschnitt">Wo soll dein Held anfangen?</h3><div class="rolle" id="wlinks"><ol class="qliste"><li class="${abschritt ? '' : 'an'}"><button class="qz ohne" data-tu="bvon:"><span><b>Ganz normal</b><small>${esc(v.e)}</small></span></button></li>${w.listen.schritte.map((z, i) => `<li class="${z.id === abschritt ? 'an' : ''}"><button class="qz" data-tu="bvon:${esc(z.id)}">${Questbau.bild(Q, z)}<span><b>${i + 1}. ${esc((schau && schau.saetze && schau.saetze[i]) || '')}</b></span></button></li>`).join('')}</ol></div>${testseite()}<div class="modtun">${testtasten()}</div></div>`;
  const kleinbild = id => `<span class="qbild breit"><img src="${kartenbild(id)}" alt=""></span>`,
    karteikarte = (tu, bildteil, n, t) =>
      `<button class="bkarteik" data-tu="${tu}" data-satz="${esc(t)}">${bildteil}<b>${esc(n)}</b></button>`;
  const angefangenes = () =>
    w && v && angefangen
      ? `<div class="liste projekt bweiter">${v.id === 'gegenstand' ? '' : kleinbild(v.id)}<span><b>${esc(name())}</b>${ordner ? 'Geändert, aber noch nicht neu gebaut.' : `${name() === v.n ? '' : esc(v.n) + '. '}Noch nicht gebaut.`}</span><button class="stempel klein" data-tu="bweiter">Weitermachen</button></div>`
      : '';
  const auswahl = () => {
    const da = c.vorlagen.filter(x => x.id !== 'aufstellen' && (!ort || x.felder.some(f => f.id === 'ort' || f.id === 'orte'))),
      ring =
        Daten.alle.find(d => d.c === 15 && d.b !== undefined && d.q >= 3) ||
        Daten.alle.find(d => d.c === 15 && d.b !== undefined);
    const karten = g =>
      da
        .filter(x => x.gr === g)
        .sort((a, b) => (b.id === 'quest') - (a.id === 'quest'))
        .flatMap(x =>
          x.id === 'gegenstand'
            ? DINGE.map(([k, n, i]) =>
                karteikarte(`bneu:gegenstand:${k}`, `<span class="bdingbild">${bild(i ? D(i) : ring)}</span>`, n, x.t),
              )
            : [karteikarte('bneu:' + x.id, `<img src="${kartenbild(x.id)}" alt="">`, x.n, x.t)],
        )
        .join('');
    return `<div class="zeil bkopf"><h2>${ort ? 'Was soll dort hin?' : 'Was möchtest du bauen?'}</h2><span>${habe() && !ort ? '<button class="link klein" data-tu="bmeine:1">Deine Mods</button>' : ''}<button class="link klein" data-tu="wzzu">Zurück</button></span></div><div class="rolle bauswahl" id="wliste">${angefangenes()}${GRUPPEN.map(
      ([g, n]) => {
        const k = karten(g);
        return k ? `<section class="b-${g}"><h3>${n}</h3><div>${k}</div></section>` : '';
      },
    ).join(
      '',
    )}</div><p class="bzeile" id="bzeile">${c.kochbuch ? 'Lieber selbst schreiben? <button class="link klein" data-tu="bbuch">Kochbuch öffnen</button>' : ''}</p>`;
  };
  const habe = () => c.projekte.length + c.kaputt.length > 0;
  const meineliste = () =>
    `<div class="zeil bkopf"><h2>Deine Mods</h2><button class="link klein" data-tu="bmeine:0">Neuer Mod</button></div><div class="rolle" id="wliste">${angefangenes()}${c.kaputt.map(p => `<div class="liste projekt bmein"><span class="bprojekt"><b>${esc(p.n)}</b><small class="rot">${c.projekte.some(q => q.ordner.split('\\').pop() === p.id) ? 'In deinem Spiel sind die Notizen zu diesem Mod beschädigt. Beim Spielen stört das nicht.' : 'Die Notizen zu diesem Mod sind beschädigt. Im Spiel stört das nicht.'}</small></span><span class="btasten"><button class="link klein" data-tu="bheil:${esc(p.id)}">Richten</button></span></div>`).join('')}${c.projekte.map((p, i) => `<div class="liste projekt bmein">${p.v === 'gegenstand' || p.v === 'aufstellen' ? `<span class="qbild breit">${p.v === 'aufstellen' ? '<img src="mods/ancaria-platzieren.webp" alt="">' : p.werte.listen.teile[0] && D(+p.werte.listen.teile[0].ding) ? bild(D(+p.werte.listen.teile[0].ding)) : ''}</span>` : kleinbild(p.v)}<span class="bprojekt"><b>${esc(p.n)}</b><small>${esc(V(p.v).n)}${p.wo ? `, ${esc(p.wo)}` : ''}${p.von ? `, von ${esc(p.von)}` : ''}, ${datum(p.zeit)}</small></span><span class="btasten"><button class="link klein" data-tu="baender:${i}">Ändern</button><button class="link klein" data-tu="btest:${i}">Ausprobieren</button><button class="link klein" data-tu="bgeben:${i}">Weitergeben</button><button class="link klein" data-tu="bprojektweg:${i}">Entfernen</button></span></div>`).join('')}</div>`;
  let gezeigt = '';
  const formfelder = () => {
    gezeigt = zeigt();
    const l = v.felder.filter(sichtbar),
      klapp = l.filter(f => f.selten);
    return (
      l
        .filter(f => !f.selten)
        .map(f => feld(f, f.id))
        .join('') +
      (klapp.length
        ? `<details class="bmehr" ${mehrauf ? 'open' : ''}><summary>Mehr einstellen</summary>${klapp.map(f => feld(f, f.id)).join('')}</details>`
        : '')
    );
  };
  document.addEventListener(
    'toggle',
    e => {
      if (e.target.matches && e.target.matches('details.bmehr')) {
        const neu = e.target.open && !mehrauf;
        mehrauf = e.target.open;
        tiefer();
        if (neu) {
          const r = e.target.closest('.rolle');
          if (r) r.scrollBy({ top: 120, behavior: 'smooth' });
        }
      }
    },
    true,
  );
  const codeseite = () => {
    const d = schau && schau.dateien.find(x => x.n === datei);
    return `<div class="arten">${schau ? schau.dateien.map(x => wort('bdatei:' + x.n, esc(x.n), x.n === datei)).join('') : ''}<span class="rechtsaussen">${wort('bsprache:1', 'Deutsch', deutsch)} ${wort('bsprache:0', 'English', !deutsch)}</span></div><p class="leise">Das schreibt der Baukasten für dich. Lesen musst du es nicht.</p><pre class="quell" id="wliste">${d ? farbig(d) : ''}</pre>`;
  };
  const grossbild = html => (v.id === 'gegenstand' ? html : html.replace(/<img[^>]*>/, () => Bauschau.bild(Q))),
    teilseite = () =>
      grossbild(
        wlinks(
          'mods/weapon-veils.webp',
          esc(name()),
          '',
          `<p class="t">Unter diesem Namen steht dein Mod bei anderen in der Liste.</p><div class="formular bteil">${(w.einzeln
            ._teilabdruck
            ? ['modname']
            : ['modname', 'autor']
          )
            .map(id => {
              const f = v.felder.find(x => x.id === id);
              return feld({ ...f, h: '' }, id, id === 'modname' ? name() : '');
            })
            .join('')}</div>`,
        ),
      );
  document.addEventListener('pointerover', e => {
    const z = $('#bzeile');
    if (!z) return;
    const b = e.target.closest && e.target.closest('[data-satz]');
    if (b) {
      if (z.vorher === undefined) z.vorher = z.innerHTML;
      z.textContent = b.dataset.satz;
    } else if (z.vorher !== undefined && !e.target.closest('#bzeile')) {
      z.innerHTML = z.vorher;
      z.vorher = undefined;
    }
  });
  W.baukasten = {
    auf: async o => {
      if (o && o.projekt) return aufschlagen(o);
      c = await ruf('baukasten');
      if (!w && !entwurfda) {
        entwurfda = true;
        const e = await ruf('bauentwurf', {}).catch(() => null);
        if (e) {
          v = V(e.vorlage);
          w = e.werte;
          ordner = e.ordner;
          deutsch = e.deutsch;
          await gang('baulies');
          if (v.id === 'gegenstand') await Stueckbau.lade();
          offen();
          angefangen = true;
        }
      }
      if (o === 'meine' || o === 'neu') {
        s = 1;
        meine = o === 'meine' && habe();
      } else if (o) {
        ort = o;
        s = 1;
        meine = false;
      }
      if (s === 3)
        stand = Object.assign(
          await ruf('baustand', { ordner }).catch(() => {
            s = 2;
            return {};
          }),
          { n: stand && stand.n, probiert: stand && stand.probiert },
        );
      if (s === 2) {
        Baukarte.vergiss();
        await vorschau();
      }
    },
    links: () => {
      if (s === 1)
        return wlinks(
          'mods/ancaria-platzieren.webp',
          'Im Spiel bauen',
          'Der einfachste Weg',
          `<p class="t">Geh mit deinem Helden dorthin, wo etwas stehen soll. Stell Figuren, Gegner und Händler mit der Maus hin und sieh sofort, wie es wirkt.</p>${c.spiel ? '' : '<p style="color:var(--siegel)">Ich brauche deinen Spielordner, um Kreaturen, Gegenstände und Texte zu finden.</p>'}`,
          '<button class="stempel" data-tu="wz:platzieren">Im Spiel bauen</button><button class="link" data-tu="bneu:aufstellen">Lieber auf der Karte</button>',
        );
      if (s === 2) queueMicrotask(hinweise);
      if (s === 2 && ed()) return ed().links(Q);
      if (s === 2) {
        return `<div class="modtext bauseite"><h1>${esc(v.n)}</h1><p class="leise">${esc(v.t)}</p><div class="rolle formular" id="wlinks">${formfelder()}</div>${fuss()}</div>`;
      }
      if (s === 4) return teilseite();
      if (quest()) {
        queueMicrotask(Baukarte.minis);
        return questfertig();
      }
      if (v.id === 'gegenstand')
        return `<div class="modtext bauseite stseite stfertig"><h1>${esc(stand.n || 'Dein Gegenstand')}</h1>${Stueckbau.fertig(Q)}<p class="lagesatz" id="bstand"><span class="lampe ${stand.s}"></span>${esc(stand.t)}</p>${testseite()}<p class="stwarn">Schaltest du den Mod hier im Buch aus, wird daraus ein gewöhnliches Stück mit denselben Werten. Ohne das Buch gilt: Mod anlassen, sonst ist es beim nächsten Speichern weg.</p><div class="modtun">${testtasten()}</div></div>`;
      return grossbild(
        wlinks(
          'mods/weapon-veils.webp',
          esc(stand.n || 'Dein Mod'),
          'ist gebaut',
          `<p class="t">${esc(v.e)}</p><p class="lagesatz" id="bstand"><span class="lampe ${stand.s}"></span>${esc(stand.t)}</p>${testseite()}`,
          testtasten(),
        ),
      );
    },
    rechts: () => {
      if (s === 1) return ablauf() + (meine ? meineliste() : auswahl());
      if (s === 2 && suche) {
        const f = feldZu(suche.wo);
        return `${ablauf()}<div class="zeil bkopf"><h2>${esc(f.n)}</h2><button class="link" data-tu="bzu">Fertig</button></div><div class="werkzeug"><input class="suche" id="bsuche" data-we="suche" value="${esc(suche.t)}" placeholder="${f.art === 'Spieltext' ? 'Ein Wort aus dem Text' : 'Name'}" aria-label="In den Spieldaten suchen"></div>${sorten(f)}<ul class="liste rolle" id="wliste">${liste()}</ul>`;
      }
      if (s === 2) {
        const tabs = [
          ...(ed() ? [['form', 'Bearbeiten']] : []),
          ...(kannkarte() ? [['karte', 'Karte']] : []),
          ...(v.id === 'gegenstand' ? [] : [['schau', 'Vorschau']]),
        ];
        if (sicht === 'karte') queueMicrotask(karte);
        const kopf = `<div class="zeil bkopf">${sicht === 'code' ? '<h2>Der Code dahinter</h2>' : tabs.length > 1 ? `<div class="breiter">${tabs.map(([k, n]) => `<button class="wort" data-tu="bsicht:${k}" aria-pressed="${k === sicht}">${n}</button>`).join('')}</div>` : `<h2>${v.id === 'gegenstand' ? 'Bearbeiten' : 'So sieht es im Spiel aus'}</h2>`}<button class="link klein" data-tu="bsicht:${sicht === 'code' ? heim() : 'code'}">${sicht === 'code' ? 'Zurück' : 'Code ansehen'}</button></div>`;
        const mitte =
            sicht === 'form'
              ? `${ed().form(Q)}<div class="btieferz"><button class="link klein" data-tu="btiefer:rechts" id="btiefer2" hidden>Weiter unten</button></div>`
              : sicht === 'karte'
                ? Baukarte.html(...kartenfuss())
                : sicht === 'schau'
                  ? Bauschau.html(Q)
                  : codeseite(),
          ab = quest() && Questbau.wahl()[0] === 's' && sicht !== 'karte';
        return `${ablauf()}${kopf}${mitte}<div class="tun btun"><span id="bfehlt">${fehlsatz()}</span><span><button class="link" data-tu="bbauen">Nur bauen</button><button class="stempel" data-tu="${ab ? 'bab' : 'bprobe'}">${ab ? 'Ab hier ausprobieren' : 'Ausprobieren'}</button></span></div>`;
      }
      if (s === 4)
        return `${ablauf()}<div class="zeil bkopf"><h2>Wie soll er zu anderen?</h2></div>${Weitergeben.html(ordner)}<div class="rolle" id="wliste">${tat('bzip', 'Als ZIP-Datei', 'Mit allen Dateien des Mods. Wer sie bekommt, zieht sie mit der Maus in dieses Buch.')}${tat('bteilen', 'Ins Netz stellen', 'Ich prüfe ihn und packe ihn so, dass Spieler jede neue Fassung angezeigt bekommen.')}${tat('bauf', 'Ordner öffnen', 'Dort liegen alle Dateien des Mods, auch der Code.')}</div><div class="fuss"><button class="link" data-tu="bgeh:3">Noch einmal ausprobieren</button><button class="link" data-tu="bfertig">Neuer Mod</button></div>`;
      const still = !stand.log || !stand.log.length;
      return `${ablauf()}<div class="zeil bkopf"><h2>${still ? 'So geht es weiter' : 'Was das Spiel dazu sagt'}</h2></div>${still ? `<div class="rolle" id="wliste"><ol class="schritte klein"><li><p><b>Sacred startet mit deinem Helden.</b> Der Mod ist dann schon an.</p></li><li><p><b>${kannkarte() && v.id !== 'reisepunkt' && !quest() ? 'Dein Held steht gleich daneben.' : quest() && abschritt ? 'Die Quest beginnt gleich beim gewählten Schritt.' : 'Dann bist du dran.'}</b> ${quest() && abschritt ? '' : esc(v.e)}</p></li><li><p><b>Noch nicht zufrieden?</b> Lass das Spiel offen, änder hier etwas und lade es neu. Das Spiel zeigt es sofort.</p></li></ol></div>` : `<p class="leise">${stand.zeit ? 'Aus dem Protokoll vom ' + datum(stand.zeit) : ''}</p><ul class="liste rolle" id="wliste">${protokoll()}</ul>`}<div class="fuss"><span class="breiter"><button class="link" data-tu="baendern">Ändern</button>${heimweg()}</span><button class="link" data-tu="bgeh:4">Weitergeben</button></div>`;
    },
    tippt: (k, x) => {
      if (k === 'suche') {
        suche.t = x;
        for (const b of document.querySelectorAll('[data-tu^="bsorte:"]'))
          b.setAttribute('aria-pressed', !x.trim() && b.dataset.tu === 'bsorte:' + suche.sorte);
        clearTimeout(suhr);
        suhr = setTimeout(() => such().catch(e => sag(e.message, true)), 180);
      } else if (k.startsWith('st:')) Stueckbau.tippt(k.slice(3), x);
      else if (k.startsWith('b:')) {
        const f = feldZu(k.slice(2));
        if (f.auswahl) return;
        setze(k.slice(2), x);
        if (ed() && ed().frisch) ed().frisch(Q);
        if (sicht === 'schau') Bauschau.frisch(Q);
        bald();
      }
    },
    setzt: (k, x) => {
      if (k === 'bkspring') return Baukarte.spring(x);
      if (k === 'bheld') {
        held = +x;
        if (v.id === 'gegenstand') formular();
        return;
      }
      if (k.startsWith('q:')) return Questbau.setzt(k.slice(2), x);
      if (k.startsWith('st:')) return Stueckbau.setzt(k.slice(3), x);
      if (!k.startsWith('b:')) return;
      const wo = k.slice(2),
        f = feldZu(wo);
      if (!f.auswahl) {
        if (!ed() && zeigt() !== gezeigt) formular();
        return;
      }
      setze(wo, x);
      if (quest()) malen();
      else formular();
      if (sicht === 'schau') Bauschau.frisch(Q);
      bald();
    },
    takt: async () => {
      if (s !== 3 || ++seit % 2 || (document.activeElement && document.activeElement.tagName === 'SELECT')) return;
      try {
        const n = await ruf('baustand', { ordner }),
          alt = JSON.stringify(stand);
        n.n = stand.n;
        n.probiert = stand.probiert;
        if (JSON.stringify(n) === alt || s !== 3 || Z.w !== 'baukasten') return;
        stand = n;
        const y = $('#wliste').scrollTop;
        formular();
        rechts();
        $('#wliste').scrollTop = y;
      } catch {}
    },
  };
  const werist = wo => {
    const m = wo.match(/^(.+)#(\d+)\./),
      z = m ? w.listen[m[1]][m[2] - 1] : w.einzeln;
    return (
      z.name ||
      z.name_en ||
      (m && m[1] === 'schritte' && `Schritt ${m[2]}`) ||
      (m && `${v.felder.find(f => f.id === m[1]).zeile} ${m[2]}`) ||
      'die Figur'
    ).trim();
  };
  const dazu = () => !!ortliste() && !(ortwo && (!lies(ortwo) || versetzen));
  const letzter = () => {
    if (zuletzt) return zuletzt;
    for (const p of c.projekte)
      for (const z of [p.werte.einzeln, ...Object.values(p.werte.listen).flat()]) if (z.ort) return z.ort;
    return null;
  };
  const ortda = () => {
    formular();
    const u = document.querySelector('.bkunten');
    if (u && sicht === 'karte' && !suche) {
      u.outerHTML = Baukarte.unten(...kartenfuss());
      karte();
      hinweise();
    } else malen();
    bald();
  };
  const setzort = (wo, x) => {
    setze(wo, x);
    zuletzt = x;
    versetzen = false;
    if (!quest()) ortwo = wo;
    ortda();
  };
  const neuort = async x => {
    const id = ortliste(),
      z = await ruf('bauzeile', { vorlage: v.id, feld: id }),
      l = w.listen[id];
    if (l.length >= v.felder.find(f => f.id === id).zeilen) return sag('Mehr passen nicht in einen Mod.', true);
    z.ort = x;
    if (id === 'figuren') {
      const a = l[l.length - 1];
      z.art = a ? a.art : 'figur';
      z.kreatur = (a && a.kreatur) || '640';
    } else {
      const n = (await ruf('bauplatzname', { ort: x }).catch(() => '')) || 'Ziel';
      let i = 1;
      do z.name = i > 1 ? `${n} ${i}` : n;
      while (l.some(q => q.name === z.name) && ++i);
    }
    l.push(z);
    angefangen = true;
    zuletzt = x;
    ortwo = `${id}#${l.length}.ort`;
    ortda();
  };
  const wegort = wo => {
    const m = wo.match(/^(orte|figuren)#(\d+)\./);
    if (m) {
      w.listen[m[1]].splice(m[2] - 1, 1);
      ortwo = null;
      angefangen = true;
    } else setze(wo, '');
    ortda();
  };
  const marken = () => {
    const l =
      v.id === 'aufstellen'
        ? Platzbau.marken(Q, ortwo).map((m, i) => ({ ...m, wo: `figuren#${i + 1}.ort` }))
        : quest()
          ? Questbau.marken().map(m => ({ ...m, tu: ortwo ? 'bkwahl:' + m.wo : m.tu, an: ortwo ? m.wo === ortwo : m.an }))
          : orte().map((o, i, a) => ({
              wo: o,
              ort: lies(o),
              n: werist(o),
              z: a.length > 1 ? String(i + 1) : '',
              bild: v.id === 'reisepunkt' ? '' : kbild(w.einzeln.aussehen || w.einzeln.kreatur || ''),
              an: o === ortwo,
              tu: 'bkwahl:' + o,
            }));
    return l.map(m =>
      m.klein ? m : { ...m, nimm: x => setzort(m.wo, x), weg: () => wegort(m.wo), wegsatz: ortliste() ? 'Entfernen' : '' },
    );
  };
  const kartensatz = () =>
    ortwo && !dazu()
      ? Spielort.wartet(ortwo)
        ? 'Klick im Spiel auf die Stelle.'
        : Baukarte.tief(lies(ortwo))
          ? 'Diese Stelle liegt unter der Erde oder in einem Haus. Die Karte zeigt nur, was darüber ist.'
          : lies(ortwo)
            ? 'Zieh den Punkt oder klick woandershin.'
            : 'Klick auf die Karte.'
      : v.id === 'reisepunkt'
        ? 'Jeder Klick ist ein neues Ziel.'
        : v.id === 'aufstellen'
          ? 'Jeder Klick stellt eine neue Figur hin.'
          : 'Zieh einen Punkt, um ihn zu versetzen.';
  const kartenfuss = () => [
    kartensatz(),
    `${quest() && ortwo ? '<button class="link klein" data-tu="bsicht:form">Fertig</button>' : ''}${ortwo ? `<button class="link klein" data-tu="bimspiel:${ortwo}">Im Spiel aussuchen</button>` : ''}`,
  ];
  const karte = () => {
    const an = ortwo && !dazu();
    Baukarte.an({
      feld: ortwo || 'alle',
      marken: marken(),
      dazu: dazu(),
      nimm: dazu() ? neuort : ortwo ? x => setzort(ortwo, x) : null,
      zurueck: ortda,
      zu: () => {
        if (sicht === 'karte') malen();
      },
      start: letzter(),
      satz: kartensatz(),
      leer: 'Klick zuerst eine Person oder einen Schritt an.',
      titel: an ? `Wo soll ${werist(ortwo)} hin?` : name(),
      mehr: ortwo ? [['Ort aus der Modder-Lupe einfügen', () => WTU.bort(ortwo)]] : [],
      neu: { bild: v.id === 'aufstellen' ? kbild('640') : '' },
    });
  };
  const legen = an =>
    ruf('baulegen', { ordner, an }).then(x => {
      const n = stand.n;
      stand = x;
      stand.n = n;
    });
  const zumFehler = x => {
    fehler = { alle: true };
    suche = null;
    const f = v.felder.find(q => q.id === x.feld.split('#')[0]);
    if (f && f.selten) mehrauf = true;
    if (ed()) {
      ed().zeige(x.feld);
      sicht = 'form';
      ortwo = null;
    }
    if (x.feld.endsWith('ort')) {
      ortwo = x.feld;
      sicht = 'karte';
    }
    malen(true);
    const e = document.querySelector(`[data-hin="${x.feld}"]`);
    if (e) e.scrollIntoView({ block: 'center' });
  };
  const ruckeln = () =>
    setTimeout(() => {
      const e = $('#bfehlt button');
      if (!e) return;
      e.classList.remove('bleucht');
      void e.offsetWidth;
      e.classList.add('bleucht');
    }, 60);
  const bauen = async () => {
    clearTimeout(uhr);
    const r = await gang('bauen', auftrag());
    if (!r) return false;
    if (r.fehlt) {
      if (schau) schau.fehlt = r.fehlt;
      zumFehler(r.fehlt[0]);
      if (s === 2) ruckeln();
      else sag(fehltext(r.fehlt[0]), true);
      return false;
    }
    ordner = r.ordner;
    stand = r.stand;
    if (r.nummern)
      r.nummern.forEach((nr, i) => {
        w.listen.teile[i].nr = nr;
      });
    if (r.modname) w.einzeln.modname = r.modname;
    nummer++;
    schau = await ruf('bauschau', auftrag()).catch(() => schau);
    stand.n = schau ? schau.name : name();
    angefangen = false;
    vergissentwurf();
    if (quelle) {
      await ruf('platzfertig', quelle);
      quelle = null;
    }
    return true;
  };
  const steht = async () => {
    if (ordner && !angefangen)
      try {
        stand = Object.assign(await ruf('baustand', { ordner }), {
          n: stand ? stand.n : name(),
          probiert: stand && stand.probiert,
        });
        return true;
      } catch {}
    return bauen();
  };
  const proben = async d => {
    const r = await ruf('bauprobe', d);
    if (!r || r.frage !== 'sichern') return r;
    return (await frage(
      'Trotzdem spielen?',
      'Deine Spielstände ließen sich vorher nicht sichern.\n\n' + r.text,
      'Trotzdem spielen',
    ))
      ? ruf('bauprobe', { ...d, ohnesichern: true })
      : null;
  };
  W.baukasten.probe = proben;
  const aufschlagen = async o => {
    if (
      angefangen &&
      w &&
      !(await frage(
        'Eine andere Quest öffnen?',
        `Im Baukasten liegt noch „${name()}“ und ist nicht gebaut. Das geht dabei verloren.`,
        'Trotzdem öffnen',
      ))
    )
      return false;
    c = await ruf('baukasten');
    const p = c.projekte.find(x => x.ordner === o.projekt);
    if (!p) throw new Error('Diesen Mod gibt es nicht mehr.');
    await beginne(p.v, p);
    if (o.werte) {
      w = o.werte;
      offen();
      angefangen = true;
    }
    s = 2;
    abschritt = '';
    await vorschau();
    if (o.wahl) {
      Questbau.waehle(Q, o.wahl);
      sicht = 'form';
    }
  };
  const testen = async ab => {
    heldwahl();
    const n = stand.n,
      r = await proben({ ordner, schritt: ab || '', stand: held });
    if (!r) return;
    stand = r.stand;
    stand.n = n;
    stand.probiert = true;
    if (r.mods) {
      neuMods(r.mods);
      LAGE.laeuft = true;
    }
    if (s !== 3) schritt(3);
    else wneu();
    await lageNeu().catch(() => {});
    sag(r.t || (held < 0 ? 'Sacred startet. Lade dort einen Spielstand.' : 'Sacred startet gleich mit deinem Helden.'));
  };
  const wirklich = async () =>
    !(angefangen && w) ||
    (await frage(
      'Etwas Neues anfangen?',
      ordner
        ? `An „${name()}“ hast du etwas geändert, aber noch nicht neu gebaut. Fängst du etwas Neues an, sind diese Änderungen weg.`
        : `„${name()}“ hast du angefangen, aber noch nicht gebaut. Fängst du etwas Neues an, ist es weg.`,
      'Neu anfangen',
      'Abbrechen',
    ));
  Object.assign(W.baukasten, {
    vorteil: async () => (angefangen && !(await bauen()) ? null : ordner),
    nachteil: async werte => {
      w = werte;
    },
    uebernimm: async p => {
      if (!(p.eigen && w && abgabe === JSON.stringify(w)) && !(await wirklich())) return false;
      abgabe = null;
      c = await ruf('baukasten');
      v = V(p.vorlage);
      w = p.werte;
      ordner = p.ordner;
      deutsch = p.deutsch;
      quelle = p.quelle;
      stand = null;
      offen();
      angefangen = true;
      s = 2;
      await W.baukasten.auf();
      return true;
    },
    oeffne: async o => {
      if (!(await wirklich())) return false;
      c = await ruf('baukasten');
      const p = c.projekte.find(x => x.ordner === o);
      if (!p) return false;
      await beginne(p.v, p);
      s = 2;
      await W.baukasten.auf();
      return true;
    },
  });
  const imspiel = wo => {
    const m = wo.match(/^(.+)#(\d+)\./),
      z = m ? w.listen[m[1]][m[2] - 1] : w.einzeln,
      f = v;
    return arbeite(LAGE.laeuft ? 'Einen Moment …' : 'Sacred startet …', async () => {
      if (
        await Spielort.hole(wo, { name: z.name || '', kreatur: z.kreatur || z.aussehen || '', ort: lies(wo) }, x => {
          if (v !== f || !w) return false;
          try {
            setze(wo, x);
          } catch {
            return false;
          }
          zuletzt = x;
          if (!quest()) ortwo = wo;
          Baukarte.vergiss();
          if (Z.w === 'baukasten' && s === 2) {
            malen();
            bald();
          }
        })
      )
        malen();
    });
  };
  Object.assign(WTU, {
    bimspiel: imspiel,
    pbwahl: i => {
      const wo = `figuren#${+i + 1}.ort`;
      ortwo = ortwo === wo ? null : wo;
      suche = null;
      sicht = 'karte';
      malen();
    },
    pbspiel: () =>
      arbeite(LAGE.laeuft ? 'Einen Moment …' : 'Sacred startet …', async () => {
        heldwahl();
        const p = await ruf('platz');
        if (
          p.figuren.length &&
          !(quelle && quelle.nummer === p.nummer && quelle.stand === p.stand) &&
          !(await frage(
            'Im Spiel steht noch etwas',
            'Dort stehen Figuren, die noch in keinem Mod sind. Machst du hier weiter, sind sie weg. Du findest sie im Kapitel „Modden“ unter „Im Spiel bauen“.',
            'Trotzdem weiter',
          ))
        )
          return;
        const r = await Spielort.starte('platzstart', { werte: w, ordner, deutsch, stand: held });
        if (!r) return;
        abgabe = JSON.stringify(w);
        await W.platzieren.auf();
        blaettern(true, () => {
          Z.wvon = 'baukasten';
          Z.w = 'platzieren';
          male();
          wtakt();
        });
        sag(r.laeuft ? 'Das Fenster ist im Spiel offen.' : 'Sacred startet. Das Fenster geht dort von selbst auf.');
      }),
    bneu: async (id, art) => {
      if (await wirklich())
        arbeite('', async () => {
          dingart = art || '';
          await beginne(id);
          schritt(2);
        });
    },
    bmeine: x => {
      meine = x === '1';
      rechts();
    },
    bkwahl: wo => {
      ortwo = wo;
      versetzen = false;
      suche = null;
      if (ed()) ed().zeige(wo);
      formular();
      if (sicht === 'karte') ortda();
      else malen();
      const e = document.querySelector(`[data-tu="bkarte:${wo}"]`);
      if (e) e.scrollIntoView({ block: 'center' });
    },
    bgeh: n => {
      n = +n;
      if (n === s) return;
      if (n === 1) return WTU.bschritt1();
      if (n === 2) return schritt(2);
      return arbeite('', async () => {
        if (angefangen || !ordner || !stand) {
          if (s === 1) {
            await vorschau1();
          }
          if (!(await steht())) {
            if (s !== 2) schritt(2);
            return;
          }
          stand.n = name();
        }
        schritt(n);
      });
    },
    bgeben: i =>
      arbeite('', async () => {
        const p = c.projekte[+i];
        if (!(await wirklich())) return;
        await beginne(p.v, p);
        await vorschau1();
        if (!(await steht())) return;
        stand.n = p.n;
        schritt(4);
      }),
    bprobe: () =>
      arbeite('Einen Moment …', async () => {
        if (!(await bauen())) return;
        try {
          await testen('');
        } catch (e) {
          if (s !== 3) schritt(3);
          throw e;
        }
      }),
    bteilen: () =>
      arbeite('Einen Moment …', async () => {
        if (!(await steht())) return;
        if ((await W.teilen.auf(ordner)) === false) return;
        blaettern(true, () => {
          Z.wvon = 'baukasten';
          Z.w = 'teilen';
          male();
          wtakt();
        });
      }),
    bweiter: () => schritt(2),
    baender: async i => {
      if (await wirklich())
        arbeite('', async () => {
          const p = c.projekte[+i];
          await beginne(p.v, p);
          schritt(2);
        });
    },
    btest: async i => {
      if (await wirklich())
        arbeite('', async () => {
          const p = c.projekte[+i];
          await beginne(p.v, p);
          await vorschau1();
          if (!(await steht())) return;
          stand.n = p.n;
          schritt(3);
        });
    },
    bprojektweg: i =>
      arbeite('Einen Moment …', async () => {
        const p = c.projekte[+i];
        if (!(await gang('bauweg', { ordner: p.ordner }))) return;
        if (ordner === p.ordner) {
          ordner = stand = null;
          if (angefangen) merke();
          else w = v = null;
        }
        c = await ruf('baukasten');
        if (!c.projekte.length) meine = false;
        await lageNeu();
        wneu();
      }),
    bbeispiel: async id => {
      if (await wirklich())
        arbeite('', async () => {
          w = await gang('baubeispiel', { id });
          offen();
          istbeispiel = true;
          await vorschau();
          malen(true);
        });
    },
    btiefer: w => {
      const r = $(w ? '#wliste' : '#wlinks');
      r.scrollBy({ top: r.clientHeight * 0.75, behavior: 'smooth' });
    },
    bbuch: () => ruf('webseite', { name: 'kochbuch' }).catch(e => sag(e.message, true)),
    bschritt1: () =>
      arbeite('', async () => {
        c = await ruf('baukasten');
        ort = null;
        schritt(1);
      }),
    bfertig: () =>
      arbeite('', async () => {
        c = await ruf('baukasten');
        w = v = ordner = null;
        angefangen = false;
        abschritt = '';
        schritt(1);
      }),
    baendern: () => schritt(2),
    bschalt: wo => {
      setze(wo, lies(wo) === '1' ? '0' : '1');
      if (ed()) malen();
      else formular();
      if (sicht === 'schau') Bauschau.frisch(Q);
      bald();
    },
    bzahl: (wo, r) => {
      const f = feldZu(wo);
      let z = parseFloat(lies(wo).replace(',', '.')) || 0;
      z = +r > 0 && z < f.schritt && f.min > 0 && z === f.min ? f.schritt : z + r * f.schritt;
      z = Math.round(Math.max(f.min, Math.min(f.max, z)) * 1000) / 1000;
      setze(wo, String(z));
      document.querySelector(`[data-we="b:${wo}"]`).value = komma(z);
      if (wo.endsWith('.gefolge')) malen();
      else if (!ed() && zeigt() !== gezeigt) formular();
      if (sicht === 'schau') Bauschau.frisch(Q);
      bald();
    },
    bdazu: id => {
      const f = v.felder.find(x => x.id === id),
        vor = w.listen[id][w.listen[id].length - 1];
      w.listen[id].push(Object.fromEntries(f.unter.map(u => [u.id, ''])));
      ruf('bauzeile', { vorlage: v.id, feld: id })
        .then(z => {
          Object.assign(w.listen[id][w.listen[id].length - 1], z);
          if (vor) for (const u of f.unter) if (u.art === 'Zahl') w.listen[id][w.listen[id].length - 1][u.id] = vor[u.id];
          angefangen = true;
          const u = f.unter.find(x => x.art === 'Ort');
          if (u) {
            ortwo = `${id}#${w.listen[id].length}.${u.id}`;
            sicht = 'karte';
            suche = null;
            malen();
          } else {
            formular();
            const a = f.unter[0];
            if (['Kreatur', 'Gegenstand', 'Spieltext'].includes(a.art)) WTU.bsuch(`${id}#${w.listen[id].length}.${a.id}`, true);
          }
          bald();
        })
        .catch(e => sag(e.message, true));
    },
    bweg: (id, i) => {
      w.listen[id].splice(+i, 1);
      angefangen = true;
      suche = null;
      ortwo = orte()[0] || null;
      if (ortliste()) ortwo = null;
      malen();
      bald();
    },
    bort: wo =>
      arbeite('', async () => {
        setzort(wo, await ruf('bauort'));
        Baukarte.zeigort(lies(wo));
      }),
    bsuch: (wo, neu) => {
      const art = feldZu(wo).art;
      suche = { wo, t: neu && gesucht.art === art ? gesucht.t : '', sorte: gesucht.sorte || 'trank', neu };
      treffer = [];
      rechts();
      $('#bsuche').focus();
      $('#bsuche').select();
      such().catch(e => sag(e.message, true));
    },
    bsorte: k => {
      suche.sorte = gesucht.sorte = k;
      suche.t = '';
      rechts();
      such().catch(e => sag(e.message, true));
    },
    bzu: () => {
      const m = suche.neu && !lies(suche.wo) && suche.wo.match(/^(.+)#(\d+)\./);
      if (m) w.listen[m[1]].splice(m[2] - 1, 1);
      suche = null;
      malen();
      vorschau().catch(() => {});
    },
    bnimm: i =>
      arbeite('', async () => {
        const wo = suche.wo,
          x = +i < 0 ? '' : treffer[+i].w;
        setze(wo, x);
        const m = wo.match(/^texte#(\d+)\.text$/);
        if (m && x && !w.listen.texte[m[1] - 1].neu) w.listen.texte[m[1] - 1].neu = (await ruf('bautext', { wert: x })) || '';
        suche = null;
        await vorschau();
        malen();
      }),
    bvon: id => {
      abschritt = id;
      formular();
      rechts();
    },
    bkarte: wo => {
      ortwo = wo;
      versetzen = true;
      suche = null;
      if (sicht !== 'karte') {
        sicht = 'karte';
        malen();
      } else ortda();
      if (lies(wo)) Baukarte.zeigort(lies(wo));
    },
    bkzoom: Baukarte.zoome,
    bsicht: k => {
      if (k !== 'karte' && quest()) ortwo = null;
      if (k === 'schau') Bauschau.seite0();
      sicht = k;
      malen(true);
    },
    bfehlt: () => zumFehler(schau.fehlt[0]),
    bdatei: n => {
      datei = n;
      rechts();
    },
    bsprache: x => {
      deutsch = x === '1';
      rechts();
      bald();
    },
    bbauen: () =>
      arbeite('', async () => {
        if (await bauen()) {
          schritt(3);
        }
      }),
    bab: () =>
      arbeite('Einen Moment …', async () => {
        const z = Questbau.wahl().slice(2);
        if (await bauen()) {
          abschritt = z;
          await testen(z);
        }
      }),
    blegen: () =>
      arbeite('Einen Moment …', async () => {
        if (!(await steht())) return;
        await legen(false);
        await lageNeu();
        wneu();
        sag('Der Mod liegt jetzt im Spiel.');
      }),
    bstart: () =>
      arbeite(LAGE.laeuft ? 'Einen Moment …' : 'Der Mod kommt ins Spiel, Sacred startet …', async () => {
        if (await steht()) await testen(abschritt);
      }),
    bzip: () =>
      arbeite('Wird gepackt …', async () => {
        if (!(await steht())) return;
        const z = await gang('bauzip', { ordner, deutsch });
        if (z) sag(`Gepackt: ${z}`);
      }),
    bauf: () =>
      arbeite('', async () => {
        if (await steht()) await ruf('bauauf', { ordner });
      }),
    bheil: id =>
      arbeite('', async () => {
        const gut = await ruf('bauheil', { id });
        c = await ruf('baukasten');
        if (!habe()) meine = false;
        wneu();
        sag(
          gut
            ? 'Gerichtet. Alle Eingaben sind wieder da.'
            : 'Die Eingaben waren nicht mehr zu retten. Der Mod läuft im Spiel wie bisher, im Baukasten kannst du ihn aber nicht mehr ändern.',
          !gut,
        );
      }),
  });
  W.baukasten.stufe = () => s;
  W.baukasten.vorlage = () => (v ? v.n : '');
  W.baukasten.offen = () => (w && v && angefangen ? name() : '');
}

{
  let c = null,
    w = {},
    roh = {},
    satz = {};
  const f1 = id => c.felder.find(f => f.id === id),
    wert = f => (w[f.id] === undefined ? f.w : w[f.id] === null ? f.vor : w[f.id]),
    anders = f => f.vor !== null && f.vor !== undefined && String(wert(f)) !== String(f.vor),
    neu = () => Object.keys(w).length > 0,
    unklar = () => Object.keys(roh).length > 0;
  const setze = (id, x) => {
    const f = f1(id);
    delete roh[id];
    delete satz[id];
    if (String(x === null ? f.vor : x) === String(f.w)) delete w[id];
    else w[id] = x;
  };
  const raster = (f, z) => {
    const k = v => Math.max(f.min, Math.min(f.max, v));
    return +k(f.min + Math.floor((k(z) - f.min) / f.schritt + 0.5) * f.schritt).toPrecision(10);
  };
  const zahl = (f, x) => {
    x = x.trim();
    if (f.max >= 1000 && Number.isInteger(f.min) && Number.isInteger(f.schritt) && /^[+-]?\d{1,3}([.,]\d{3})+$/.test(x))
      x = x.replace(/[.,]/g, '');
    x = x.replace(',', '.');
    return /^[+-]?(\d+\.?\d*|\.\d+)$/.test(x) ? +x : null;
  };
  const eingabe = (f, x) => {
    if (f.art === 'number') {
      const z = zahl(f, x);
      if (z === null) {
        delete w[f.id];
        roh[f.id] = x;
        satz[f.id] = x.trim() ? `Das ist keine Zahl. Es bleibt bei ${f.w}.` : `Hier fehlt eine Zahl. Es bleibt bei ${f.w}.`;
        return;
      }
      const g = raster(f, z);
      setze(f.id, g);
      if (g !== z)
        satz[f.id] =
          z < f.min || z > f.max
            ? `Es geht von ${f.min} bis ${f.max}. Daraus wird ${g}.`
            : `Es geht nur in Schritten von ${f.schritt}. Daraus wird ${g}.`;
      return;
    }
    if (new TextEncoder().encode(x).length <= f.laenge) return setze(f.id, x);
    delete w[f.id];
    roh[f.id] = x;
    satz[f.id] =
      `Das ist zu lang und wird nicht gespeichert. Ins Spiel passen hier ${f.laenge} Buchstaben, Umlaute zählen doppelt.`;
  };
  const feld = f => {
    const x = roh[f.id] !== undefined ? roh[f.id] : wert(f),
      a = `data-we="${esc(f.id)}" aria-label="${esc(f.n)}"`,
      zurueck = anders(f) ? ` <button class="link klein" data-tu="mwvor:${esc(f.id)}">Vorgabe</button>` : '';
    return `<div class="feld quer"><b class="fn">${esc(f.n)}${zurueck}</b>${f.art === 'bool' ? schalter('mwschalt:' + f.id, x === true, f.n) : f.art === 'number' ? `<span class="stell"><button data-tu="mwzahl:${esc(f.id)}:-1" aria-label="Weniger">−</button><input ${a} value="${esc(x)}" inputmode="decimal"><button data-tu="mwzahl:${esc(f.id)}:1" aria-label="Mehr">+</button></span>` : f.art === 'choice' ? `<select ${a}>${(f.wahl || []).map(q => `<option value="${esc(q.w)}" ${String(q.w) === String(x) ? 'selected' : ''}>${esc(q.n)}</option>`).join('')}</select>` : f.art === 'text' ? `<input class="suche" ${a} value="${esc(x)}">` : '<span class="leise">nur im Spiel</span>'}<p class="fh" style="color:var(--siegel)" data-satz-zu="${esc(f.id)}" ${satz[f.id] ? '' : 'hidden'}>${esc(satz[f.id] || '')}</p>${f.h ? `<p class="fh">${esc(f.h)}</p>` : ''}</div>`;
  };
  const fuss = () => (c.laeuft ? 'Beende zuerst das Spiel.' : neu() || unklar() ? '' : 'Noch nichts geändert.'),
    speichere = async () => {
      c = await ruf('modwertesetzen', { id: c.id, werte: w });
      w = {};
      for (const id in satz)
        if (roh[id] === undefined) delete satz[id];
        else if (f1(id).art === 'number') eingabe(f1(id), roh[id]);
    };
  const felder = () => {
    let g = '';
    return c.felder
      .map(f => {
        const h = f.gr && f.gr !== g ? `<h3 style="margin-top:.9rem">${esc(f.gr)}</h3>` : '';
        g = f.gr || '';
        return h + feld(f);
      })
      .join('');
  };
  W.modwerte = {
    auf: async id => {
      c = await ruf('modwerte', { id });
      w = {};
      roh = {};
      satz = {};
    },
    ungesichert: () => neu() || unklar(),
    bleibt: async () => {
      if (!neu() && !unklar()) return false;
      const kann = neu() && !c.laeuft,
        r = await wahl({
          titel: 'Noch nicht gespeichert',
          text:
            `Du hast Einstellungen von „${c.n}“ geändert.` +
            (c.laeuft
              ? ' Speichern geht erst, wenn das Spiel aus ist.'
              : unklar()
                ? ' Ein Feld mit rotem Hinweis wird dabei nicht gespeichert.'
                : ''),
          knoepfe: ['Hier bleiben', 'Verwerfen', ...(kann ? ['Speichern'] : [])],
        });
      if (r.knopf === 0) return true;
      if (r.knopf === 2)
        try {
          await speichere();
          sag('Gespeichert. Gilt ab dem nächsten Start.');
        } catch (e) {
          sag(e.message, true);
          return true;
        }
      w = {};
      roh = {};
      satz = {};
      rechtsneu();
      return false;
    },
    links: () => L.mods(),
    rechts: () =>
      `${wkopf('Einstellungen')}<p class="leise">Dieselben, die im Spiel unter F11 stehen. Tasten änderst du dort.${c.mehr ? ' Ein paar weitere gibt es nur dort.' : ''}</p><div class="rolle formular" id="wliste">${felder()}</div><div class="tun"><span class="leise" id="mwfuss">${fuss()}</span><button class="stempel" data-tu="mwsichern" ${neu() && !c.laeuft ? '' : 'disabled'}>Speichern</button></div>`,
    tippt: (id, x) => {
      const f = f1(id);
      if (f.art === 'choice') return;
      eingabe(f, x);
      const p = document.querySelector(`[data-satz-zu="${id}"]`);
      p.textContent = satz[id] || '';
      p.hidden = !satz[id];
      $('#mwfuss').textContent = fuss();
      document.querySelector('[data-tu="mwsichern"]').disabled = c.laeuft || !neu();
    },
    setzt: (id, x, e) => {
      const f = f1(id);
      if (f.art === 'choice') {
        setze(id, x);
        rechtsneu();
      } else if (f.art === 'number' && roh[id] === undefined) e.value = wert(f);
    },
  };
  const rechtsneu = () => {
    const y = $('#wliste').scrollTop;
    rechts();
    $('#wliste').scrollTop = y;
  };
  Object.assign(WTU, {
    mwschalt: id => {
      setze(id, wert(f1(id)) !== true);
      rechtsneu();
    },
    mwvor: id => {
      setze(id, null);
      rechtsneu();
    },
    mwzahl: (id, r) => {
      const f = f1(id);
      setze(id, raster(f, wert(f) + r * f.schritt));
      rechtsneu();
    },
    mwsichern: () =>
      arbeite('Einen Moment …', async () => {
        await speichere();
        rechtsneu();
        sag(unklar() ? 'Gespeichert, bis auf das Feld mit dem roten Hinweis.' : 'Gespeichert. Gilt ab dem nächsten Start.');
      }),
  });
}
