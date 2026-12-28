'use strict';
{
  let e = null,
    suche = null,
    treffer = [],
    karte = null,
    held = null,
    uhr,
    suhr,
    nr = 0,
    snr = 0,
    tippen = null,
    alt = false,
    gesehen = null;
  const w = (k, ...x) => x.reduce((t, v, i) => t.replace(`{${i}}`, v), e.t[k] || k),
    fertig = () => e.blatt > 6;
  const gegen = z => `<span class="ekart" data-mini="${esc(z)}"><span></span></span>`,
    dingbild = i => (D(+i) ? bild(D(+i)) : ''),
    tatbild = (art, b) => (art === 'bringen' ? `<span class="eding">${dingbild(b)}</span>` : kbild(b));
  const tu = async (was, wert, mehr = {}, ruhig) => {
    const n = ++nr,
      r = await ruf('erstertun', { was, wert: String(wert), ...mehr });
    if (n !== nr) return;
    e = r;
    if (Z.w !== 'erstermod') return;
    if (ruhig) {
      links();
      minis();
    } else neu();
  };
  const minis = () => queueMicrotask(Baukarte.minis),
    neu = () => {
      const l = $('#wliste'),
        y = l ? l.scrollTop : 0;
      wneu();
      if ($('#wliste')) $('#wliste').scrollTop = y;
      minis();
    };
  const sichern = async () => {
    clearTimeout(uhr);
    if (!tippen) return;
    const [feld, x] = tippen;
    tippen = null;
    await tu('text', x, { feld }, true);
  };
  const blatt = async n => {
    await sichern();
    const vor = n > e.blatt,
      r = await ruf('erstertun', { was: 'blatt', wert: String(n) });
    suche = karte = null;
    blaettern(vor, () => {
      e = r;
      wneu();
      minis();
    });
  };

  const gespraech = () => {
    const ende = e.blatt === 5,
      text = ende ? e.dank : e.bitte;
    return `<div class="foto espiel">${gegen(e.person.ort)}<div class="egespraech"><span class="ekopf">${kbild(e.person.b)}</span><div><b>${esc(e.person.n)}</b><p>${esc(text)}</p><footer><i>${w(ende ? 'gern' : 'ja')}</i>${ende ? '' : `<i>${w('nein')}</i>`}</footer></div></div></div>`;
  };
  const zeile = (n, b, t, u) =>
    `<li class="${e.blatt === n ? 'an' : ''}"><button class="qz" data-tu="eblatt:${n}">${b}<span><b>${esc(t)}</b><small>${esc(u)}</small></span></button></li>`;
  const geschichte = () =>
    `<div class="modtext egeschichte"><button class="etitel" data-tu="eblatt:6"><h1>${esc(e.titel)}</h1></button><p class="leise">${fertig() ? '' : esc(w('frage', e.blatt))}</p><ol class="qliste">${zeile(e.blatt === 2 ? 2 : 1, `<span class="qbild">${kbild(e.person.b)}</span>`, e.person.n, e.person.wo)}${zeile(3, `<span class="qbild${e.tat.art === 'bringen' ? ' ding' : ''}">${e.tat.art === 'bringen' ? dingbild(e.tat.b) : kbild(e.tat.b)}</span>`, e.tat.kurz, e.tat.wo)}${zeile(5, `<span class="qbild ding">${dingbild(e.lohnding || (+e.gold >= 2000 ? 5200 : 6051))}</span>`, e.lohn || '–', w('belohnung'))}</ol></div>`;

  const kachel = (t, b, n, an) =>
    `<button class="ekachel" data-tu="${t}" aria-pressed="${!!an}"><span>${b}</span><b>${esc(n)}</b></button>`;
  const feld = (f, x, lang, zeilen = 0) =>
    zeilen
      ? `<textarea class="suche" rows="${zeilen}" maxlength="${lang}" data-we="t:${f}" aria-label="${f}">${esc(x)}</textarea>`
      : `<input class="suche" maxlength="${lang}" data-we="t:${f}" value="${esc(x)}" aria-label="${f}">`;
  const stell = (was, x, n) =>
    `<span class="stell"><button data-tu="ezahl:${was}:-1" aria-label="${w('weniger')}">−</button><input data-we="z:${was}" value="${esc(x)}" inputmode="numeric" aria-label="${esc(n)}"><button data-tu="ezahl:${was}:1" aria-label="${w('mehr')}">+</button></span>`;
  const mini = (was, ort, n) =>
    `<button class="aussuch mitbild" data-tu="ekarte:${was}"><span class="omini" data-mini="${esc(ort)}"><span></span></span><span><b>${esc(n)}</b> <small>${w('stelle')}</small></span></button>`;
  const wahlknopf = (was, b, n, t) =>
    `<button class="aussuch mitbild" data-tu="esuch:${was}"><span class="qbild${was === 'ding' || was === 'lohnding' ? ' ding' : ''}">${b}</span><span><b>${esc(n)}</b> <small>${t}</small></span></button>`;
  const FRAGE = {
    1: () =>
      `<div class="ekacheln drei">${e.leute.map(l => kachel('ewahl:wer:' + l.id, kbild(l.b), l.n, l.id === e.person.wer)).join('')}</div><div class="feld quer"><b class="fn">${w('name')}</b>${feld('name', e.person.n, 40)}</div>${e.person.wer ? '' : `<div class="feld">${wahlknopf('aussehen', kbild(e.person.b), e.person.n, w('andere'))}</div>`}`,
    2: () =>
      `<div class="ekacheln zwei">${e.plaetze.map(p => kachel('ewahl:wo:' + p.id, gegen(p.ort), p.n, p.id === e.person.platz)).join('')}</div>${e.person.platz ? '' : mini('stelle', e.person.ort, e.person.wo)}`,
    3: () => {
      const t = e.tat,
        a = t.art;
      return `<div class="ekacheln drei">${e.taten.map(x => kachel('ewahl:was:' + x.id, tatbild(x.art, x.b), x.n, x.id === t.id)).join('')}</div><div class="erest">${a === 'besiegen' ? wahlknopf('kreatur', kbild(t.b), t.wen, w('gegner')) : a === 'boss' ? wahlknopf('kreatur', kbild(t.b), t.boss, w('andersboss')) : a === 'bringen' ? wahlknopf('ding', dingbild(t.b), t.wen, w('anderding')) : wahlknopf('wen', kbild(t.b), t.wen, w('empfang'))}${mini('tatort', t.ort, t.wo)}${a === 'besiegen' ? `<div class="feld quer"><b class="fn">${w('wieviele')}</b>${stell('anzahl', t.anzahl, w('wieviele'))}</div>` : a === 'boss' ? `<div class="feld quer"><b class="fn">${w('bossname')}</b>${feld('boss', t.boss, 40)}</div>` : ''}${t.schwer ? `<p class="leise">${w('schwer')}</p>` : ''}</div>`;
    },
    4: () =>
      `<ol class="etoene">${e.toene.map((x, i) => `<li><button data-tu="ewahl:sage:${i}" aria-pressed="${i === e.ton}">${esc(x.bitte)}</button></li>`).join('')}</ol><div class="feld"><b class="fn">${w('bitte')}</b>${feld('bitte', e.bitte, 400, 3)}</div>${e.antwort === null ? '' : `<div class="feld"><b class="fn">${esc(w('antwort', e.tat.wen))}</b>${feld('antwort', e.antwort, 400, 2)}</div>`}<div class="feld"><b class="fn">${w('dank')}</b>${feld('dank', e.dank, 400, 2)}</div>`,
    5: () =>
      `<div class="ekacheln drei dinge">${e.loehne.map(l => kachel('ewahl:lohn:' + l.id, dingbild(l.b), l.n, l.id === e.lohnwahl)).join('')}</div><div class="feld quer"><b class="fn">${w('gold')}</b>${stell('gold', e.gold, w('gold'))}</div><div class="feld quer"><b class="fn">${w('erfahrung')}</b>${stell('erfahrung', e.erfahrung, w('erfahrung'))}</div>${wahlknopf('lohnding', dingbild(e.lohnding), e.lohnname || w('keins'), w('anderding'))}`,
    6: () =>
      `<ol class="etoene titel">${e.toene.map((x, i) => `<li><button data-tu="ewahl:titel:${i}" aria-pressed="${i === e.titelwahl}">${esc(x.titel)}</button></li>`).join('')}</ol><div class="feld"><b class="fn">${w('eigenertitel')}</b>${feld('titel', e.titel, 30)}<p class="fh">${w('titelhilfe')}</p></div><div class="equestbuch"><small>${w('imbuch')}</small><b>${esc(e.titel)}</b><p>${esc(e.buch)}</p></div>`,
  };
  const ANDERS = {
    1: () => `<button class="link klein" data-tu="esuch:aussehen">${w('andere')}</button>`,
    2: () => `<button class="link klein" data-tu="ekarte:stelle">${w('stelle')}</button>`,
  };
  const leer = () => {
    const f =
      {
        1: [['name', e.person.n]],
        3: e.tat.art === 'boss' ? [['boss', e.tat.boss]] : [],
        4: [['bitte', e.bitte], ['dank', e.dank], ...(e.antwort === null ? [] : [['antwort', e.antwort]])],
        6: [['titel', e.titel]],
      }[e.blatt] || [];
    return (f.find(([, x]) => !x.trim()) || [])[0];
  };

  const ART = { aussehen: 'Kreatur', kreatur: 'Kreatur', wen: 'Kreatur', ding: 'Gegenstand', lohnding: 'Gegenstand' },
    such = async () => {
      const n = ++snr,
        k = suche.was,
        r = await ruf('bausuche', {
          art: ART[k],
          such: suche.t,
          vor: k === 'aussehen' || k === 'wen' ? e.figuren : k === 'lohnding' ? e.lohndinge : e.leicht,
        });
      if (n !== snr || !suche) return;
      treffer = r;
      $('#wliste').innerHTML = trefferliste();
      $('#wliste').scrollTop = 0;
    };
  const trefferliste = () => {
    const k = ART[suche.was] === 'Kreatur';
    return (
      (suche.was === 'lohnding' && !suche.t
        ? `<li class="handlung" data-tu="enimm:-1"><span><b>${w('keins')}</b></span></li>`
        : '') +
      (treffer
        .map(
          (x, i) =>
            `<li class="schatz" data-tu="enimm:${i}"><span class="sbild${k ? ' krea' : ''}">${k ? kbild(x.w) : dingbild(x.typ || x.w)}</span><div><b>${esc(x.n)}</b></div></li>`,
        )
        .join('') || leerseite(w('nichts')))
    );
  };
  const suchseite = () =>
    `<div class="zeil"><h2>${w({ aussehen: 'w1', kreatur: e.tat.art === 'boss' ? 'andersboss' : 'gegner', wen: 'empfang', ding: 'anderding', lohnding: 'ding' }[suche.was])}</h2><button class="link" data-tu="ezu">${w('zurueck')}</button></div><div class="werkzeug"><input class="suche" id="esuche" data-we="suche" value="${esc(suche.t)}" placeholder="${w('suchen')}" aria-label="${w('suchen')}"></div><ul class="liste rolle" id="wliste">${trefferliste()}</ul>`;
  const kartenseite = () => {
    queueMicrotask(() => {
      const o = karte.was === 'stelle' ? e.person.ort : e.tat.ort;
      Baukarte.an({
        feld: 'e:' + karte.was,
        marken: [
          {
            ort: o,
            n: '',
            bild: karte.was === 'stelle' ? kbild(e.person.b) : '',
            z: '',
            an: true,
            nimm: x => arbeite('', () => tu(karte.was, x)),
          },
        ],
        nimm: x => arbeite('', () => tu(karte.was, x)),
        titel: w('stelle'),
        satz: esc(w('karte')),
      });
    });
    return `<div class="zeil"><h2>${w('stelle')}</h2><button class="stempel klein" data-tu="ezu">${w('fertig')}</button></div>${Baukarte.html(w('karte'))}`;
  };

  const helden = () =>
      spielbar()
        .slice()
        .sort((a, b) => b.zeit - a.zeit),
    heldwahl = () => {
      const l = helden();
      if (held === null || (held >= 0 && !l.some(x => x.nr === held))) held = l.length ? l[0].nr : -1;
      return `<select data-we="held" aria-label="${w('mit')}">${l.map(x => `<option value="${x.nr}" ${x.nr === held ? 'selected' : ''}>${esc(x.name)}, ${w('stufe')} ${x.stufe}</option>`).join('')}<option value="-1" ${held < 0 ? 'selected' : ''}>${w('menue')}</option></select>`;
    };
  const imSpiel = () => {
    const id = (e.ordner || '').split('\\').pop(),
      m = M(id);
    return !!m && m.an;
  };
  const hindernis = () => {
    if (!LAGE.spiel) return ohneSpiel();
    const a = modsaus(true);
    if (a)
      return `<div class="ergebnis schlecht"><p><b>${a[0]}.</b> ${a[1]}</p><div class="ktun"><button class="stempel klein" data-tu="${a[2][0]}">${a[2][1]}</button></div></div>`;
    if (LAGE.laeuft && !imSpiel()) return `<div class="ergebnis schlecht"><p>${w('imspiel')}</p></div>`;
    return '';
  };
  const probierseite = () => {
    const h = hindernis(),
      l = helden();
    heldwahl();
    return `<div class="zeil"><h2>${w('w7')}</h2></div>${h || `<p class="egross">${esc(LAGE.laeuft ? w('imspielda') : l.length ? w('daneben', e.person.n) : w('ohneheld', e.person.n))}</p>${LAGE.laeuft || !l.length ? '' : `<div class="btest"><label><b>${w('mit')}</b>${heldwahl()}</label></div>`}<div class="elos"><button class="siegel gross" data-tu="elos">${LAGE.laeuft ? w('neuladen') : l.length ? w('los') : w('menue')}</button>${sichert() && !LAGE.laeuft && l.length ? `<p class="leise">${w('sicher')}</p>` : ''}</div>`}<div class="tun"><button class="link" data-tu="eblatt:6">${w('zurueck')}</button><button class="link" data-tu="eblatt:8">${w('w8')}</button></div>`;
  };
  const danach = () => {
    const k = (b, t, n, u) => `<button class="kachel" data-tu="${t}">${b}<b>${w(n)}</b><span>${w(u)}</span></button>`,
      fig = (i, f = '') => `<span class="egrossbild ${f}">${f ? dingbild(i) : kbild(i)}</span>`;
    return `<div class="zeil"><h2>${w('w8')}</h2><button class="link" data-tu="wzzu">${w('schliessen')}</button></div><div class="kacheln">${k(fig(273), 'edazu:besiegen', 'd1', 'd1t')}${k(fig(38), 'edazu:boss', 'd2', 'd2t')}${k(fig(5200, 'ding'), 'ezip', 'd3', 'd3t')}${k('<img src="mods/ancaria-questreihe.webp" alt="">', 'ebau', 'd4', 'd4t')}</div><div class="tun"><button class="link" data-tu="eneu">${w('neue')}</button><button class="stempel" data-tu="${e.fremd ? 'elos' : 'eblatt:7'}">${w('nochmal')}</button></div>`;
  };

  W.erstermod = {
    auf: async () => {
      e = await ruf('erster');
      suche = karte = tippen = null;
      alt = false;
    },
    links: () => {
      if (!LAGE.spiel || !e) return wlinks('mods/ancaria-questreihe.webp', e ? w('titel') : '', '', e ? w('werbung') : '');
      minis();
      if (e.fremd)
        return `${gespraechfremd()}<div class="modtext egeschichte"><h1>${esc(e.titel)}</h1><p class="leise">${w('fremd')}</p><p class="t">${esc(e.lohn)}</p></div>`;
      return gespraech() + geschichte();
    },
    rechts: () => {
      if (alt) {
        alt = false;
        ruf('erster')
          .then(r => {
            e = r;
            if (Z.w === 'erstermod') neu();
          })
          .catch(f => sag(f.message, true));
      }
      if (!LAGE.spiel)
        return `<div class="zeil"><h2>${w('titel')}</h2><button class="link" data-tu="wzzu">${w('zurueck')}</button></div>${ohneSpiel()}`;
      if (suche) return suchseite();
      if (karte) return kartenseite();
      if (e.blatt === 7) return probierseite();
      if (e.blatt === 8) return danach();
      return `<div class="zeil ekopfz"><h2>${w('w' + e.blatt)}</h2><button class="link" data-tu="wzzu">${w('spaeter')}</button></div><div class="rolle formular efrage" id="wliste">${FRAGE[e.blatt]()}</div><div class="tun">${e.blatt > 1 ? `<button class="link" data-tu="eblatt:${e.blatt - 1}">${w('zurueck')}</button>` : '<span></span>'}<span class="ebeide">${ANDERS[e.blatt] ? ANDERS[e.blatt]() : ''}<button class="stempel" data-tu="eweiter">${w('weiter')}</button></span></div>`;
    },
    zu: () => {
      sichern().catch(() => {});
    },
    takt: () => {
      const x = [LAGE.laeuft, LAGE.modsaus, LAGE.spiel, LAGE.staende.length].join();
      if (e && e.blatt === 7 && gesehen !== x && !(document.activeElement && document.activeElement.tagName === 'SELECT')) {
        if (gesehen !== null) rechts();
        gesehen = x;
      }
    },
    tippt: (k, x) => {
      if (k === 'suche') {
        suche.t = x;
        clearTimeout(suhr);
        suhr = setTimeout(() => such().catch(f => sag(f.message, true)), 180);
      } else if (k.startsWith('t:')) {
        tippen = [k.slice(2), x];
        clearTimeout(uhr);
        uhr = setTimeout(() => sichern().catch(f => sag(f.message, true)), 300);
      }
    },
    setzt: (k, x) => {
      if (k === 'bkspring') return Baukarte.spring(x);
      if (k === 'held') {
        held = +x;
        return;
      }
      if (k.startsWith('z:')) return arbeite('', () => tu(k.slice(2), Math.round(+x.replace(/[^\d]/g, '')) || 0));
    },
  };
  const gespraechfremd = () =>
    `<div class="foto espiel">${gegen(e.person.ort)}<span class="ekopf gross">${kbild(e.person.b)}</span></div>`;

  const los = () =>
    arbeite(LAGE.laeuft ? '' : w('geht'), async () => {
      heldwahl();
      const lief = LAGE.laeuft,
        r = await W.baukasten.probe({ ordner: e.ordner, schritt: 's1', stand: held });
      if (!r) return;
      if (r.mods) {
        neuMods(r.mods);
        LAGE.laeuft = true;
      }
      if (!lief) {
        const n = await ruf('erstertun', { was: 'blatt', wert: '8' });
        blaettern(true, () => {
          e = n;
          wneu();
          minis();
        });
      }
      sag(r.t || w(held < 0 ? 'startetmenue' : 'startet'));
    });
  Object.assign(WTU, {
    ewahl: (was, x) =>
      arbeite('', async () => {
        await sichern();
        await tu(was, x);
      }),
    eblatt: n =>
      arbeite('', async () => {
        if (+n !== e.blatt || suche || karte) await blatt(+n);
      }),
    eweiter: () =>
      arbeite('', async () => {
        await sichern();
        const f = leer();
        if (f) {
          sag(w('leer'), true);
          const x = document.querySelector(`[data-we="t:${f}"]`);
          if (x) x.focus();
          return;
        }
        if (e.blatt < 6) return blatt(e.blatt + 1);
        const r = await gang('bauen', { vorlage: 'quest', werte: e.werte, deutsch: e.deutsch, ordner: e.ordner });
        if (!r) return;
        if (r.fehlt) {
          sag(r.fehlt[0].n + ': ' + r.fehlt[0].t, true);
          return;
        }
        const n = await ruf('erstertun', { was: 'gebaut', wert: r.ordner });
        blaettern(true, () => {
          e = n;
          wneu();
          minis();
        });
      }),
    ezahl: (was, r) =>
      arbeite('', () => {
        const x = was === 'anzahl' ? e.tat.anzahl : +e[was],
          s = was === 'anzahl' ? 1 : 100;
        return tu(was, Math.max(0, x + r * s));
      }),
    esuch: was => {
      suche = { was, t: '' };
      karte = null;
      treffer = [];
      rechts();
      $('#esuche').focus();
      such().catch(f => sag(f.message, true));
    },
    enimm: i =>
      arbeite('', async () => {
        const was = suche.was,
          x = +i < 0 ? 0 : treffer[+i].w;
        suche = null;
        await tu(was, x);
      }),
    ekarte: was =>
      arbeite('', async () => {
        await sichern();
        karte = { was };
        suche = null;
        Baukarte.vergiss();
        rechts();
      }),
    ezu: () => {
      suche = karte = null;
      neu();
    },
    elos: los,
    ezip: async () => {
      alt = true;
      await WTU.wz('baukasten', { projekt: e.ordner });
      await WTU.bgeh(4);
    },
    eneu: () =>
      arbeite('', async () => {
        const n = await ruf('erstertun', { was: 'neu' });
        suche = karte = null;
        blaettern(false, () => {
          e = n;
          wneu();
          minis();
        });
      }),
    ebau: () => {
      alt = true;
      return WTU.wz('baukasten', { projekt: e.ordner });
    },
    edazu: async art => {
      alt = true;
      const r = await arbeite('', () => ruf('ersterdazu', { art }));
      if (r) await WTU.wz('baukasten', { projekt: e.ordner, werte: r.werte, wahl: 's:' + r.wahl });
    },
  });
}
