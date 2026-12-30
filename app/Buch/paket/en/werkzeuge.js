'use strict';
const GRUPPE_HOLEN = {
  werkstatt: 'By us',
  bequem: 'Comfort',
  spiel: 'Content',
  regeln: 'Rules',
  netz: 'Multiplayer',
  modder: 'Modders',
  sonst: 'Other',
};
const W = {},
  wz = () => Z.w && W[Z.w];
const wkopf = (t, zurueck = 'wzzu', n = 'Back') =>
  `<div class="zeil"><h2>${t}</h2><button class="link" data-tu="${zurueck}">${n}</button></div>`;
const wlinks = (bild, titel, unter, text, tun = '') =>
  `<div class="foto"><img src="${bild}" alt=""></div><div class="modtext"><h1>${titel}</h1>${unter ? `<p class="leise">${unter}</p>` : ''}${text.startsWith('<') ? text : `<p class="t">${text}</p>`}${tun ? `<div class="modtun">${tun}</div>` : ''}</div>`;
const tat = (tu, n, t, mehr = '') =>
  `<button class="liste handlung" style="flex:none;display:grid;align-items:center;border-bottom:.08rem solid var(--linie)" data-tu="${tu}"><span><b>${n}</b>${t}</span>${mehr}</button>`;
const punkt = (s, n, t) => `<li class="${s}"><i></i><div><b>${n}</b>${t ? `<p>${t}</p>` : ''}</div></li>`,
  leerseite = (t, tun = '') => `<div class="leerseite"><p>${t}</p>${tun}</div>`;
const wneu = () => {
    if (wz()) {
      links();
      rechts();
    }
  },
  anfang = () => {
    const l = $('#wliste');
    if (l) l.scrollTop = 0;
  };
const netzknopf = (s, tu, art = 'link klein') =>
  s ? `<button class="${art}" data-tu="${tu}" title="${esc(s.a)}">${esc(s.w)}</button>` : '';
const fremdzeile = (x, i) => tat('wbfremd:' + i, `${esc(x.n)} <small>${esc(x.von)}</small>`, esc(x.t));
async function hinaus(tu, d = {}) {
  try {
    const w = await ruf(tu, d);
    if (w && w.frage && (await frage('Open this page?', `Your browser will open: ${w.frage}`, 'Open')))
      await ruf(tu, { ...d, ja: true });
  } catch (e) {
    sag(e.message, true);
  }
}

async function gang(tu, d) {
  const v = await ruf(tu, d);
  if (!v || !v.gang) return v;
  const nr = v.gang,
    a = $('#arbeit');
  let s;
  a.innerHTML =
    '<div class="amt"><p></p><ol class="skplan" hidden></ol><div class="lade"><i></i></div><button class="link">Cancel</button></div>';
  const [p, plan, l, b] = a.firstChild.children;
  b.onclick = () => {
    b.hidden = true;
    ruf('gangtun', { nr, halt: true }).catch(() => {});
  };
  try {
    for (;;) {
      s = await ruf('gang', { nr });
      for (const m of s.meldungen) sag(m.text, m.schlecht);
      if (s.fertig) break;
      if (s.frage) {
        a.classList.remove('da');
        const w = await wahl(s.frage);
        await ruf('gangtun', { nr, frage: s.frage.nr, knopf: w.knopf, text: w.text });
        continue;
      }
      a.classList.add('da');
      p.textContent = s.text;
      if (s.schritte) {
        plan.hidden = false;
        plan.innerHTML = s.schritte.map(x => `<li class="${x.s}"><i></i>${esc(x.n)}</li>`).join('');
      }
      l.hidden = s.anteil < 0;
      l.firstChild.style.width = Math.max(0, s.anteil) * 100 + '%';
      if (s.fest) b.hidden = true;
      else if (!b.dataset.weg) b.hidden = false;
      await new Promise(r => setTimeout(r, 150));
    }
  } finally {
    a.classList.remove('da');
    a.textContent = '';
  }
  if (s.fehler) throw new Error(s.fehler);
  return s.fehler === '' ? undefined : s.wert;
}
async function welches() {
  if (!LAGE.eigenreborn || (M('reborn') || {}).an) return '';
  const a = await wahl({
    titel: 'What do you want to play?',
    text: 'The standalone Sacred ReBorn HD is in your game folder too.',
    liste: [
      ['Sacred Gold', 'The game as you know it.'],
      ['Sacred ReBorn HD', 'With its own exe.'],
    ],
    unten: `Both use the same saves.${sichert() ? ' I back them up first.' : ''}`,
    knoepfe: ['Cancel'],
  });
  return a.knopf ? (a.knopf === 2 ? 'reborn' : '') : null;
}
async function starten(d) {
  if (!(await Halbzurueck.fragen())) return null;
  let r = await ruf('start', d);
  if (r && (r.frage === 'startklar' || r.frage === 'startprobe')) {
    const w = await Startklar.klaeren(r);
    if (!w) return null;
    d = { ...d, ...w };
    const a = $('#arbeit');
    a.textContent = 'Sacred is starting …';
    a.classList.add('da');
    r = await ruf('start', d);
  }
  if (!r || r.frage !== 'sichern') return r;
  return (await frage('Play anyway?', `Your saves could not be backed up first.\n\n${r.text}`, 'Play anyway'))
    ? ruf('start', { ...d, ohnesichern: true })
    : null;
}
const tue = (tu, d, dann) =>
  arbeite('One moment …', async () => {
    const w = await gang(tu, d);
    if (w === undefined) return;
    if (dann) await dann(w);
    wneu();
  });
