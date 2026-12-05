#!/usr/bin/env node
// sforja_bridge.mjs — EL PUENTE SFORJA ↔ PIXELFX (v6.204)
//
// La carta: «usa https://github.com/patch-gg/pixelfx para mejorar la SForja,
// usa todos los recursos por completo, no te saltes nada». Este puente es la
// parte de node: carga el CORE REAL de pixelfx (vendido en src/ — ni un
// efecto re-escrito a mano, CERO pérdida de calidad) y produce, por efecto:
//
//   · frames del efecto SOLO (sin muñeco, sin fondo) en RGBA con ALPHA RECTO
//     — compositamos sobre transparente con Porter-Duff Over normalizado
//     (el fix del issue #4 de pixelfx: su canvas.paste escribe RGB
//     premultiplicado con alpha recto y el glow sale oscuro en Aseprite/
//     Godot/Unity; aquí el canal del alfa se compone de verdad:
//     oa = a + da*(1-a); rgb = (src*a + dst*da*(1-a)) / oa).
//   · el búfer de LUZ por separado (la máscara de glow de tModLoader:
//     color con alfa, listo para el _Glow.png).
//   · el manifiesto json con fps · loop · duración · tamaño · pivote ·
//     categorías · tags · opciones por defecto · act (el timing del muñeco,
//     dato puro) — todo lo que la SForja necesita para exportar a tML.
//
// Entrada: un JSON por stdin con
//   { cmd: "efecto", id: "shadow/eclipse", opts?: {...}, frames?: N, fps?: N,
//     seed?: N, out: "carpeta" }
//   { cmd: "catalogo" }                       → el catálogo completo (244)
//   { cmd: "act", id: "melee/sword-slash", out: "carpeta" }  → la actuación
// Salida: una línea JSON con lo hecho (o {"error": ...} + código 1).

import { mkdirSync, writeFileSync } from "node:fs";
import { join } from "node:path";
import { loadEffect, allIds, renderFrames, renderAct, save } from "./tools/lib/fxlib.mjs";
import { categories } from "./src/fx/categories.js";
import { PAL } from "./src/core/color.js";

const AQUI = new URL(".", import.meta.url).pathname;

// Porter-Duff Over con alpha recto: src sobre dst transparente → alfa
// compuesto de verdad y RGB dividido por el alfa de salida (JAMÁS
// premultiplicado). Es el fix del issue #4 aplicado en la frontera.
function componerRecto(frame, w, h) {
  // frame.raw  = el búfer de COLOR uint32 de pixelfx (ABGR, alfa arriba) — SIN componer
  // frame.light= el búfer de LUZ uint32 (aditivo, canales clampados) — SIN componer
  // (frame.color/frame.clear son RGBA ya compuestos por su composite() con bg
  //  null: NO se usan aquí — la composición la hacemos nosotras, con alpha recto)
  const C = frame.raw, L = frame.light;
  const out = new Uint8ClampedArray(w * h * 4), glow = new Uint8ClampedArray(w * h * 4);
  for (let i = 0; i < w * h; i++) {
    const c = C[i], ca = c >>> 24, l = L[i] & 0xffffff;
    let r = c & 255, g = (c >>> 8) & 255, b = (c >>> 16) & 255, a = ca;
    if (l) {
      // la luz sobre transparencia se vuelve color+alfa (su canal más
      // brillante) y se compone con Over — el look del glow de la casa.
      const lr = (l & 255) * 0.9, lg = ((l >>> 8) & 255) * 0.9, lb = ((l >>> 16) & 255) * 0.9;
      const la = Math.max(lr, lg, lb), sa = la / 255, da = a / 255, oa = sa + da * (1 - sa);
      if (oa > 0) {
        r = (lr * sa + r * da * (1 - sa)) / oa; g = (lg * sa + g * da * (1 - sa)) / oa;
        b = (lb * sa + b * da * (1 - sa)) / oa; a = Math.round(oa * 255);
      }
    }
    const o = i * 4;
    out[o] = r; out[o + 1] = g; out[o + 2] = b; out[o + 3] = a;
    // la máscara de glow: la luz tal cual (color con alfa por brillo)
    if (l) {
      const lr = l & 255, lg = (l >>> 8) & 255, lb = (l >>> 16) & 255;
      const la = Math.max(lr, lg, lb);
      glow[o] = lr; glow[o + 1] = lg; glow[o + 2] = lb; glow[o + 3] = la;
    }
  }
  return { out, glow };
}

