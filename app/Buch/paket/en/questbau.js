'use strict';
const kbild = id => `<img src="kreaturen/${esc(id)}.webp" data-kr alt="" draggable="false">`;
document.addEventListener(
  'error',
  e => {
    if (e.target.matches && e.target.matches('img[data-kr]')) e.target.remove();
  },
  true,
);

const Questbau = (() => {
  let wahl = 'quest',
    en = true,
    b = null;
  const ART = { reden: 'Talk', besiegen: 'Fight', bringen: 'Bring', gehen: 'Go there', boss: 'Boss' },
    FRAGE = {
      reden: 'Talk to someone',
      besiegen: 'Beat enemies',
      bringen: 'Bring something',
      gehen: 'Go to a place',
      boss: 'Beat a boss',
    };
  const S = () => b.w.listen.schritte,
    P = () => b.w.listen.leute,
    person = id => P().find(p => p.id === id),
    t = (z, f) => (en ? z[f + '_en'] || z[f] : z[f] || z[f + '_en']) || '',
    frei = (l, k) => {
      let n = 1;
      while (l.some(z => z.id === k + n)) n++;
      return k + n;
    };
  const nr = () =>
      wahl[0] === 's'
        ? S().findIndex(z => 's:' + z.id === wahl)
        : wahl[0] === 'p'
          ? P().findIndex(z => 'p:' + z.id === wahl)
          : -1,
    fehltIn = (liste, i) => b.schau && b.fehler.alle && b.schau.fehlt.some(f => f.feld.startsWith(`${liste}#${i + 1}.`));
  const bildZu = z => {
    if (z.art === 'gehen')
      return z.ort && Baukarte.hat(z.ort)
        ? `<span class="qbild" data-mini="${esc(z.ort)}"><span></span></span>`
        : '<span class="qbild"></span>';
    if (z.art === 'bringen') return `<span class="qbild ding">${z.ding && D(+z.ding) ? bild(D(+z.ding)) : ''}</span>`;
    const p = z.art === 'reden' ? person(z.wer) : null;
    return `<span class="qbild">${z.art === 'reden' ? (p ? kbild(p.aussehen) : '') : z.kreatur ? kbild(z.kreatur) : ''}</span>`;
  };
  const ziel = x =>
    x === 'sieg'
      ? 'Quest done'
      : x === 'ende'
        ? 'Quest ends without a reward'
        : x === 'bleib'
          ? 'keep talking'
          : (i => (i < 0 ? '' : `go on with step ${i + 1}`))(S().findIndex(z => z.id === x));
  const sprung = z =>
    z.art === 'reden'
      ? [1, 2, 3]
          .filter(i => (z['a' + i] || z[`a${i}_en`]) && z[`a${i}_dann`] && !['weiter', 'bleib'].includes(z[`a${i}_dann`]))
          .map(i => `“${esc(t(z, 'a' + i))}”: ${ziel(z[`a${i}_dann`])}`)
      : z.danach && z.danach !== 'weiter'
        ? [`Then: ${ziel(z.danach)}`]
        : [];
  const wo = (z, i) => {
      const n = b.schau && b.schau.namen[`schritte#${i + 1}.ort`];
      return n && n.gut !== false && z.ort && !ohneOrt(z) ? esc(n.n) : '';
    },
    ohneOrt = z => z.art === 'reden' || (z.art === 'besiegen' && z.wo === 'ueberall') || (z.art === 'bringen' && z.liegt !== '1');
  const links = () => {
    const e = b.w.einzeln,
      q = b.schau && b.schau.saetze,
      lohn = [
        +e.gold ? `${(+e.gold).toLocaleString('en-GB')} gold` : '',
        +e.erfahrung ? `${(+e.erfahrung).toLocaleString('en-GB')} experience` : '',
        e.ding && D(+e.ding) ? dname(D(+e.ding)) : '',
      ]
        .filter(Boolean)
        .join(', ');
    return `<div class="modtext questseite"><button class="qkopf" data-tu="qwahl:quest" aria-pressed="${wahl === 'quest'}"><h1>${esc(t(e, 'titel') || 'Your quest')}</h1><p class="leise">${lohn ? `Reward: ${esc(lohn)}` : 'No reward yet'}</p></button><div class="rolle" id="wlinks"><ol class="qliste">${S()
      .map((z, i) => {
        const nie = b.schau && b.schau.nie && b.schau.nie.includes(i + 1),
          s = q && q.length === S().length ? q[i] : FRAGE[z.art];
        return `<li class="${'s:' + z.id === wahl ? 'an' : ''}"><button class="qz" data-tu="qwahl:s:${esc(z.id)}">${bildZu(z)}<span><b>${i + 1}. ${esc(s)}</b>${[
          wo(z, i),
          ...sprung(z),
        ]
          .filter(Boolean)
          .map(x => `<small>${x}</small>`)
          .join(
            '',
          )}${nie ? '<small class="rot">Nothing leads here.</small>' : ''}${fehltIn('schritte', i) ? '<small class="rot">Something is still missing here.</small>' : ''}</span></button><span class="qtun"><button data-tu="qschieb:${i}:-1" aria-label="Move up" ${i ? '' : 'disabled'}>▲</button><button data-tu="qschieb:${i}:1" aria-label="Move down" ${i < S().length - 1 ? '' : 'disabled'}>▼</button><button data-tu="qweg:s:${i}" aria-label="Delete step">✕</button></span></li>`;
      })
      .join('')}</ol>${
      S().length < 20
        ? `<div class="qneu"><b>New step</b>${Object.entries(ART)
            .map(([k, n]) => `<button class="link klein" data-tu="qneu:${k}">${n}</button>`)
            .join('')}</div>`
        : ''
    }<h3 class="abschnitt">People</h3><ol class="qliste">${P()
      .map(
        (p, i) =>
          `<li class="${'p:' + p.id === wahl ? 'an' : ''}"><button class="qz" data-tu="qwahl:p:${esc(p.id)}"><span class="qbild">${kbild(p.aussehen)}</span><span><b>${esc(t(p, 'name') || 'No name yet')}</b><small>${esc(b.schau && b.schau.namen[`leute#${i + 1}.ort`] ? b.schau.namen[`leute#${i + 1}.ort`].n : p.ort ? '' : 'Has no place yet')}</small>${fehltIn('leute', i) ? '<small class="rot">Something is still missing here.</small>' : ''}</span></button><span class="qtun"><button data-tu="qweg:p:${i}" aria-label="Delete person">✕</button></span></li>`,
      )
      .join(
        '',
      )}</ol>${P().length < 10 ? '<div class="qneu"><button class="link klein" data-tu="qperson">New person</button></div>' : ''}</div>${b.fuss()}</div>`;
  };
  const optionen = (l, x) =>
    l.map(([k, n]) => `<option value="${esc(k)}" ${k === x ? 'selected' : ''}>${esc(n)}</option>`).join('');
  const dann = (wo, x, antwort) =>
    `<div class="feld quer"><b class="fn">Then</b><select data-we="q:${wo}" aria-label="Then">${optionen(
      [
        ['weiter', nr() === S().length - 1 ? 'Quest done' : 'Next step'],
        ...(antwort ? [['bleib', 'Keep talking']] : []),
        ...(nr() === S().length - 1 ? [] : [['sieg', 'Quest done']]),
        ['ende', 'Quest ends without a reward'],
        ...S()
          .map((z, i) => [z.id, `Step ${i + 1}: ${(b.schau && b.schau.saetze && b.schau.saetze[i]) || FRAGE[z.art]}`])
          .filter(([k]) => k !== S()[nr()].id),
      ],
      x || 'weiter',
    )}</select></div>`;
  const felder = (unter, wo, z) =>
    unter
      .filter(
        u =>
          u.id !== 'id' &&
          !u.en &&
          (!u.bei || u.bei.includes(z.art)) &&
          !/^a\d/.test(u.id) &&
          u.id !== 'danach' &&
          u.id !== 'art' &&
          !(u.id === 'ort' && ((z.art === 'besiegen' && z.wo === 'ueberall') || (z.art === 'bringen' && z.liegt !== '1'))) &&
          !(u.id === 'gefolge_art' && !+z.gefolge),
      )
      .map(u => {
        if (u.id === 'wer')
          return `<div class="feld quer"><b class="fn">${z.art === 'reden' ? 'Talk to' : 'Bring it to'}</b><select data-we="q:${wo}wer" aria-label="Person">${optionen([...P().map(p => [p.id, t(p, 'name') || 'No name yet']), ['neu', 'New person …']], z.wer)}</select></div>`;
        const d = unter.find(x => x.id === u.id + '_en');
        return b.feld(en && d ? { ...d, n: u.n, h: u.h } : u, wo + (en && d ? d.id : u.id), en && d ? z[u.id] : '');
      })
      .join('');
  const antworten = (f, wo, z) => {
    const n = [1, 2, 3].filter(i => i === 1 || z['a' + i] || z[`a${i}_en`] || z[`a${i}_offen`]);
    return `<h3 class="abschnitt">The player's answers</h3>${n
      .map(i => {
        const q = k => {
          const u = f.unter.find(x => x.id === `a${i}${k}`),
            d = f.unter.find(x => x.id === `a${i}${k}_en`);
          return b.feld(en && d ? { ...d, n: u.n, h: u.h } : u, wo + (en && d ? d.id : u.id), en && d ? z[u.id] : '');
        };
        return `<div class="zeilenkasten">${i > 1 ? `<div class="zeil"><b></b><button class="link klein" data-tu="qantwortweg:${i}">Remove</button></div>` : ''}${q('')}${q('_sagt')}${dann(`${wo}a${i}_dann`, z[`a${i}_dann`], true)}${q('_gold')}</div>`;
      })
      .join('')}${n.length < 3 ? '<button class="link klein" data-tu="qantwort">Another answer</button>' : ''}`;
  };
  const form = () => {
    const i = nr(),
      v = b.v,
      spr = `<span class="rechtsaussen">${wort('qsprache:0', 'Deutsch', !en)} ${wort('qsprache:1', 'English', en)}</span>`;
    if (wahl !== 'quest' && i < 0) wahl = 'quest';
    if (wahl === 'quest') {
      const u = v.felder.filter(f => f.art !== 'Liste');
      return `<div class="arten"><b>Title and reward</b>${spr}</div><div class="rolle formular" id="wliste">${felder(
        u.filter(f => !f.selten),
        '',
        b.w.einzeln,
      )}<details class="bmehr" ${b.mehr ? 'open' : ''}><summary>More settings</summary>${felder(
        u.filter(f => f.selten),
        '',
        b.w.einzeln,
      )}</details></div>`;
    }
    const liste = wahl[0] === 's' ? 'schritte' : 'leute',
      z = b.w.listen[liste][i],
      f = v.felder.find(x => x.id === liste),
      wo = `${liste}#${i + 1}.`;
    return `<div class="arten"><b>${liste === 'leute' ? esc(t(z, 'name') || 'New person') : `Step ${i + 1}: ${FRAGE[z.art]}`}</b>${spr}</div><div class="rolle formular" id="wliste">${felder(f.unter, wo, z)}${liste === 'leute' ? '' : z.art === 'reden' ? antworten(f, wo, z) : dann(wo + 'danach', z.danach, false)}</div>`;
  };
  const neu = () => {
    b.gemacht();
    b.malen();
  };
  const personNeu = () => {
    const id = frei(P(), 'p');
    P().push({ ...Object.fromEntries(b.v.felder.find(f => f.id === 'leute').unter.map(u => [u.id, ''])), id, aussehen: '640' });
    return id;
  };
  Object.assign(WTU, {
    qwahl: (k, id) => {
      wahl = id ? k + ':' + id : k;
      b.schliesse();
      b.malen(true);
    },
    qsprache: x => {
      en = x === '1';
      b.malen();
    },
    qneu: art =>
      arbeite('', async () => {
        const z = await ruf('bauzeile', { vorlage: 'quest', feld: 'schritte' }),
          i = nr(),
          wohin = wahl[0] === 's' && i >= 0 ? i + 1 : S().length;
        z.id = frei(S(), 's');
        z.art = art;
        if (art === 'reden' || art === 'bringen') {
          if (!P().length) personNeu();
          z.wer = P()[0].id;
        }
        if (art === 'besiegen') z.anzahl = '3';
        if (art === 'boss') z.kreatur = '38';
        S().splice(wohin, 0, z);
        wahl = 's:' + z.id;
        b.schliesse();
        neu();
      }),
    qschieb: (i, r) => {
      const l = S(),
        z = l.splice(+i, 1)[0];
      l.splice(+i + +r, 0, z);
      neu();
    },
    qweg: async (art, i) => {
      if (art === 's') {
        const z = S()[+i];
        S().splice(+i, 1);
        for (const x of S()) {
          if (x.danach === z.id) x.danach = 'weiter';
          for (const n of [1, 2, 3]) if (x[`a${n}_dann`] === z.id) x[`a${n}_dann`] = 'weiter';
        }
        if (wahl === 's:' + z.id) wahl = S().length ? 's:' + S()[Math.min(+i, S().length - 1)].id : 'quest';
        b.schliesse();
        return neu();
      }
      const p = P()[+i];
      if (S().some(z => z.wer === p.id && (z.art === 'reden' || z.art === 'bringen')))
        return sag(`${t(p, 'name') || 'This person'} is still needed in a step.`, true);
      P().splice(+i, 1);
      if (wahl === 'p:' + p.id) wahl = 'quest';
      b.schliesse();
      neu();
    },
    qperson: () => {
      wahl = 'p:' + personNeu();
      b.schliesse();
      neu();
    },
    qantwort: () => {
      const z = S()[nr()],
        i = z.a2 || z.a2_en || z.a2_offen ? 3 : 2;
      z[`a${i}_offen`] = '1';
      b.malen();
      const e = document.querySelector(`[data-we="b:schritte#${nr() + 1}.a${i}${en ? '_en' : ''}"]`);
      if (e) {
        e.scrollIntoView({ block: 'center' });
        e.focus();
      }
    },
    qantwortweg: i => {
      const z = S()[nr()];
      for (const k of ['', '_en', '_sagt', '_sagt_en', '_offen']) z[`a${i}${k}`] = '';
      z[`a${i}_dann`] = 'weiter';
      z[`a${i}_gold`] = '0';
      neu();
    },
  });
  return {
    bild: (x, z) => {
      b = x;
      return bildZu(z);
    },
    links: x => {
      b = x;
      return links();
    },
    form: x => {
      b = x;
      return form();
    },
    anfang: (g, x) => {
      b = x;
      wahl = 'quest';
      en = true;
    },
    waehle: (x, was) => {
      b = x;
      wahl = was;
    },
    setzt: (k, x) => {
      const m = k.match(/^(.+)#(\d+)\.(.+)$/),
        z = b.w.listen[m[1]][m[2] - 1];
      z[m[3]] = x === 'neu' && m[3] === 'wer' ? personNeu() : x;
      if (x === 'neu') wahl = 'p:' + z.wer;
      neu();
    },
    zeige: f => {
      const m = f.match(/^(\w+)#(\d+)\./);
      wahl = m ? (m[1] === 'leute' ? 'p:' : 's:') + b.w.listen[m[1]][m[2] - 1].id : 'quest';
      en = /_en$/.test(f);
    },
    wahl: () => wahl,
    marken: () => [
      ...P().map((p, i) => ({
        wo: `leute#${i + 1}.ort`,
        ort: p.ort,
        n: p.name,
        bild: kbild(p.aussehen),
        tu: 'qwahl:p:' + p.id,
        an: wahl === 'p:' + p.id,
      })),
      ...S().map((z, i) => ({
        wo: `schritte#${i + 1}.ort`,
        ort: ohneOrt(z) ? '' : z.ort,
        n: `Step ${i + 1}`,
        z: String(i + 1),
        tu: 'qwahl:s:' + z.id,
        an: wahl === 's:' + z.id,
      })),
    ],
  };
})();
