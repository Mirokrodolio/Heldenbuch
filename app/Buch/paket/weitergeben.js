'use strict';
const Codes = (() => {
  const ART = [
    ['bau', /ANCMOD\s*\d/i],
    ['mods', /ANC1-/],
    ['einladung', /(^|[^0-9A-Z-])[0-9A-Z]{4}(-[0-9A-Z]{4}){3,5}(?![0-9A-Z-])/i],
  ];
  const art = t => (ART.find(([, r]) => r.test(t || '')) || [''])[0];
  const oeffne = async d => {
    const r = await arbeite('Einen Moment …', () => gang('codelesen', d));
    if (!r) return false;
    if (r.art === 'mods') await WTU.wz('weisen', 'code', r.text);
    else if (r.art === 'einladung' || r.art === 'antwort') await WTU.wz('einladen', r);
    else if (r.art === 'link') {
      await WTU.wz('mods', 'eigene');
      await W.mods.faellt(r.text);
    } else await W.erhalten.zeige(r);
    return true;
  };
  const fremd = (t, hier) => {
    const a = art(t);
    if (!a || a === hier) return false;
    oeffne({ text: t });
    return true;
  };
  return { art, oeffne, fremd };
})();

const Weitergeben = (() => {
  let x = null,
    fuer = null;
  const kopf = () => {
    if (!x) return '<div class="cteil" id="cteil"><h3>Als Text verschicken</h3><p class="leise">Einen Moment …</p></div>';
    if (!x.geht) return `<div class="cteil" id="cteil"><h3>Als Text verschicken</h3><p>${esc(x.warum)}</p></div>`;
    const wer = x.fremd
        ? `<p class="leise">${x.anders ? esc(x.von ? `Du hast einen Mod von ${x.von} geändert. Beim Verschicken steht dein Name dabei, und dahinter: nach einer Idee von ${x.von}.` : 'Du hast einen erhaltenen Mod geändert. Beim Verschicken steht dein Name dabei.') + ` ${x.ich ? `Dein Name: ${esc(x.ich)}` : ''} <button class="link klein" data-tu="cname">${x.ich ? 'Ändern' : 'Name eintragen'}</button>` : esc(x.von ? `Der Mod ist von ${x.von}. Du hast nichts daran geändert, darum steht weiter ${x.von} dabei.` : 'Den Mod hat dir jemand geschickt. Wer ihn gebaut hat, steht nicht dabei.')}</p>`
        : '',
      mit = x.dabei.length ? `<p class="leise">Dein eigener Gegenstand kommt mit: ${x.dabei.map(esc).join(', ')}</p>` : '';
    return `<div class="cteil" id="cteil"><h3>Als Text verschicken</h3><p>${x.passt ? 'Kopieren, in Discord einfügen, fertig. Wer den Text bekommt, fügt ihn in Ancaria ein und hat deinen Mod.' : 'Für eine einzige Nachricht ist dieser Mod zu groß. Nimm die kleine Datei: Zieh sie in Discord. Wer sie bekommt, zieht sie in Ancaria hinein.'}</p>${wer}${mit}<div class="ktun"><button class="stempel" data-tu="${x.passt ? 'ckopier' : 'cdatei'}">${x.passt ? 'Als Text kopieren' : 'Kleine Datei machen'}</button>${x.passt ? '<button class="link klein" data-tu="cdatei">Lieber als kleine Datei</button>' : ''}<span class="leise claenge">${nf.format(x.laenge)} Zeichen${x.passt ? ', passt in eine Nachricht' : ', in eine Nachricht passen 2.000'}</span></div></div>`;
  };
  const lade = async ordner => {
    fuer = ordner;
    x = null;
    const r = await leise('codeschau', { ordner }).catch(e => ({ geht: false, warum: e.message }));
    if (fuer !== ordner) return;
    x = r;
    const e = $('#cteil');
    if (e) e.outerHTML = kopf();
  };
  const html = ordner => {
    queueMicrotask(() => lade(ordner));
    return kopf();
  };
  const mache = datei =>
    arbeite('Einen Moment …', async () => {
      const o = await W.baukasten.vorteil();
      if (!o) return;
      const r = await gang('codemachen', { ordner: o, datei });
      if (!r) return;
      await W.baukasten.nachteil(r.werte);
      wneu();
      sag(
        r.datei
          ? `„${r.datei}“ liegt in dem Ordner, der gerade aufgeht. Zieh die Datei in Discord.`
          : 'Kopiert. Füg den Text jetzt in Discord ein.',
      );
    });
  Object.assign(WTU, {
    ckopier: () => mache(false),
    cdatei: () => mache(true),
    cname: async () => {
      const a = await wahl({
        titel: 'Wie heißt du hier?',
        text: 'Der Name steht bei Mods, die du verschickst. Er darf auch leer bleiben.',
        knoepfe: ['Abbrechen', 'Merken'],
        eingabe: x.ich || '',
        lang: 30,
      });
      if (a.knopf === 1)
        arbeite('', async () => {
          await ruf('codename', { name: a.text });
          await lade(fuer);
        });
    },
  });
  return { html };
})();

