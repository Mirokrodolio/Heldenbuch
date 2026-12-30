'use strict';
const GRUPPE_HOLEN = {
  werkstatt: 'Von uns',
  bequem: 'Bequemer',
  spiel: 'Neues',
  regeln: 'Regeln',
  netz: 'Netzspiel',
  modder: 'Für Modder',
  sonst: 'Andere',
};
const W = {},
  wz = () => Z.w && W[Z.w];
const wkopf = (t, zurueck = 'wzzu', n = 'Zurück') =>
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
    if (w && w.frage && (await frage('Diese Seite öffnen?', `Dein Browser öffnet dann: ${w.frage}`, 'Öffnen')))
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
    '<div class="amt"><p></p><ol class="skplan" hidden></ol><div class="lade"><i></i></div><button class="link">Abbrechen</button></div>';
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
    titel: 'Was willst du spielen?',
    text: 'In deinem Spielordner liegt auch das eigenständige Sacred ReBorn HD.',
    liste: [
      ['Sacred Gold', 'Das Spiel, wie du es kennst.'],
      ['Sacred ReBorn HD', 'Mit seinem eigenen Programm.'],
    ],
    unten: 'Beide nehmen dieselben Spielstände.' + (sichert() ? ' Ich sichere sie vorher.' : ''),
    knoepfe: ['Abbrechen'],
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
    a.textContent = 'Sacred startet …';
    a.classList.add('da');
    r = await ruf('start', d);
  }
  if (!r || r.frage !== 'sichern') return r;
  return (await frage(
    'Trotzdem spielen?',
    'Deine Spielstände ließen sich vorher nicht sichern.\n\n' + r.text,
    'Trotzdem spielen',
  ))
    ? ruf('start', { ...d, ohnesichern: true })
    : null;
}
const tue = (tu, d, dann) =>
  arbeite('Einen Moment …', async () => {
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
    arbeite('Einen Moment …', async () => {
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
        ruhig ? 'Alles in Ordnung' : 'Das kannst du tun',
        `${b.an} ${b.an === 1 ? 'Mod ist' : 'Mods sind'} an`,
        `<ul class="merk gross">${b.rat.map(t => `<li>${esc(t)}</li>`).join('')}</ul>`,
        `${b.vereinen ? `<button class="stempel" data-tu="ausgleich">${b.veraltet ? 'Ausgleich neu bauen' : 'Änderungen vereinen'}</button>` : ''}<button class="link" data-tu="konfliktneu">Neu prüfen</button>`,
      );
    },
    rechts: () => {
      const l = b.liste.filter(x => harmlos || x.g < 2),
        satz =
          [
            b.schwer && mal(b.schwer, 'Einmal vertragen sie sich nicht', '-mal vertragen sie sich nicht'),
            b.mittel && mal(b.mittel, 'einmal gilt nur einer', '-mal gilt nur einer'),
          ]
            .filter(Boolean)
            .join(', ') || 'Deine Mods kommen sich nicht in die Quere';
      let von = '';
      return `${wkopf('Vertragen sich deine Mods?')}<p class="leise">${satz[0].toUpperCase() + satz.slice(1)}.${b.leicht ? ` ${mal(b.leicht, 'Eine Überschneidung ist', ' Überschneidungen sind')} harmlos.` : ''}</p>${b.leicht ? `<div class="arten" style="margin-top:.5rem">${wort('konfliktalle', 'Auch Harmloses zeigen', harmlos)}</div>` : ''}<ul class="liste rolle punkte" id="wliste">${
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
                      `${m.gilt && x.g < 2 ? '<u>gilt</u> ' : ''}${esc(m.n.replace(/^Ancaria: /, ''))}: ${esc(m.w)}${m.aus && M(m.aus) ? ` <button class="link klein" data-tu="konfliktaus:${esc(m.aus)}">Ausschalten</button>` : ''}`,
                  )
                  .join('<br>') + `<br><em>${esc(x.folge)}</em>`,
              )
            );
          })
          .join('') || leerseite('Keine Konflikte. Du kannst einfach losspielen.')
      }${b.hinweise.length ? `<li class="bereich"><h3>Nicht lesbar</h3></li>${b.hinweise.map(t => punkt('achtung', esc(t))).join('')}` : ''}</ul>`;
    },
  };
  Object.assign(WTU, {
    konfliktneu: () =>
      arbeite('Einen Moment …', async () => {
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
  const an = () => (c.da && c.an ? '' : c.da ? '<button class="stempel" data-tu="chronikan">Mod einschalten</button>' : '');
  const held = () => c.helden[h],
    wann = ms => new Date(ms).toLocaleString('de-DE', { day: 'numeric', month: 'long', year: 'numeric' });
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
        ? `<div class="modtext" style="top:3.4rem"><h1>${esc(b.titel)}</h1><p class="leise">${esc(b.klasse)}, geschrieben bis ${wann(b.stand)}</p>${c.helden.length > 1 ? `<div class="wahl" style="margin-top:.8rem"><select data-we="held" aria-label="Welcher Held">${c.helden.map((x, i) => `<option value="${i}" ${i === h ? 'selected' : ''}>${esc(x.held)}, ${esc(x.klasse)}</option>`).join('')}</select></div>` : ''}<ul class="liste rolle" id="wlinks" style="margin-top:.6rem">${b.kapitel.map((x, i) => `<li class="handlung ${i === k ? 'offen' : ''}" data-tu="kapitel:${i}"><span><b>${esc(x.n)}</b>${esc(x.nr)}${x.u ? ', ' + esc(x.u.replace(/ *· */g, ', ')) : ''}</span></li>`).join('')}</ul><div class="modtun" style="padding-top:.9rem"><button class="link" data-tu="chroniksichern">Als Datei sichern</button>${an()}</div></div>`
        : wlinks(
            'mods/ancaria-chronik.webp',
            'Heldenchronik',
            '',
            'Der Mod „Heldenchronik“ schreibt mit, was dein Held erlebt. Bei jedem Speichern kommt der neue Stand hier an.',
            an(),
          );
    },
    rechts: () => {
      const b = held(),
        x = b && b.kapitel[k];
      return !b
        ? wkopf('Noch keine Geschichte') +
            leerseite(
              !c.da
                ? 'Der Mod „Heldenchronik“ liegt noch nicht in deinem Spiel. Du findest ihn unter „Mods holen“.'
                : c.an
                  ? 'Spiel ein Stück und speichere. Dann steht hier das erste Kapitel.'
                  : 'Schalte den Mod ein, spiel ein Stück und speichere. Dann steht hier das erste Kapitel.',
            )
        : `<div class="zeil"><span class="leise">${esc(x.nr)}</span><button class="link" data-tu="wzzu">Zurück</button></div><h2>${esc(x.n)}</h2><div class="rolle lesen" id="wliste">${x.t.map(t => `<p>${esc(t)}</p>`).join('')}${k === b.kapitel.length - 1 && b.schluss ? `<p class="leise">${esc(b.schluss)}</p>` : ''}</div><div class="fuss">${k ? `<button class="link" data-tu="kapitel:${k - 1}">Voriges Kapitel</button>` : '<span></span>'}${k < b.kapitel.length - 1 ? `<button class="link" data-tu="kapitel:${k + 1}">Nächstes Kapitel</button>` : ''}</div>`;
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
      arbeite('Einen Moment …', async () => {
        const n = await ruf('chroniksichern', { held: held().held, klasse: held().klasse });
        if (n) sag('Gesichert: ' + n);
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
      ? 'Der Mod „Handykarte“ fehlt noch, ohne ihn kommt nichts aufs Handy. <button class="link klein" data-tu="karteholen">Einbauen</button>'
      : !c.modan
        ? 'Der Mod „Handykarte“ ist noch aus. <button class="link klein" data-tu="kartemod">Einschalten</button>'
        : '';
  const stand = () =>
    `<ul class="punkte">${fehlt() ? punkt('stopp', 'So bleibt die Karte leer', fehlt() + (LAGE.laeuft ? '<br>Das geht erst, wenn Sacred zu ist.' : '')) : punkt(c.held ? 'gut' : 'achtung', c.held ? 'Dein Held: ' + esc(c.held) : c.verbunden ? 'Noch kein Held geladen' : 'Warte auf das Spiel')}${punkt(c.handys ? 'gut' : 'achtung', !c.handys ? 'Noch kein Handy verbunden' : c.handys === 1 ? 'Ein Gerät zeigt die Karte' : c.handys + ' Geräte zeigen die Karte')}</ul>`;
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
        'Karte auf dem Handy',
        '',
        `<p class="t">Leg das Handy neben die Tastatur. Es zeigt live, wo dein Held ist, dazu Leben, Portale und Quests.</p><ul class="merk" style="margin-top:.8rem"><li>Beim ersten Mal fragt die Windows-Firewall. Erlaube den Zugriff für private Netzwerke, aber nur bei dir zu Hause.</li><li>Die Karte ist nur in deinem Heimnetz zu sehen. Es geht nichts ins Internet, und das Handy kann im Spiel nichts ändern.</li>${c.vpn ? '<li style="color:var(--siegel)">Auf diesem PC läuft ein VPN. Findet dein Handy die Karte nicht, schalte es kurz aus.</li>' : ''}</ul>`,
      ),
    rechts: () => {
      if (c.an)
        return `${wkopf('Halt die Handykamera drauf')}<svg class="qr" viewBox="0 0 ${c.qr.n} ${c.qr.n}" role="img" aria-label="Code mit der Adresse der Karte"><path d="${c.qr.p}"/></svg><p class="adr">${esc(c.adresse)}</p><div id="kstand">${stand()}</div><div class="tun"><span><button class="link" data-tu="kartekopie">Adresse kopieren</button> <button class="link" data-tu="karteansehen" style="margin-left:1.4rem">Am PC ansehen</button></span><button class="stempel" data-tu="kartestop">Karte beenden</button></div>`;
      return `${wkopf('So geht es')}${c.fehler ? `<div class="ergebnis schlecht"><p>${esc(c.fehler)}</p></div>` : ''}<ol class="schritte"><li><b>Mod einschalten und spielen</b><p>${fehlt() || 'Der Mod „Handykarte“ ist schon an. Starte einfach das Spiel.'}</p></li><li><b>Karte starten</b><p>Dein Handy muss im selben WLAN sein wie dieser PC.</p></li><li><b>Code abfotografieren</b><p>Er erscheint hier, sobald die Karte läuft.</p></li></ol>${c.netze.length > 1 ? `<div class="einst" style="grid-template-columns:1fr"><label>Welches Netz<select data-we="netz" style="max-width:none">${c.netze.map(n => `<option value="${n.ip}" ${n.ip === c.netz ? 'selected' : ''}>${esc(n.n)}, ${n.ip}</option>`).join('')}</select></label></div>` : ''}<div class="tun"><span class="leise" style="max-width:21rem">${c.netze.length ? '' : 'Dieser PC ist gerade mit keinem Heimnetz verbunden.'}</span><button class="siegel" data-tu="kartestart">Starten</button></div>`;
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
      arbeite('Die Karte startet …', async () => {
        c = await ruf('kartestart', { ip: c.netz });
        wneu();
      }),
    kartestop: () =>
      arbeite('Einen Moment …', async () => {
        c = await ruf('kartestop');
        wneu();
      }),
    kartekopie: () => kopiere(c.adresse, 'Adresse kopiert.'),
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
        return {
          ...k('beheben:speicher', 'Jetzt beheben'),
          t: 'Sacred nutzt von Haus aus nur 2 GB. Ein Klick, und es darf 4 GB nehmen.',
        };
      if (v.seit && c.zeit < v.seit)
        return { ok: 'Schon behoben: Sacred darf jetzt 4 GB nutzen. Das Protokoll ist noch von davor.' };
      return {
        ...k('k:grafik', 'Zur Grafik'),
        t: 'Sacred nutzt schon 4 GB. Reicht das nicht, nimm die einfachere Grafik oder schalte Mods mit vielen Gegnern aus.',
      };
    }
    if (id.startsWith('absturz-') && id !== 'absturz-grafiktreiber') return k('wz:rettung', 'Ursache finden');
    if (id === 'mod-braucht-aus')
      return d && d.an
        ? { ok: `„${esc(d.n)}“ ist inzwischen an.` }
        : d
          ? k('schalte:' + d.i, 'Einschalten')
          : k('wz:mods', 'Mods holen');
    if (id === 'mod-braucht-fehlt') return d ? { ok: `„${esc(d.n)}“ ist inzwischen da.` } : k('wz:mods', 'Mods holen');
    if (/^(gear|bild|mods)-veraltet$|^mod-braucht-gear$|^bild-ohne-gear$|^bericht-gear-fehlt$/.test(id))
      return LAGE.neueMods || id !== 'mods-veraltet'
        ? { ...k('wz:mods', 'Erneuern'), t: '' }
        : { ok: 'Inzwischen ist alles auf dem neuesten Stand.' };
    if (/^modliste-(kaputt|unlesbar)$/.test(id))
      return LAGE.modkaputt ? { ...k('modretten', 'Reparieren'), t: '' } : { ok: 'Die Liste ist wieder in Ordnung.' };
    if (id === 'overlay-doppelte-datei') return k('wz:konflikte', 'Ansehen');
    if (/^mod-(doppelt|nicht-gefunden)$/.test(id)) return k('oeffnen:mods', 'Ordner öffnen');
    if (id === 'keine-mods') return k('k:mods', 'Zu den Mods');
    if (/^(d3d12-ausfall|nvrhi-wechsel|d3d9-|ddraw-|absturz-grafiktreiber)/.test(id)) return k('k:grafik', 'Zur Grafik');
    if (/^(mod-|overlay-)/.test(id) && m)
      return m.an ? k('schalte:' + m.i, 'Mod ausschalten') : { ok: 'Der Mod ist inzwischen aus.' };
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
        'Bericht für Helfer',
        '',
        `<p class="t">Für jemanden, der dir helfen will. Der Bericht landet als ZIP auf deinem Desktop, verschickt wird nichts.</p><ul class="merk" style="margin-top:.7rem"><li>Hinein kommen: ${esc([...c.inhalt, 'eine Übersicht'].join(', '))}.</li><li>Nicht hinein kommen CD-Keys, settings.cfg und deine Spielstände. Dein Windows-Name wird ersetzt.</li></ul>`,
        '<button class="stempel" data-tu="berichtpacken">Bericht packen</button><button class="link" data-tu="oeffnen:spiel">Spielordner</button><button class="link" data-tu="oeffnen:mods">Mods-Ordner</button>',
      ),
    rechts: () => {
      if (!erg)
        return (
          wkopf('Was war los?') +
          leerseite('Es gibt noch kein Protokoll. Starte Sacred einmal mit SacredBild, dann steht hier, was aufgefallen ist.')
        );
      const l = erg.befunde.filter(b => b.regel.stufe !== 'harmlos'),
        n = erg.befunde.length - l.length,
        z = b => {
          const x = Sprechstunde.texte(b, 'de', erg.geheim),
            h = hilft(b),
            rat = h.ok || h.t !== undefined ? [h.ok || h.t].filter(Boolean) : x.tun.map(esc);
          return `<li class="${h.ok ? 'gut' : ART[b.regel.stufe]} ${h.k ? 'mitknopf' : ''}"><i></i><div><b>${esc(x.titel)}${b.nurFrueher ? ' <small>nur früher</small>' : ''}</b><p>${esc(x.was)}${rat.length ? '<br>' + rat.map(t => '<em>' + t + '</em>').join('<br>') : ''}</p></div>${h.k || ''}</li>`;
        },
        schlimm = l.filter(b => !hilft(b).ok);
      return `${wkopf('Was war los?')}<p class="leise">Ich habe das Protokoll${c.zeit ? ' vom ' + datum(c.zeit) : ''} gelesen. ${schlimm.some(b => b.regel.stufe === 'fehler') ? 'Das ist aufgefallen:' : schlimm.length ? 'Nichts Schlimmes, nur das hier:' : l.length ? 'Alles davon ist schon erledigt.' : 'Es ist nichts aufgefallen.'}</p><ul class="liste rolle punkte" id="wliste" style="margin-top:.5rem">${l.map(z).join('') || leerseite('Sacred lief zuletzt ohne Fehler.')}${
        mehr
          ? erg.befunde
              .filter(b => b.regel.stufe === 'harmlos')
              .map(z)
              .join('')
          : ''
      }</ul><div class="fuss">${n ? `<button class="link" data-tu="hilfemehr">${mehr ? 'Harmloses ausblenden' : n === 1 ? 'Eine harmlose Meldung zeigen' : n + ' harmlose Meldungen zeigen'}</button>` : '<span></span>'}<button class="link" data-tu="kurzbericht">Kurzfassung kopieren</button></div>`;
    },
  };
  Object.assign(WTU, {
    hilfemehr: () => {
      mehr = !mehr;
      rechts();
    },
    kurzbericht: () =>
      kopiere(Sprechstunde.kurzbericht(erg, regeln, 'de'), 'Kopiert. Mit Strg+V kannst du es in eine Nachricht einfügen.'),
    berichtpacken: () =>
      tue('bericht', {}, async w => {
        if (
          await frage(
            'Der Bericht liegt auf dem Desktop',
            w.name + '\n\nSieh kurz hinein, bevor du ihn verschickst.',
            'Ansehen',
            'Fertig',
          )
        )
          await ruf('berichtauf', { pfad: w.pfad });
      }),
  });
}