// PNG RGBA mínimo (Sub filter, zlib) — el mismo writer de pixelfx
import { deflateSync } from "node:zlib";
const CRC = new Int32Array(256);
for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; CRC[n] = c; }
function crc32(buf) { let c = -1; for (let i = 0; i < buf.length; i++) c = CRC[(c ^ buf[i]) & 255] ^ (c >>> 8); return (c ^ -1) >>> 0; }
function chunk(type, data) {
  const len = Buffer.alloc(4), body = Buffer.concat([Buffer.from(type, "ascii"), data]), crc = Buffer.alloc(4);
  len.writeUInt32BE(data.length); crc.writeUInt32BE(crc32(body));
  return Buffer.concat([len, body, crc]);
}
function encodePNG(w, h, rgba) {
  const stride = w * 4, raw = Buffer.alloc((stride + 1) * h);
  const src = Buffer.from(rgba.buffer, rgba.byteOffset, rgba.byteLength);
  for (let y = 0; y < h; y++) {
    const o = y * (stride + 1); raw[o] = 1;
    for (let x = 0; x < stride; x++) raw[o + 1 + x] = (src[y * stride + x] - (x >= 4 ? src[y * stride + x - 4] : 0)) & 255;
  }
  const ihdr = Buffer.alloc(13);
  ihdr.writeUInt32BE(w, 0); ihdr.writeUInt32BE(h, 4); ihdr[8] = 8; ihdr[9] = 6;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk("IHDR", ihdr), chunk("IDAT", deflateSync(raw, { level: 9 })), chunk("IEND", Buffer.alloc(0))]);
}

function escribirFrames(out, frames, w, h) {
  // cada frame su PNG (color recto) + su glow, más la hoja de contactos
  const archivos = [];
  frames.forEach((f, i) => {
    const { out: rgba, glow } = componerRecto(f, w, h);
    const n = String(i).padStart(4, "0");
    archivos.push(save(join(out, `f_${n}.png`), encodePNG(w, h, rgba)));
    archivos.push(save(join(out, `g_${n}.png`), encodePNG(w, h, glow)));
    // LA REFERENCIA: el composite oficial de pixelfx sobre transparente —
    // el QA de Python lo compara píxel a píxel (los píxeles sin luz deben
    // ser IDÉNTICOS; así se caza cualquier búfer equivocado).
    archivos.push(save(join(out, `r_${n}.png`), encodePNG(w, h, f.clear)));
  });
  return archivos;
}

function leerEntrada() {
  return new Promise((resolve) => {
    let s = "";
    process.stdin.on("data", (d) => (s += d));
    process.stdin.on("end", () => resolve(JSON.parse(s)));
  });
}

const pedido = await leerEntrada();
try {
  if (pedido.cmd === "catalogo") {
    const efectos = [];
    for (const id of allIds()) {
      const { meta } = await loadEffect(id);
      efectos.push({
        id, nombre: meta.name, desc: meta.desc, tags: meta.tags ?? [],
        tam: meta.size, origen: meta.origin, duracion: meta.duration,
        loop: !!meta.loop, fps: meta.fps ?? 30, actor: meta.actor ?? 0,
        bg: meta.bg ?? null, opciones: meta.options ?? {}, categorias: meta.tags ?? [],
      });
    }
    const orden = new Map(categories.map((c, i) => [c.id, i]));
    efectos.sort((a, b) => (orden.get(a.id.split("/")[0]) ?? 99) - (orden.get(b.id.split("/")[0]) ?? 99) || a.id.localeCompare(b.id));
    process.stdout.write(JSON.stringify({ ok: true, n: efectos.length, categorias: categories.map((c) => ({ id: c.id, nombre: c.name, blurb: c.blurb })), efectos, PAL }));
  } else if (pedido.cmd === "efecto") {
    const fx = await loadEffect(pedido.id);
    const r = renderFrames(fx, {
      fps: pedido.fps, seed: pedido.seed, bg: "none", actor: false,
      options: pedido.opts ?? {},
    });
    const out = pedido.out;
    mkdirSync(out, { recursive: true });
    const archivos = escribirFrames(out, r.frames, r.w, r.h);
    const m = fx.meta;
    process.stdout.write(JSON.stringify({
      ok: true, id: pedido.id, n: r.n, w: r.w, h: r.h, fps: r.fps,
      loop: !!m.loop, duracion: m.duration, origen: m.origin,
      nombre: m.name, act: fx.mod.act ?? null, opciones: m.options ?? {},
      archivos: archivos.length,
    }));
  } else if (pedido.cmd === "act") {
    const fx = await loadEffect(pedido.id);
    const r = renderAct(fx, { seed: pedido.seed, fps: pedido.fps ?? 30, options: pedido.opts ?? {} });
    const out = pedido.out;
    mkdirSync(out, { recursive: true });
    const archivos = [];
    r.frames.forEach((f, i) => {
      const n = String(i).padStart(4, "0");
      archivos.push(save(join(out, `f_${n}.png`), encodePNG(r.w, r.h, f.clear)));
    });
    process.stdout.write(JSON.stringify({
      ok: true, id: pedido.id, n: r.n, w: r.w, h: r.h, fps: r.fps,
      pivote: r.pivot, act: fx.mod.act ?? null, archivos: archivos.length,
    }));
  } else {
    throw new Error(`cmd desconocido: ${pedido.cmd}`);
  }
} catch (e) {
  process.stdout.write(JSON.stringify({ error: String(e?.message ?? e) }));
  process.exit(1);
}