{
  let v = null,
    text = '',
    ablage = false,
    fertig = null;
  const satz1 = s => (s ? s[0].toUpperCase() + s.slice(1) : s),
    vonwem = () =>
      [v.von ? 'von ' + v.von : 'ohne Namen verschickt', v.ideen && 'nach einer Idee von ' + v.ideen].filter(Boolean).join(', ');
  const hindernis = () => {
    if (!LAGE.spiel) return ohneSpiel();
    const a = modsaus(true);
    return a
      ? `<div class="ergebnis schlecht"><p><b>${a[0]}.</b> ${a[1]}</p><div class="ktun"><button class="stempel klein" data-tu="${a[2][0]}">${a[2][1]}</button></div></div>`
      : '';
  };
  const karte = () => {
    queueMicrotask(() => {
      if (Z.w !== 'erhalten' || !v) return;
      const l = v.marken;
      Baukarte.an({
        feld: 'c:' + v.nr,
        marken: l.map((m, i) => ({
          ort: m.ort,
          n: m.n,
          bild: m.k ? kbild(m.k) : '',
          z: m.k ? '' : i + 1,
          an: l.length === 1,
          tu: '',
        })),
        nimm: null,
        dazu: false,
        start: l[0].ort,
        satz: '',
        leer: 'Das ist nur die Vorschau.',
        titel: v.n,
      });
    });
    return Baukarte.html(l1());
  };
  const l1 = () => esc(new Set(v.marken.map(m => m.wo)).size === 1 ? v.marken[0].wo : `${v.marken.length} Orte`);
  const stuecke = () =>
    `<ul class="liste rolle cstuecke" id="wlinks">${v.teile.map(t => `<li><span class="sbild">${D(+t.ding) ? bild(D(+t.ding)) : ''}</span><div><h3>${esc(t.n)}</h3><p>${[t.stueck && `Zu tragen ab Stufe ${t.stueck.ab}`, ...t.boni.map(esc)].filter(Boolean).join(', ')}</p></div></li>`).join('')}</ul>`;
  const schonsatz = x =>
    x.eigen
      ? `„${x.n}“ hast du selbst gebaut.`
      : x.anders
        ? `„${x.n}“ ist schon bei dir, und du hast selbst etwas daran geändert.`
        : x.gleich
          ? `„${x.n}“ ist schon genau so bei dir. Du musst nichts tun.`
          : `„${x.n}“ ist schon bei dir, in einer anderen Fassung.`;
  const einbauen = async spielen => {
    let ordner = null,
      r = null;
    if (v.schon.length) {
      const x = v.schon[0],
        a = await wahl({
          titel: 'Den hast du schon',
          text: `${schonsatz(x)} ${x.eigen || x.anders ? '„Erneuern“ ersetzt ihn, deine Änderungen sind dann weg.' : '„Erneuern“ ersetzt ihn.'} „Daneben einbauen“ lässt ihn da und macht einen zweiten.`,
          knoepfe: ['Abbrechen', 'Daneben einbauen', 'Erneuern'],
        });
      if (!a.knopf) return;
      if (a.knopf === 2) ordner = x.ordner;
    }
    await arbeite('Einen Moment …', async () => {
      r = await gang('codeeinbauen', { nr: v.nr, ordner });
      if (!r) return;
      fertig = r;
      await lageNeu();
      neuMods(LAGE.mods);
    });
    if (!r) return;
    blaettern(true, wneu);
    if (spielen && !LAGE.laeuft && !hindernis()) await los();
    else sag(`„${r.n}“ ist eingebaut.`);
  };
  const los = () =>
    arbeite('Spielstände werden gesichert, Sacred startet …', async () => {
      const da = await starten({ weise: 'jetzt', stand: -1, quests: [] });
      if (!da) return;
      neuMods(da);
      LAGE.laeuft = true;
      wneu();
      sag('Sacred startet. Lade dort deinen Helden.');
    });

  W.erhalten = {
    auf: async () => {
      v = null;
      fertig = null;
      text = '';
      ablage = await ruf('codeablage').catch(() => false);
    },
    zeige: async r => {
      v = r;
      fertig = null;
      Baukarte.zu();
      Baukarte.vergiss();
      if (Z.w === 'erhalten') return blaettern(true, wneu);
      blaettern(true, () => {
        Z.wvon = Z.w;
        Z.w = 'erhalten';
        male();
        wtakt();
      });
    },
    links: () =>
      !v
        ? wlinks(
            'bilder/bau_quest.webp',
            'Code einfügen',
            '',
            '<p class="t">Jemand hat dir eine Nachricht mit einem Code geschickt? Ich erkenne selbst, was darin steckt:</p><ul class="merk gross"><li>einen selbst gebauten Mod, zum Beispiel eine Quest oder einen Boss</li><li>eine Mod-Liste, damit ihr dieselben Mods habt</li><li>eine Einladung zum Zusammenspielen</li></ul>',
          )
        : `<div class="modtext cvor"><h1>${esc(v.n)}</h1><p class="cwer"><b>${esc(satz1(v.was))}</b>, ${esc(vonwem())}</p>${v.teile.length && !v.marken.length ? stuecke() : v.marken.length ? karte() : `<div class="cbild">${v.schau ? Bauschau.bild({ w: v.schau.w, v: { id: v.v, felder: [] }, schau: { namen: v.schau.namen } }) : '<img src="bilder/bau_quest.webp" alt="">'}</div>`}</div>`,
    rechts: () => {
      if (!v)
        return `${wkopf('Hier einfügen')}${ablage ? '<div class="ergebnis cbereit"><p>Du hast gerade einen Code kopiert.</p><button class="stempel" data-tu="cein">Ansehen</button></div>' : '<p>Kopier die ganze Nachricht, die du bekommen hast. Klick dann auf „Einfügen“.</p><div class="ktun"><button class="stempel" data-tu="cein">Einfügen</button></div>'}<h3 class="abschnitt">Oder von Hand</h3><textarea class="suche ctext" id="ctext" data-we="ctext" rows="5" spellcheck="false" placeholder="Nachricht mit dem Code" aria-label="Nachricht mit dem Code">${esc(text)}</textarea><div class="ktun"><button class="link" data-tu="clies">Ansehen</button><button class="link" data-tu="cwaehl">Datei auswählen</button></div><p class="leise cunten">Du siehst immer zuerst, was drin ist. Eingebaut wird erst, wenn du es sagst.</p>`;
      const h = hindernis(),
        liste = l => `<ul class="merk gross">${l.map(t => `<li>${esc(t)}</li>`).join('')}</ul>`;
      if (fertig)
        return `${wkopf('Eingebaut')}<p class="egross">„${esc(fertig.n)}“ ist jetzt bei deinen Mods.</p>${h || `<p class="lagesatz"><span class="lampe ${LAGE.laeuft ? 'achtung' : fertig.stand.s}"></span>${LAGE.laeuft ? 'Sacred läuft gerade. Drück dort F11 und schalte den Mod ein.' : fertig.stand.s === 'gut' ? 'Der Mod ist eingeschaltet. Wenn du das nächste Mal spielst, ist er dabei.' : esc(fertig.stand.t)}</p><h3>Das wartet im Spiel</h3>${liste(v.tut.slice(0, 3))}${LAGE.laeuft ? '' : '<div class="elos"><button class="siegel" data-tu="cspiel">Spielen</button></div>'}`}<div class="tun"><button class="link" data-tu="cneu">Noch ein Code</button><button class="link" data-tu="cbau">Im Baukasten öffnen</button></div>`;
      return `${wkopf('Das steckt drin', 'cneu', 'Anderer Code')}<div class="rolle lesen cinfo" id="wliste">${v.stark ? `<div class="ergebnis"><p><b>Gut zu wissen:</b> ${esc(v.stark)}</p></div>` : ''}<h3>Was passiert</h3>${liste(v.tut)}${v.gibt.length ? `<h3>${v.v === 'quest' ? 'Das ist die Belohnung' : 'Das bekommst du'}</h3><p>${v.gibt.map(esc).join(', ')}</p>` : ''}${v.schon.length ? `<h3>Den hast du schon</h3><p>${esc(schonsatz(v.schon[0]))}</p>` : ''}${h || '<h3>Was der Mod braucht</h3><p>Nur Sacred Gear, und das hast du schon.</p>'}</div><div class="tun ctun"><span><button class="link" data-tu="cansehen">Im Baukasten öffnen</button><button class="link" data-tu="cbauen">Nur einbauen</button></span><button class="siegel" data-tu="${LAGE.laeuft ? 'cbauen' : 'cbauspiel'}">${LAGE.laeuft ? 'Einbauen' : 'Einbauen und spielen'}</button></div>`;
    },
    tippt: (f, w) => {
      if (f === 'ctext') text = w;
    },
    zu: () => {
      Baukarte.zu();
      Baukarte.vergiss();
    },
    faellt: p => Codes.oeffne({ pfad: p }),
  };
  let lage = '';
  W.erhalten.takt = () => {
    const x = [LAGE.laeuft, LAGE.modsaus, LAGE.spiel].join();
    if (v && lage && lage !== x) rechts();
    lage = x;
  };
  document.addEventListener('paste', e => {
    if (e.target.id === 'ctext')
      setTimeout(() => {
        if (Codes.art(text)) WTU.clies();
      });
  });
  Object.assign(WTU, {
    cein: async () => {
      let t;
      try {
        t = await ruf('einfuegen');
      } catch (e) {
        return sag(e.message, true);
      }
      return Codes.oeffne({ text: t });
    },
    clies: () => (text.trim() ? Codes.oeffne({ text }) : sag('Füg zuerst die Nachricht mit dem Code ein.', true)),
    cwaehl: () => Codes.oeffne({ waehlen: true }),
    cneu: () =>
      arbeite('', async () => {
        await W.erhalten.auf();
        ablage = false;
        Baukarte.zu();
        Baukarte.vergiss();
        blaettern(false, wneu);
      }),
    cbauen: () => einbauen(false),
    cbauspiel: () => einbauen(true),
    cspiel: () => los(),
    cbau: () => WTU.wz('baukasten', { projekt: fertig.ordner }),
    cansehen: async () => {
      if (
        v.v === 'quest' &&
        !(await frage('Im Baukasten steht alles', 'Dort siehst du die ganze Quest, auch wie sie ausgeht.', 'Trotzdem ansehen'))
      )
        return;
      const x = v.schon.find(q => q.gleich);
      if (x) return WTU.wz('baukasten', { projekt: x.ordner });
      await arbeite('Einen Moment …', async () => {
        const r = await gang('codeansehen', { nr: v.nr });
        if (!r || !(await W.baukasten.uebernimm(r))) return;
        blaettern(true, () => {
          Z.wvon = 'erhalten';
          Z.w = 'baukasten';
          male();
          wtakt();
        });
      });
    },
  });
}
