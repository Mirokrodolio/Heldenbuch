'use strict';
const Codes = (() => {
  const ART = [
    ['bau', /ANCMOD\s*\d/i],
    ['mods', /ANC1-/],
    ['einladung', /(^|[^0-9A-Z-])[0-9A-Z]{4}(-[0-9A-Z]{4}){3,5}(?![0-9A-Z-])/i],
  ];
  const art = t => (ART.find(([, r]) => r.test(t || '')) || [''])[0];
  const oeffne = async d => {
    const r = await arbeite('One moment …', () => gang('codelesen', d));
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
    if (!x) return '<div class="cteil" id="cteil"><h3>Send as text</h3><p class="leise">One moment …</p></div>';
    if (!x.geht) return `<div class="cteil" id="cteil"><h3>Send as text</h3><p>${esc(x.warum)}</p></div>`;
    const wer = x.fremd
        ? `<p class="leise">${x.anders ? esc(x.von ? `You changed a mod by ${x.von}. When you send it, it carries your name, followed by: based on an idea by ${x.von}.` : 'You changed a mod you received. When you send it, it carries your name.') + ` ${x.ich ? `Your name: ${esc(x.ich)}` : ''} <button class="link klein" data-tu="cname">${x.ich ? 'Change' : 'Enter a name'}</button>` : esc(x.von ? `The mod is by ${x.von}. You changed nothing, so it still says ${x.von}.` : 'Somebody sent you this mod. It does not say who built it.')}</p>`
        : '',
      mit = x.dabei.length ? `<p class="leise">Your own item comes along: ${x.dabei.map(esc).join(', ')}</p>` : '';
    return `<div class="cteil" id="cteil"><h3>Send as text</h3><p>${x.passt ? 'Copy, paste into Discord, done. Whoever gets the text pastes it into Ancaria and has your mod.' : 'This mod is too big for a single message. Use the small file: drag it into Discord. Whoever gets it drags it into Ancaria.'}</p>${wer}${mit}<div class="ktun"><button class="stempel" data-tu="${x.passt ? 'ckopier' : 'cdatei'}">${x.passt ? 'Copy as text' : 'Make a small file'}</button>${x.passt ? '<button class="link klein" data-tu="cdatei">Use a small file instead</button>' : ''}<span class="leise claenge">${nf.format(x.laenge)} characters${x.passt ? ', fits into one message' : ', one message holds 2,000'}</span></div></div>`;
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
    arbeite('One moment …', async () => {
      const o = await W.baukasten.vorteil();
      if (!o) return;
      const r = await gang('codemachen', { ordner: o, datei });
      if (!r) return;
      await W.baukasten.nachteil(r.werte);
      wneu();
      sag(
        r.datei
          ? `“${r.datei}” is in the folder that is opening now. Drag the file into Discord.`
          : 'Copied. Now paste the text into Discord.',
      );
    });
  Object.assign(WTU, {
    ckopier: () => mache(false),
    cdatei: () => mache(true),
    cname: async () => {
      const a = await wahl({
        titel: 'What is your name here?',
        text: 'The name is shown with mods you send. It may also stay empty.',
        knoepfe: ['Cancel', 'Save'],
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
      [v.von ? `by ${v.von}` : 'sent without a name', v.ideen && `based on an idea by ${v.ideen}`].filter(Boolean).join(', ');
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
        leer: 'This is only the preview.',
        titel: v.n,
      });
    });
    return Baukarte.html(l1());
  };
  const l1 = () => esc(new Set(v.marken.map(m => m.wo)).size === 1 ? v.marken[0].wo : `${v.marken.length} places`);
  const stuecke = () =>
    `<ul class="liste rolle cstuecke" id="wlinks">${v.teile.map(t => `<li><span class="sbild">${D(+t.ding) ? bild(D(+t.ding)) : ''}</span><div><h3>${esc(t.n)}</h3><p>${[t.stueck && `Usable from level ${t.stueck.ab}`, ...t.boni.map(esc)].filter(Boolean).join(', ')}</p></div></li>`).join('')}</ul>`;
  const schonsatz = x =>
    x.eigen
      ? `You built “${x.n}” yourself.`
      : x.anders
        ? `You already have “${x.n}”, and you changed something in it yourself.`
        : x.gleich
          ? `You already have “${x.n}”, exactly like this. There is nothing to do.`
          : `You already have “${x.n}” in a different version.`;
  const einbauen = async spielen => {
    let ordner = null,
      r = null;
    if (v.schon.length) {
      const x = v.schon[0],
        a = await wahl({
          titel: 'You already have this one',
          text: `${schonsatz(x)} ${x.eigen || x.anders ? '“Update” replaces it, and your changes are gone then.' : '“Update” replaces it.'} “Install next to it” keeps it and adds a second one.`,
          knoepfe: ['Cancel', 'Install next to it', 'Update'],
        });
      if (!a.knopf) return;
      if (a.knopf === 2) ordner = x.ordner;
    }
    await arbeite('One moment …', async () => {
      r = await gang('codeeinbauen', { nr: v.nr, ordner });
      if (!r) return;
      fertig = r;
      await lageNeu();
      neuMods(LAGE.mods);
    });
    if (!r) return;
    blaettern(true, wneu);
    if (spielen && !LAGE.laeuft && !hindernis()) await los();
    else sag(`“${r.n}” is installed.`);
  };
  const los = () =>
    arbeite('Backing up your saves, Sacred is starting …', async () => {
      const da = await starten({ weise: 'jetzt', stand: -1, quests: [] });
      if (!da) return;
      neuMods(da);
      LAGE.laeuft = true;
      wneu();
      sag('Sacred is starting. Load your hero there.');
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
            'Paste code',
            '',
            '<p class="t">Did somebody send you a message with a code? I can tell what is in it:</p><ul class="merk gross"><li>a mod somebody built, for example a quest or a boss</li><li>a mod list, so that you both have the same mods</li><li>an invitation to play together</li></ul>',
          )
        : `<div class="modtext cvor"><h1>${esc(v.n)}</h1><p class="cwer"><b>${esc(satz1(v.was))}</b>, ${esc(vonwem())}</p>${v.teile.length && !v.marken.length ? stuecke() : v.marken.length ? karte() : `<div class="cbild">${v.schau ? Bauschau.bild({ w: v.schau.w, v: { id: v.v, felder: [] }, schau: { namen: v.schau.namen } }) : '<img src="bilder/bau_quest.webp" alt="">'}</div>`}</div>`,
    rechts: () => {
      if (!v)
        return `${wkopf('Paste here')}${ablage ? '<div class="ergebnis cbereit"><p>You have just copied a code.</p><button class="stempel" data-tu="cein">View</button></div>' : '<p>Copy the whole message you got. Then click “Paste”.</p><div class="ktun"><button class="stempel" data-tu="cein">Paste</button></div>'}<h3 class="abschnitt">Or by hand</h3><textarea class="suche ctext" id="ctext" data-we="ctext" rows="5" spellcheck="false" placeholder="Message with the code" aria-label="Message with the code">${esc(text)}</textarea><div class="ktun"><button class="link" data-tu="clies">View</button><button class="link" data-tu="cwaehl">Select a file</button></div><p class="leise cunten">You always see first what is inside. Nothing is installed until you say so.</p>`;
      const h = hindernis(),
        liste = l => `<ul class="merk gross">${l.map(t => `<li>${esc(t)}</li>`).join('')}</ul>`;
      if (fertig)
        return `${wkopf('Installed')}<p class="egross">“${esc(fertig.n)}” is now among your mods.</p>${h || `<p class="lagesatz"><span class="lampe ${LAGE.laeuft ? 'achtung' : fertig.stand.s}"></span>${LAGE.laeuft ? 'Sacred is running. Press F11 there and switch the mod on.' : fertig.stand.s === 'gut' ? 'The mod is switched on. It will be there the next time you play.' : esc(fertig.stand.t)}</p><h3>What awaits you in the game</h3>${liste(v.tut.slice(0, 3))}${LAGE.laeuft ? '' : '<div class="elos"><button class="siegel" data-tu="cspiel">Play</button></div>'}`}<div class="tun"><button class="link" data-tu="cneu">Another code</button><button class="link" data-tu="cbau">Open in the builder</button></div>`;
      return `${wkopf('What is inside', 'cneu', 'Another code')}<div class="rolle lesen cinfo" id="wliste">${v.stark ? `<div class="ergebnis"><p><b>Good to know:</b> ${esc(v.stark)}</p></div>` : ''}<h3>What happens</h3>${liste(v.tut)}${v.gibt.length ? `<h3>${v.v === 'quest' ? 'The reward' : 'What you get'}</h3><p>${v.gibt.map(esc).join(', ')}</p>` : ''}${v.schon.length ? `<h3>You already have this one</h3><p>${esc(schonsatz(v.schon[0]))}</p>` : ''}${h || '<h3>What the mod needs</h3><p>Only Sacred Gear, and you already have that.</p>'}</div><div class="tun ctun"><span><button class="link" data-tu="cansehen">Open in the builder</button><button class="link" data-tu="cbauen">Install only</button></span><button class="siegel" data-tu="${LAGE.laeuft ? 'cbauen' : 'cbauspiel'}">${LAGE.laeuft ? 'Install' : 'Install and play'}</button></div>`;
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
    clies: () => (text.trim() ? Codes.oeffne({ text }) : sag('Paste the message with the code first.', true)),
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
        !(await frage('The builder shows everything', 'There you see the whole quest, including how it ends.', 'View anyway'))
      )
        return;
      const x = v.schon.find(q => q.gleich);
      if (x) return WTU.wz('baukasten', { projekt: x.ordner });
      await arbeite('One moment …', async () => {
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
