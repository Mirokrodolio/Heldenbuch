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
    arbeite('Spielstände werden gesichert, Sacred startet …', async () => {
      const da = await starten({ weise: 'jetzt', stand: -1, quests: [], ...d });
      if (!da) return;
      neuMods(da);
      LAGE.laeuft = true;
      await lies('rettung');
      wneu();
      sag(satz);
    });
  const punkte = f =>
    `<div class="ergebnis ${f.aus ? 'gut' : ['KeinFund', 'Abgebrochen'].includes(f.art) ? '' : 'schlecht'}"><h2>${esc(f.titel)}</h2><p>${esc(f.satz)}</p>${f.rat ? `<p class="leise">${esc(f.rat)}</p>` : ''}${f.aus ? `<p><b>Ausgeschaltet: ${esc(f.aus.join(', '))}</b></p>` : ''}</div>`;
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
        'Mein Spiel stürzt ab',
        '',
        '<p class="t">Es stürzt ab, friert ein oder ein Mod macht Fehler? Ich starte Sacred ein paar Mal kurz und unsichtbar, jedes Mal mit anderen Mods. Übrig bleibt der, der stört.</p><p class="leise" style="margin-top:.7rem">Deine Spielstände und Einstellungen bleiben, wie sie sind. Alles läuft in einer Kopie.</p>',
        '<button class="link" data-tu="rohne">Ohne Mods spielen</button><button class="link" data-tu="wz:hilfe">Was war los?</button><button class="link" data-tu="rsicher">Spielstand zurückholen</button>',
      ),
    rechts: () => {
      if (c.lage === 'sucht') {
        setTimeout(sucht);
        return `${wkopf('Ich suche')}<p class="prozent zahl" id="rzahl"></p><p class="leise" id="rvon" style="text-align:center"></p><div class="lade" role="progressbar" aria-label="Fortschritt"><i id="rbalken"></i></div><p class="lagetext" id="rsatz"></p><p class="leise" id="rzeit"></p><div class="marken rolle" id="wliste"></div><div class="tun"><span class="leise">Du kannst weiterblättern oder am PC etwas anderes machen.</span><button class="stempel" data-tu="rhalt">Abbrechen</button></div>`;
      }
      if (c.lage === 'fertig')
        return `${wkopf('Das kam heraus', 'rweg', 'Fertig')}<div class="rolle" id="wliste">${c.fehler ? `<div class="ergebnis schlecht"><h2>Die Suche ging nicht</h2><p>${esc(c.fehler)}</p></div>` : ''}${c.funde.map((f, i) => punkte(f) + `<div class="ktun">${f.aus ? `<button class="stempel" data-tu="rspiel">Jetzt spielen</button><button class="link" data-tu="ran:${i}">Wieder einschalten</button>` : f.knoepfe.map((k, j) => `<button class="${j ? 'link' : 'stempel'}" data-tu="raus:${i}:${j}">${esc(k.t)}</button>`).join('')}${f.art === 'KeinFund' && !c.lang ? '<button class="stempel" data-tu="rlang">Gründlicher suchen</button>' : ''}${f.art === 'Spielstand' ? '<button class="stempel" data-tu="rsicher">Zu den Sicherungen</button>' : ''}</div>`).join('')}${(c.neben || []).length ? `<h3 style="margin-top:1rem">Nebenbei aufgefallen</h3><ul class="merk">${c.neben.map(t => `<li>${esc(t)}</li>`).join('')}</ul>` : ''}</div><div class="fuss"><span class="leise">${esc(c.zeit || '')}${c.stelle ? ', Absturzstelle ' + esc(c.stelle) : ''}</span>${c.log ? '<button class="link" data-tu="rlog">Protokolle öffnen</button>' : ''}</div>`;
      const v = c.vorfall;
      return `${wkopf('Welcher Mod ist schuld?')}${v ? `<div class="ergebnis schlecht"><p><b>${esc(v.satz)}</b> ${esc(v.hinweis)}</p><div class="ktun">${v.schwer.length ? `<button class="stempel klein" data-tu="rschwer">${v.schwer.length === 1 ? esc(v.schwername) + ' ausschalten' : v.schwer.length + ' Mods ausschalten'}</button>` : v.neu.length ? `<button class="stempel klein" data-tu="rneu">Ohne ${v.neu.length === 1 ? esc(v.neuname) : 'die ' + v.neu.length + ' neuen Mods'} spielen</button>` : ''}<button class="link klein" data-tu="rok">Erledigt</button></div></div>` : ''}<p class="leise" style="margin:.5rem 0 .8rem">Die Suche dauert meist ein bis drei Minuten. Nimm einen Spielstand, in dem der Fehler auftritt, er wird nur kopiert.</p><div class="einst" style="grid-template-columns:1fr"><label>Mit diesem Stand<select data-we="stand" style="max-width:29rem">${c.staende.map((s, i) => `<option value="${s.d}" ${s.d === stand ? 'selected' : ''}>${esc(s.n)}${i ? '' : ' (der neueste)'}</option>`).join('') || '<option value="">Nur das Hauptmenü</option>'}</select></label><div>Der Fehler kommt erst nach einer Weile ${schalter('rlanger', lang, 'Länger zusehen')}</div><div>Nach jeder neuen Fassung kurz prüfen, ob das Spiel läuft ${schalter('rauto', c.auto, 'Nach Neuem kurz prüfen')}</div></div>${c.bildfehlt ? `<div class="ergebnis"><p>Ich starte Sacred dafür unsichtbar. Mit dem Original geht das nicht, dazu brauche ich SacredBild. Danach kannst du unter Grafik wieder das Original einschalten.</p><div class="ktun"><button class="stempel klein" data-tu="bildholen">SacredBild holen</button></div></div>` : ''}<div class="tun"><span class="leise">${!c.kann ? 'Gerade laufen keine Mods, also gibt es auch keinen Schuldigen.' : c.laeuft ? 'Sacred läuft gerade. Beende es, dann kann ich suchen.' : ''}</span><button class="siegel" data-tu="rsuche" ${c.kann && !c.laeuft && !c.bildfehlt ? '' : 'disabled'}>Suchen</button></div>`;
    },
    setzt: (f, w) => {
      stand = w;
    },
  };
  const sucht = () => {
    if (!$('#rsatz') || c.lage !== 'sucht') return;
    $('#rzahl').textContent = c.zahl == null ? '…' : c.zahl;
    $('#rvon').textContent = c.zahl == null ? '' : `von ${c.von} Mods im Verdacht`;
    $('#rbalken').style.width = Math.max(2, c.anteil * 100) + '%';
    $('#rsatz').textContent = c.text;
    $('#rzeit').textContent = c.zeit;
    $('#wliste').innerHTML = c.mods.map(m => `<span class="${m.l}">${esc(m.n)}</span>`).join('');
  };
  const ruhig = (tu, d) =>
    arbeite('Einen Moment …', async () => {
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
      return arbeite('Einen Moment …', async () => {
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
      arbeite('Einen Moment …', async () => {
        await lies('rettungaus', { fund: +i, ids: c.funde[i].knoepfe[j].ids });
        await lageNeu();
        wneu();
        await stuecksatz();
      }),
    ran: i =>
      arbeite('Einen Moment …', async () => {
        await lies('rettungan', { fund: +i });
        await lageNeu();
        wneu();
        await stuecksatz();
      }),
    rschwer: () =>
      arbeite('Einen Moment …', async () => {
        const n = c.vorfall.schwername;
        await lies('rettungaus', { ids: c.vorfall.schwer });
        await lageNeu();
        wneu();
        sag('Ausgeschaltet: ' + n);
        await stuecksatz();
      }),
    rspiel: () => spiel({}, 'Sacred startet. Viel Spaß!'),
    rneu: () => {
      const v = c.vorfall;
      return arbeite('Einen Moment …', () => lies('rettungok')).then(() =>
        spiel({ aus: v.neu }, 'Sacred startet ohne ' + v.neuname + '.'),
      );
    },
    rohne: async () => {
      if (
        await frage(
          'Ohne Mods spielen?',
          'Alle Mods gehen aus, dann startet Sacred. Unter Mods schaltest du sie wieder ein.',
          'Spielen',
        )
      )
        await spiel({ weise: 'fest-ohne-mods' }, 'Sacred startet ohne Mods.');
    },
    rsicher: () =>
      arbeite('Sicherungen werden gelesen …', async () => {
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
      'Starte Sacred. Im Hauptmenü: <b>Multiplayer</b>, dann <b>Lokales Netzwerk</b>.',
      'Wähl deinen Helden, klick auf <b>Weiter</b>, dann auf <b>Erstellen</b>.',
      'Klapp „Freies Spiel“ auf und nimm <b>Kampagne</b> oder <b>Kampagne Underworld</b>. Das ist der Koop-Modus.',
      'Wähl die Schwierigkeit und klick auf <b>Erstellen</b>. Mit <b>Laden</b> setzt ihr eine Kampagne fort.',
    ],
    GAST = [
      'Starte Sacred. Im Hauptmenü: <b>Multiplayer</b>, dann <b>Lokales Netzwerk</b>.',
      'Wähl deinen Helden und klick auf <b>Weiter</b>.',
      'Klick links oben die Partie an, dann auf <b>Beitreten</b>.',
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
                )}${p.einzeln.length > 4 ? `<br><button class="link klein" data-tu="pauf:${k}">${auf[k] ? 'Weniger zeigen' : `Alle ${p.einzeln.length} zeigen`}</button>` : ''}`,
            );
          })
          .join(
            '',
          )}</ul>${`<div class="ktun">${a.s === 'gut' ? '' : c.art === 'freund' && !c.frei ? `<button class="stempel klein" data-tu="pfrei:${a.s}">Trotzdem beitreten</button>` : ''}${a.paket ? '<button class="link klein" data-tu="ppaket">Mods angleichen</button>' : ''}<button class="link klein" data-tu="pneu">Noch einmal vergleichen</button></div>`}</div>`;
  const platz = (p, i) =>
    `<li class="platz"><h3>${lampe(p.s, c.art === 'freund' ? 'Gastgeber' : 'Freund ' + (i + 1))} <small>${esc(p.kurz)}</small><small class="ping" data-ping="${p.nr}"></small></h3><p>${esc(p.lang)}</p>${c.art === 'gastgeber' && p.code && !p.da ? `<p class="code">${esc(p.code)}</p><div class="ktun"><button class="stempel klein" data-tu="pbrief:${i}">Einladung kopieren</button><button class="link klein" data-tu="pcode:${i}">Nur den Code</button></div><div class="werkzeug" style="margin:.4rem 0 0"><textarea class="suche" rows="1" id="pa${p.nr}" data-we="antwort:${p.nr}" placeholder="Antwort deines Freundes, falls er eine schickt" aria-label="Antwort deines Freundes">${esc(antw[p.nr] || '')}</textarea><button class="link klein" data-tu="pantwort:${p.nr}">Eingeben</button></div>` : ''}${p.antwort ? `<p class="code">${esc(p.antwort)}</p><div class="ktun"><button class="stempel klein" data-tu="pschick:${i}">Antwort kopieren</button></div>` : ''}${ab(p.ab, p.nr)}${c.art === 'gastgeber' ? `<div class="kleine"><button class="link klein" data-tu="pweg:${p.nr}:${p.da ? 1 : 0}">Einladung zurücknehmen</button></div>` : ''}</li>`;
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
        else sag('Du bist schon in einer Partie. Beende sie zuerst, dann füg den Code noch einmal ein.', true);
      } else if (r.art === 'antwort') {
        const p = c.art === 'gastgeber' && (c.plaetze || []).find(x => !x.da && x.code);
        if (p) antw[p.nr] = r.text;
        else sag('Das ist die Antwort auf eine Einladung. Gerade hast du aber keine offen.', true);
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
            'Zusammen spielen',
            '',
            '<p class="t">Spielt die Kampagne zu zweit, zu dritt oder zu viert übers Internet. Einer lädt ein, die anderen fügen seinen Code ein. Ein VPN braucht ihr nicht.</p><p class="leise" style="margin-top:.7rem">Sitzt ihr im selben Haus, zeigt Sacred die Partie von selbst unter „Lokales Netzwerk“ an. Fehlt sie dort, nehmt trotzdem einen Code.</p>',
            '<button class="link" data-tu="wz:weisen:code">Mods mit einem Freund angleichen</button>',
          )
        : `<div class="modtext" style="top:3.4rem"><h1>Eure Partie</h1><p class="t">${lampe(c.offen ? 'gut' : 'aus', '')} ${esc(c.satz)}</p><h3 style="margin-top:1rem">So geht es im Spiel</h3>${schritte(c.art === 'freund' ? GAST : HOST)}<ul class="merk"><li>Lass das Buch offen, solange ihr spielt. Umblättern darfst du.</li><li>Die Geschichte läuft für alle gemeinsam. Wer eingeladen hat, speichert auch.</li></ul>${c.art === 'freund' && c.hosts !== null && da() ? `<p class="leise" style="margin-top:.7rem">${c.hosts ? 'Die Partie ist jetzt zusätzlich in deiner SacredBild.ini eingetragen (127.77.1.1, nur dieser PC). Starte Sacred neu, damit es gilt.' : 'Die Partie steht nach ein paar Sekunden nicht in der Liste? Dann kann ich SacredBild sagen, wo sie zu finden ist.'} <button class="link klein" data-tu="phosts">${c.hosts ? 'Eintrag entfernen' : 'Eintragen'}</button></p>` : ''}<div class="modtun"><button class="link" data-tu="pverlauf">Es klappt nicht?</button></div></div>`,
    rechts: () => {
      if (c.art === 'keine')
        return `${wkopf('Bei dir wird gespielt')}<p>Du bekommst einen Code und schickst ihn deinem Freund. Bis zu drei Freunde passen dazu, jeder bekommt seinen eigenen.</p><div class="ktun"><button class="stempel" data-tu="pladen">Freund einladen</button></div><h2 style="margin-top:1.6rem">Du hast einen Code bekommen</h2><p>Füg ihn hier ein. Es geht auch die ganze Nachricht.</p><div class="werkzeug" style="margin-top:.6rem"><textarea class="suche" rows="2" id="pbei" data-we="bei" placeholder="Code deines Freundes" aria-label="Code deines Freundes">${esc(bei)}</textarea><button class="link" data-tu="pein">Einfügen</button></div><div class="ktun"><button class="stempel" data-tu="pbei">Verbinden</button></div><p class="leise" style="margin-top:auto;border-left:.2rem solid var(--siegel);padding-left:1rem">Gib deinen Code nur Freunden, denen du vertraust. In ihm steckt die Internetadresse deines PCs. Fragt Windows, ob Ancaria oder Sacred ins Netzwerk darf, wähl „Zulassen“.</p>`;
      setTimeout(pings);
      const f = c.art === 'freund',
        fehler = f && (c.kaputt || (c.plaetze[0] || {}).fehler);
      return `${wkopf(f ? 'Du trittst einem Freund bei' : 'Deine Einladung')}${c.kaputt ? `<div class="ergebnis schlecht"><p>${esc(c.kaputt)}</p></div>` : ''}<ul class="liste rolle" id="wliste">${c.plaetze.map(platz).join('') || leerseite('Gerade ist keine Einladung offen.')}</ul><p class="leise" style="margin:.4rem 0">${f ? 'Schick eine Antwort nur dem Gastgeber' : 'Gib jeden Code nur dem Freund, für den er ist'}. Darin steckt die Internetadresse deines PCs.</p><div class="fuss"><button class="link" data-tu="pende">${f ? (da() ? 'Verbindung beenden' : 'Abbrechen') : 'Einladung beenden'}</button>${fehler ? '<button class="stempel" data-tu="pnochmal">Noch einmal versuchen</button>' : c.mehr ? '<button class="link" data-tu="pladen">Noch einen Freund einladen</button>' : ''}</div>`;
    },
    tippt: (f, w) => {
      if (f === 'bei') bei = w;
      else antw[f.split(':')[1]] = w;
    },
  };
  const ruhig = (tu, d, satz) =>
      arbeite('Einen Moment …', async () => {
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
        if (!bei) sag('Die Zwischenablage ist leer.', true);
        rechts();
      } catch (e) {
        sag(e.message, true);
      }
    },
    pbrief: i => kopiere(c.plaetze[i].brief, 'Einladung kopiert. Schick sie deinem Freund.'),
    pcode: i => kopiere(c.plaetze[i].code, 'Code kopiert.'),
    pschick: i => kopiere(c.plaetze[i].antwort, 'Antwort kopiert. Schick sie dem Gastgeber.'),
    pantwort: nr =>
      arbeite('Einen Moment …', async () => {
        await lies('partieantwort', { text: antw[nr] || '' });
        delete antw[nr];
        wneu();
        sag('Antwort angenommen. Ich suche den Weg zu deinem Freund.');
      }),
    pauf: (a, b) => {
      auf[a + ':' + b] = !auf[a + ':' + b];
      rechts();
    },
    pweg: async (nr, d) => {
      if (
        !+d ||
        (await frage(
          'Einladung zurücknehmen?',
          'Dieser Freund fliegt dann aus der Partie, und sein Code gilt nicht mehr.',
          'Zurücknehmen',
        ))
      )
        await ruhig('partieplatz', { nr: +nr });
    },
    pende: async () => {
      if (
        !da() ||
        (await frage(
          c.art === 'freund' ? 'Verbindung beenden?' : 'Einladung beenden?',
          c.art === 'freund'
            ? 'Du fliegst dann aus der Partie.'
            : 'Deine Freunde fliegen dann aus der Partie. Eure Codes gelten nicht mehr.',
          'Beenden',
        ))
      )
        await ruhig('partieende');
    },
    pfrei: async s => {
      if (
        s !== 'stopp' ||
        (await frage(
          'Trotzdem beitreten?',
          'Eure Spiele passen noch nicht zusammen. Das Spiel kann abstürzen, oder ihr seht Verschiedenes. Kaputt geht dabei nichts, aber sichere vorher deinen Helden.',
          'Trotzdem beitreten',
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
          'SacredBild.ini ändern?',
          'Ich trage unter [Net] bei Hosts die Adresse 127.77.1.1 ein. Sie führt nur zu diesem Buch auf deinem PC. Vorher lege ich eine Sicherung an. Mit einem Klick ist der Eintrag wieder weg.',
          'Eintragen',
        ))
      )
        await ruhig(
          'partiehosts',
          { an: !c.hosts },
          c.hosts ? 'Der Eintrag ist wieder weg.' : 'Eingetragen. Starte Sacred jetzt neu.',
        );
    },
    pverlauf: async () => {
      const t = await ruf('partieverlauf');
      const w = await wahl({
        titel: 'Was bisher geschah',
        text: (t.split('\r\n').slice(-14).join('\n') || 'Noch nichts.') + '\n\nDarin stehen keine Codes und keine Adressen.',
        knoepfe: ['Schließen', 'Alles kopieren'],
      });
      if (w.knopf === 1) kopiere(t, 'Verlauf kopiert.');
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
      `<div class="modtext" style="top:3.4rem"><h1>Mod-Auswahl</h1><p class="leise">Jede merkt sich, welche Mods an sind und wie sie eingestellt sind.</p><ul class="liste rolle" id="wlinks" style="margin-top:.6rem">${l.map(x => `<li class="handlung ${x.id === w().id ? 'offen' : ''}" data-tu="wwahl:${x.id}"><span><b>${esc(x.n)}</b>${x.mods.length} ${x.mods.length === 1 ? 'Mod' : 'Mods'}${x.aktiv ? ', zuletzt gespielt' : ''}</span></li>`).join('')}</ul><div class="modtun"><button class="link" data-tu="wmerken">Jetzige Mod-Auswahl speichern</button></div></div>`,
    rechts: () => {
      const x = w(),
        h = x.fehlt.filter(f => f.holbar);
      return `${wkopf(reiter === 'code' ? 'Mods angleichen' : esc(x.n))}<div class="kapitel" role="tablist">${[
        ['drin', 'Das ist drin'],
        ['code', 'Mit einem Freund'],
      ]
        .map(([k, n]) => `<button class="wort" role="tab" data-tu="wreiter:${k}" aria-selected="${reiter === k}">${n}</button>`)
        .join('')}</div>${
        reiter === 'drin'
          ? `${x.t ? `<p>${esc(x.t)}</p>` : ''}<div class="rolle" id="wliste" style="margin-top:.5rem">${x.fehlt.length ? `<h3>Das fehlt noch</h3><p>${x.fehlt.map(f => esc(f.n)).join(', ')} ${h.length ? `<button class="link klein" data-tu="wholen">${h.length === 1 ? 'Holen' : 'Alle holen'}</button>` : ''}</p>` : ''}<ul class="merk zwei">${x.mods.map(m => `<li>${esc(m)}</li>`).join('') || '<li>Keine Mods, nur das Spiel.</li>'}</ul></div><div class="tun"><span><button class="link" data-tu="wcode">Code kopieren</button>${x.fest ? '' : ' <button class="link" data-tu="wname" style="margin-left:1.4rem">Umbenennen</button> <button class="link" data-tu="wweg" style="margin-left:1.4rem">Löschen</button>'}</span><button class="stempel" data-tu="wan">Einstellen</button></div>`
          : `<p>Damit ihr zusammen spielen könnt, braucht ihr dieselben Mods. Schick deinem Freund deinen Code oder füg hier seinen ein.</p><div class="ktun"><button class="stempel klein" data-tu="wmein">Meinen Code kopieren</button></div><div class="werkzeug" style="margin-top:.6rem"><textarea class="suche" rows="1" id="wcodefeld" data-we="code" placeholder="Code deines Freundes" aria-label="Code deines Freundes">${esc(code)}</textarea><button class="link" data-tu="wein">Einfügen</button><button class="stempel klein" data-tu="wvergleich">Vergleichen</button></div>${erg ? `<h3 style="margin-top:.6rem">${erg.gleich === erg.zeilen.length && !erg.mehr.length ? 'Alles gleich. Ihr habt dieselben Mods.' : `${erg.gleich} von ${erg.zeilen.length} Mods sind gleich`}</h3><ul class="liste rolle punkte" id="wliste">${erg.zeilen.map(z => punkt(z.s, esc(z.n), esc(z.t))).join('')}${erg.mehr.length ? `<li class="bereich"><h3>Hast nur du an</h3><p>${erg.mehr.map(esc).join(', ')}</p></li>` : ''}</ul><div class="fuss">${erg.zeilen.some(z => z.holen) ? '<button class="stempel klein" data-tu="wfehlt">Fehlende holen</button>' : '<span></span>'}<button class="link" data-tu="wnehmen">Mod-Auswahl speichern</button></div>` : ''}`
      }`;
    },
    tippt: (f, v) => {
      code = v;
    },
  };
  const fragname = (t, v) =>
    wahl({
      titel: t,
      text: 'Unter diesem Namen steht sie auf der Startseite.',
      knoepfe: ['Abbrechen', 'Speichern'],
      eingabe: v,
    }).then(r => (r.knopf === 1 && r.text.trim()) || null);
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
      const n = await fragname('Mod-Auswahl speichern', 'Meine Mod-Auswahl');
      if (n)
        await arbeite('Wird gespeichert …', async () => {
          const r = await ruf('weisemerken', { name: n });
          await neu(r);
          wneu();
          sag(`„${r.n}“ ist gespeichert.`);
        });
    },
    wan: () =>
      arbeite('Mods werden eingestellt …', async () => {
        const r = await ruf('weisean', { id: w().id });
        l = r.w;
        await lageNeu();
        Z.weise = 'jetzt';
        wneu();
        sag(`„${w().n}“ ist eingestellt.` + (r.stuecke ? ' ' + r.stuecke : ''));
        await modhinweis(r);
      }),
    wname: async () => {
      const n = await fragname('Umbenennen', w().n);
      if (n && n !== w().n)
        await arbeite('Einen Moment …', async () => {
          await neu(await ruf('weisename', { id: w().id, name: n }));
          wneu();
        });
    },
    wweg: async () => {
      if (
        await frage('Mod-Auswahl löschen?', `„${w().n}“ verschwindet. Die Mods bleiben im Spiel und an, wie sie sind.`, 'Löschen')
      )
        await arbeite('Einen Moment …', async () => {
          l = await ruf('weiseweg', { id: w().id });
          id = null;
          await lies();
          await lageNeu();
          if (!LAGE.weisen.some(x => x.id === Z.weise)) Z.weise = 'jetzt';
          wneu();
        });
    },
    wcode: async () => kopiere(await ruf('modcode', { id: w().id }), 'Code kopiert. Schick ihn deinem Freund.'),
    wmein: async () => kopiere(await ruf('modcode'), 'Code kopiert. Schick ihn deinem Freund.'),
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
          ? arbeite('Einen Moment …', async () => {
              await vergleiche();
              rechts();
            })
          : sag('Füg zuerst den Code deines Freundes ein.', true),
    wnehmen: async () => {
      const n = await fragname('Mod-Auswahl speichern', erg.n || 'Paket von einem Freund');
      if (n)
        await arbeite('Wird gespeichert …', async () => {
          const r = await ruf('modcodemerken', { code, name: n });
          await neu(r);
          reiter = 'drin';
          wneu();
          sag(`„${r.n}“ ist gespeichert.`);
        });
    },
  });
}
