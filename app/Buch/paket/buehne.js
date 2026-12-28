'use strict';
const Daten = { helden: [], modelle: {}, tex: {}, klar: new Set(), bin: null, alle: [], ding: {}, sets: [] };
async function ladeDaten() {
  const hol = async (p, art) => {
    const r = await fetch(p);
    if (!r.ok) throw new Error(p + ' fehlt');
    return r[art]();
  };
  const [j, bin] = await Promise.all([hol('alles.json', 'json'), hol('alles.bin', 'arrayBuffer')]);
  Daten.bin = bin;
  Daten.helden = j.helden;
  Daten.modelle = j.modelle;
  Daten.alle = j.dinge;
  Daten.sets = j.sets || [];
  j.dinge.forEach(d => (Daten.ding[d.i] = d));
  for (const [i, k] of Object.entries(j.gleich)) if (Daten.ding[k]) Daten.ding[i] = { ...Daten.ding[k], i: +i };
  for (const [i, s] of Object.entries(j.schein || {})) if (Daten.ding[i]) Daten.ding[i].schein = s;
  Daten.klar = new Set(j.klar);
}
const sicht = (T, a) => new T(Daten.bin, a[0], a[1]);

function mAus(p, q, s, o = new Float32Array(12)) {
  const [x, y, z, w] = q,
    r = [
      1 - 2 * (y * y + z * z),
      2 * (x * y - z * w),
      2 * (x * z + y * w),
      2 * (x * y + z * w),
      1 - 2 * (x * x + z * z),
      2 * (y * z - x * w),
      2 * (x * z - y * w),
      2 * (y * z + x * w),
      1 - 2 * (x * x + y * y),
    ];
  for (let i = 0; i < 3; i++) {
    for (let j = 0; j < 3; j++)
      o[i * 4 + j] = s ? r[i * 3] * s[j] + r[i * 3 + 1] * s[3 + j] + r[i * 3 + 2] * s[6 + j] : r[i * 3 + j];
    o[i * 4 + 3] = p[i];
  }
  return o;
}
function mMal(a, b, o = new Float32Array(12)) {
  for (let i = 0; i < 3; i++) {
    const p = a[i * 4],
      q = a[i * 4 + 1],
      r = a[i * 4 + 2];
    for (let j = 0; j < 4; j++) o[i * 4 + j] = p * b[j] + q * b[4 + j] + r * b[8 + j] + (j === 3 ? a[i * 4 + 3] : 0);
  }
  return o;
}
function mInv(m) {
  const [a, b, c, tx, d, e, f, ty, g, h, i, tz] = m,
    A = e * i - f * h,
    B = c * h - b * i,
    C = b * f - c * e,
    k = 1 / (a * A + d * B + g * C || 1e-9);
  const n = [
    A * k,
    B * k,
    C * k,
    (f * g - d * i) * k,
    (a * i - c * g) * k,
    (c * d - a * f) * k,
    (d * h - e * g) * k,
    (b * g - a * h) * k,
    (a * e - b * d) * k,
  ];
  return new Float32Array([
    n[0],
    n[1],
    n[2],
    -(n[0] * tx + n[1] * ty + n[2] * tz),
    n[3],
    n[4],
    n[5],
    -(n[3] * tx + n[4] * ty + n[5] * tz),
    n[6],
    n[7],
    n[8],
    -(n[6] * tx + n[7] * ty + n[8] * tz),
  ]);
}
function mStarr(m) {
  const sp = j => [m[j], m[4 + j], m[8 + j]],
    L = v => Math.hypot(...v),
    g = Math.max(1, L(sp(0))),
    o = new Float32Array(m);
  for (let j = 0; j < 3; j++) {
    const v = sp(j),
      l = (L(v) || 1) / g;
    for (let i = 0; i < 3; i++) o[i * 4 + j] = v[i] / l;
  }
  return o;
}

const texLager = {};
function textur(name) {
  if (texLager[name]) return texLager[name];
  const t = new THREE.Texture();
  t.encoding = THREE.sRGBEncoding;
  t.wrapS = t.wrapT = THREE.RepeatWrapping;
  t.anisotropy = 8;
  t.flipY = false;
  t.bereit = new Promise(fertig => {
    let n = 0;
    const los = () => {
      const im = new Image();
      im.onload = () => {
        t.image = im;
        t.needsUpdate = true;
        fertig(true);
      };
      im.onerror = () => {
        if (++n < 3) setTimeout(los, 250 * n);
        else {
          delete texLager[name];
          console.warn('Textur fehlt', name);
          fertig(false);
        }
      };
      im.src = 'tex/' + name + '.webp';
    };
    los();
  });
  return (texLager[name] = t);
}
const modLager = {};
function modellDaten(n) {
  if (modLager[n]) return modLager[n];
  const r = Daten.modelle[n],
    P = sicht(Int16Array, r.pos),
    N = sicht(Int8Array, r.nrm),
    U = sicht(Int16Array, r.uv),
    br = sicht(Float32Array, r.br),
    m = { n, r, vz: P.length / 3 };
  m.pos = Float32Array.from(P, v => (v / 32767) * r.mx);
  m.nrm = Float32Array.from(N, v => v / 127);
  m.uv = Float32Array.from(U, v => (v / 32767) * r.mu);
  m.bi = sicht(Uint8Array, r.bi);
  m.bw = Float32Array.from(sicht(Uint8Array, r.bw), v => v / 255);
  m.idx = sicht(Uint16Array, r.idx);
  m.lokal = [];
  m.ruhe = [];
  r.bn.forEach((_, i) => {
    const o = i * 16,
      l = mAus(br.subarray(o, o + 3), br.subarray(o + 3, o + 7), br.subarray(o + 7, o + 16));
    m.lokal.push(l);
    m.ruhe.push(r.bp[i] < i ? mMal(m.ruhe[r.bp[i]], l) : l);
  });
  m.inv = m.ruhe.map(mInv);
  m.klein = r.bn.map(x => x.toLowerCase());
  return (modLager[n] = m);
}
const nachDrei = new THREE.Matrix4().set(1, 0, 0, 0, 0, 0, 1, 0, 0, -1, 0, 0, 0, 0, 0, 1);