const kopiere = (text, satz) =>
  ruf('kopieren', { text })
    .then(() => sag(satz))
    .catch(e => sag(e.message, true));

let wuhr;
function wtakt() {
  clearInterval(wuhr);
  if (wz() && wz().takt)
    wuhr = setInterval(() => {
      if (!beschaeftigt && wz() && wz().takt) wz().takt();
    }, 1000);
}
const WTU = {
  webseite: id => hinaus('link', { id }),
  wz: (id, ...x) =>
    arbeite('One moment …', async () => {
      if (wz() && wz().bleibt && (await wz().bleibt())) return;
      const w = W[id];
      if (w.auf && (await w.auf(...x)) === false) return;
      blaettern(true, () => {
        if (Z.w !== id) Z.wvon = Z.w;
        Z.w = id;
        male();
        wtakt();
      });
    }),
  wzzu: async sicher => {
    if (sicher !== true && wz() && wz().bleibt && (await wz().bleibt())) return;
    const w = wz(),
      von = Z.wvon && Z.wvon !== Z.w ? Z.wvon : null;
    if (w && w.zu) w.zu();
    blaettern(false, () => {
      Z.w = von;
      Z.wvon = null;
      male();
      wtakt();
    });
  },
};
document.addEventListener('input', e => {
  const t = e.target;
  if (t.dataset.we && wz() && wz().tippt) wz().tippt(t.dataset.we, t.value, t);
});
document.addEventListener('change', e => {
  const t = e.target;
  if (t.dataset.we && wz() && wz().setzt) wz().setzt(t.dataset.we, t.type === 'checkbox' ? t.checked : t.value, t);
});

