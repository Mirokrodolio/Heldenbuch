'use strict';
{
  const q = new URLSearchParams(location.search),
    EN = q.has('en'),
    t = (de, en) => (EN ? en : de),
    $ = s => document.querySelector(s),
    host = window.chrome && chrome.webview,
    warten = {};
  let nr = 0;
  document.documentElement.lang = EN ? 'en' : 'de';
  if (host)
    host.addEventListener('message', e => {
      const m = e.data,
        o = warten[m.id];
      if (!o) return;
      delete warten[m.id];
      m.ok ? o[0](m.wert) : o[1](new Error(m.text));
    });
  const ruf = (tu, d) =>
    host
      ? new Promise((r, x) => {
          const id = ++nr;
          warten[id] = [r, x];
          host.postMessage({ id, tu, d });
        })
      : fetch('/ruf', { method: 'POST', headers: { 'X-Buch': q.get('k') }, body: JSON.stringify({ tu, d }) })
          .then(r => r.json())
          .then(j => {
            if (!j.ok) throw new Error(j.text);
            return j.wert;
          });
  const ruhe = ms => new Promise(r => setTimeout(r, ms));
  const zeige = (titel, satz, { teil, schritt = '', knopf, tat } = {}) => {
    $('#zettel h1').textContent = titel;
    $('#satz').textContent = satz;
    $('#schritt').textContent = schritt;
    const b = $('#balken');
    b.hidden = teil === undefined;
    if (teil !== undefined) {
      b.firstChild.style.width = 100 * teil + '%';
      b.setAttribute('aria-valuenow', Math.round(100 * teil));
    }
    const k = $('#tat');
    k.hidden = !knopf;
    k.textContent = knopf || '';
    k.onclick = tat || null;
    $('#wege').hidden = !knopf;
    if (knopf && document.activeElement !== k) k.focus();
  };
  const MOMENT = t('Einen Moment', 'One moment'),
    HOLE = t(
      'Ich hole die Bilder aus deinem Sacred. Das mache ich nur beim ersten Mal.',
      'I am fetching the pictures from your Sacred. This only happens the first time.',
    );
  $('#einfach').textContent = t('Ohne Buch öffnen', 'Open without the book');
  $('#einfach').onclick = () => ruf('einrichteinfach');
  $('#weg').title = t('Schließen', 'Close');
  if (!EN) $('#weg').setAttribute('aria-label', 'Schließen');
  else $('#weg').setAttribute('aria-label', 'Close');
  const ANTEIL = 0.3;

  const ordner = async () => {
    try {
      const w = await ruf('ordner');
      if (w) return anfang();
    } catch (e) {
      zeige(t('Hier ist kein Sacred', 'No Sacred here'), e.message, {
        knopf: t('Anderen Ordner zeigen', 'Show another folder'),
        tat: ordner,
      });
    }
  };
  async function anfang() {
    const s = await ruf('einricht');
    if (s.mangel === 'ordner')
      return zeige(
        t('Wo liegt Sacred?', 'Where is Sacred?'),
        t(
          'Das Buch zeigt Figuren und Bilder aus deinem eigenen Spiel. Zeig mir den Ordner mit der sacred.exe.',
          'The book shows figures and pictures from your own game. Show me the folder with sacred.exe.',
        ),
        { knopf: t('Ordner zeigen', 'Show the folder'), tat: ordner },
      );
    if (s.mangel)
      return zeige(
        t('Hier fehlt etwas', 'Something is missing'),
        t(
          `In deinem Sacred-Ordner fehlt die Datei PAK\\${s.mangel}. Ohne sie habe ich keine Bilder. Vielleicht ist das Spiel nicht ganz installiert.`,
          `The file PAK\\${s.mangel} is missing in your Sacred folder. Without it I have no pictures. Maybe the game is not fully installed.`,
        ),
        { knopf: t('Anderen Ordner zeigen', 'Show another folder'), tat: ordner },
      );
    await ruf('einrichtlos');
    return holen();
  }
  async function holen() {
    for (;;) {
      const s = await ruf('einricht'),
        x = s.teil;
      if (s.fehler)
        return zeige(t('Das hat nicht geklappt', 'That did not work'), s.fehler, {
          knopf: t('Noch einmal', 'Try again'),
          tat: anfang,
        });
      zeige(MOMENT, HOLE, {
        teil: ANTEIL * x,
        schritt:
          x < 0.35
            ? t('Helden und Rüstungen', 'Heroes and armour')
            : x < 0.8
              ? t('Stoffe und Farben', 'Cloth and colours')
              : t('Landschaften und Karte', 'Landscapes and map'),
      });
      if (s.da) {
        q.set('malen', '1');
        location.replace('einrichten.html?' + q);
        return;
      }
      await ruhe(120);
    }
  }
  async function malen() {
    zeige(MOMENT, HOLE, { teil: ANTEIL, schritt: t('Gegenstände', 'Items') });
    await ladeDaten();
    const erste = new Map();
    for (const d of Daten.alle) if (!erste.has(d.b)) erste.set(d.b, d);
    const l = [...erste],
      n = l.length;
    let i = 0,
      stapel = [],
      offen = [];
    const weg = async () => {
      const s = stapel;
      stapel = [];
      if (!s.length) return;
      offen.push(ruf('einrichtbild', { l: s }));
      if (offen.length > 3) await offen.shift();
    };
    for (const [b, d] of l) {
      let u = '';
      try {
        u = await Bildchen.hole(d);
      } catch {}
      Bildchen.lager = {};
      if (u.startsWith('data:image/webp')) stapel.push([b, u.slice(u.indexOf(',') + 1)]);
      i++;
      if (stapel.length >= 24) await weg();
      if (i % 12 === 0) {
        zeige(MOMENT, HOLE, {
          teil: ANTEIL + ((1 - ANTEIL) * i) / n,
          schritt: t(`Gegenstände, ${i} von ${n}`, `Items, ${i} of ${n}`),
        });
        await ruhe(0);
      }
    }
    await weg();
    await Promise.all(offen);
    const seite = await ruf('einrichtfertig');
    zeige(t('Fertig', 'Done'), t('Viel Spaß mit deinem Buch.', 'Enjoy your book.'), { teil: 1 });
    await ruhe(500);
    q.delete('malen');
    q.delete('en');
    location.replace(seite + (q.toString() ? '?' + q : ''));
  }
  (q.has('malen') ? malen() : anfang()).catch(e => {
    console.error(e);
    zeige(t('Das hat nicht geklappt', 'That did not work'), e.message, {
      knopf: t('Noch einmal', 'Try again'),
      tat: () => {
        q.delete('malen');
        location.replace('einrichten.html?' + q);
      },
    });
  });
}
