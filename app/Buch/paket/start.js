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
      u = d.toLocaleTimeString('de-DE', { hour: '2-digit', minute: '2-digit' });
    return t <= 0
      ? `Heute um ${u}`
      : t === 1
        ? `Gestern um ${u}`
        : d.toLocaleDateString('de-DE', { day: 'numeric', month: 'long' }) + ` um ${u}`;
  };
  const lang = m =>
    m < 1 ? 'keine Minute' : m < 60 ? `${m} ${m === 1 ? 'Minute' : 'Minuten'}` : `${Math.floor(m / 60)} Std. ${m % 60} Min.`;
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
          'Windows schützt deinen Spielordner',
          'So kann ich keine Mods, Grafik und Spielstände ändern. Mit deiner Erlaubnis starte ich neu und darf es dann.',
          knopf('alsadmin', 'Erlauben'),
        ),
      );
    if ((LAGE.spielart || {}).leer)
      l.push(
        zeile(
          'stopp',
          'Deine Spielstände sind nicht erreichbar',
          esc(LAGE.spielart.warnung),
          LAGE.spielart.woanders ? knopf('k:grafik', 'Ansehen') : '',
        ),
      );
    if (LAGE.modkaputt)
      l.push(zeile('stopp', 'Deine Mod-Liste ist beschädigt', esc(LAGE.modkaputt), knopf('modretten', 'Reparieren')));
    if (LAGE.zurueckoffen && !LAGE.laeuft) l.push(Halbzurueck.zeile(LAGE.zurueckoffen));
    if (aus) l.push(zeile('stopp', aus[0], aus[1], knopf(aus[2][0], aus[2][1])));
    if (LAGE.spiel && !g.aktiv && g.fremd)
      l.push(zeile('achtung', 'Eine andere Grafik ist eingebaut', esc(g.fremd), knopf('k:grafik', 'Ansehen')));
    if (g.sacraFehlt && g.lauf == null && g.aktiv !== 'SacredBild' && !(g.fremd && !g.aktiv))
      l.push(
        zeile(
          'stopp',
          'Von Sacra Ancaria fehlen Dateien',
          g.lader
            ? 'Vielleicht hat sie der Virenschutz weggenommen. Du siehst gerade andere Spielstände, deine sind noch da.'
            : 'Vielleicht hat sie der Virenschutz weggenommen.',
          knopf('zusacra', 'Reparieren'),
        ),
      );
    if (Z.haengt && LAGE.laeuft)
      l.push(
        zeile(
          'stopp',
          'Sacred zeigt kein Fenster',
          'Es läuft, aber es kommt nichts. Ich kann es beenden und nachsehen, woran es liegt.',
          knopf('skweg', 'Beenden'),
        ),
      );
    if (Z.vorfall && !LAGE.laeuft)
      l.push(
        zeile(
          'stopp',
          {
            haenger: 'Sacred hat nicht mehr reagiert',
            mod: 'Ein Mod hatte einen Fehler',
            sofortweg: 'Sacred ging gleich wieder zu',
          }[Z.vorfall.art] || 'Sacred ist abgestürzt',
          esc(Z.vorfall.satz) + (Z.vorfall.schritt === 'richten' && Z.vorfall.rat ? ' ' + esc(Z.vorfall.rat) : ''),
          Z.vorfall.schritt === 'richten'
            ? knopf('skricht', 'Richten und spielen')
            : Z.vorfall.schritt === 'seite'
              ? knopf('wz:startklar', 'Nachsehen')
              : knopf('wz:rettung', 'Ursache finden'),
        ),
      );
    if (offen.includes('speicher') && ((v.frei !== null && v.frei < 200) || g.aktiv === 'SacraAncaria'))
      l.push(
        zeile(
          'achtung',
          'Der Speicher wird knapp',
          v.selbst
            ? 'Sacred nutzt nur 2 GB. Beim nächsten Start stelle ich es auf 4 GB um.'
            : 'Sacred nutzt nur 2 GB. Es kann auf 4 GB umgestellt werden.',
          knopf('beheben:speicher', 'Jetzt beheben'),
        ),
      );
    if (offen.includes('zeiger'))
      l.push(
        zeile(
          'achtung',
          'Der Mauszeiger kann fehlen',
          'Mit dieser Grafik malt ihn Windows. Besser macht das wieder das Spiel.',
          knopf('beheben:zeiger', 'Beheben'),
        ),
      );
    if (LAGE.einrichten && !LAGE.laeuft && !g.fremd)
      l.push(
        zeile(
          'achtung',
          LAGE.fehlt ? esc(LAGE.fehlt) : 'Sacred ist noch nicht eingerichtet',
          'Klick auf „Sacred spielen“, dann erledige ich das.',
        ),
      );
    else if (offen.includes('farben') && !v.selbst)
      l.push(
        zeile(
          'achtung',
          'Sacred startet mit zu wenig Farben',
          'So bleibt es oft beim Laden stehen.',
          knopf('beheben:farben', 'Beheben'),
        ),
      );
    if (LAGE.buchneu)
      l.push(
        zeile('neu', `Heldenbuch ${esc(LAGE.buchneu)} ist da`, 'Eine neue Fassung von diesem Buch.', knopf('buchneu', 'Ansehen')),
      );
    if (LAGE.neueMods)
      l.push(
        zeile(
          'neu',
          LAGE.neueMods === 1 ? 'Ein Mod hat eine neue Fassung' : `${LAGE.neueMods} Mods haben neue Fassungen`,
          'Ein Klick bringt alles auf den neuesten Stand.',
          knopf('wz:mods:neu', 'Ansehen'),
        ),
      );
    if (g.sacraNeu && g.lauf == null)
      l.push(
        zeile(
          'neu',
          `Sacra Ancaria ${esc(g.sacraNeu)} ist da`,
          `Du hast ${esc(g.sacraVersion)}. Es wird nur geladen, was sich geändert hat.`,
          knopf('zusacra', 'Ansehen'),
        ),
      );
    if (ARMA.s && ARMA.s.repariert.da && ARMA.s.repariert.neuer && ARMA.s.baubar)
      l.push(
        zeile(
          'neu',
          'Für Armalion gibt es eine bessere Reparatur',
          'Deine Spielstände bleiben.',
          knopf('wz:armalion', 'Ansehen'),
        ),
      );
    if (g.lauf != null)
      l.push(
        zeile('neu', 'Sacra Ancaria wird geladen', `${Math.floor(g.lauf * 100)} % sind schon da.`, knopf('kgrafik', 'Ansehen')),
      );
    if (v.start)
      l.push(
        zeile(
          'gut',
          vorhin(v.start) + ' gespielt',
          v.ende
            ? `${lang(Math.round((v.ende - v.start) / 6e4))}${v.gut === false ? ', mit einem Fehler am Ende' : ''}`
            : LAGE.laeuft
              ? 'Läuft noch.'
              : '',
        ),
      );
    return l;
  }
  window.Halbzurueck = {
    satz: o =>
      o.da && o.n === 1
        ? `Der Spielstand aus der Sicherung vom ${datum(o.zeit)} ist vielleicht noch nicht ganz zurück.`
        : o.da
          ? `Ein Teil deiner Spielstände ist deshalb aus der Sicherung vom ${datum(o.zeit)}, der Rest ist von heute.`
          : 'Ein Teil deiner Spielstände ist deshalb aus einer alten Sicherung, der Rest ist von heute. Diese Sicherung gibt es nicht mehr.',
    zeile: o =>
      zeile(
        'stopp',
        'Das Zurückholen ist mittendrin abgebrochen',
        `${Halbzurueck.satz(o)} <button class="link klein" data-tu="zurueckso">So lassen</button>`,
        o.da ? knopf('zurueckende', 'Zu Ende bringen') : knopf('kfrueher', 'Andere suchen'),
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
      const l = o.da ? ['Abbrechen', 'So lassen', 'Zu Ende bringen'] : ['Abbrechen', 'So lassen'],
        a = await wahl({
          titel: 'Das Zurückholen ist mittendrin abgebrochen',
          text:
            Halbzurueck.satz(o) + (o.da ? ' Soll ich es vor dem Spielen zu Ende bringen?' : ' Willst du trotzdem so spielen?'),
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
        ? `${LAGE.gefunden ? '<button class="siegel gross" data-tu="dasnehmen">Dieses nehmen</button>' : '<button class="siegel gross" data-tu="ordner">Sacred suchen</button>'}<p class="leise">${suchsatz()}</p>${LAGE.gefunden ? '<button class="link klein" style="align-self:flex-start;margin-top:.6rem" data-tu="ordner">Anderen Ordner wählen</button>' : ''}`
        : `<button class="siegel gross" data-tu="start:menue" ${LAGE.laeuft ? 'disabled' : ''}>${LAGE.laeuft ? 'Sacred läuft' : 'Sacred spielen'}</button>
      <div class="mitwas"><label><span>Mods</span> <select id="weise" aria-label="Mit welchen Mods">${[{ id: 'jetzt', n: 'Meine Auswahl' }, ...LAGE.weisen].map(x => `<option value="${x.id}" ${x.id === Z.weise ? 'selected' : ''}>${esc(x.n)}</option>`).join('')}</select></label><button class="link klein" data-tu="wz:weisen:drin">Mod-Auswahl verwalten</button></div>
      <button class="modreihe" data-tu="${w ? 'wz:weisen:drin' : 'zeigmods'}" title="${esc(d.map(m => m.n).join(', '))}">${d
        .slice(0, 7)
        .map(m => `<img src="mods/${m.i}.webp" data-mod="${esc(m.i)}" alt="">`)
        .join(
          '',
        )}<span>${d.length ? (d.length > 7 ? `und ${d.length - 7} weitere` : d.length === 1 ? 'Ein Mod ist dabei' : `${d.length} Mods sind dabei`) : 'Kein Mod ist dabei'}</span></button>
      <div class="mitwas"><span>Grafik</span><b>${GN[(LAGE.grafik || {}).aktiv] || 'Unbekannt'}</b><button class="link klein" data-tu="k:grafik">Ändern</button></div><div class="nebenbei"><button class="link klein" data-tu="wz:einladen">Mit Freunden spielen</button><button class="link klein" data-tu="wz:handykarte">Karte aufs Handy</button></div>`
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
    return `${ARMA.tafel()}<div class="startfeld"><h2>Neues${l.length > 3 ? ` <small>${l.length} Hinweise</small>` : ''}</h2><ul class="rolle">${l.join('') || `<li class="leise">${LAGE.spiel ? 'Alles in Ordnung.' : 'Hier steht etwas, sobald ich dein Sacred kenne.'}</li>`}</ul></div>`;
  };
  Object.assign(TU, {
    zurueckende: () =>
      arbeite('Wird zurückgeholt …', async () => {
        await Halbzurueck.fertig(true);
        sag('Fertig. Was du zurückhaben wolltest, ist wieder da.');
      }),
    zurueckso: () =>
      arbeite('Einen Moment …', async () => {
        await Halbzurueck.fertig(false);
        sag('Alles bleibt, wie es jetzt ist.');
      }),
    alsadmin: async () => {
      if (
        await frage(
          'Neu starten?',
          'Windows fragt dich gleich, ob das Programm Änderungen am Gerät machen darf. Danach geht das Buch wieder auf.\n\nSolange es so läuft, haben auch Sacred und deine Mods diese Rechte, wenn du von hier spielst. Stell darum nur ein, was du brauchst. Schließ das Buch dann und öffne es wieder ganz normal.',
          'Neu starten',
        )
      )
        await arbeite('Einen Moment …', () => ruf('alsadmin'));
    },
    beheben: was =>
      arbeite('Einen Moment …', async () => {
        LAGE.vorsorge = await ruf('beheben', { was });
        LAGE.einst = await ruf('einst');
        links();
        rechts();
        sag(
          was === 'speicher'
            ? 'Behoben. Sacred darf ab dem nächsten Start 4 GB nutzen.'
            : was === 'farben'
              ? 'Behoben. Sacred startet jetzt mit vollen Farben.'
              : 'Behoben. Der Mauszeiger kommt wieder vom Spiel.',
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
    : `<div class="laufkarte"><div><b>Sacred läuft gerade</b><p>${Z.datei === LAUF && HE[LAUF] && Z.geholt ? `Geholt um ${new Date(Z.geholt).toLocaleTimeString('de-DE', { hour: '2-digit', minute: '2-digit' })}. „Ins Spiel“ bringt deine Änderungen sofort hinein.` : 'Hol dir die Partie, ändere sie und spiel gleich damit weiter.'}</p></div><button class="stempel" data-tu="holen">${Z.datei === LAUF && Z.geholt ? 'Neu holen' : 'Laufendes Spiel holen'}</button></div>`;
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
            `<li class="kaputt"><div><h3>${esc(s.titel)} lässt sich nicht lesen</h3><p>${esc(s.fehler)}</p></div><button class="link" data-tu="frueher:${esc(s.datei)}">Frühere Fassung zurückholen</button></li>`,
        )
        .join('');
  const eigenmod = () => {
    const m = LAGE.mods.find(x => x.an && x.eigenstaende === 'spiel');
    return m
      ? `<p class="leise" id="eigenmod">Der Mod „${esc(m.n)}“ ist an und hat eigene Spielstände. Die siehst du nur im Spiel, nicht hier.</p>`
      : '';
  };
  const standliste = () =>
    `<div class="standseite"><h1>Spielstände</h1>${Spielarten.zeile()}${laufkarte()}${eigenmod()}<ul class="liste rolle" id="wlinks" role="listbox" aria-label="Spielstände">${kaputte(false)}${zeilen(staende()) || (kaputt(false).length || (LAGE.spielart || {}).leer ? '' : '<li class="nix leise">Noch kein Spielstand. Fang ein neues Spiel an und speichere einmal.</li>')}</ul><div class="fuss"><button class="link" data-tu="kfrueher">Frühere Fassung zurückholen</button><button class="link" data-tu="wz:schatzkammer">Schatzkammer</button></div></div>`;
  const heldenliste = () =>
    `<div class="standseite"><h1>Exportierte Helden</h1>${Spielarten.zeile()}<ul class="liste rolle" id="wlinks" role="listbox" aria-label="Exportierte Helden">${kaputte(true)}${zeilen(sorte('helden').sort((a, b) => a.datei.localeCompare(b.datei, 'de', { sensitivity: 'base' })))}</ul><div class="fuss"><button class="link" data-tu="k:stand">Zu den Spielständen</button></div></div>`;
  const keinHeld = () =>
    `<div class="foto"><img src="${THRON}" alt=""></div><div class="modtext"><h1>Exportierte Helden</h1><p class="t">Einen exportierten Helden kannst du in ein neues Spiel mitnehmen. In Sacred steht das im Optionsmenü unter „Exportieren“.</p></div>`;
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
      : `<p class="nix leise">${staende().length ? 'Such dir links einen Spielstand aus.' : kaputt(false).length ? 'Hol links eine frühere Fassung zurück, dann geht es hier weiter.' : 'Links steht noch kein Spielstand.'}</p>`;
  R.helden = () =>
    hierda()
      ? rechtsheld()
      : sorte('helden').length
        ? '<p class="nix leise">Such dir links einen Helden aus.</p>'
        : `<h2>Noch kein Held exportiert</h2><p style="margin:.6rem 0 1rem">Hier änderst du nur exportierte Helden. Die aus deinen Spielständen findest du im Kapitel Spielstand.</p><div><button class="stempel" data-tu="k:stand">Zu den Spielständen</button></div>${
            staende().length
              ? `<h3 style="margin-top:1.6rem">Deine Spielstände</h3><ul class="liste rolle">${staende()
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
    return `<div class="uebersicht ${v.bild ? '' : 'ohnebild'}">${v.bild ? `<img src="${v.bild}" alt="">` : '<span></span>'}<ul class="daten"><li><span>Klasse</span><b>${esc(s.h.klasse)}</b></li><li><span>Gespeichert</span><b>${datum(v.zeit)}</b></li>${v.spielzeit ? `<li><span>Im Spiel</span><b>${esc(v.spielzeit)}</b></li>` : ''}<li><span>Datei</span><b>${esc(v.datei)}</b></li>${s.j.held ? '' : `<li><span>Laufende Quests</span><b class="zahl">${n === null ? '…' : n}</b></li>`}</ul></div>
      <ul class="werte breit" style="margin-top:.7rem">${zeile('Stufe', 'st', s.st)}${zeile('Gold', 'gold', s.gold)}</ul><div style="margin-top:.3rem">${tatb('t:dinge', 'Held bearbeiten', 'Ausrüstung, ganze Sets, Werte und Fertigkeiten.')}${s.j.held ? '<p class="leise" style="margin-top:.8rem">Was du hier änderst, gilt, sobald du den Helden in ein neues Spiel importierst. In Spielständen, in denen er schon steckt, ändert sich nichts.</p>' : tatb('wz:quests', 'Quest-Doktor', 'Sagt, warum eine Quest hängt, und repariert sie.') + tatb('wz:chronik', 'Heldenchronik', 'Die Geschichte dieses Helden zum Nachlesen.')}</div>
      <div class="ktun" style="padding:0;gap:.5rem .8rem">${LAGE.laeuft || s.j.held ? '' : '<button class="link" data-tu="start:direkt">Direkt hier weiterspielen</button>'}${s.j.held ? '' : '<button class="link" data-tu="standkopie">Kopie anlegen</button>'}<button class="link" data-tu="standweg">Löschen</button></div>${speichern()}`;
  };
  E.ort = () => {
    const s = S(),
      da = p => s.ort && s.ort[0] === p.wx && s.ort[1] === p.wy,
      p = PORTAL.find(da);
    return `<div class="zeil"><h3>${p ? 'Du landest hier: ' + p.n : 'Wohin soll dein Held?'}</h3>${s.ort ? '<button class="link" data-tu="ort:-1">Doch nicht</button>' : ''}</div><div id="karte" class="orte">${PORTAL.map((p, i) => ortspunkt(p, 'ort:' + i, da(p))).join('')}</div>${speichern(offen() ? '' : `<span class="leise" style="max-width:22rem">${imLauf() ? 'Klick einen Ort an, dann „Ins Spiel“.' : 'Dein Held steht dort, wenn du den Spielstand das nächste Mal lädst.'}</span>`)}`;
  };
  Object.assign(TU, {
    frueher: async f => {
      const l = await arbeite('Sicherungen werden gelesen …', () => ruf('sicherungen'));
      if (!l) return;
      const art = (LAGE.spielart || {}).id,
        hat = x =>
          x.staende.find(
            y => y.datei.toLowerCase() === f.toLowerCase() && y.held && y.stufe > 0 && (!art || !y.art || y.art === art),
          ),
        s = l.find(x => !x.fremd && hat(x)) || l.find(hat);
      if (!s) return sag(`Von ${f} gibt es keine lesbare Sicherung.`, true);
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
          'Neu holen?',
          'Deine Änderungen an der laufenden Partie sind noch nicht im Spiel. Sie gehen dann verloren.',
          'Neu holen',
        ))
      )
        return;
      return arbeite('Sacred speichert deine Partie …', async () => {
        const w = await gang('laufendholen');
        if (!w) return;
        LAGE.staende = w.staende;
        delete HE[LAUF];
        Z.geholt = w.zeit;
        await waehle(LAUF);
        sag('Da ist sie. Ändere, was du willst, und klick auf „Ins Spiel“.');
      });
    },
    standkopie: () =>
      arbeite('Einen Moment …', async () => {
        const w = await ruf('standkopie', { datei: Z.datei });
        LAGE.staende = w.staende;
        await waehle(w.datei);
        sag(`Kopiert nach ${w.datei}.`);
      }),
    standweg: async () => {
      const f = Z.datei;
      if (LAGE.laeuft) {
        sag('Beende zuerst Sacred, dann kannst du Spielstände löschen.', true);
        return;
      }
      if (
        !(await frage(
          stand().held ? 'Exportierten Helden löschen?' : 'Spielstand löschen?',
          `${f} von ${S().h.name} verschwindet aus dem Spiel. Vorher lege ich eine Sicherung an, aus der du ihn zurückholen kannst.`,
          'Löschen',
        ))
      )
        return;
      await arbeite('Einen Moment …', async () => {
        LAGE.staende = await ruf('standweg', { datei: f });
        delete HE[f];
        const n = ((HREITER[Z.k] ? sorte(Z.k) : lesbar())[0] || {}).datei;
        Z.datei = null;
        if (n) await waehle(n);
        else {
          heldAuf();
          male();
        }
        sag('Gelöscht. Unter Hilfe kannst du ihn zurückholen.');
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
    return `<div class="foto"><img src="${THRON}" alt=""></div><div class="status"><h1>Einstellungen</h1><ul><li><span>Spielordner</span><b class="pfad">${esc(LAGE.spiel || 'nicht gefunden')}</b></li><li><span>Sacred</span><b>${esc(LAGE.version || '?')}, ${esc(LAGE.sprache || '')}</b></li><li><span>SacredBild</span><b>${esc(bildstand())}</b></li><li><span>Sacred Gear</span><b>${esc(LAGE.gear || 'nicht eingebaut')}</b></li><li><span>Dieses Programm</span><b>${esc(e.fassung || '')}</b></li></ul><div class="ktun" style="padding:0"><button class="stempel klein" data-tu="ordner">Anderen Ordner wählen</button><button class="link" data-tu="oeffnen:spiel">Öffnen</button><button class="link" data-tu="oeffnen:sicherungen">Sicherungen</button></div></div>`;
  };
  R.einst = () => {
    const e = LAGE.einst;
    if (!e) return '<p class="nix leise">Einen Moment …</p>';
    return `<ul class="liste rolle" id="einstliste"><li class="gruppe"><h2>Updates</h2></li>${an('beimstart', 'Beim Programmstart nach Updates suchen', 'Für dieses Buch, deine Mods, SacredBild, Sacred Gear und Sacra Ancaria.')}${an('gleichan', 'Neue Mods gleich einschalten', 'Sonst kommen sie ausgeschaltet dazu.')}<li class="einstz"><div><h3>Jetzt nachsehen</h3><p>${gesucht === null ? 'Sieht sofort nach.' : gesucht ? esc(gesucht) : LAGE.buchneu || LAGE.neueMods || neueSacra() ? 'Es gibt etwas Neues:' : 'Alles ist aktuell.'}</p></div><button class="stempel klein" data-tu="einstsuchen">Suchen</button></li>${LAGE.buchneu ? `<li class="einstz"><div><h3>Heldenbuch ${esc(LAGE.buchneu)}</h3><p>Du hast ${esc(e.fassung)}.</p></div><button class="stempel klein" data-tu="buchneu">Ansehen</button></li>` : ''}${LAGE.neueMods ? `<li class="einstz"><div><h3>${LAGE.neueMods === 1 ? 'Ein Mod' : LAGE.neueMods + ' Mods'}</h3><p>${LAGE.neueMods === 1 ? 'Eine neue Fassung ist da.' : 'Neue Fassungen sind da.'}</p></div><button class="stempel klein" data-tu="wz:mods:neu">Ansehen</button></li>` : ''}${neueSacra() ? `<li class="einstz"><div><h3>Sacra Ancaria ${esc(neueSacra())}</h3><p>Du hast ${esc(LAGE.grafik.sacraVersion)}.</p></div><button class="stempel klein" data-tu="zusacra">Ansehen</button></li>` : ''}
      <li class="gruppe"><h2>Beim Spielen</h2></li>${an('sichern', 'Vor jedem Spielen Spielstände sichern', 'Zurückholen kannst du sie unter Hilfe.')}${an('vorsorge', 'Bekannte Probleme selbst beheben', 'Knapper Speicher und fehlender Mauszeiger, gleich vor dem Start.')}${an('film', 'Vorspann überspringen', 'Sacred kommt schneller ins Hauptmenü.')}<li class="einstz"><div><h3>Wenn Sacred läuft</h3><p>Was dieses Fenster dann macht.</p></div><select id="nachstart" aria-label="Wenn Sacred läuft">${[
        ['offen', 'Offen bleiben'],
        ['klein', 'Verkleinern'],
        ['zu', 'Schließen'],
      ]
        .map(([k, n]) => `<option value="${k}" ${e.nachstart === k ? 'selected' : ''}>${n}</option>`)
        .join('')}</select></li>
      <li class="gruppe"><h2>Technik</h2></li>${e.vierGb === null ? '' : an('vierGb', 'Sacred darf 4 GB Speicher nutzen', 'Ohne das sind es nur 2 GB, mit Sacra Ancaria ist das zu wenig.')}${e.zeiger === null ? '' : an('zeiger', 'Mauszeiger vom Spiel malen lassen', 'Schalte das nur aus, wenn der Zeiger ruckelt.')}${an('blaettern', 'Seiten umblättern', 'Aus: Die Seiten wechseln sofort.')}${an('freibuch', 'Nur das Buch zeigen, ohne Fenster', 'Aus: normales Fenster mit Rahmen. Gilt ab dem nächsten Start.')}</ul>`;
  };
  const setzen = (feld, wert) =>
    arbeite('Einen Moment …', async () => {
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
      if (ungesp().length) return sag('Speichere erst deine Änderungen, danach geht es weiter.', true);
      return arbeite('Einen Moment …', () => gang('buchneu'));
    },
    zusacra: () =>
      arbeite('Einen Moment …', async () => {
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
      arbeite('Ich sehe nach …', async () => {
        const w = await modwacht({ jetzt: true });
        gesucht = (w && w.warum) || '';
        rechts();
        sag(
          (w && w.satz) ||
            (gesucht
              ? 'Ich konnte nicht überall nachsehen.'
              : LAGE.buchneu || LAGE.neueMods || neueSacra()
                ? 'Es gibt etwas Neues.'
                : 'Alles ist aktuell.'),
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
        'Danke an',
        '',
        '<p class="t">In diesem Buch steckt die Arbeit von vielen anderen. Ohne sie gäbe es keine Mods für Sacred, kein scharfes Bild und kein Armalion.</p><p class="t">Rechts stehen sie alle. Ein Klick öffnet ihre Seite in deinem Browser.</p>',
      ),
    rechts: () =>
      `${wkopf('Wer dahinter steckt')}<ul class="liste rolle" id="wliste" style="margin-top:.5rem">${l.map(g => `<li class="gruppe"><h2>${esc(g.n)}</h2></li>${g.l.map(x => `<li class="einstz"><div><h3>${esc(x.n)} <small>${esc(x.von)}</small></h3><p>${esc(x.t)}</p></div>${netzknopf(x.s, 'webseite:' + x.id)}</li>`).join('')}`).join('')}</ul>`,
  };
}
