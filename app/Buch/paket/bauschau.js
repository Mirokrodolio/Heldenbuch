'use strict';
const Bauschau = (() => {
  let b = null,
    seite = 0,
    meldung = '',
    zu = false,
    uhr = 0,
    letzte = '';
  const E = f => (b.w.einzeln[f] || '').trim(),
    Li = f => b.w.listen[f] || [],
    N = (x, sonst = 0) => {
      const n = parseFloat(String(x ?? '').replace(',', '.'));
      return isNaN(n) ? sonst : n;
    },
    zeilen = t => esc(t).replace(/\n/g, '<br>'),
    name = wo => ((b.schau && b.schau.namen[wo]) || {}).n || '';
  const figur = (k, n, art = '', gross = 1) =>
      `<span class="spfig ${art}" style="--g:${gross}">${n ? `<b>${esc(n)}</b>` : ''}${k ? kbild(k) : ''}</span>`,
    szene = (innen, k = '') => (letzte = `<div class="spszene ${k}">${innen}</div>`),
    tafel = (t, s) => `<div class="sptafel"><b>${esc(t)}</b>${s ? `<span>${zeilen(s)}</span>` : ''}</div>`;
  const reden = (k, wer, text, antworten) =>
    `<div class="spreden"><span class="spkopf">${k ? kbild(k) : ''}</span><div><b>${esc(wer)}</b><p>${zeilen(text)}</p></div><footer>${antworten.map(([n, tu]) => `<button ${tu ? `data-tu="${tu}"` : 'disabled'}>${esc(n)}</button>`).join('')}</footer></div>`;
  const fenster = (titel, innen, hin) =>
      `<div class="spfenster"><header>${esc(titel)}<button data-tu="bsp:zu" aria-label="Schließen">✕</button></header>${innen}${hin ? `<small>${esc(hin)}</small>` : ''}</div>`,
    taste = () => (b.v.felder.find(f => f.id === 'taste').auswahl.find(a => a[0] === E('taste')) || ['', ''])[1],
    tastenknopf = () => `<button class="sptaste" data-tu="bsp:auf">Drück ${esc(taste())}</button>`;
  const balken = (n, x) => {
    const h = Math.min(1, x / 4),
      g = v => v.toLocaleString('de-DE');
    return `<div class="spbalken"><span>${n}</span><i style="--w:${h * 100}%"><em></em></i><b>${g(x)} ×</b></div>`;
  };
  const ART = {
    haendler: () => {
      const w = E('art') === 'haendler' ? Li('ware').filter(z => D(+z.ding)) : [];
      return (
        szene(figur(E('aussehen'), E('name'), 'mitte'), w.length ? 'flach' : '') +
        (w.length
          ? `<h3 class="abschnitt">Das verkauft er</h3><div class="spware">${w.map(z => `<span class="fach" title="${esc(dname(D(+z.ding)))}">${bild(D(+z.ding))}</span>`).join('')}</div>`
          : '')
      );
    },
    gespraech: () => {
      const f = Li('fragen').filter(z => (z.frage || '').trim()),
        gibt = N(E('gold')) > 0 || E('ding'),
        q = seite > 0 && f[seite - 1];
      if (seite > 0 && !q && seite !== 9) seite = 0;
      const zur = ['Zurück', 'bsp:0'];
      return (
        szene(
          figur(E('aussehen'), E('name'), 'mitte tief') +
            reden(
              E('aussehen'),
              E('name'),
              seite === 9 ? E('geschenktext') : q ? q.antwort || '…' : E('begruessung'),
              seite === 9 || q
                ? [zur]
                : [
                    ...f.map((z, i) => [z.frage, 'bsp:' + (i + 1)]),
                    ...(gibt ? [['Ein Geschenk?', 'bsp:9']] : []),
                    [E('abschied') || 'Leb wohl', 'bsp:0'],
                  ],
            ),
        ) + (f.length || gibt ? '<p class="leise">Klick auf die grünen Antworten.</p>' : '')
      );
    },
    boss: () => {
      const n = Math.min(6, N(E('gefolge'))),
        l = [
          ['-9rem', '1rem'],
          ['9rem', '1rem'],
          ['-6rem', '4.4rem'],
          ['6rem', '4.4rem'],
          ['-13rem', '4rem'],
          ['13rem', '4rem'],
        ];
      return szene(
        (E('ruf') ? tafel(E('name'), E('ruf')) : '') +
          l
            .slice(0, n)
            .map(([x, y]) => `<span class="spneben" style="--x:${x};--y:${y}">${figur(E('gefolge_art'), '')}</span>`)
            .join('') +
          figur(E('kreatur'), '', 'mitte tief', Math.max(0.7, Math.min(1.7, N(E('groesse'), 1)))) +
          `<div class="spziel">[${esc(E('stufe'))}] ${esc(E('name'))}</div>`,
      );
    },
    beute: () => {
      const d = D(+E('ding')),
        l =
          E('wer') === 'bestimmte'
            ? Li('gegner')
                .map(z => z.kreatur)
                .filter(Boolean)
            : [38, 512, 32];
      return szene(
        d
          ? l
              .slice(0, 3)
              .map(
                (k, i, a) =>
                  `<span class="spneben" style="--x:${(i - (a.length - 1) / 2) * 9}rem;--y:-2rem">${figur(k, '')}</span>`,
              )
              .join('') + `<span class="spding">${bild(d)}<b>${esc(dname(d))}</b></span>`
          : `<p class="spleer">Such links aus, was fallen soll.</p>`,
      );
    },
    gegnerwerte: () => {
      const l = Li('gegner')
        .map((z, i) => [z, i])
        .filter(([z]) => z.kreatur);
      return l.length
        ? `<div class="spwerte">${l.map(([z, i]) => `<div><span class="qbild">${kbild(z.kreatur)}</span><div><b>${esc(name(`gegner#${i + 1}.kreatur`))}</b>${balken('Hält aus', N(z.leben, 1))}${balken('Schaden', N(z.schaden, 1))}</div></div>`).join('')}</div><p class="leise">Der Strich zeigt, wie es sonst im Spiel ist.</p>`
        : szene('<p class="spleer">Such links einen Gegner aus.</p>');
    },
    text: () => {
      const l = Li('texte')
        .map((z, i) => [z, i])
        .filter(([z]) => z.text);
      return l.length
        ? l
            .map(
              ([z, i]) =>
                `<div class="spvorher"><div><small>Vorher</small><p>${zeilen(name(`texte#${i + 1}.text`))}</p></div><div><small>Nachher</small><p>${zeilen(z.neu || '…')}</p></div></div>`,
            )
            .join('')
        : szene('<p class="spleer">Such links einen Text aus dem Spiel aus.</p>');
    },
    fenster: () =>
      szene(
        (meldung ? tafel(E('titel'), meldung) : '') +
          (zu
            ? tastenknopf()
            : fenster(
                E('titel'),
                `<p>${zeilen(E('text'))}</p>${Li('knoepfe')
                  .map((z, i) => `<button class="spknopf" data-tu="bsp:k:${i}">${esc(z.name || '…')}</button>`)
                  .join('')}`,
              )),
      ) + (zu ? '' : '<p class="leise">Klick auf die Knöpfe.</p>'),
    reisepunkt: () =>
      szene(
        zu
          ? tastenknopf()
          : fenster(
              E('titel'),
              Li('orte')
                .map(
                  (z, i) =>
                    `<button class="spknopf" data-tu="bsp:reise:${i}">${esc(z.name || name(`orte#${i + 1}.ort`) || '…')}</button>`,
                )
                .join('') || '<p>Klick auf die Karte, dann stehen hier deine Ziele.</p>',
              N(E('preis')) ? `Jede Reise kostet ${E('preis')} Gold.` : '',
            ),
      ),
    leer: () => szene(zu ? tastenknopf() : tafel('Leerer Mod', E('meldung')) + tastenknopf()),
    aufstellen: () => {
      const l = Li('figuren').filter(z => z.kreatur);
      return szene(
        l.length
          ? l
              .slice(0, 5)
              .map(
                (z, i, a) =>
                  `<span class="spneben" style="--x:${(i - (a.length - 1) / 2) * 6.6}rem;--y:${i % 2 ? 2.4 : -1}rem">${figur(z.kreatur, Platzbau.name(b, z, Li('figuren').indexOf(z)))}</span>`,
              )
              .join('')
          : '<p class="spleer">Hier steht noch niemand.</p>',
      );
    },
    quest: () => {
      const l = Li('schritte'),
        wahl = Questbau.wahl(),
        i = Math.max(
          0,
          l.findIndex(z => 's:' + z.id === wahl),
        ),
        z = l[i];
      if (!z) return szene('<p class="spleer">Leg links einen Schritt an.</p>');
      const t = f => (z[f] || z[f + '_en'] || '').trim(),
        p = Li('leute').find(x => x.id === z.wer),
        satz = j => (l[j].aufgabe || l[j].aufgabe_en || '').trim() || (b.schau && b.schau.saetze && b.schau.saetze[j]) || '',
        wer = p ? p.name || p.name_en : '';
      let oben;
      if (z.art === 'reden') {
        const a = [1, 2, 3].filter(n => t('a' + n)),
          s = seite > 0 && t(`a${seite}_sagt`);
        oben = szene(
          meldung
            ? tafel(E('titel') || E('titel_en'), meldung) + figur(p && p.aussehen, wer, 'mitte tief')
            : figur(p && p.aussehen, wer, 'mitte tief') +
                reden(
                  p && p.aussehen,
                  wer,
                  s || t('text') || '…',
                  s
                    ? [['Zurück', 'bsp:0']]
                    : a.length
                      ? a.map(n => [
                          t('a' + n),
                          t(`a${n}_sagt`) ? 'bsp:' + n : (z[`a${n}_dann`] || 'weiter') === 'bleib' ? '' : 'bsp:dann:' + n,
                        ])
                      : [['Leb wohl', '']],
                ),
        );
      } else if (z.art === 'bringen')
        oben = szene(
          figur(p && p.aussehen, wer, 'mitte tief') +
            reden(
              p && p.aussehen,
              wer,
              seite ? t('dank') || '…' : t('text') || '…',
              seite ? [['Zurück', 'bsp:0']] : [[t('knopf') || 'Hier, bitte', 'bsp:1']],
            ),
        );
      else if (z.art === 'gehen')
        oben = szene(
          t('ankunft')
            ? tafel(E('titel') || E('titel_en'), t('ankunft'))
            : '<p class="spleer">Der Held kommt an, und es geht weiter.</p>',
        );
      else if (z.art === 'boss')
        oben = szene(
          (t('ruf') ? tafel(t('name'), t('ruf')) : '') +
            figur(z.kreatur, '', 'mitte tief', Math.max(0.7, Math.min(1.7, N(z.groesse, 1)))) +
            `<div class="spziel">${esc(t('name') || 'Boss')}</div>`,
        );
      else
        oben = szene(
          [...Array(Math.min(4, Math.max(1, N(z.anzahl, 1))))]
            .map(
              (x, n, a) =>
                `<span class="spneben" style="--x:${(n - (a.length - 1) / 2) * 7}rem;--y:${n % 2 ? 1.6 : -1}rem">${figur(z.kreatur, '')}</span>`,
            )
            .join(''),
        );
      return `${oben}<div class="spbuch"><small>Im Questbuch</small><h3>${esc(E('titel') || E('titel_en'))}</h3>${l
        .slice(0, i + 1)
        .map((x, j) => `<p class="${j < i ? 'fertig' : ''}">${esc(satz(j))}</p>`)
        .join('')}</div>`;
    },
  };
  const bildvon = x => {
    b = x;
    seite = 0;
    meldung = '';
    zu = false;
    const id = b.v.id,
      r =
        id === 'text'
          ? Li('texte')
              .filter(z => z.neu)
              .slice(0, 1)
              .map(z => tafel(name('texte#1.text').slice(0, 60), z.neu))
              .join('')
          : id === 'gegnerwerte'
            ? Li('gegner')
                .map((z, i) => [z, i])
                .filter(([z]) => z.kreatur)
                .slice(0, 3)
                .map(
                  ([z, i], n, a) =>
                    `<span class="spneben" style="--x:${(n - (a.length - 1) / 2) * 9}rem;--y:1rem">${figur(z.kreatur, name(`gegner#${i + 1}.kreatur`))}</span>`,
                )
                .join('')
            : '';
    if (r) szene(r);
    else ART[id]();
    return letzte;
  };
  const innen = () => {
    const t = (b.schau && b.schau.tut) || [];
    return `${ART[b.v.id]()}${t.length ? `<ul class="sptut">${t.map(x => `<li>${esc(x)}</li>`).join('')}</ul>` : ''}`;
  };
  const neu = () => {
    const e = $('#bschau');
    if (e && b) {
      const y = e.scrollTop;
      e.innerHTML = innen();
      e.scrollTop = y;
    }
  };
  WTU.bsp = (was, i) => {
    if (was === 'zu' || was === 'auf') {
      zu = was === 'zu';
      meldung = '';
    } else if (was === 'k') {
      const z = Li('knoepfe')[+i],
        w = (z.wert || '').trim();
      if (z.was === 'schliessen') zu = true;
      else {
        meldung =
          z.was === 'gold'
            ? `Dein Held bekommt ${w || 100} Gold.`
            : z.was === 'tempo'
              ? `Dein Held läuft ${w || 30} Sekunden lang schneller.`
              : z.was === 'meldung'
                ? w || '…'
                : 'Das Leben deines Helden ist wieder voll.';
        clearTimeout(uhr);
        uhr = setTimeout(() => {
          meldung = '';
          neu();
        }, 3200);
      }
    } else if (was === 'dann') {
      const l = Li('schritte'),
        n = l.findIndex(z => 's:' + z.id === Questbau.wahl()),
        d = l[n][`a${i}_dann`] || 'weiter',
        z = d === 'weiter' ? l[n + 1] : l.find(q => q.id === d);
      if (z) return WTU.qwahl('s', z.id);
      meldung = d === 'ende' ? 'Die Quest endet ohne Belohnung.' : 'Quest geschafft!';
      clearTimeout(uhr);
      uhr = setTimeout(() => {
        meldung = '';
        neu();
      }, 3200);
    } else if (was === 'reise') {
      const z = Li('orte')[+i];
      if (z && z.ort) {
        WTU.bsicht('karte');
        Baukarte.zeigort(z.ort);
      }
      return;
    } else seite = +was;
    neu();
  };
  return {
    bild: bildvon,
    html: x => {
      b = x;
      return `<div class="rolle bschau" id="bschau">${innen()}</div>`;
    },
    frisch: x => {
      b = x;
      neu();
    },
    anfang: () => {
      seite = 0;
      meldung = '';
      zu = false;
    },
    seite0: () => {
      seite = 0;
      meldung = '';
    },
  };
})();