const TIEFER = 1.5,
  UHR = { value: 0 },
  haut = (o, innen, glut) => {
    const m = new THREE.MeshStandardMaterial({ ...o, side: innen ? THREE.BackSide : THREE.FrontSide });
    m.onBeforeCompile = s => {
      const F = (a, b) => (s.fragmentShader = s.fragmentShader.replace(a, b));
      F('#include <dithering_fragment>', '#include <dithering_fragment>\ngl_FragColor.a = 1.;');
      if (innen) s.vertexShader = s.vertexShader.replace('#include <project_vertex>', '#include <project_vertex>\n' + HINTEN);
      if (glut) {
        s.uniforms.glut = { value: glut };
        s.uniforms.uhr = UHR;
        F('#include <common>', '#include <common>\nuniform sampler2D glut; uniform float uhr;');
        F(
          '#include <map_fragment>',
          'vec4 stoff = mapTexelToLinear(texture2D(map, vUv)); diffuseColor.rgb *= stoff.rgb * stoff.a;',
        );
        F(
          '#include <emissivemap_fragment>',
          'totalEmissiveRadiance += (1. - stoff.a) * pow(min(vec3(1.), texture2D(glut, vUv + uhr / 16.384).rgb + texture2D(glut, vUv + uhr / 32.768).rgb), vec3(2.2));',
        );
      }
    };
    m.customProgramCacheKey = () => (innen ? 'innen' : 'aussen') + (glut ? 'glut' : '');
    return m;
  };
const HINTEN = `vec4 hinten = projectionMatrix * (mvPosition - vec4(0., 0., ${TIEFER.toFixed(2)}, 0.)); gl_Position.z = hinten.z / hinten.w * gl_Position.w;`;
const ZUG = { 2: 'vec2(0., uhr / 2.048)', 3: 'vec2(uhr / 2.048, 0.)', 4: 'vec2(uhr / 1.024, 0.)', 9: 'blitz()' };
const leuchten = (map, art, maske) => {
  const m = new THREE.ShaderMaterial({
    side: THREE.DoubleSide,
    transparent: true,
    depthWrite: false,
    blending: THREE.CustomBlending,
    blendSrc: THREE.OneFactor,
    blendDst: THREE.OneFactor,
    uniforms: { bild: { value: map }, maske: { value: maske }, uhr: UHR },
    vertexShader:
      'varying vec2 u; void main() { u = uv; gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.); }',
    fragmentShader: `varying vec2 u; uniform sampler2D bild, maske; uniform float uhr; vec2 blitz() { float x = mod(uhr, 2.048) * 7.8125; return x < 8. ? vec2(x, floor(x) * .125) : vec2(0.); } void main() { vec4 f = texture2D(bild, u + ${ZUG[art]}); vec3 l = f.rgb * f.a${maske ? ' * (1. - texture2D(maske, u).a)' : ''}; gl_FragColor = vec4(l, max(l.r, max(l.g, l.b))); }`,
  });
  m.map = map;
  return m;
};