{
  let b = null,
    harmlos = false;
  const suche = async () => {
      const w = await gang('konflikte');
      if (w === undefined) return false;
      b = w;
    },
    ART = ['stopp', 'achtung', 'gut'];
  const mal = (n, eins, viele) => (n === 1 ? eins : `${n}${viele}`);
  W.konflikte = {
    auf: suche,
    links: () => {
      const ruhig = !b.schwer && !b.mittel && !b.veraltet;
      return wlinks(
        'mods/ancaria-arena.webp',
        ruhig ? 'Everything is fine' : 'What you can do',
        `${b.an} ${b.an === 1 ? 'mod is' : 'mods are'} on`,
        `<ul class="merk gross">${b.rat.map(t => `<li>${esc(t)}</li>`).join('')}</ul>`,
        `${b.vereinen ? `<button class="stempel" data-tu="ausgleich">${b.veraltet ? 'Rebuild balance mod' : 'Combine changes'}</button>` : ''}<button class="link" data-tu="konfliktneu">Check again</button>`,
      );
    },
    rechts: () => {
      const l = b.liste.filter(x => harmlos || x.g < 2),
        satz =
          [
            b.schwer && mal(b.schwer, 'They clash once', 'x they clash'),
            b.mittel && mal(b.mittel, 'once only one mod counts', 'x only one mod counts'),
          ]
            .filter(Boolean)
            .join(', ') || "Your mods do not get in each other's way";
      let von = '';
      return `${wkopf('Do your mods get along?')}<p class="leise">${satz[0].toUpperCase() + satz.slice(1)}.${b.leicht ? ` ${mal(b.leicht, 'One overlap is', ' overlaps are')} harmless.` : ''}</p>${b.leicht ? `<div class="arten" style="margin-top:.5rem">${wort('konfliktalle', 'Show harmless ones too', harmlos)}</div>` : ''}<ul class="liste rolle punkte" id="wliste">${
        l
          .map(x => {
            const k = x.bereich !== von ? `<li class="bereich"><h3>${esc((von = x.bereich))}</h3></li>` : '';
            return (
              k +
              punkt(
                ART[x.g],
                `${esc(x.was)} <small>${esc(x.kurz)}</small>`,
                x.mods
                  .map(
                    m =>
                      `${m.gilt && x.g < 2 ? '<u>counts</u> ' : ''}${esc(m.n.replace(/^Ancaria: /, ''))}: ${esc(m.w)}${m.aus && M(m.aus) ? ` <button class="link klein" data-tu="konfliktaus:${esc(m.aus)}">Turn off</button>` : ''}`,
                  )
                  .join('<br>') + `<br><em>${esc(x.folge)}</em>`,
              )
            );
          })
          .join('') || leerseite('No conflicts. Just go ahead and play.')
      }${b.hinweise.length ? `<li class="bereich"><h3>Cannot be read</h3></li>${b.hinweise.map(t => punkt('achtung', esc(t))).join('')}` : ''}</ul>`;
    },
  };
  Object.assign(WTU, {
    konfliktneu: () =>
      arbeite('One moment …', async () => {
        await suche();
        wneu();
      }),
    konfliktaus: async id => {
      const m = M(id);
      if (m && m.an) await TU.schalte(id);
      if (!M(id) || !M(id).an) await WTU.konfliktneu();
    },
    konfliktalle: () => {
      harmlos = !harmlos;
      rechts();
    },
    ausgleich: () =>
      tue('ausgleich', {}, w => {
        b = w;
        return lageNeu();
      }),
  });
}

{
  let c = null,
    h = 0,
    k = 0;
  const an = () => (c.da && c.an ? '' : c.da ? '<button class="stempel" data-tu="chronikan">Switch mod on</button>' : '');
  const held = () => c.helden[h],
    wann = ms => new Date(ms).toLocaleString('en-GB', { day: 'numeric', month: 'long', year: 'numeric' });
  W.chronik = {
    auf: async () => {
      c = await ruf('chronik');
      if (h >= c.helden.length) h = 0;
      const b = held();
      if (b) k = Math.min(k || b.kapitel.length - 1, b.kapitel.length - 1);
    },
    links: () => {
      const b = held();
      return b
        ? `<div class="modtext" style="top:3.4rem"><h1>${esc(b.titel)}</h1><p class="leise">${esc(b.klasse)}, written up to ${wann(b.stand)}</p>${c.helden.length > 1 ? `<div class="wahl" style="margin-top:.8rem"><select data-we="held" aria-label="Which hero">${c.helden.map((x, i) => `<option value="${i}" ${i === h ? 'selected' : ''}>${esc(x.held)}, ${esc(x.klasse)}</option>`).join('')}</select></div>` : ''}<ul class="liste rolle" id="wlinks" style="margin-top:.6rem">${b.kapitel.map((x, i) => `<li class="handlung ${i === k ? 'offen' : ''}" data-tu="kapitel:${i}"><span><b>${esc(x.n)}</b>${esc(x.nr)}${x.u ? ', ' + esc(x.u.replace(/ *· */g, ', ')) : ''}</span></li>`).join('')}</ul><div class="modtun" style="padding-top:.9rem"><button class="link" data-tu="chroniksichern">Save as a file</button>${an()}</div></div>`
        : wlinks(
            'mods/ancaria-chronik.webp',
            "Hero's Chronicle",
            '',
            "The mod “Hero's Chronicle” writes down what your hero goes through. Each time you save, the latest part shows up here.",
            an(),
          );
    },
    rechts: () => {
      const b = held(),
        x = b && b.kapitel[k];
      return !b
        ? wkopf('No story yet') +
            leerseite(
              !c.da
                ? "The mod “Hero's Chronicle” is not in your game yet. You can find it under “Get mods”."
                : c.an
                  ? 'Play a little and save. Then the first chapter appears here.'
                  : 'Switch the mod on, play a little and save. Then the first chapter appears here.',
            )
        : `<div class="zeil"><span class="leise">${esc(x.nr)}</span><button class="link" data-tu="wzzu">Back</button></div><h2>${esc(x.n)}</h2><div class="rolle lesen" id="wliste">${x.t.map(t => `<p>${esc(t)}</p>`).join('')}${k === b.kapitel.length - 1 && b.schluss ? `<p class="leise">${esc(b.schluss)}</p>` : ''}</div><div class="fuss">${k ? `<button class="link" data-tu="kapitel:${k - 1}">Previous chapter</button>` : '<span></span>'}${k < b.kapitel.length - 1 ? `<button class="link" data-tu="kapitel:${k + 1}">Next chapter</button>` : ''}</div>`;
    },
    setzt: (f, w) => {
      h = +w;
      k = held().kapitel.length - 1;
      wneu();
    },
  };
  Object.assign(WTU, {
    kapitel: v => {
      const vor = +v > k;
      blaettern(vor, () => {
        k = +v;
        wneu();
        $('#wliste').scrollTop = 0;
      });
    },
    chronikan: () =>
      TU.schalte('ancaria-chronik').then(async () => {
        c = await ruf('chronik');
        wneu();
      }),
    chroniksichern: () =>
      arbeite('One moment …', async () => {
        const n = await ruf('chroniksichern', { held: held().held, klasse: held().klasse });
        if (n) sag(`Saved: ${n}`);
      }),
  });
}

