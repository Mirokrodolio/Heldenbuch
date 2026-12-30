'use strict';
{
  let c = null,
    reiter = 'entdecken',
    grp = 'alle',
    such = '',
    wahlId = null,
    d = null,
    neues = null,
    blatt = null,
    link = '',
    achten = true,
    zeige = 80;
  const GR = { alle: 'All', basis: 'Basics', ...GRUPPE_HOLEN },
    KNOPF = { holen: 'Get', neu: 'Update', eigen: 'Update', seite: 'Web page' };
  const nimm = w => {
    if (!w) return;
    if (w.blatt) {
      blatt = w;
      achten = true;
      return;
    }
    blatt = null;
    c = w;
    LAGE.neueMods = c.neues.filter(x => !x.still && !x.wartet).length;
  };
  const detail = async id => {
    wahlId = id;
    d = id ? await ruf('holendetail', { id }).catch(() => null) : null;
    neues = null;
    if (d)
      leise('holenneues', { id })
        .then(l => {
          if (l && d && d.i === id) {
            neues = l;
            if (Z.w === 'mods') links();
          }
        })
        .catch(() => {});
  };
  const nach = async w => {
    nimm(w);
    if (w && w.pruefen && w.pruefen.length)
      leise('holenpruefung', { ids: w.pruefen })
        .then(async x => {
          if (x) {
            await lageNeu();
            if (Z.w === 'mods') {
              nimm(x);
              wneu();
            } else male();
          }
        })
        .catch(() => {});
    await lageNeu();
    if (wahlId) await detail(wahlId);
  };
  const mbild = i => `<img src="mods/${i}.webp" data-mod="${esc(i)}" alt="" loading="lazy">`;
  const offen = () => c.neues.filter(x => !x.still && !x.wartet),
    sacraNeu = () => LAGE.grafik && LAGE.grafik.lauf == null && LAGE.grafik.sacraNeu,
    zahlNeu = () => offen().length + (sacraNeu() ? 1 : 0);
  const sacraZeile = () =>
    sacraNeu()
      ? `<li class="modz" data-tu="zusacra"><img src="bilder/grafik_SacraAncaria.webp" data-mod="grafik_SacraAncaria" alt="" loading="lazy"><div><h3>Sacra Ancaria <small>by Bardur</small></h3><p>From ${esc(LAGE.grafik.sacraVersion)} to ${esc(sacraNeu())}. </p></div><button class="stempel klein" data-tu="zusacra">View</button></li>`
      : '';
  const zeile = m =>
    `<li class="modz" data-tu="hmod:${m.i}" aria-selected="${m.i === wahlId}">${mbild(m.i)}<div><h3>${esc(m.n)}${m.wer ? ` <small>${esc(m.wer)}</small>` : ''}</h3><p>${m.neu && reiter === 'neu' ? `From ${esc(m.da)} to ${esc(m.neu)}. ${m.sperre ? esc(m.sperre) : m.still ? 'You paused this one.' : ''}` : esc(m.k)}</p></div>${m.knopf ? `<button class="${m.knopf === 'seite' ? 'link' : 'stempel'} klein" data-tu="${m.knopf === 'seite' ? 'hseite' : m.knopf === 'eigen' ? 'heigen' : 'hholen'}:${m.i}">${m.neu ? 'Update' : KNOPF[m.knopf]}</button>` : `<span class="leise dabei">${m.sperre && !m.wartet ? 'By hand' : m.da ? 'Installed' : ''}</span>`}</li>`;
  const passt = () => {
    const q = such.trim().toLowerCase();
    return c.liste.filter(
      m => (grp === 'alle' || m.g === grp) && (!q || (m.n + ' ' + m.k + ' ' + m.i).toLowerCase().includes(q)),
    );
  };
  const liste = () => {
    const l = passt();
    return (
      l.slice(0, zeige).map(zeile).join('') +
        (l.length > zeige
          ? `<li class="nix"><button class="link" data-tu="hmehr">Show ${l.length - zeige} more</button></li>`
          : '') ||
      leerseite(
        c.geladen
          ? 'No mod found.'
          : 'The list of mods is not here yet. I need the internet once to get it, after that it works without.',
        c.geladen ? '' : '<button class="stempel" data-tu="hsuchen">Load list</button>',
      )
    );
  };
  const quelle = q =>
    `<li class="quellz"><i class="lampe ${q.an ? q.s : 'aus'}"></i><div><h3>${esc(q.n)}</h3><p>${esc([q.drin, q.her].filter(Boolean).join(', '))}</p><p class="leise">${esc(q.lage)}</p><div class="kleine">${q.holen ? `<button class="link klein" data-tu="hquelle:${esc(q.q)}">${q.holen === 'ein' ? 'Install' : 'Update'}</button>` : ''}${q.gesehen ? `<button class="link klein" data-hq="gesehen">Seen</button>` : ''}<button class="link klein" data-hq="name">Rename</button>${q.datei ? '' : `<button class="link klein" data-hq="auf">${q.ordner ? 'Open folder' : 'Web page'}</button>`}<button class="link klein" data-hq="weg">Remove</button></div></div>${q.datei ? '' : `<button class="schalter" role="switch" aria-checked="${q.an}" data-hq="schalten" aria-label="Look for updates"><i></i><b>${q.an ? 'On' : 'Off'}</b></button>`}</li>`.replaceAll(
      'data-hq="',
      `data-q="${esc(q.q)}" data-tu="hq:`,
    );
  const REITER = {
    entdecken: () =>
      `<div class="werkzeug"><input class="suche" id="hsuch" data-we="such" value="${esc(such)}" placeholder="Search mods" aria-label="Search mods"></div><div class="arten">${Object.entries(
        GR,
      )
        .filter(([k]) => k === 'alle' || c.liste.some(m => m.g === k))
        .map(([k, n]) => wort('hgrp:' + k, n, grp === k))
        .join(
          '',
        )}</div>${c.geladen ? '' : `<div class="ergebnis schlecht"><p>The list of mods from the internet is still missing here. ${esc(c.warum || '')}</p><div class="ktun"><button class="stempel klein" data-tu="hsuchen">Load list</button></div></div>`}<ul class="liste rolle" id="wliste">${liste()}</ul><div class="fuss"><button class="link" data-tu="hsuchen">Look for new mods</button><span class="leise">Switch new ones on ${schalter('hset:gleichan', c.gleichan, 'Switch new mods on right away')}</span></div>`,
    neu: () =>
      `<ul class="liste rolle" id="wliste">${sacraZeile() + c.neues.map(zeile).join('') || leerseite(c.warum ? esc(c.warum) : c.gesucht ? 'All your mods are up to date.' : c.zuletzt ? `I have not checked yet today. The last time was on ${new Date(c.zuletzt).toLocaleDateString('en-GB', { day: 'numeric', month: 'long' })}.` : 'I have not checked yet.')}</ul><div class="fuss"><button class="link" data-tu="hsuchen">Check now</button>${offen().filter(x => !x.sperre).length > 1 ? `<button class="stempel" data-tu="halle">Update all ${offen().filter(x => !x.sperre).length}</button>` : `<span class="leise">Check at startup ${schalter('hset:beimstart', c.beimstart, 'Check at startup')}</span>`}</div>`,
    eigene: () =>
      `<p class="leise">Found a mod that is missing here? Paste its link. You see what is inside first.</p><div class="werkzeug" style="margin-top:.7rem"><input class="suche" id="hlink" data-we="link" value="${esc(link)}" placeholder="Link from GitHub, Nexus Mods or ModDB" aria-label="Link to the mod"><button class="link" data-tu="hein">Paste</button><button class="stempel" data-tu="hansehen">View</button></div><div class="arten" style="margin-top:.2rem"><button class="link klein" data-tu="hansehen:datei">File on this PC</button><button class="link klein" data-tu="hansehen:ordner">Folder on this PC</button></div><ul class="liste rolle" id="wliste" style="margin-top:.4rem">${c.quellen.map(quelle).join('')}${c.listen.map(l => `<li class="quellz"><i class="lampe ${l.fehler ? 'stopp' : 'gut'}"></i><div><h3>${esc(l.n)}</h3><p>A list of mods, ${esc(l.her)}</p>${l.fehler ? `<p class="leise">${esc(l.fehler)}</p>` : ''}<div class="kleine"><button class="link klein" data-q="${esc(l.e)}" data-tu="hq:liste">Remove</button></div></div></li>`).join('') || (c.quellen.length ? '' : leerseite('Nothing of your own here yet.'))}</ul>`,
  };
  const BLATT = {
    browser: () =>
      `${wkopf('Only in the browser', 'hblattzu')}<p class="leise">${esc([blatt.her, blatt.v && `Version ${blatt.v}`].filter(Boolean).join(', '))}</p><ol class="schritte"><li><b>Open the page</b><p><button class="link klein" data-tu="hblattseite">Open in browser</button></p></li><li><b>Download the file</b><p>${blatt.datei ? esc(blatt.datei) : 'It usually ends up in the Downloads folder.'}</p></li><li><b>Choose the file here</b><p><button class="link klein" data-tu="hblattdatei">Choose file</button></p></li></ol><div class="rolle lesen" id="wliste">${blatt.text ? `<p class="leise">${esc(blatt.text)}</p>` : ''}</div>${blatt.gemerkt ? '' : '<div class="fuss"><button class="link" data-tu="hblattmerken">Just watch it and tell me</button></div>'}`,
    vorschau: () =>
      `${wkopf(blatt.neuer ? 'What changes' : 'What is inside', 'hblattzu')}<div class="vonwem"><b>${esc(blatt.wer)}</b>${netzknopf(blatt.seite, 'hblattseite')}<span>${esc([blatt.v && `Version ${blatt.v}`, blatt.her].filter(Boolean).join(', '))}</span></div><ul class="liste rolle punkte" id="wliste" style="margin-top:.4rem">${blatt.sperre ? punkt('stopp', 'Not possible yet', esc(blatt.sperre)) : ''}${blatt.warnungen.map(w => punkt(w.ernst ? 'stopp' : 'achtung', w.ernst ? 'Please read this first' : 'Good to know', esc(w.t))).join('')}${blatt.teile.map((t, i) => `<li class="teilz"><div><b>${esc(t.n)}${t.v ? ` <small>${esc(t.v)}</small>` : ''}</b><p>${esc(t.t || '')}</p><p>${esc(t.s)}</p></div>${blatt.teile.length > 1 ? schalter('hteil:' + i, t.an, t.n) : ''}</li>`).join('')}${blatt.neues ? `<li class="bereich"><h3>What the author says</h3><p>${esc(blatt.neues).replace(/\n/g, '<br>')}</p></li>` : ''}</ul><div class="tun"><span class="leise">${blatt.achten ? `${blatt.achten === 'ordner' ? 'Keep folder connected' : 'Watch for updates'} ${schalter('hachten', achten, 'Watch for updates')}` : 'Your saves are backed up first.'}</span><button class="siegel" data-tu="hblattja" style="font-size:1.14rem;${blatt.sperre ? 'filter:grayscale(.7) brightness(.95);opacity:.75' : ''}">${blatt.neuer ? 'Update' : 'Install'}</button></div>`,
  };
  const abs = (n, l) => (l && l.length ? `<h3>${n}</h3><p>${l.map(esc).join(', ')}</p>` : '');
  W.mods = {
    auf: async (was, id) => {
      if (was) reiter = was;
      if (id) {
        wahlId = id;
        such = '';
        grp = 'alle';
      }
      nimm(await ruf('holen'));
      if (!c.geladen && !c.warum) {
        const w = await gang('holensuchen');
        nimm(w);
      }
      const l = reiter === 'neu' && c.neues.length ? c.neues : c.liste;
      await detail(wahlId || (l.find(m => m.i === 'ancaria-arena') || l.find(m => !m.da) || l[0] || {}).i);
    },
    links: () => {
      if (!d) return wlinks('mods/ancaria-mods.webp', 'Get mods', '', 'Pick a mod on the right.');
      const kn = [
        d.knopf &&
          `<button class="${d.knopf === 'seite' ? 'link' : 'stempel'}" data-tu="${d.knopf === 'seite' ? 'hseite' : d.knopf === 'eigen' ? 'heigen' : 'hholen'}:${d.i}">${d.neu ? `Update to ${esc(d.neu)}` : KNOPF[d.knopf]}</button>`,
        d.zurueck && `<button class="link" data-tu="hzurueck:${d.i}">Go back to ${esc(d.zurueck)}</button>`,
        d.weg && `<button class="link" data-tu="hweg:${d.i}">Remove</button>`,
      ]
        .filter(Boolean)
        .join('');
      return `<div class="foto kurz">${mbild(d.i)}</div><div class="modtext kurz"><h1>${esc(d.n)}</h1><div class="vonwem"><b>${esc(d.wer)}</b>${d.knopf === 'seite' ? '' : netzknopf(d.seite, 'hseite:' + d.i)}<span>${d.da ? `You have version ${esc(d.da)}` : `Version ${esc(d.v)}`}</span></div><div class="rolle lesen klein" id="wlinks"><p>${esc(d.k)}</p>${d.wartet ? '<p>You are playing with Sacra Ancaria. It brings its own SacredBild and also updates it itself.</p>' : d.sperre ? `<p style="color:var(--siegel)">${esc(d.sperre)}</p>` : ''}${d.regel && !d.wartet ? `<label class="regel">If there is an update <select data-we="regel">${[['Melden', 'just tell me'], ...(d.allein ? [['Automatisch', 'update it by itself']] : []), ['Behalten', 'leave it as it is']].map(([k, n]) => `<option value="${k}" ${k === d.regel ? 'selected' : ''}>${n}</option>`).join('')}</select></label>` : ''}${d.aeltere.length ? `<label class="regel">Older version <select data-we="alt"><option value="">choose</option>${d.aeltere.map(v => `<option>${esc(v)}</option>`).join('')}</select></label>` : ''}${abs('Needs', d.braucht)}${abs('Goes well with', d.empfohlen)}${abs('Clashes with', d.streit)}${d.text ? `<h3>Description</h3><p>${esc(d.text)}</p>` : ''}${abs('These files in the game', d.dateien)}${neues && neues.length ? `<h3>What is new</h3>${neues.map(n => `<p><b>${esc(n.v)}</b>${n.d ? ` <span class="leise">${esc(n.d)}</span>` : ''}</p><ul class="merk">${n.p.map(x => `<li>${esc(x)}</li>`).join('')}</ul>`).join('')}` : ''}</div><div class="modtun">${kn}</div></div>`;
    },
    rechts: () =>
      blatt
        ? BLATT[blatt.blatt]()
        : `<div class="zeil"><h2>Get mods</h2><span class="czwei"><button class="link" data-tu="wz:erhalten">Paste code</button><button class="link" data-tu="wzzu">Back</button></span></div><div class="kapitel" role="tablist">${[
            ['entdecken', 'Discover'],
            ['neu', `New versions${zahlNeu() ? ` <span class="zahl">${zahlNeu()}</span>` : ''}`],
            ['eigene', 'My own'],
          ]
            .map(
              ([k, n]) => `<button class="wort" role="tab" data-tu="hreiter:${k}" aria-selected="${reiter === k}">${n}</button>`,
            )
            .join('')}</div>${REITER[reiter]()}`,
    zu: () => {
      if (blatt) {
        blatt = null;
        ruf('eigenzu').catch(() => {});
      }
    },
    tippt: (f, w) => {
      if (f === 'such') {
        such = w;
        zeige = 80;
        $('#wliste').innerHTML = liste();
      } else if (f === 'link') link = w;
    },
    setzt: (f, w, t) => {
      if (f === 'regel')
        arbeite('One moment …', async () => {
          nimm(await ruf('holenregel', { id: d.i, regel: w }));
          d.regel = w;
          rechts();
        });
      else if (f === 'alt' && w) {
        t.value = '';
        tue('holenein', { ids: [d.i], version: w }, nach);
      }
    },
    faellt: datei =>
      tue(
        blatt && blatt.blatt === 'browser' ? 'eigendatei' : 'eigenansehen',
        blatt && blatt.blatt === 'browser' ? { pfad: datei } : { was: datei },
        w => {
          reiter = 'eigene';
          return w.blatt ? nimm(w) : nach(w);
        },
      ),
  };
  const blattnach = w => (w.blatt ? nimm(w) : nach(w));
  Object.assign(WTU, {
    hreiter: v => {
      reiter = v;
      rechts();
    },
    hgrp: v => {
      grp = v;
      zeige = 80;
      rechts();
      $('#wliste').scrollTop = 0;
    },
    hmehr: () => {
      zeige += 80;
      $('#wliste').innerHTML = liste();
    },
    hmod: v =>
      arbeite('One moment …', async () => {
        await detail(v);
        wneu();
      }),
    hholen: v =>
      v === 'sacred-bild' && LAGE.grafik && LAGE.grafik.fremd && !LAGE.grafik.aktiv
        ? TU.bildholen()
        : tue('holenein', { ids: [v] }, nach),
    halle: () => tue('holenalle', {}, nach),
    hzurueck: v => tue('holenzurueck', { id: v }, nach),
    hweg: v => tue('holenweg', { id: v }, nach),
    hseite: v => hinaus('holenseite', { id: v }),
    hsuchen: () =>
      tue('holensuchen', {}, w => {
        nimm(w);
        if (c.warum) sag(c.warum, true);
        else
          sag(
            zahlNeu()
              ? `${zahlNeu() === 1 ? 'A new version is' : `${zahlNeu()} new versions are`} out.`
              : 'I checked, everything is up to date.',
          );
      }),
    hset: f =>
      arbeite('One moment …', async () => {
        nimm(await ruf('holenset', { feld: f, wert: !c[f] }));
        rechts();
      }),
    hein: async () => {
      try {
        const t = (await ruf('einfuegen')).trim().split(/[\r\n]/)[0];
        if (!t) return sag('The clipboard is empty. Copy the link in your browser first.', true);
        if (Codes.fremd(await ruf('einfuegen'), '')) return;
        link = t;
        rechts();
      } catch (e) {
        sag(e.message, true);
      }
    },
    hansehen: art => (!art && Codes.fremd(link, '') ? null : tue('eigenansehen', art ? { art } : { was: link }, blattnach)),
    heigen: v => {
      const q = d && d.i === v ? d.quelle : null;
      return q
        ? tue('eigenansehen', { quelle: q }, blattnach)
        : arbeite('One moment …', async () => {
            await detail(v);
            const w = await gang('eigenansehen', { quelle: d.quelle });
            if (w) await blattnach(w);
            wneu();
          });
    },
    hquelle: (...v) => tue('eigenansehen', { quelle: v.join(':') }, blattnach),
    hq: function (was) {
      const q = this.dataset.q;
      return tue('eigenquelle', { quelle: q, was }, nach);
    },
    hblattzu: () =>
      arbeite('One moment …', async () => {
        nimm(await ruf('eigenzu'));
        wneu();
      }),
    hblattseite: () => hinaus('eigenseite'),
    hblattdatei: () => tue('eigendatei', {}, blattnach),
    hblattmerken: () =>
      arbeite('One moment …', async () => {
        nimm(await ruf('eigenmerken'));
        wneu();
        sag('Noted. I will tell you when there is something new there.');
      }),
    hteil: i =>
      arbeite('One moment …', async () => {
        const a = achten;
        blatt = await ruf('eigenteil', { nr: +i, an: !blatt.teile[i].an });
        achten = a;
        rechts();
      }),
    hachten: () => {
      achten = !achten;
      rechts();
    },
    hblattja: () =>
      blatt.sperre
        ? sag(blatt.sperre, true)
        : tue('eigenein', { achten }, async w => {
            if (!w.blatt) {
              reiter = 'eigene';
              link = '';
            }
            await blattnach(w);
          }),
  });
}
async function leise(tu, d) {
  const v = await ruf(tu, d);
  if (!v || !v.gang) return v;
  for (;;) {
    const s = await ruf('gang', { nr: v.gang });
    for (const m of s.meldungen) sag(m.text, m.schlecht);
    if (s.frage && !$('#frage').classList.contains('da')) {
      const w = await wahl(s.frage);
      await ruf('gangtun', { nr: v.gang, frage: s.frage.nr, knopf: w.knopf, text: w.text });
      continue;
    }
    if (s.fertig) {
      if (s.fehler) throw new Error(s.fehler);
      return s.wert;
    }
    await new Promise(r => setTimeout(r, 400));
  }
}
async function modwacht(d) {
  const w = await leise('holenwacht', d);
  if (!w) return null;
  if (w.geaendert) await lageNeu();
  LAGE.neueMods = w.neu;
  if ('buch' in w) LAGE.buchneu = w.buch;
  if (LAGE.grafik && 'sacra' in w) LAGE.grafik.sacraNeu = w.sacra;
  if (!Z.w && ['mods', 'spielen', 'grafik'].includes(Z.k) && !Z.sacra) rechts();
  return w;
}
async function vorfall() {
  try {
    const v = await ruf('vorfall'),
      neu = JSON.stringify(v) !== JSON.stringify(Z.vorfall || null);
    Z.vorfall = v;
    if (neu && Z.k === 'spielen' && !Z.w) rechts();
  } catch {}
}
WTU.modretten = () =>
  arbeite('One moment …', async () => {
    const j = await gang('modlisteretten');
    if (j) {
      await lageNeu(j);
      male();
    }
  });
addEventListener('dragover', e => {
  e.preventDefault();
  e.dataTransfer.dropEffect = host ? 'copy' : 'none';
});
addEventListener('drop', async e => {
  e.preventDefault();
  const l = e.dataTransfer.files,
    t = e.dataTransfer.getData('text/plain').trim();
  if (beschaeftigt) return;
  if (!l.length && !/^https:/.test(t)) {
    Codes.fremd(t, '');
    return;
  }
  if (l.length > 1) {
    sag('One at a time, please.', true);
    return;
  }
  if (!l.length) {
    if (Z.w !== 'mods') {
      TU.k('mods');
      await TU.wz('mods', 'eigene');
    }
    W.mods.faellt(t);
    return;
  }
  if (host) host.postMessageWithAdditionalObjects({ fallen: 1 }, l);
});