class Koerper3D {
  constructor(n, art, eigen, schein) {
    this.m = modellDaten(n);
    const g = (this.g = new THREE.BufferGeometry()),
      m = this.m;
    this.p = new Float32Array(m.pos);
    this.q = new Float32Array(m.nrm);
    g.setAttribute('position', new THREE.BufferAttribute(this.p, 3));
    g.setAttribute('normal', new THREE.BufferAttribute(this.q, 3));
    g.setAttribute('uv', new THREE.BufferAttribute(m.uv, 2));
    g.setIndex(new THREE.BufferAttribute(m.idx, 1));
    const da = x => x !== undefined && x >= 0,
      bild = t => (da(eigen) ? eigen : da(m.r.tex[t]) ? m.r.tex[t] : m.r.tex.find(da)),
      licht = m.r.licht || [],
      glut = schein && schein[1] === 1 ? textur(schein[0]) : null,
      stoff = innen =>
        m.r.grp.map(([, , t]) => {
          if (licht.includes(t)) return null;
          const tx = bild(t);
          return haut(
            {
              map: da(tx) ? textur(tx) : null,
              roughness: art === 'haut' ? 0.78 : art === 'waffe' ? 0.4 : 0.5,
              metalness: art === 'waffe' ? 0.38 : art === 'haut' ? 0 : 0.14,
              envMapIntensity: art === 'haut' ? 0.21 : 0.54,
              alphaTest: glut ? 0 : Daten.klar.has(tx) ? 0.04 : 0.3,
              color: da(tx) ? 0xffffff : 0x777777,
            },
            innen,
            glut,
          );
        });
    m.r.grp.forEach(([s, z], i) => g.addGroup(s, z, i));
    const aussen = stoff(false),
      innen = stoff(true);
    this.mat = [...aussen, ...innen].filter(Boolean);
    this.netz = new THREE.Mesh(g, aussen);
    this.innen = new THREE.Mesh(g, innen);
    this.netz.add(this.innen);
    for (const n of [this.netz, this.innen]) {
      n.frustumCulled = false;
      n.castShadow = n.receiveShadow = true;
    }
    const strahl = schein && !glut && !licht.length;
    if (licht.length || strahl) {
      const l = (this.licht = new THREE.Mesh(
        g,
        m.r.grp.map(([, , t]) =>
          strahl
            ? leuchten(textur(schein[0]), schein[1], textur(bild(t)))
            : licht.includes(t)
              ? leuchten(textur(m.r.tex[t]), 9)
              : null,
        ),
      ));
      l.frustumCulled = false;
      this.netz.add(l);
    }
    this.schein = [...(this.licht ? this.licht.material.filter(Boolean) : []), ...(glut ? [{ map: glut, dispose() {} }] : [])];
  }
  punkte(welt) {
    const m = this.m,
      S = this.S || (this.S = welt.map(() => new Float32Array(12)));
    welt.forEach((w, i) => mMal(w, m.inv[i], S[i]));
    const { pos, nrm, bi, bw } = m,
      p = this.p,
      q = this.q;
    for (let v = 0, a = 0, b = 0; v < m.vz; v++, a += 3, b += 4) {
      const x = pos[a],
        y = pos[a + 1],
        z = pos[a + 2],
        i = nrm[a],
        j = nrm[a + 1],
        k = nrm[a + 2];
      let X = 0,
        Y = 0,
        Z = 0,
        I = 0,
        J = 0,
        K = 0;
      for (let c = 0; c < 4; c++) {
        const w = bw[b + c];
        if (!w) continue;
        const s = S[bi[b + c]];
        if (!s) continue;
        X += w * (s[0] * x + s[1] * y + s[2] * z + s[3]);
        Y += w * (s[4] * x + s[5] * y + s[6] * z + s[7]);
        Z += w * (s[8] * x + s[9] * y + s[10] * z + s[11]);
        I += w * (s[0] * i + s[1] * j + s[2] * k);
        J += w * (s[4] * i + s[5] * j + s[6] * k);
        K += w * (s[8] * i + s[9] * j + s[10] * k);
      }
      p[a] = X;
      p[a + 1] = Y;
      p[a + 2] = Z;
      q[a] = I;
      q[a + 1] = J;
      q[a + 2] = K;
    }
    this.g.attributes.position.needsUpdate = true;
    this.g.attributes.normal.needsUpdate = true;
  }
  starr(M) {
    const { pos, nrm } = this.m,
      p = this.p,
      q = this.q;
    for (let a = 0; a < p.length; a += 3) {
      const x = pos[a],
        y = pos[a + 1],
        z = pos[a + 2],
        i = nrm[a],
        j = nrm[a + 1],
        k = nrm[a + 2];
      p[a] = M[0] * x + M[1] * y + M[2] * z + M[3];
      p[a + 1] = M[4] * x + M[5] * y + M[6] * z + M[7];
      p[a + 2] = M[8] * x + M[9] * y + M[10] * z + M[11];
      q[a] = M[0] * i + M[1] * j + M[2] * k;
      q[a + 1] = M[4] * i + M[5] * j + M[6] * k;
      q[a + 2] = M[8] * i + M[9] * j + M[10] * k;
    }
    this.g.attributes.position.needsUpdate = true;
    this.g.attributes.normal.needsUpdate = true;
  }
  weg() {
    this.g.dispose();
    [...this.mat, ...this.schein].forEach(m => m.dispose());
  }
}