{
  let c = null;
  const lies = async () => {
    c = await ruf('karte');
  };
  const fehlt = () =>
    !c.mod
      ? 'The mod “Phone map” is missing. Without it nothing gets to your phone. <button class="link klein" data-tu="karteholen">Install</button>'
      : !c.modan
        ? 'The mod “Phone map” is still off. <button class="link klein" data-tu="kartemod">Switch on</button>'
        : '';
  const stand = () =>
    `<ul class="punkte">${fehlt() ? punkt('stopp', 'Like this the map stays empty', fehlt() + (LAGE.laeuft ? '<br>Close Sacred first.' : '')) : punkt(c.held ? 'gut' : 'achtung', c.held ? `Your hero: ${esc(c.held)}` : c.verbunden ? 'No hero loaded yet' : 'Waiting for the game')}${punkt(c.handys ? 'gut' : 'achtung', !c.handys ? 'No phone connected yet' : c.handys === 1 ? 'One device shows the map' : `${c.handys} devices show the map`)}</ul>`;
  W.handykarte = {
    auf: lies,
    takt: async () => {
      if (!c.an) return;
      try {
        const alt = JSON.stringify(c);
        await lies();
        if (alt !== JSON.stringify(c) && Z.w === 'handykarte') {
          const s = $('#kstand');
          if (s && c.an) s.innerHTML = stand();
          else rechts();
        }
      } catch {}
    },
    links: () =>
      wlinks(
        'bilder/karte.webp',
        'Map on your phone',
        '',
        `<p class="t">Put your phone next to the keyboard. It shows live where your hero is, plus health, portals and quests.</p><ul class="merk" style="margin-top:.8rem"><li>The first time, the Windows firewall will ask. Allow access for private networks, but only at home.</li><li>The map can only be seen in your home network. Nothing goes to the internet, and the phone cannot change anything in the game.</li>${c.vpn ? '<li style="color:var(--siegel)">A VPN is running on this PC. If your phone cannot find the map, switch the VPN off for a moment.</li>' : ''}</ul>`,
      ),
    rechts: () => {
      if (c.an)
        return `${wkopf('Scan with your phone')}<svg class="qr" viewBox="0 0 ${c.qr.n} ${c.qr.n}" role="img" aria-label="Code with the address of the map"><path d="${c.qr.p}"/></svg><p class="adr">${esc(c.adresse)}</p><div id="kstand">${stand()}</div><div class="tun"><span><button class="link" data-tu="kartekopie">Copy address</button> <button class="link" data-tu="karteansehen" style="margin-left:1.4rem">View on this PC</button></span><button class="stempel" data-tu="kartestop">Stop the map</button></div>`;
      return `${wkopf('How it works')}${c.fehler ? `<div class="ergebnis schlecht"><p>${esc(c.fehler)}</p></div>` : ''}<ol class="schritte"><li><b>Switch the mod on and play</b><p>${fehlt() || 'The mod “Phone map” is already on. Just start the game.'}</p></li><li><b>Start the map</b><p>Your phone must be on the same Wi-Fi as this PC.</p></li><li><b>Scan the code</b><p>It appears here as soon as the map is running.</p></li></ol>${c.netze.length > 1 ? `<div class="einst" style="grid-template-columns:1fr"><label>Which network<select data-we="netz" style="max-width:none">${c.netze.map(n => `<option value="${n.ip}" ${n.ip === c.netz ? 'selected' : ''}>${esc(n.n)}, ${n.ip}</option>`).join('')}</select></label></div>` : ''}<div class="tun"><span class="leise" style="max-width:21rem">${c.netze.length ? '' : 'This PC is not connected to a home network right now.'}</span><button class="siegel" data-tu="kartestart">Start</button></div>`;
    },
    setzt: (f, w) => {
      c.netz = w;
    },
  };
  Object.assign(WTU, {
    karteholen: () =>
      tue('holenein', { ids: ['ancaria-handykarte'] }, async () => {
        await lageNeu();
        const m = M('ancaria-handykarte');
        if (m && !m.an) await TU.schalte(m.i);
        await lies();
      }),
    kartestart: () =>
      arbeite('Starting the map …', async () => {
        c = await ruf('kartestart', { ip: c.netz });
        wneu();
      }),
    kartestop: () =>
      arbeite('One moment …', async () => {
        c = await ruf('kartestop');
        wneu();
      }),
    kartekopie: () => kopiere(c.adresse, 'Address copied.'),
    karteansehen: () => ruf('karteansehen').catch(e => sag(e.message, true)),
    kartemod: () =>
      TU.schalte('ancaria-handykarte').then(async () => {
        await lies();
        wneu();
      }),
  });
}

