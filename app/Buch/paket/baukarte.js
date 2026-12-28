'use strict';
const Baukarte = (() => {
  const FELD = 53.665631459994955,
    X0 = 25856,
    ST = 512,
    B = 51200,
    H = 25600,
    NAH = -2.2,
    FERN = 6,
    DORF = '180023, 136284, 0',
    bilder = new Map(),
    boeden = new Map();
  let e = null,
    c = null,
    o = { marken: [] },
    orte = null,
    blick = null,
    ziel = null,
    zug = null,
    bestellt = 0,
    vorlaeufig = null,
    wirfweg = false,
    gross = null,
    kaputt = 0,
    feld = null,
    satzuhr = 0,
    setznr = 0;
  const punkt = (tx, ty) => [4 * (tx - ty) + X0, 2 * (tx + ty)],
    stelle = (x, y) => {
      const d = (x - X0) / 4,
        s = y / 2;
      return [(s + d) / 2, (s - d) / 2];
    },
    lies = t => {
      const m = (t || '').match(/-?\d+/g);
      return m && m.length > 1 ? [m[0] / FELD, m[1] / FELD, +(m[2] || 0)] : null;
    },
    ortvon = (tx, ty) => `${Math.round((tx + 0.5) * FELD)}, ${Math.round((ty + 0.5) * FELD)}, 0`;
  const tief = t => {
    const p = lies(t);
    return !!p && p[2] > 0;
  };
  const klemm = (v, a, b) => Math.max(a, Math.min(b, v)),
    masse = () => ({ b: e.clientWidth, h: e.clientHeight, s: 2 ** blick.z }),
    hin = (x, y, m) => [(x - blick.x) / m.s + m.b / 2, (y - blick.y) / m.s + m.h / 2],
    her = (mx, my, m) => [blick.x + (mx - m.b / 2) * m.s, blick.y + (my - m.h / 2) * m.s];

  const hole = (z, x, y) => {
    const k = `${z}/${x}/${y}`;
    let b = bilder.get(k);
    if (b && b.s === 'fehler' && b.mal < 4 && Date.now() > b.wann) {
      bilder.delete(k);
      b = { ...b, neu: true };
    }
    if (b && !b.neu) return b;
    const n = { s: 'lauf', i: null, mal: b ? b.mal : 0 };
    bilder.set(k, n);
    ruf('baukarte', { s: z, x, y })
      .then(q => {
        if (!q) {
          n.s = 'leer';
          return;
        }
        const i = new Image();
        i.onload = () => {
          n.i = i;
          n.s = 'da';
          kaputt = 0;
          bitte();
        };
        i.src = q;
      })
      .catch(() => {
        n.s = 'fehler';
        n.mal++;
        n.wann = Date.now() + 2500 * n.mal;
        kaputt++;
        bitte();
        setTimeout(bitte, 2600 * n.mal);
      });
    if (bilder.size > 420)
      for (const [q, w] of bilder) {
        if (w.s !== 'lauf' && !q.startsWith('6/') && !q.startsWith('4/')) {
          bilder.delete(q);
          break;
        }
      }
    return n;
  };
  const da = (z, x, y) => {
    const b = bilder.get(`${z}/${x}/${y}`);
    return b && b.i;
  };
  const boden = (sx, sy) => {
    const k = sx + '/' + sy;
    if (!boeden.has(k)) {
      boeden.set(k, null);
      ruf('bauboden', { x: sx, y: sy })
        .then(t => {
          if (!t) return;
          const l = document.createElement('canvas');
          l.width = l.height = 64;
          const q = l.getContext('2d'),
            d = q.createImageData(64, 64);
          for (let i = 0; i < 4096; i++) if (t[i] !== '0') d.data.set([18, 9, 2, 118], i * 4);
          q.putImageData(d, 0, 0);
          boeden.set(k, { t, l });
          bitte();
        })
        .catch(() => {});
      if (boeden.size > 260) boeden.delete(boeden.keys().next().value);
    }
    return boeden.get(k);
  };

  const bitte = () => {
    if (!bestellt) bestellt = requestAnimationFrame(schritt);
  };
  const schritt = () => {
    bestellt = 0;
    if (!e || !e.isConnected) return;
    if (ziel) {
      const m = masse(),
        alt = blick.z,
        f = 0.24;
      blick.z += (ziel.z - blick.z) * f;
      const fertig = Math.abs(ziel.z - blick.z) < 0.008;
      if (fertig) blick.z = ziel.z;
      if (ziel.x !== undefined) {
        blick.x += (ziel.x - blick.x) * f;
        blick.y += (ziel.y - blick.y) * f;
        if (fertig && Math.hypot(ziel.x - blick.x, ziel.y - blick.y) < 2 ** blick.z) {
          blick.x = ziel.x;
          blick.y = ziel.y;
          ziel = null;
        }
      } else {
        const d = 2 ** alt - 2 ** blick.z;
        blick.x += (ziel.mx - m.b / 2) * d;
        blick.y += (ziel.my - m.h / 2) * d;
        if (fertig) ziel = null;
      }
      if (ziel) bitte();
    }
    male();
  };
  const male = () => {
    if (!e || !e.isConnected || !blick) return;
    const dpr = Math.min(2, window.devicePixelRatio || 1),
      m = masse();
    if (!m.b || !m.h) return;
    if (c.width !== Math.round(m.b * dpr) || c.height !== Math.round(m.h * dpr)) {
      c.width = Math.round(m.b * dpr);
      c.height = Math.round(m.h * dpr);
    }
    blick.x = klemm(blick.x, 0, B);
    blick.y = klemm(blick.y, 0, H);
    const g = c.getContext('2d');
    g.setTransform(dpr, 0, 0, dpr, 0, 0);
    g.fillStyle = '#061719';
    g.fillRect(0, 0, m.b, m.h);
    g.imageSmoothingEnabled = true;
    g.imageSmoothingQuality = 'high';
    const kachel = (z, bestellen) => {
      const s = 2 ** z * ST,
        l = blick.x - (m.b * m.s) / 2,
        t = blick.y - (m.h * m.s) / 2;
      for (let y = Math.max(0, Math.floor(t / s)); y * s < Math.min(H, t + m.h * m.s); y++)
        for (let x = Math.max(0, Math.floor(l / s)); x * s < Math.min(B, l + m.b * m.s); x++) {
          if (bestellen) hole(z, x, y);
          let i = da(z, x, y),
            q = z,
            a = x,
            b = y;
          while (!i && q < 6) {
            q++;
            a >>= 1;
            b >>= 1;
            i = da(q, a, b);
          }
          if (!i) continue;
          const w = ST / 2 ** (q - z),
            dx = Math.round((x * s - l) / m.s),
            dy = Math.round((y * s - t) / m.s),
            rx = Math.round(((x + 1) * s - l) / m.s),
            ry = Math.round(((y + 1) * s - t) / m.s);
          g.drawImage(i, (x - a * 2 ** (q - z)) * w, (y - b * 2 ** (q - z)) * w, w, w, dx, dy, rx - dx, ry - dy);
        }
    };
    for (const x of [0, 1]) hole(6, x, 0);
    const z = klemm(Math.floor((ziel ? ziel.z : blick.z) + 0.25 - Math.log2(dpr)), 0, 6),
      jetzt = klemm(Math.floor(blick.z + 0.25 - Math.log2(dpr)), 0, 6);
    kachel(jetzt, !ziel || z === jetzt);
    const deckt = o.nimm ? klemm((1.9 - blick.z) / 0.9, 0, 1) : 0;
    if (deckt > 0) {
      const ecken = [
          [0, 0],
          [m.b, 0],
          [0, m.h],
          [m.b, m.h],
        ].map(([x, y]) => stelle(...her(x, y, m))),
        xs = ecken.map(p => p[0] >> 6),
        ys = ecken.map(p => p[1] >> 6);
      g.globalAlpha = deckt;
      g.imageSmoothingEnabled = blick.z > 0.4;
      for (let sy = Math.min(...ys); sy <= Math.max(...ys); sy++)
        for (let sx = Math.min(...xs); sx <= Math.max(...xs); sx++) {
          const [x, y] = hin(...punkt(sx * 64, sy * 64), m),
            w = 256 / m.s;
          if (x + w < 0 || x - w > m.b || y > m.h || y + w < 0) continue;
          const f = boden(sx, sy);
          if (!f) continue;
          g.setTransform((dpr * 4) / m.s, (dpr * 2) / m.s, (-dpr * 4) / m.s, (dpr * 2) / m.s, dpr * x, dpr * y);
          g.drawImage(f.l, 0, 0);
        }
      g.setTransform(dpr, 0, 0, dpr, 0, 0);
      g.globalAlpha = 1;
    }
    namen(g, m);
    marken(g, m);
    fehler();
  };
  const namen = (g, m) => {
    if (!orte) return;
    const belegt = [],
      r = parseFloat(getComputedStyle(document.documentElement).fontSize),
      k = klemm(1.32 - blick.z * 0.035, 1.08, 1.32) * r;
    g.font = `600 ${k}px Texturina, serif`;
    g.textAlign = 'center';
    g.textBaseline = 'middle';
    g.lineJoin = 'round';
    for (const q of orte) {
      const [x, y] = hin(...punkt(q.x, q.y), m);
      if (x < -80 || y < -20 || x > m.b + 80 || y > m.h + 20) continue;
      const w = (q.w = q.w && q.k === k ? q.w : g.measureText(q.n).width);
      q.k = k;
      const a = [x - w / 2 - 7, y - k * 0.7, x + w / 2 + 7, y + k * 0.7];
      if (belegt.some(b => a[0] < b[2] && b[0] < a[2] && a[1] < b[3] && b[1] < a[3])) continue;
      belegt.push(a);
      g.lineWidth = k * 0.26;
      g.strokeStyle = '#1c0f05d8';
      g.strokeText(q.n, x, y);
      g.fillStyle = '#fdf0cf';
      g.fillText(q.n, x, y);
    }
  };
  const alleMarken = () => (vorlaeufig ? [...o.marken.filter(x => o.dazu || !x.an), vorlaeufig] : o.marken);
  const marken = (g, m) => {
    for (const x of o.marken)
      if (x.klein) {
        const p = lies(x.ort);
        if (!p) continue;
        const [px, py] = hin(...punkt(p[0], p[1]), m);
        g.lineWidth = 2;
        g.strokeStyle = '#2b1405';
        g.fillStyle = '#e8b23a';
        g.beginPath();
        g.arc(px, py, 5, 0, 7);
        g.fill();
        g.stroke();
      }
    const l = e.querySelector('.bkpunkte'),
      soll = alleMarken()
        .filter(x => !x.klein)
        .map((x, i) => ({ x, i, p: lies(x.ort) }))
        .filter(x => x.p);
    while (l.children.length > soll.length) l.lastChild.remove();
    soll.forEach(({ x, p }, n) => {
      const [px, py] = hin(...punkt(p[0], p[1]), m),
        an = !!x.an,
        r = klemm(9 / m.s, 7, 26);
      g.lineWidth = klemm(1.6 / m.s, 2, 4);
      g.strokeStyle = '#1c0f0599';
      g.beginPath();
      g.ellipse(px, py + 1.5, r, r / 2, 0, 0, 7);
      g.stroke();
      g.strokeStyle = an ? '#f2a02a' : '#e9d9b4';
      g.beginPath();
      g.ellipse(px, py, r, r / 2, 0, 0, 7);
      g.stroke();
      let b = l.children[n];
      if (!b) {
        b = document.createElement('button');
        l.append(b);
      }
      const k = `bkm${an ? ' an' : ''}${x.bild ? ' mitbild' : ''}${zug && zug.marke === x ? ' fasst' : ''}${p[2] > 0 ? ' bktief' : ''}`,
        inn = `<span>${x.bild || esc(x.z || '')}</span>`;
      if (b.className !== k) b.className = k;
      if (b.inn !== inn) {
        b.innerHTML = inn;
        b.inn = inn;
      }
      b.marke = x;
      b.title =
        p[2] > 0
          ? 'Diese Stelle liegt unter der Erde oder in einem Haus.'
          : x.n || (an ? 'Zieh den Punkt, um ihn zu versetzen.' : '');
      if (x.tu && !an) b.dataset.tu = x.tu;
      else delete b.dataset.tu;
      b.style.transform = `translate(${px.toFixed(1)}px,${py.toFixed(1)}px)`;
    });
  };
  const fehler = () => {
    const f = e.querySelector('.bkfehler'),
      soll = kaputt > 2 && !da(6, 0, 0) && !da(6, 1, 0);
    if (f) f.hidden = !soll;
  };
  const sagt = t => {
    const s = e && e.querySelector('.bksagt');
    if (!s) return;
    s.textContent = t;
    s.classList.add('da');
    clearTimeout(satzuhr);
    satzuhr = setTimeout(() => s.classList.remove('da'), 4200);
  };

  const fahre = (x, y, z) => {
      ziel = { x: klemm(x, 0, B), y: klemm(y, 0, H), z: klemm(z, NAH, FERN) };
      if (matchMedia('(prefers-reduced-motion:reduce)').matches) {
        Object.assign(blick, ziel);
        ziel = null;
      }
      bitte();
    },
    naeher = (dz, mx, my) => {
      const m = masse();
      ziel = {
        z: klemm((ziel && ziel.x === undefined ? ziel.z : blick.z) + dz, NAH, FERN),
        mx: mx ?? m.b / 2,
        my: my ?? m.h / 2,
      };
      bitte();
    };
  const zeige = (l, rand = 90) => {
    const p = l
      .map(m => lies(m.ort))
      .filter(Boolean)
      .map(p => punkt(p[0], p[1]));
    if (!p.length || !e) return;
    const m = masse(),
      [x0, x1, y0, y1] = [0, 1].flatMap(k => [Math.min(...p.map(q => q[k])), Math.max(...p.map(q => q[k]))]),
      z = Math.max(
        p.length > 1 ? 0 : 0.6,
        Math.log2(Math.max((x1 - x0) / Math.max(60, m.b - rand), (y1 - y0) / Math.max(60, m.h - rand), 0.01)),
      );
    Object.assign(blick, { x: (x0 + x1) / 2, y: (y0 + y1) / 2, z: klemm(z, NAH, FERN) });
  };
  const imbild = t => {
    const p = lies(t),
      m = masse(),
      [x, y] = hin(...punkt(p[0], p[1]), m);
    return x > 20 && y > 20 && x < m.b - 20 && y < m.h - 20 && blick.z < 2.4;
  };
  const welt = () => {
    const m = masse();
    fahre(B * 0.47, H * 0.47, Math.log2(Math.max((B * 0.86) / m.b, (H * 0.86) / m.h)));
  };

  const GRUND = {
      1: 'Dort ist kein Platz. Der Punkt steht jetzt gleich daneben.',
      2: 'Dort ist Wasser. Der Punkt steht jetzt am Ufer.',
      3: 'Dort ist die Welt zu Ende. Der Punkt steht jetzt am Rand.',
    },
    NICHTS = {
      1: 'Dort kann niemand stehen. Klick auf eine helle Stelle.',
      2: 'Dort ist nur Wasser. Klick aufs Land.',
      3: 'Dort ist die Welt zu Ende. Klick aufs Land.',
    };
  const setze = async (tx, ty, marke, war) => {
    if (!o.nimm && !marke) return sagt(o.leer || 'Klick zuerst einen Punkt an.');
    const fuer = o.feld,
      weit = blick.z,
      nr = ++setznr;
    tx = Math.floor(tx);
    ty = Math.floor(ty);
    const an = marke || (!o.dazu && o.marken.find(x => x.an));
    if (marke ? war : an && tief(an.ort)) {
      if (marke) marke.ort = ortvon(tx, ty);
      if (
        !(await frage(
          'Die Stelle nach draußen verlegen?',
          'Bisher liegt sie unter der Erde oder in einem Haus. Auf der Karte kannst du nur Stellen unter freiem Himmel aussuchen.',
          'Nach draußen verlegen',
          'Lassen',
        ))
      ) {
        (o.zurueck || (() => {}))();
        return bitte();
      }
      if (nr !== setznr || o.feld !== fuer) return;
    }
    vorlaeufig = marke ? null : { ...(an || o.neu || {}), an: true, tu: '', ort: ortvon(tx, ty) };
    if (marke) marke.ort = ortvon(tx, ty);
    bitte();
    let r;
    try {
      r = await ruf('bauplatz', { x: tx, y: ty, weit: Math.round(klemm((14 * 2 ** weit) / 4, 24, 150)) });
    } catch {
      r = { x: tx, y: ty, was: 0, frei: true };
    }
    if (nr !== setznr || o.feld !== fuer) {
      vorlaeufig = null;
      return;
    }
    vorlaeufig = null;
    if (!r.frei) {
      sagt(NICHTS[r.was] || NICHTS[1]);
      if (marke) (o.zurueck || (() => {}))();
      if (weit > 2.4 && r.was !== 3) fahre(...punkt(tx, ty), Math.max(1.4, weit - 2));
      bitte();
      return;
    }
    const ort = ortvon(r.x, r.y),
      [x, y] = punkt(r.x + 0.5, r.y + 0.5);
    if (weit > 1.3) fahre(x, y, 0.7);
    ((marke && marke.nimm) || o.nimm)(ort);
    const gerueckt = Math.hypot(r.x - tx, r.y - ty) > 1.5 && r.was;
    setTimeout(() => {
      if (gerueckt) sagt(GRUND[r.was] || GRUND[1]);
      else if (weit > 1.3) sagt('Gesetzt. Zieh den Punkt, um ihn genau zu rücken.');
    }, 60);
  };

  const menue = (x, y, punkte) => {
      zumenue();
      const d = document.createElement('div');
      d.className = 'bkmenue';
      punkte.forEach(([n, tu]) => {
        const b = document.createElement('button');
        b.textContent = n;
        b.onclick = f => {
          f.stopPropagation();
          zumenue();
          tu();
        };
        d.append(b);
      });
      e.append(d);
      d.style.left = Math.min(x, e.clientWidth - d.offsetWidth - 6) + 'px';
      d.style.top = Math.min(y, e.clientHeight - d.offsetHeight - 6) + 'px';
    },
    zumenue = () => {
      const d = e && e.querySelector('.bkmenue');
      if (d) d.remove();
      return !!d;
    };
  const verbinde = neu => {
    e = neu;
    c = e.querySelector('canvas');
    const ort = f => {
        const r = c.getBoundingClientRect();
        return [f.clientX - r.left, f.clientY - r.top];
      },
      imfeld = (x, y) => stelle(...her(x, y, masse()));
    if (e.dran) return;
    e.dran = true;
    e.addEventListener('pointerdown', f => {
      wirfweg = false;
      if (f.target.closest('.bkmenue,.bkzoom,.bkfehler')) return;
      if (zumenue()) wirfweg = true;
      if (f.button) return;
      f.preventDefault();
      if (document.activeElement && document.activeElement !== document.body) document.activeElement.blur();
      const b = f.target.closest('.bkm'),
        [x, y] = ort(f);
      ziel = null;
      zug = { x, y, bx: blick.x, by: blick.y, weit: false, marke: b && b.marke.nimm ? b.marke : null };
      e.setPointerCapture(f.pointerId);
    });
    e.addEventListener('pointermove', f => {
      if (zug && !(f.buttons & 1)) return los(f);
      const [x, y] = ort(f);
      if (!zug) {
        if (o.nimm && blick.z < 2.4 && !f.target.closest('button')) {
          const [tx, ty] = imfeld(x, y),
            b = blick.z < 1.9 && boden(tx >> 6, ty >> 6),
            w = b ? b.t[(ty & 63) * 64 + (tx & 63)] : '0';
          e.dataset.boden = w;
        } else delete e.dataset.boden;
        return;
      }
      if (!zug.weit && Math.hypot(x - zug.x, y - zug.y) < 5) return;
      zug.weit = true;
      const m = masse();
      if (zug.marke) {
        const [px, py] = hin(...punkt(...(p => [p[0], p[1]])((zug.von = zug.von || lies(zug.marke.ort)))), { ...m }),
          [tx, ty] = stelle(...her(px + x - zug.x, py + y - zug.y, m));
        zug.marke.ort = `${Math.round(tx * FELD)}, ${Math.round(ty * FELD)}, 0`;
        e.classList.add('zieht');
        const b = blick.z < 2.2 && boden(tx >> 6, ty >> 6);
        e.dataset.boden = b ? b.t[(ty & 63) * 64 + (tx & 63)] : '0';
      } else {
        e.classList.add('zieht');
        blick.x = zug.bx - (x - zug.x) * m.s;
        blick.y = zug.by - (y - zug.y) * m.s;
      }
      bitte();
    });
    const los = f => {
      const g = zug;
      zug = null;
      e.classList.remove('zieht');
      if (!g) return;
      if (g.weit) {
        wirfweg = true;
        if (g.marke) {
          const p = lies(g.marke.ort);
          setze(p[0], p[1], g.marke, g.von && g.von[2] > 0);
        }
        bitte();
      }
    };
    e.addEventListener('pointerup', los);
    e.addEventListener('pointercancel', los);
    e.addEventListener('pointerleave', () => {
      delete e.dataset.boden;
    });
    e.addEventListener('click', f => {
      if (f.target.closest('.bkmenue,.bkzoom,.bkfehler')) return;
      const b = document.elementFromPoint(f.clientX, f.clientY),
        m = b && b.closest('.bkm');
      if (wirfweg) {
        wirfweg = false;
        f.stopPropagation();
        return;
      }
      if (m) {
        if (f.target.closest('.bkm') !== m && m.dataset.tu) {
          f.stopPropagation();
          m.click();
        }
        return;
      }
      f.stopPropagation();
      const [x, y] = ort(f);
      if (f.detail > 1) {
        ziel = null;
        return naeher(-1.4, x, y);
      }
      setze(...imfeld(x, y));
    });
    e.addEventListener('contextmenu', f => {
      f.preventDefault();
      if (f.target.closest('.bkmenue')) return;
      const [x, y] = ort(f),
        b = f.target.closest('.bkm'),
        l = [],
        q = b && b.marke;
      if (q && q.weg) l.push([q.wegsatz || 'Punkt wegnehmen', () => q.weg()]);
      if (!q && o.nimm)
        l.push([o.dazu ? 'Hier etwas hinstellen' : 'Punkt hierher setzen', () => setze(...imfeld(x, y))], ...(o.mehr || []));
      l.push(['Näher heran', () => naeher(-1.4, x, y)], ['Ganze Welt zeigen', welt]);
      menue(x, y, l);
    });
    e.addEventListener(
      'wheel',
      f => {
        f.preventDefault();
        zumenue();
        const [x, y] = ort(f),
          d = f.deltaMode ? f.deltaY * 33 : f.deltaY;
        if (zug) return;
        naeher(klemm(d / 200, -1.2, 1.2), x, y);
      },
      { passive: false },
    );
  };
  addEventListener('resize', () => {
    if (e && e.isConnected) bitte();
  });
  document.addEventListener(
    'click',
    f => {
      if (gross && f.target.closest && f.target.closest('#reiter,#losknopf')) schliesse();
    },
    true,
  );
  document.addEventListener('keydown', f => {
    if (f.key === 'Escape' && gross && !$('#frage').classList.contains('da')) WTU.bkgross();
  });

  const an = opt => {
    const n = gross || $('#bkarte');
    if (!n) {
      e = null;
      return;
    }
    o = opt;
    verbinde(n);
    vorlaeufig = null;
    const l = o.marken.filter(x => lies(x.ort)),
      m = l.find(x => x.an),
      erst = !blick || feld === null;
    if (!blick) blick = { x: 0, y: 0, z: 1.6 };
    if (o.feld !== feld) {
      feld = o.feld;
      if (erst) {
        ziel = null;
        if (m) {
          const p = lies(m.ort);
          [blick.x, blick.y] = punkt(p[0], p[1]);
          blick.z = 0.9;
        } else if (l.length) zeige(l);
        else {
          const p = lies(o.start) || lies(DORF);
          [blick.x, blick.y] = punkt(p[0], p[1]);
          blick.z = 1.5;
        }
      } else if (m && !ziel && !imbild(m.ort)) {
        const p = lies(m.ort);
        fahre(...punkt(p[0], p[1]), Math.min(blick.z, 1.4));
      }
    }
    if (gross) kopfzeile();
    if (!orte)
      ruf('bauorte')
        .then(r => {
          orte = r.slice().sort((a, b) => a.r - b.r);
          orte.wahl = r;
          for (const w of document.querySelectorAll('[data-we="bkspring"]')) w.innerHTML = spring();
          document.fonts.load('600 16px Texturina').then(bitte, bitte);
        })
        .catch(() => {});
    bitte();
  };
  const spring = () =>
      `<option value="">Gehe zu …</option>${((orte && orte.wahl) || []).map((g, i) => `<option value="${i}">${esc(g.n)}</option>`).join('')}`,
    wahl = () => `<select data-we="bkspring" aria-label="Gehe zu">${spring()}</select>`;
  const innen = g =>
    `<canvas></canvas><div class="bkpunkte"></div><p class="bksagt" role="status"></p><div class="bkfehler" hidden><p>Die Karte ließ sich nicht aus deinem Spiel lesen.</p><button class="link" data-tu="bknochmal">Noch einmal</button></div><div class="bkzoom"><button data-tu="bkgross" class="wortknopf">${g ? 'Klein' : 'Groß'}</button><button data-tu="bkzoom:-1" aria-label="Näher" title="Näher">+</button><button data-tu="bkzoom:1" aria-label="Weiter weg" title="Weiter weg">−</button></div>`;
  const unten = (satz, mehr = '') =>
      `<div class="tun bkunten"><span class="leise">${satz}</span><span class="bkfuss">${mehr}${wahl()}</span></div>`,
    html = (satz, mehr) => `<div class="bkarte" id="bkarte">${innen(false)}</div>${unten(satz, mehr)}`;
  const kopfzeile = () => {
    const k = $('#bkgross .bkkopf');
    if (!k) return;
    k.querySelector('b').textContent = o.titel || 'Die Karte von Ancaria';
    k.querySelector('.leise').innerHTML = o.satz || '';
  };
  const oeffne = () => {
      const d = document.createElement('div');
      d.id = 'bkgross';
      d.innerHTML = `<div class="bkkopf"><b></b><span class="leise"></span>${wahl()}<button class="stempel klein" data-tu="bkgross">Fertig</button></div><div class="bkarte">${innen(true)}</div>`;
      $('#buch').append(d);
      gross = d.querySelector('.bkarte');
      const alt = e;
      if (alt) delete alt.dataset.boden;
      verbinde(gross);
      kopfzeile();
      bitte();
    },
    schliesse = () => {
      const d = $('#bkgross');
      if (d) d.remove();
      gross = null;
      const n = $('#bkarte');
      if (n) {
        verbinde(n);
        bitte();
      } else e = null;
    };

  const kacheln = (zielf, cx, cy, z, b, h) => {
    const s = 2 ** z,
      l = cx - (b * s) / 2,
      t = cy - (h * s) / 2,
      alt = new Map([...zielf.children].map(i => [i.dataset.k, i])),
      soll = new Set();
    for (let y = Math.max(0, Math.floor(t / ST / s)); y * ST * s < Math.min(H, t + h * s); y++)
      for (let x = Math.max(0, Math.floor(l / ST / s)); x * ST * s < Math.min(B, l + b * s); x++) {
        const k = `${z}/${x}/${y}`;
        soll.add(k);
        let i = alt.get(k);
        if (!i) {
          i = new Image();
          i.dataset.k = k;
          i.alt = '';
          i.style.visibility = 'hidden';
          zielf.append(i);
          const n = i;
          ruf('baukarte', { s: z, x, y })
            .then(q => {
              if (q) {
                n.src = q;
                n.style.visibility = '';
              }
            })
            .catch(() => {});
        }
        i.style.transform = `translate(${Math.round(x * ST - l / s)}px,${Math.round(y * ST - t / s)}px)`;
      }
    for (const [k, i] of alt) if (!soll.has(k)) i.remove();
  };
  const minis = () => {
    for (const m of document.querySelectorAll('[data-mini]')) {
      const p = lies(m.dataset.mini);
      if (!p) continue;
      const [x, y] = punkt(p[0], p[1]);
      kacheln(m.firstChild, x, y, +(m.dataset.nah || 1), m.clientWidth, m.clientHeight);
    }
  };
  Object.assign(WTU, {
    bkgross: () => {
      if (gross) {
        schliesse();
        if (o.zu) o.zu();
      } else oeffne();
    },
    bknochmal: () => {
      for (const [k, b] of bilder) if (b.s === 'fehler') bilder.delete(k);
      kaputt = 0;
      bitte();
    },
  });
  return {
    an,
    html,
    unten,
    minis,
    offen: () => !!gross,
    zu: () => {
      if (gross) schliesse();
    },
    zoome: d => naeher(+d * 0.8),
    hat: t => !!lies(t),
    tief,
    vergiss: () => {
      feld = null;
      ziel = null;
    },
    zeigort: t => {
      const p = lies(t);
      if (p && blick) fahre(...punkt(p[0], p[1]), Math.min(blick.z, 1));
    },
    spring: i => {
      const g = orte && orte.wahl[i];
      if (!g || !e) return;
      fahre(...punkt(g.x, g.y), 1.2);
      for (const w of document.querySelectorAll('[data-we="bkspring"]')) w.value = '';
    },
    lage: () => ({ ...blick, ruht: !ziel && !zug && !bestellt, weg: o.marken.filter(x => x.klein && lies(x.ort)).length }),
    schirm: t => {
      const p = lies(t),
        r = c.getBoundingClientRect(),
        [x, y] = hin(...punkt(p[0], p[1]), masse());
      return [x + r.left, y + r.top];
    },
  };
})();