const ZWEIHAND = new Set([4, 6, 8, 9, 21, 23, 24, 31]);
class Buehne {
  constructor(leinwand) {
    const r = (this.r = new THREE.WebGLRenderer({
      canvas: leinwand,
      alpha: true,
      antialias: true,
      powerPreference: 'high-performance',
    }));
    r.outputEncoding = THREE.sRGBEncoding;
    r.toneMapping = THREE.NoToneMapping;
    r.shadowMap.enabled = true;
    r.shadowMap.type = THREE.PCFSoftShadowMap;
    this.sz = new THREE.Scene();
    this.k = new THREE.PerspectiveCamera(24, 1, 5, 2000);
    this.dreh = new THREE.Group();
    this.fig = new THREE.Group();
    this.fig.applyMatrix4(nachDrei);
    this.dreh.add(this.fig);
    this.sz.add(this.dreh);
    this.hemi = new THREE.HemisphereLight(0xffffff, 0x222222, 0.5);
    this.haupt = new THREE.DirectionalLight(0xffffff, 1.6);
    this.kante = new THREE.DirectionalLight(0xffffff, 0.8);
    this.fuell = new THREE.DirectionalLight(0xffffff, 0.3);
    this.glut = new THREE.PointLight(0xff7722, 0, 90, 2);
    const s = this.haupt.shadow;
    s.mapSize.set(2048, 2048);
    s.bias = -0.0012;
    s.normalBias = 0.35;
    s.radius = 5;
    Object.assign(s.camera, { left: -70, right: 70, top: 110, bottom: -30, near: 10, far: 500 });
    this.haupt.castShadow = true;
    this.sz.add(this.hemi, this.haupt, this.haupt.target, this.kante, this.fuell, this.glut);
    this.haupt.target.position.set(0, 35, 0);
    this.boden = new THREE.Mesh(new THREE.PlaneGeometry(500, 500), new THREE.ShadowMaterial({ opacity: 0.55 }));
    this.boden.rotation.x = -Math.PI / 2;
    this.boden.receiveShadow = true;
    this.sz.add(this.boden);
    this.#umwelt();
    this.funken = this.#funken();
    this.sz.add(this.funken);
    this.teile = {};
    this.lage = { x: 0.5, y: 0.86, h: 0.6, wx: 0.5, wy: 0.86, wh: 0.6 };
    this.w = this.ww = 0;
    this.nick = this.wnick = 0.1;
    this.nah = this.wnah = 1;
    this.blick = this.wblick = 0.5;
    this.t = 0;
    this.farbe = null;
    this.laeuft = true;
    this.#maus(leinwand);
    this.uhr = performance.now();
    const tick = n => {
      requestAnimationFrame(tick);
      const dt = Math.max(0, Math.min(0.05, (n - this.uhr) / 1000));
      this.uhr = n;
      if (this.laeuft && this.held) this.bild(dt);
    };
    requestAnimationFrame(tick);
  }
  #umwelt() {
    const s = new THREE.Scene(),
      c = document.createElement('canvas');
    c.width = 8;
    c.height = 128;
    const x = c.getContext('2d'),
      v = x.createLinearGradient(0, 0, 0, 128);
    v.addColorStop(0, '#fff3cf');
    v.addColorStop(0.32, '#8f8a6c');
    v.addColorStop(0.55, '#3a3a30');
    v.addColorStop(1, '#0d0b08');
    x.fillStyle = v;
    x.fillRect(0, 0, 8, 128);
    const t = new THREE.CanvasTexture(c);
    t.encoding = THREE.sRGBEncoding;
    s.add(new THREE.Mesh(new THREE.SphereGeometry(50, 32, 16), new THREE.MeshBasicMaterial({ map: t, side: THREE.BackSide })));
    for (const [p, w, h, f] of [
      [[22, 26, 14], 16, 9, 0xfff0c4],
      [[-26, 8, 10], 5, 26, 0x9fb4d8],
      [[8, 10, -30], 22, 12, 0xffd58a],
    ]) {
      const m = new THREE.Mesh(
        new THREE.PlaneGeometry(w, h),
        new THREE.MeshBasicMaterial({ color: new THREE.Color(f).multiplyScalar(3.2), side: THREE.DoubleSide }),
      );
      m.position.set(...p);
      m.lookAt(0, 0, 0);
      s.add(m);
    }
    const g = new THREE.PMREMGenerator(this.r);
    this.sz.environment = g.fromScene(s, 0.03).texture;
    g.dispose();
  }
  passe(sofort) {
    this.messen = sofort ? 2 : 1;
  }
  #einpassen() {
    const w = this.ww + (this.grund || 0),
      cs = Math.cos(w),
      sn = Math.sin(w);
    let x0 = 1e9,
      x1 = -1e9,
      y1 = this.hoehe;
    for (const p in this.teile) {
      const { k } = this.teile[p];
      if (!k.netz.visible) continue;
      for (let i = 0; i < k.p.length; i += 3) {
        const x = k.p[i] * cs - k.p[i + 1] * sn,
          y = k.p[i + 2];
        if (x < x0) x0 = x;
        if (x > x1) x1 = x;
        if (y > y1) y1 = y;
      }
    }
    if (!(x1 > x0)) return;
    const c = this.r.domElement,
      a = c.clientWidth / c.clientHeight,
      o = this.rahmen || { h: 0.84, b: 0.84, fuss: 0.93 },
      h = Math.min((o.h * this.hoehe) / y1, (o.b * a * this.hoehe) / (x1 - x0), 0.8),
      m = (((x0 + x1) / 2) * h) / this.hoehe / a;
    this.platz(Math.max(0.34, Math.min(0.66, 0.5 - m)), o.fuss, h, this.messen === 2);
    this.messen = 0;
  }
  licht(o) {
    const f = (l, c, s, p) => {
      l.color.set(c);
      l.intensity = s;
      if (p) l.position.set(...p);
    };
    f(this.haupt, ...o.haupt);
    f(this.kante, ...o.kante);
    f(this.fuell, ...o.fuell);
    this.hemi.color.set(o.himmel[0]);
    this.hemi.groundColor.set(o.himmel[1]);
    this.hemi.intensity = o.himmel[2];
    this.boden.material.opacity = o.schatten;
  }
  setHeld(h, traegt) {
    this.held = h;
    const b = modellDaten(h.body);
    this.leib = b;
    this.ix = {};
    b.klein.forEach((n, i) => (this.ix[n] = i));
    this.welt = b.lokal.map(l => new Float32Array(12));
    Object.values(this.teile).forEach(t => {
      this.fig.remove(t.k.netz);
      t.k.weg();
    });
    this.teile = {};
    this.#teil('koerper', h.body, 'haut');
    this.hoehe = this.#mass();
    this.anziehen(traegt || h.traegt);
    this.lokalJetzt = null;
    this.spiel(this.ruhepose());
    this.#haltung(0);
    this.#vorn();
    this.passe(true);
  }
  #vorn() {
    const d = [0, 0];
    for (const [n, g] of [
      ['thigh', 1],
      ['upperarm', 0.6],
    ]) {
      const l = this.welt[this.ix['bip01 l ' + n]],
        r = this.welt[this.ix['bip01 r ' + n]];
      if (l && r) {
        d[0] += (r[3] - l[3]) * g;
        d[1] += (r[7] - l[7]) * g;
      }
    }
    this.grund = d[0] || d[1] ? Math.atan2(-d[1], d[0]) - Math.PI : 0;
  }
  #mass() {
    const p = this.leib.pos;
    let z = 0;
    for (let i = 2; i < p.length; i += 3) z = Math.max(z, p[i]);
    return z;
  }
  #teil(platz, modell, art, ding) {
    const alt = this.teile[platz];
    if (alt) {
      if (alt.modell === modell && alt.tx === (ding && ding.t + '|' + ding.schein)) {
        alt.ding = ding;
        return;
      }
      this.fig.remove(alt.k.netz);
      alt.k.weg();
      delete this.teile[platz];
    }
    if (!modell || !Daten.modelle[modell]) return;
    const k = new Koerper3D(modell, art, ding && ding.t, ding && ding.schein);
    this.fig.add(k.netz);
    this.teile[platz] = { k, modell, ding, tx: ding && ding.t + '|' + ding.schein };
  }
  anziehen(t) {
    this.traegt = t;
    const f = id => Daten.ding[id],
      waffe = f(t.waffe),
      zwei = waffe && (waffe.h === undefined ? ZWEIHAND.has(waffe.c) : !!waffe.h);
    for (const p of [
      'kopf',
      'brust',
      'arme',
      'beine',
      'guertel',
      'schultern',
      'schultern2',
      'fuesse',
      'haende',
      'fluegel',
      'schild',
      'waffe',
    ]) {
      const d = t[p] && f(t[p]);
      this.#teil(p, d && !(p === 'schild' && zwei) ? d.m : null, p === 'waffe' || p === 'schild' ? 'waffe' : 'ruestung', d);
    }
    this.#teil('unter', t.guertel && this.teile.guertel ? null : this.held.unter, 'ruestung');
    this.gluehen(this.farbe);
    this.passe();
  }
  waffenart() {
    const d = this.teile.waffe && this.teile.waffe.ding;
    if (!d) return '1';
    if (d.c === 8) return 'Bogen';
    if (d.c === 9 || d.c === 31) return 'Armbrust';
    if (d.c === 30) return 'Pistole';
    if (d.c === 23 || d.c === 24 || d.c === 21) return 'Stab';
    return ZWEIHAND.has(d.c) ? '2' : '1';
  }
  #erste(...n) {
    return n.find(x => this.held.bew[x]) || 'stehen';
  }
  ruhepose() {
    return (
      {
        Stab: this.#erste('stehenStab', 'stehen'),
        Pistole: this.#erste('stehenPistole', 'stehen'),
        2: this.#erste('stehen2', 'stehen'),
      }[this.waffenart()] || 'stehen'
    );
  }
  angriff() {
    return (
      {
        Stab: this.#erste('hiebStab', 'hieb'),
        Pistole: this.#erste('schussPistole', 'hieb'),
        Bogen: this.#erste('schussBogen', 'hieb'),
        Armbrust: this.#erste('schussArmbrust', 'hieb'),
        2: this.#erste('hieb2', 'hieb'),
      }[this.waffenart()] || 'hieb'
    );
  }
  spiel(name, einmal) {
    const b = this.held.bew[name];
    if (!b) return;
    if (!b.Q) {
      b.Q = sicht(Int16Array, b.q);
      b.P0 = sicht(Float32Array, b.p0);
      b.P = sicht(Float32Array, b.p);
      b.ix = b.k.map(x => this.leib.klein.indexOf(x.toLowerCase()));
    }
    this.alt = this.lokalJetzt ? this.lokalJetzt.map(x => x && { p: x.p.slice(), q: x.q.slice() }) : null;
    this.mix = 0;
    this.bew = b;
    this.bewName = name;
    this.t = 0;
    this.einmal = einmal;
  }
  #haltung(dt) {
    const b = this.bew,
      L = this.leib,
      n = L.lokal.length;
    this.t += dt;
    if (this.t >= b.d) {
      if (this.einmal) {
        this.spiel(this.ruhepose());
        return this.#haltung(0);
      }
      this.t %= b.d;
    }
    this.mix = Math.min(1, this.mix + dt * 6);
    const f = (this.t / b.d) * (b.n - 1),
      i0 = Math.floor(f),
      i1 = Math.min(b.n - 1, i0 + 1),
      u = f - i0,
      br = sicht(Float32Array, L.r.br),
      J = (this.lokalJetzt = this.lokalJetzt && this.lokalJetzt.length === n ? this.lokalJetzt : Array(n).fill(null)),
      gesetzt = new Set(),
      W = this.welt;
    b.ix.forEach((k, j) => {
      if (k < 0) return;
      gesetzt.add(k);
      const a = (j * b.n + i0) * 4,
        c = (j * b.n + i1) * 4,
        q = [0, 1, 2, 3].map(e => (b.Q[a + e] * (1 - u) + b.Q[c + e] * u) / 32767),
        l = Math.hypot(...q) || 1;
      for (let e = 0; e < 4; e++) q[e] /= l;
      const pk = b.pk.indexOf(j),
        p =
          pk < 0
            ? [b.P0[j * 3], b.P0[j * 3 + 1], b.P0[j * 3 + 2]]
            : [0, 1, 2].map(e => b.P[(pk * b.n + i0) * 3 + e] * (1 - u) + b.P[(pk * b.n + i1) * 3 + e] * u);
      J[k] = { p, q };
    });
    for (let k = 0; k < n; k++) {
      let l = L.lokal[k];
      const x = gesetzt.has(k) && J[k];
      if (x) {
        const y = this.mix < 1 && this.alt && this.alt[k];
        if (y) {
          const m = this.mix * this.mix * (3 - 2 * this.mix),
            s = x.q[0] * y.q[0] + x.q[1] * y.q[1] + x.q[2] * y.q[2] + x.q[3] * y.q[3] < 0 ? -1 : 1,
            q = x.q.map((v, e) => v * m + y.q[e] * s * (1 - m)),
            h = Math.hypot(...q) || 1;
          x.q = q.map(v => v / h);
          x.p = x.p.map((v, e) => v * m + y.p[e] * (1 - m));
        }
        l = mAus(x.p, x.q, br.subarray(k * 16 + 7, k * 16 + 16));
      }
      const v = L.r.bp[k];
      if (v < k) mMal(W[v], l, W[k]);
      else W[k].set(l);
    }
  }
  #hand(platz, k) {
    const d = this.teile[platz].ding,
      links = platz === 'schild' || (d && d.c === 8),
      am =
        platz === 'schild' && !(d && d.p === 'waffe')
          ? ['bip01 l forearm']
          : links
            ? ['bone_weapon_02', 'bip01 l hand']
            : ['bone_weapon_01', 'bip01 r hand'],
      g = links ? ['bone_weapon_02', 'bone_weapon_01'] : ['bone_weapon_01', 'bone_weapon_02'];
    const b = am.map(n => this.ix[n]).find(i => i !== undefined),
      gi = g.map(n => k.m.klein.indexOf(n)).find(i => i >= 0);
    return b === undefined ? null : gi === undefined ? this.welt[b] : mMal(this.welt[b], mInv(mStarr(k.m.ruhe[gi])));
  }
  #ruecken(k) {
    const b = this.welt[this.ix['bip01 spine2']],
      i = k.m.klein.indexOf('bone_spine');
    return b && i >= 0 ? mMal(b, mInv(mStarr(k.m.ruhe[i]))) : null;
  }
  bild(dt) {
    UHR.value = (performance.now() / 1000) % 65.536;
    this.#haltung(dt);
    const l = this.lage,
      z = 1 - Math.pow(0.002, dt);
    l.x += (l.wx - l.x) * z;
    l.y += (l.wy - l.y) * z;
    l.h += (l.wh - l.h) * z;
    this.w += (this.ww - this.w) * z;
    this.nick += (this.wnick - this.nick) * z;
    this.nah += (this.wnah - this.nah) * z;
    this.blick += (this.wblick - this.blick) * z;
    for (const p in this.teile) {
      const { k } = this.teile[p];
      if (p === 'koerper') k.punkte(this.welt);
      else if (p === 'waffe' || p === 'schild') {
        const M = this.#hand(p, k);
        k.netz.visible = !!M;
        if (M) k.starr(M);
        if (p === 'waffe' && M) this.#glut(k, M, dt);
      } else if (p === 'fluegel' && this.#ruecken(k)) k.starr(this.#ruecken(k));
      else {
        const w = [];
        k.m.klein.forEach((n, i) => {
          const j = this.ix[n];
          w.push(j !== undefined ? this.welt[j] : k.m.r.bp[i] < i ? mMal(w[k.m.r.bp[i]], k.m.lokal[i]) : k.m.lokal[i]);
        });
        k.punkte(w);
      }
    }
    if (this.messen && (this.messen === 2 || (this.bewName === this.ruhepose() && this.mix >= 1))) this.#einpassen();
    this.dreh.rotation.y = this.w + (this.grund || 0);
    const c = this.r.domElement,
      B = c.clientWidth,
      H = c.clientHeight,
      pr = Math.min(2, devicePixelRatio);
    if (c.width !== Math.round(B * pr) || c.height !== Math.round(H * pr)) {
      this.r.setPixelRatio(pr);
      this.r.setSize(B, H, false);
    }
    if (!B || !H) return;
    const h = l.h * this.nah,
      fov = (this.k.fov * Math.PI) / 180,
      ab = this.hoehe / h / 2 / Math.tan(fov / 2),
      mitte = this.hoehe * 0.5;
    this.k.aspect = B / H;
    this.k.position.set(0, mitte + Math.sin(this.nick) * ab, Math.cos(this.nick) * ab);
    this.k.lookAt(0, mitte, 0);
    const ruheMitte = l.y - l.h / 2,
      ziel = this.nah > 1.01 ? ruheMitte + (this.blick - 0.5) * h : l.y - h / 2;
    this.k.setViewOffset(B, H, (0.5 - l.x) * B, (0.5 - ziel) * H, B, H);
    this.r.render(this.sz, this.k);
  }
  platz(x, y, h, sofort) {
    Object.assign(this.lage, { wx: x, wy: y, wh: h });
    if (sofort) Object.assign(this.lage, { x, y, h });
  }
  zeige(teil) {
    const z = {
      kopf: [2.3, 0.9],
      brust: [1.7, 0.68],
      arme: [1.7, 0.6],
      haende: [1.8, 0.52],
      guertel: [1.9, 0.53],
      schultern: [1.9, 0.76],
      schultern2: [1.7, 0.7],
      beine: [1.7, 0.32],
      fuesse: [2.1, 0.14],
      fluegel: [1.05, 0.6],
      waffe: [1.15, 0.5],
      schild: [1.35, 0.55],
    }[teil];
    this.wnah = z ? z[0] : 1;
    this.wblick = z ? z[1] : 0.5;
    if (teil === 'fluegel') this.dreheZu(2.6);
  }
  dreheZu(w) {
    const r = Math.PI * 2;
    this.ww = w + Math.round((this.ww - w) / r) * r;
  }
  #maus(c) {
    let z = null;
    c.addEventListener('pointerdown', e => {
      z = [e.clientX, e.clientY, this.ww, this.wnick];
      c.setPointerCapture(e.pointerId);
      c.classList.add('greift');
    });
    c.addEventListener('pointermove', e => {
      if (!z) return;
      this.ww = z[2] + (e.clientX - z[0]) * 0.009;
      this.wnick = Math.max(-0.12, Math.min(0.7, z[3] + (e.clientY - z[1]) * 0.004));
    });
    const aus = () => {
      z = null;
      c.classList.remove('greift');
    };
    c.addEventListener('pointerup', aus);
    c.addEventListener('pointercancel', aus);
    c.addEventListener(
      'wheel',
      e => {
        e.preventDefault();
        this.wnah = Math.max(0.8, Math.min(3, this.wnah * (e.deltaY < 0 ? 1.12 : 0.89)));
      },
      { passive: false },
    );
  }
  gluehen(f) {
    this.farbe = f;
    const w = this.teile.waffe;
    if (w)
      w.k.mat.forEach(m => {
        m.emissive.set(f || 0);
        m.emissiveMap = f ? m.map : null;
        m.needsUpdate = true;
      });
    this.funken.visible = !!f;
    if (f) {
      this.glut.color.set(f);
      this.funken.material.color.set(f);
    } else this.glut.intensity = 0;
  }
  #funken() {
    const n = 90,
      g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.BufferAttribute(new Float32Array(n * 3).fill(-999), 3));
    const c = document.createElement('canvas');
    c.width = c.height = 32;
    const x = c.getContext('2d'),
      v = x.createRadialGradient(16, 16, 0, 16, 16, 16);
    v.addColorStop(0, '#fff');
    v.addColorStop(0.3, 'rgba(255,255,255,.6)');
    v.addColorStop(1, 'rgba(255,255,255,0)');
    x.fillStyle = v;
    x.fillRect(0, 0, 32, 32);
    const p = new THREE.Points(
      g,
      new THREE.PointsMaterial({
        size: 3.2,
        map: new THREE.CanvasTexture(c),
        transparent: true,
        depthWrite: false,
        blending: THREE.AdditiveBlending,
      }),
    );
    p.frustumCulled = false;
    p.leben = Array.from({ length: n }, () => ({ t: Math.random() }));
    return p;
  }
  #glut(k, M, dt) {
    if (!this.farbe) return;
    const puls = 1 + Math.sin(performance.now() / 230) * 0.25,
      m = new THREE.Vector3();
    k.mat.forEach(x => (x.emissiveIntensity = 2.6 * puls));
    const p = k.p,
      a = this.funken.geometry.attributes.position;
    let s = [0, 0, 0];
    for (let i = 0; i < p.length; i += 3) {
      s[0] += p[i];
      s[1] += p[i + 1];
      s[2] += p[i + 2];
    }
    const v = p.length / 3;
    m.set(s[0] / v, s[1] / v, s[2] / v);
    this.dreh.updateMatrixWorld();
    this.glut.position.copy(this.fig.localToWorld(m));
    this.glut.intensity = 5 * puls;
    this.funken.leben.forEach((f, i) => {
      f.t += dt * (f.v || 1);
      if (f.t > 1 || !f.p) {
        const j = Math.floor(Math.random() * v) * 3;
        f.p = this.fig.localToWorld(new THREE.Vector3(p[j], p[j + 1], p[j + 2]));
        f.t = 0;
        f.v = 0.7 + Math.random();
        f.d = [(Math.random() - 0.5) * 6, 5 + Math.random() * 12, (Math.random() - 0.5) * 6];
      }
      a.setXYZ(i, f.p.x + f.d[0] * f.t, f.p.y + f.d[1] * f.t, f.p.z + f.d[2] * f.t);
    });
    a.needsUpdate = true;
  }
}