{
  let c = null,
    erg = null,
    regeln = null,
    mehr = false;
  const ART = { fehler: 'stopp', warnung: 'achtung', hinweis: 'gut', harmlos: 'gut' };
  const hilft = b => {
    const id = b.regel.id,
      w = b.werte || {},
      v = LAGE.vorsorge || {},
      m = w.mod && M(w.mod),
      d = w.dazu && M(w.dazu),
      k = (tu, n) => ({ k: `<button class="stempel klein" data-tu="${tu}">${n}</button>` });
    if (id.startsWith('speicher-')) {
      if ((v.offen || []).includes('speicher'))
        return { ...k('beheben:speicher', 'Fix now'), t: 'By default Sacred only uses 2 GB. One click and it may use 4 GB.' };
      if (v.seit && c.zeit < v.seit) return { ok: 'Already fixed: Sacred may use 4 GB now. The log is from before that.' };
      return {
        ...k('k:grafik', 'Go to graphics'),
        t: 'Sacred already uses 4 GB. If that is not enough, pick the simpler graphics or switch off mods with lots of enemies.',
      };
    }
    if (id.startsWith('absturz-') && id !== 'absturz-grafiktreiber') return k('wz:rettung', 'Find the cause');
    if (id === 'mod-braucht-aus')
      return d && d.an ? { ok: `“${esc(d.n)}” is on now.` } : d ? k('schalte:' + d.i, 'Switch on') : k('wz:mods', 'Get mods');
    if (id === 'mod-braucht-fehlt') return d ? { ok: `“${esc(d.n)}” is installed now.` } : k('wz:mods', 'Get mods');
    if (/^(gear|bild|mods)-veraltet$|^mod-braucht-gear$|^bild-ohne-gear$|^bericht-gear-fehlt$/.test(id))
      return LAGE.neueMods || id !== 'mods-veraltet'
        ? { ...k('wz:mods', 'Update'), t: '' }
        : { ok: 'Everything is up to date now.' };
    if (/^modliste-(kaputt|unlesbar)$/.test(id))
      return LAGE.modkaputt ? { ...k('modretten', 'Repair'), t: '' } : { ok: 'The list is fine again.' };
    if (id === 'overlay-doppelte-datei') return k('wz:konflikte', 'View');
    if (/^mod-(doppelt|nicht-gefunden)$/.test(id)) return k('oeffnen:mods', 'Open folder');
    if (id === 'keine-mods') return k('k:mods', 'Go to the mods');
    if (/^(d3d12-ausfall|nvrhi-wechsel|d3d9-|ddraw-|absturz-grafiktreiber)/.test(id)) return k('k:grafik', 'Go to graphics');
    if (/^(mod-|overlay-)/.test(id) && m) return m.an ? k('schalte:' + m.i, 'Switch mod off') : { ok: 'The mod is off now.' };
    return {};
  };
  W.hilfe = {
    auf: async () => {
      regeln = regeln || (await fetch('regeln.json').then(r => r.json()));
      c = await ruf('protokolle');
      erg = c.dateien.length ? Sprechstunde.auswerten(c.dateien, regeln) : null;
    },
    links: () =>
      wlinks(
        EISBILD,
        'Report for helpers',
        '',
        `<p class="t">For someone who wants to help you. The report is saved as a ZIP on your desktop, nothing is sent.</p><ul class="merk" style="margin-top:.7rem"><li>What goes in: ${esc([...c.inhalt, 'an overview'].join(', '))}.</li><li>What stays out: CD keys, settings.cfg and your saves. Your Windows name is replaced.</li></ul>`,
        '<button class="stempel" data-tu="berichtpacken">Pack report</button><button class="link" data-tu="oeffnen:spiel">Game folder</button><button class="link" data-tu="oeffnen:mods">Mods folder</button>',
      ),
    rechts: () => {
      if (!erg)
        return (
          wkopf('What happened?') +
          leerseite('There is no log yet. Start Sacred once with SacredBild, then you can read here what I noticed.')
        );
      const l = erg.befunde.filter(b => b.regel.stufe !== 'harmlos'),
        n = erg.befunde.length - l.length,
        z = b => {
          const x = Sprechstunde.texte(b, 'en', erg.geheim),
            h = hilft(b),
            rat = h.ok || h.t !== undefined ? [h.ok || h.t].filter(Boolean) : x.tun.map(esc);
          return `<li class="${h.ok ? 'gut' : ART[b.regel.stufe]} ${h.k ? 'mitknopf' : ''}"><i></i><div><b>${esc(x.titel)}${b.nurFrueher ? ' <small>earlier only</small>' : ''}</b><p>${esc(x.was)}${rat.length ? '<br>' + rat.map(t => '<em>' + t + '</em>').join('<br>') : ''}</p></div>${h.k || ''}</li>`;
        },
        schlimm = l.filter(b => !hilft(b).ok);
      return `${wkopf('What happened?')}<p class="leise">I have read the log${c.zeit ? ` from ${datum(c.zeit)}` : ''}. ${schlimm.some(b => b.regel.stufe === 'fehler') ? 'This is what I noticed:' : schlimm.length ? 'Nothing bad, only this:' : l.length ? 'All of it is already sorted out.' : 'I noticed nothing unusual.'}</p><ul class="liste rolle punkte" id="wliste" style="margin-top:.5rem">${l.map(z).join('') || leerseite('Sacred last ran without errors.')}${
        mehr
          ? erg.befunde
              .filter(b => b.regel.stufe === 'harmlos')
              .map(z)
              .join('')
          : ''
      }</ul><div class="fuss">${n ? `<button class="link" data-tu="hilfemehr">${mehr ? 'Hide harmless ones' : n === 1 ? 'Show one harmless message' : `Show ${n} harmless messages`}</button>` : '<span></span>'}<button class="link" data-tu="kurzbericht">Copy short version</button></div>`;
    },
  };
  Object.assign(WTU, {
    hilfemehr: () => {
      mehr = !mehr;
      rechts();
    },
    kurzbericht: () => kopiere(Sprechstunde.kurzbericht(erg, regeln, 'en'), 'Copied. Press Ctrl+V to paste it into a message.'),
    berichtpacken: () =>
      tue('bericht', {}, async w => {
        if (
          await frage(
            'The report is on your desktop',
            `${w.name}\n\nTake a quick look inside before you send it.`,
            'View',
            'Done',
          )
        )
          await ruf('berichtauf', { pfad: w.pfad });
      }),
  });
}
