(function (w) {
  'use strict';
  const NW = w.NW || (w.NW = {}),
    R = (NW.regeln = {});
  const H = () => NW.helden;
  const ab = Math.trunc;
  const [ST, WI, GE, PR, MR, CH] = [0, 1, 2, 3, 4, 5];
  R.MAX_STUFE = 216;

  R.klasse = id => H().klassen.find(k => k.id === id);
  R.kurve = (s, A, C) => (s < 1 ? 0 : 2 * (C - A) * (1 - 1 / ((s - 1) / 50 + 1)) + A);
  R.fertProzent = (fert, stufe, wirkung) => {
    const z = H().fertigkeiten[fert].kurven.find(k => k[0] === wirkung);
    return z ? R.kurve(stufe, z[1], z[2]) : 0;
  };
  R.gewachsen = (basis, L) => basis + ab((basis * (L - 1)) / 10);
  R.punkteAttribute = L => L - 1;
  R.plaetze = L => 2 + H().schwellen.filter(x => x <= L).length;
  R.punkteFertigkeiten = L => {
    let p = 0;
    for (let n = 2; n <= L; n++) p += ab(R.plaetze(n) * 0.5 + 0.5);
    return p;
  };
  R.naechsterPlatz = L => H().schwellen.find(x => x > L) || 0;
  R.erfahrung = L => {
    const k = L - 1;
    return k < 1 ? 0 : Math.floor((-90 + 200 * k + 150 * k * k + 40 * k ** 3 + k ** 4) / 100) * 100;
  };
  R.auswahl = (klasse, gelernt) => klasse.liste.filter(x => !gelernt.includes(x)).slice(0, 8);

  R.leben = (basis, werte, L, konst) => {
    const s = basis[ST] + basis[PR],
      x = s < 60 ? 60 - s : 0;
    const A = R.gewachsen(basis[ST], L) + R.gewachsen(basis[PR], L);
    let hp = ab(Math.pow(A, x * 0.00399632 + 1.5) * ((werte[PR] + werte[ST]) / A) * 0.3225806451612903);
    if (konst > 0) hp = ab(hp + hp * R.kurve(konst, 4, 130) * Math.fround(0.01));
    return hp;
  };
  R.angriff = werte => 0.5 * werte[ST] + 0.5 * werte[GE];
  R.verteidigung = werte => 0.2 * werte[ST] + 0.8 * werte[GE];
  const g = L => (((156 - 20) * L) / 156 + 29) * 0.1;
  R.schadenPhys = (basis, mehr, L, attr) => ((basis[attr] * g(L) + mehr[attr]) / 220) * 100;
  R.schadenFeuer = (basis, mehr, L) => (((basis[GE] + basis[ST]) * g(L) + 2 * (mehr[GE] + mehr[ST])) / 440) * 100;
  R.schadenMagie = (basis, mehr, L) => ((basis[MR] * g(L) + mehr[MR]) / 220) * 100;
  R.schadenGift = (basis, mehr, L) => (((basis[CH] + basis[WI]) * g(L) + 2 * (mehr[CH] + mehr[WI])) / 440) * 100;
  R.widerstandRoh = v => [(v[PR] + v[WI]) / 22, v[GE] / 17, v[MR] / 17, (v[CH] + v[WI]) / 25];
  R.widerstandFaktor = (basis, mehr, L, ruestung) => {
    const E = basis[WI] * g(L) + mehr[WI];
    const p = R.kurve(ruestung, 12, 250) / 100,
      r = R.kurve(ruestung, 12, 200) / 100;
    return [1 + E / 280 + p, 1 + E / 280 + r, 1 + E / 320 + r, 1 + E / 260 + r];
  };
  R.widerstand = (basis, werte, mehr, L, ruestung) => {
    const f = R.widerstandFaktor(basis, mehr, L, ruestung);
    return R.widerstandRoh(werte).map((x, i) => ab(x * f[i] + 0.5));
  };
  R.regenKunst = werte => 1 + werte[PR] * 0.01;
  R.regenZauber = (klasseId, werte, meditation) =>
    klasseId === 8 ? R.regenKunst(werte) : (1 + werte[MR] * 0.01) * (1 + R.kurve(meditation, 12, 300) / 100);
  R.regeneration = (kunst, stufe, klasseId, werte, fert) => {
    let t = kunst[3][0] + kunst[3][1] * stufe;
    for (const s in fert)
      if ((NW.kuenste.beschleunigt[s] || []).includes(kunst[0]))
        t = Math.max(1, t / (1 + R.fertProzent(+s, fert[s], 'regen') / 100));
    const zauber = kunst[1] === 'z' || kunst[0] === 1019;
    return t / (zauber ? R.regenZauber(klasseId, werte, fert[12] || 0) : R.regenKunst(werte));
  };

  R.formel = (f, S, L) => {
    const k = (x, max) => (max && x > max ? max : x),
      fast = x => ab(x + (x < 0 ? -1e-7 : 1e-7));
    switch (f[0]) {
      case 'lin':
        return k(fast(f[1] + f[2] * S), f[3]);
      case 'lin2':
        return f[1] + f[2] * S;
      case 'quo':
        return k(fast((f[1] + f[2] * S) / (f[3] + f[4] * S)), f[5]);
      case 'quo2':
        return 2 * fast((f[1] + f[2] * S) / (f[3] + f[4] * S)) + 1;
      case 'inv':
        return fast(10000 / (f[1] + f[2] * S));
      case 'block': {
        const x = f[1] * (5 * S + 9);
        return ab((100 * x) / (L + 9 + x));
      }
      case 'pot':
        return ab(100 * (1 - Math.pow(f[1], S)));
      case 'wolf':
        return 3 * S + ab(L * 0.4);
      case 'tritt':
        return f[1] * Math.min(1, (5 * S) / L);
      case 'gegner':
        return f[1] * S;
      case 'dmg':
        return [0, 1, 2, 3].map(i => ab(f[1 + 2 * i] + f[2 + 2 * i] * S));
    }
    return 0;
  };

  R.LEBEN_GRAD = [1, 1.1, 1.25, 1.4, 1.5];
  R.lebenStufe = L =>
    L < 4 || L > 35 ? 1.1 + L * (1.1 / 35) : L <= 10 ? 0.8 + L * (0.1 / 6) : L <= 20 ? 0.9 + 0.01 * L : 1.0 + L * (0.1 / 15);
  R.wesen = (z, L, grad) => {
    const basis = z[5],
      v = basis.map(b => R.gewachsen(b, L)),
      b = z[8],
      quelle = { 1: v[ST], 2: v[WI], 5: v[GE] };
    const schaden = [null, null, null, null],
      res = R.widerstandRoh(v);
    for (let i = 0; i < b.length; i += 3) {
      const x = (b[i + 2] / 100) * quelle[b[i]],
        ziel = b[i + 1];
      if (ziel <= 4) {
        const s = schaden[ziel - 1] || (schaden[ziel - 1] = [0, 0]);
        s[0] += x * 0.5 + 1;
        s[1] += x;
      } else res[ziel - 5] += x;
    }
    const konst = z[6].slice(0, 2).includes(10) ? 1 : 0;
    return { werte: v, leben: ab(R.leben(basis, v, L, konst) * R.lebenStufe(L) * R.LEBEN_GRAD[grad]), schaden, res };
  };

  R.neuerPlan = k => ({ k, L: 1, p: [0, 0, 0, 0, 0, 0], f: R.klasse(k).start.map(x => [x, 1]), n: '', b: null });
  R.basis = plan => plan.b || R.klasse(plan.k).basis;
  R.werte = plan => R.basis(plan).map((b, i) => R.gewachsen(b, plan.L) + plan.p[i]);
  R.stand = plan => {
    const L = plan.L,
      vergebenA = plan.p.reduce((a, b) => a + b, 0),
      vergebenF = plan.f.reduce((a, f) => a + f[1] - 1, 0);
    return {
      attrGesamt: R.punkteAttribute(L),
      attrFrei: R.punkteAttribute(L) - vergebenA,
      fertGesamt: R.punkteFertigkeiten(L),
      fertFrei: R.punkteFertigkeiten(L) - vergebenF,
      plaetze: R.plaetze(L),
      plaetzeFrei: R.plaetze(L) - plan.f.length,
      zuHoch: plan.f.filter(f => f[1] > L).map(f => f[0]),
    };
  };
  R.ordnen = plan => {
    const kl = R.klasse(plan.k),
      gut = kl.start.map(id => plan.f.find(f => f[0] === id) || [id, 1]);
    for (const f of plan.f) {
      if (gut.length >= R.plaetze(plan.L)) break;
      const ids = gut.map(x => x[0]);
      if (!ids.includes(f[0]) && R.auswahl(kl, ids).includes(f[0])) gut.push(f);
    }
    plan.f = gut;
    return plan;
  };

  const ZEICHEN = 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_';
  const zuText = b => {
    let s = '';
    for (let i = 0; i < b.length; i += 3) {
      const n = (b[i] << 16) | ((b[i + 1] || 0) << 8) | (b[i + 2] || 0),
        r = b.length - i;
      s += ZEICHEN[n >> 18] + ZEICHEN[(n >> 12) & 63] + (r > 1 ? ZEICHEN[(n >> 6) & 63] : '') + (r > 2 ? ZEICHEN[n & 63] : '');
    }
    return s;
  };
  const vonText = s => {
    const b = [];
    for (let i = 0; i < s.length; i += 4) {
      const t = s.slice(i, i + 4),
        v = [...t].map(c => ZEICHEN.indexOf(c));
      if (v.some(x => x < 0) || t.length === 1) return null;
      const n = (v[0] << 18) | (v[1] << 12) | ((v[2] || 0) << 6) | (v[3] || 0);
      b.push(n >> 16);
      if (t.length > 2) b.push((n >> 8) & 255);
      if (t.length > 3) b.push(n & 255);
    }
    return b;
  };
  const pruef = b => {
    const x = b.reduce((a, c) => (a * 31 + c + 1) % 65521, 7);
    return [x & 255, x >> 8];
  };
  const zwei = x => [x & 255, (x >> 8) & 255];
  R.zuCode = plan => {
    const b = [1, plan.k | (plan.b ? 16 : 0), plan.L, ...plan.p, plan.f.length];
    for (const f of plan.f) b.push(f[0], Math.min(255, f[1]));
    if (plan.b) for (const x of plan.b) b.push(...zwei(x));
    b.push(...new TextEncoder().encode(plan.n || '').slice(0, 60));
    b.push(...pruef(b));
    return zuText(b);
  };
  R.vonCode = code => {
    const b = vonText((code || '').trim());
    if (!b || b.length < 12 || b[0] !== 1 || pruef(b.slice(0, -2)).join() !== b.slice(-2).join()) return null;
    const k = b[1] & 15,
      kl = R.klasse(k),
      n = b[9];
    if (!kl || b[2] < 1 || b[2] > R.MAX_STUFE || n < 2 || n > 8) return null;
    let o = 10;
    const f = [];
    for (let i = 0; i < n; i++, o += 2) {
      if (!H().fertigkeiten[b[o]] || !kl.liste.includes(b[o]) || !b[o + 1] || f.some(x => x[0] === b[o])) return null;
      f.push([b[o], b[o + 1]]);
    }
    let bb = null;
    if (b[1] & 16) {
      bb = [];
      for (let i = 0; i < 6; i++, o += 2) bb.push(b[o] | (b[o + 1] << 8));
    }
    if (o > b.length - 2) return null;
    const name = new TextDecoder().decode(new Uint8Array(b.slice(o, -2)));
    return { k, L: b[2], p: b.slice(3, 9), f, n: name.replace(/[\u0000-\u001f\ufffd]/g, ''), b: bb };
  };

  async function entpacken(b) {
    if (typeof DecompressionStream === 'undefined') throw new Error('alt');
    const s = new Blob([b]).stream().pipeThrough(new DecompressionStream('deflate'));
    return new Uint8Array(await new Response(s).arrayBuffer());
  }
  R.leseHeld = async puffer => {
    const d = new DataView(puffer),
      u8 = new Uint8Array(puffer);
    if (puffer.byteLength < 0x200) throw new Error('datei');
    const n = d.getUint32(4, true);
    let c7 = null,
      kopf = null;
    if (n < 1 || n > 64) throw new Error('datei');
    for (let i = 0; i < n; i++) {
      const o = 0x100 + 12 * i;
      if (o + 12 > puffer.byteLength) throw new Error('datei');
      const art = d.getUint32(o, true),
        start = d.getUint32(o + 4, true);
      if (art !== 0xc7 && art !== 0xc3) continue;
      if (start + 0x20 > puffer.byteLength) throw new Error('datei');
      let e;
      if (d.getUint32(start, true) !== 0xbaadc0de) e = u8.slice(start, start + d.getUint32(o + 8, true));
      else
        try {
          e = await entpacken(u8.slice(start + 0x20, start + 0x20 + d.getUint32(start + 4, true)));
        } catch (x) {
          throw new Error(x.message === 'alt' ? 'alt' : 'datei');
        }
      if (art === 0xc7) c7 = e;
      else kopf = e;
    }
    if (!c7 || c7.length < 0x4d0) throw new Error('datei');
    const v = new DataView(c7.buffer, c7.byteOffset, c7.byteLength),
      k = c7[0x3dd],
      kl = R.klasse(k);
    if (!kl) throw new Error('klasse');
    const L = v.getUint16(0x42b, true),
      basis = [],
      p = [],
      jetzt = [],
      f = [],
      mitItems = {};
    if (L < 1 || L > R.MAX_STUFE) throw new Error('datei');
    for (let i = 0; i < 6; i++) {
      basis.push(v.getUint16(0x41f + 2 * i, true));
      p.push(c7[0x3f1 + i]);
      jetzt.push(v.getUint16(0x3e5 + 2 * i, true));
    }
    for (let i = 0; i < 8; i++) {
      const id = c7[0x3f9 + i],
        s = c7[0x401 + i];
      if (id && kl.liste.includes(id)) {
        f.push([id, Math.max(1, s)]);
        mitItems[id] = s + c7[0x409 + i];
      }
    }
    if (f.length < 2) throw new Error('datei');
    let name = '';
    if (kopf)
      for (let i = 8; i + 1 < kopf.length && name.length < 24; i += 2) {
        const z = kopf[i] | (kopf[i + 1] << 8);
        if (!z) break;
        name += String.fromCharCode(z);
      }
    const kuenste = {},
      anzahl = c7[0x4cb];
    for (let i = 0; i < anzahl && 0x4cd + 22 * (i + 1) <= c7.length; i++) {
      const o = 0x4cd + 22 * i,
        id = v.getUint16(o + 4, true);
      if (c7[o + 6]) kuenste[id] = { stufe: c7[o + 6], mehr: c7[o + 7], zeit: v.getFloat32(o + 10, true) };
    }
    const anders = basis.some((x, i) => x !== kl.basis[i]);
    return {
      plan: { k, L, p, f, n: name, b: anders ? basis : null },
      jetzt,
      mitItems,
      kuenste,
      leben: v.getUint32(0x3c9, true),
      xp: v.getUint32(0x3e1, true),
      freiA: c7[0x3f8],
      freiF: v.getUint16(0x417, true),
      regen: [v.getFloat32(0x3d5 + 0xee, true), v.getFloat32(0x3d5 + 0xf2, true)],
      rohAngriff: v.getFloat32(0x3d5 + 0xe6, true),
      schaden: [0, 1, 2, 3].map(i => v.getFloat32(0x3d5 + 0xa6 + 4 * i, true)),
      resFaktor: [0, 1, 2, 3].map(i => v.getFloat32(0x3d5 + 0xd6 + 4 * i, true)),
    };
  };
})(typeof window === 'undefined' ? globalThis : window);