const Bildchen = {
  lager: {},
  async hole(d) {
    const sl = d.m + '|' + d.t + '|' + d.schein;
    if (this.lager[sl]) return this.lager[sl];
    if (!this.r) {
      const c = document.createElement('canvas');
      this.r = new THREE.WebGLRenderer({ canvas: c, alpha: true, antialias: true, preserveDrawingBuffer: true });
      this.r.setSize(224, 224, false);
      this.r.outputEncoding = THREE.sRGBEncoding;
      this.k = new THREE.OrthographicCamera(-1, 1, 1, -1, -500, 500);
      this.s = new THREE.Scene();
      const l = new THREE.DirectionalLight(0xfff2dc, 1.5),
        l2 = new THREE.DirectionalLight(0x9db6d8, 0.7);
      l.position.set(-1, 2, 2);
      l2.position.set(2, 0.5, -1);
      this.s.add(l, l2, new THREE.HemisphereLight(0xffffff, 0x554433, 0.75));
    }
    return (this.lager[sl] = this.reihe =
      (this.reihe || Promise.resolve())
        .then(async () => {
          const w = d.p === 'waffe' || d.p === 'schild',
            k = new Koerper3D(d.m, w ? 'waffe' : 'ruestung', d.t, d.schein);
          await Promise.all([...k.mat, ...k.schein].map(m => m.map && m.map.bereit));
          const g = new THREE.Group();
          g.add(k.netz);
          if (w) {
            k.g.computeBoundingBox();
            const b = k.g.boundingBox,
              e = [b.max.x - b.min.x, b.max.y - b.min.y, b.max.z - b.min.z],
              o = [0, 1, 2].sort((a, c) => e[c] - e[a]),
              M = new THREE.Matrix4(),
              v = i => new THREE.Vector3(i === 0 ? 1 : 0, i === 1 ? 1 : 0, i === 2 ? 1 : 0);
            M.makeBasis(v(o[1]), v(o[0]), v(o[2])).transpose();
            k.g.applyMatrix4(M);
            if (d.p === 'waffe') g.rotation.z = -0.72;
          } else if (d.p === 'sonst' || d.p === 'ring' || d.p === 'amulett') {
            k.g.computeBoundingBox();
            const b = k.g.boundingBox,
              x = b.max.x - b.min.x,
              y = b.max.y - b.min.y,
              h = b.max.z - b.min.z;
            if (h < 0.45 * Math.max(x, y)) g.rotation.x = -0.3;
            else {
              k.g.applyMatrix4(nachDrei);
              g.rotation.y = x < 0.7 * y ? Math.PI / 2 - 0.3 : 0.3;
            }
          } else {
            k.g.applyMatrix4(nachDrei);
            g.rotation.y = 0.35;
          }
          this.s.add(g);
          g.updateMatrixWorld(true);
          const b = new THREE.Box3().setFromObject(g),
            m = b.getCenter(new THREE.Vector3()),
            z = b.getSize(new THREE.Vector3()),
            h = Math.max(z.x, z.y) * 0.54;
          Object.assign(this.k, { left: m.x - h, right: m.x + h, top: m.y + h, bottom: m.y - h });
          this.k.updateProjectionMatrix();
          this.r.render(this.s, this.k);
          const u = this.r.domElement.toDataURL('image/webp', 0.9);
          this.s.remove(g);
          k.weg();
          return u;
        })
        .catch(e => (console.warn('Bildchen', d.m, e), '')));
  },
};
