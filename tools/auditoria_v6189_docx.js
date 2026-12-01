// Generador del informe de auditoría (docx) — AethonMod v6.189, Grimorio Eterno, niveles 1–5000.
// Lee el JSON de datos (auditoria_estadisticas_v6189.py), las definiciones de estadísticas (auditoria_v6189_xlsx.py)
// y la figura matplotlib; escribe /home/z/my-project/download/Informe_Auditoria_Estadisticas_Grimorio_v6.189.docx
const fs = require("fs");
const path = require("path");
const {
  Document, Packer, Paragraph, TextRun, Table, TableRow, TableCell, ImageRun,
  Header, Footer, PageNumber, NumberFormat, AlignmentType, HeadingLevel, WidthType, BorderStyle,
  ShadingType, TableLayoutType, TableOfContents, SectionType,
} = require("docx");

const HERRAMIENTAS = "/home/z/my-project/mod/tools";
const D = JSON.parse(fs.readFileSync("/home/z/my-project/scripts/auditoria_v6189_datos.json", "utf8"));
const EST = JSON.parse(fs.readFileSync(path.join(HERRAMIENTAS, "auditoria_v6189_estadisticas.json"), "utf8"));
const FIGURA = path.join(HERRAMIENTAS, "auditoria_v6189_figura1.png");
const SALIDA = "/home/z/my-project/download/Informe_Auditoria_Estadisticas_Grimorio_v6.189.docx";

const FILAS = D.filas, P = D.provenencia, C = D.constantes, K = D.nombres_bonitos, DISCRETAS = D.discretas;
const fila = (n) => FILAS[n - 1];
const SAT = Object.fromEntries(D.saturaciones.map((s) => [s.estadistica, s]));
const nombre = (k) => K[k] || k;

// ---------- formato de texto ----------
const FUENTE = "Times New Roman", FUENTE_H = "Arial";
function fx(v) {
  if (v === undefined || v === null || v === "") return "";
  const x = Number(v);
  if (!isFinite(x)) return String(v);
  if (Number.isInteger(x)) return x.toLocaleString("es-ES");
  return x.toLocaleString("es-ES", { minimumFractionDigits: 2, maximumFractionDigits: 2 });
}
const run = (text, o = {}) => new TextRun({
  text: String(text), size: o.size || 24, bold: !!o.bold, italics: !!o.italics,
  color: o.color || "000000", font: o.font || FUENTE,
});
const par = (contenido, o = {}) => new Paragraph({
  alignment: AlignmentType.LEFT, spacing: { line: 312, after: o.after === undefined ? 120 : o.after, before: o.before || 0 },
  keepNext: !!o.keepNext, children: Array.isArray(contenido) ? contenido : [run(contenido, o)],
});
const vineta = (contenido) => new Paragraph({ bullet: { level: 0 }, alignment: AlignmentType.LEFT, spacing: { line: 312, after: 80 }, children: Array.isArray(contenido) ? contenido : [run(contenido)] });
const h1 = (t) => new Paragraph({ heading: HeadingLevel.HEADING_1, spacing: { before: 360, after: 160, line: 312 }, children: [new TextRun({ text: t, bold: true, size: 32, color: "0B1C2C", font: FUENTE_H })] });
const h2 = (t) => new Paragraph({ heading: HeadingLevel.HEADING_2, spacing: { before: 280, after: 120, line: 312 }, children: [new TextRun({ text: t, bold: true, size: 28, color: "0B1C2C", font: FUENTE_H })] });
const neg = (t) => run(t, { bold: true });

// ---------- tablas (paleta DS-1 Deep Sea, variante de tabla) ----------
const T = { headerBg: "529286", headerText: "FFFFFF", accentLine: "529286", innerLine: "BECFCC", surface: "E8ECEB" };
const NB = { style: BorderStyle.NONE, size: 0, color: "FFFFFF" };
const allNoBorders = { top: NB, bottom: NB, left: NB, right: NB, insideHorizontal: NB, insideVertical: NB };
const BORDES = {
  top: { style: BorderStyle.SINGLE, size: 6, color: T.accentLine }, bottom: { style: BorderStyle.SINGLE, size: 6, color: T.accentLine },
  left: NB, right: NB, insideHorizontal: { style: BorderStyle.SINGLE, size: 2, color: T.innerLine }, insideVertical: NB,
};
let nTabla = 0;
function tituloTabla(texto) {
  nTabla += 1;
  return par([run(`Tabla ${nTabla}. ${texto}`, { bold: true, size: 20 })], { keepNext: true, before: 160, after: 80 });
}
function tabla(encabezados, filas, anchos, opciones = {}) {
  const size = opciones.size || 18;
  const celda = (texto, esCab, i, k) => {
    const o = {
      margins: { top: 30, bottom: 30, left: 90, right: 90 },
      width: { size: anchos[i], type: WidthType.PERCENTAGE },
      children: [new Paragraph({
        alignment: opciones.derecha && opciones.derecha[i] && !esCab ? AlignmentType.RIGHT : AlignmentType.LEFT,
        spacing: { line: 240, before: 0, after: 0 },
        children: [new TextRun({ text: String(texto), size, bold: !!esCab, color: esCab ? T.headerText : "000000", font: FUENTE })],
      })],
    };
    if (esCab) o.shading = { type: ShadingType.CLEAR, fill: T.headerBg };
    else if (opciones.cebRA && k % 2 === 1) o.shading = { type: ShadingType.CLEAR, fill: T.surface };
    return new TableCell(o);
  };
  return new Table({
    width: { size: 100, type: WidthType.PERCENTAGE }, borders: BORDES,
    rows: [
      new TableRow({ tableHeader: true, cantSplit: true, children: encabezados.map((h, i) => celda(h, true, i, 0)) }),
      ...filas.map((f, k) => new TableRow({ cantSplit: true, children: f.map((v, i) => celda(v, false, i, k)) })),
    ],
  });
}

// ---------- portada (receta R1, paleta DS-1) ----------
function portada() {
  const pal = { bg: "0B1C2C", titleColor: "FFFFFF", subtitleColor: "B0B8C0", metaColor: "90989F", accent: "529286", footerColor: "687078" };
  const padL = 1200, padR = 800;
  const arial = { ascii: "Arial" };
  const hijos = [];
  hijos.push(new Paragraph({ spacing: { before: 3000 } }));
  hijos.push(new Paragraph({
    indent: { left: padL, right: padR }, spacing: { after: 500 },
    border: { bottom: { style: BorderStyle.SINGLE, size: 6, color: pal.accent, space: 8 } },
    children: [new TextRun({ text: "INFORME TÉCNICO · AUDITORÍA DE CÓDIGO", size: 18, color: pal.accent, font: arial, characterSpacing: 40 })],
  }));
  const lineasTitulo = ["Auditoría de estadísticas", "del Grimorio Eterno"];
  lineasTitulo.forEach((t, i) => hijos.push(new Paragraph({
    indent: { left: padL }, spacing: { after: i < lineasTitulo.length - 1 ? 100 : 300, line: 830, lineRule: "atLeast" },
    children: [new TextRun({ text: t, size: 72, bold: true, color: pal.titleColor, font: arial })],
  })));
  hijos.push(new Paragraph({
    indent: { left: padL }, spacing: { after: 800 },
    children: [new TextRun({ text: "AethonMod — Aethon, el Grimorio Eterno · versión 6.189 · niveles 1 a 5000 del nivel normal", size: 24, color: pal.subtitleColor, font: arial })],
  }));
  const meta = [
    "Objeto: qué estadísticas sube el grimorio, con qué fórmula, con qué frecuencia y hasta qué tope.",
    "Fuentes: WeaponScaling.cs, GrimoireEternal.cs y OjoEternoMinion.cs (mod de tModLoader).",
    "Método: espejo en float32 de las fórmulas C#, verificado a mano y contra C# compilado en 12 niveles.",
    "Fecha: 1 de diciembre de 2026.",
  ];
  for (const linea of meta) hijos.push(new Paragraph({
    indent: { left: padL + 200 }, spacing: { after: 80 },
    border: { left: { style: BorderStyle.SINGLE, size: 8, color: pal.accent, space: 12 } },
    children: [new TextRun({ text: linea, size: 22, color: pal.metaColor, font: arial })],
  }));
  hijos.push(new Paragraph({ spacing: { before: 2200 } }));
  hijos.push(new Paragraph({
    indent: { left: padL, right: padR }, spacing: { before: 200 },
    border: { top: { style: BorderStyle.SINGLE, size: 2, color: pal.accent, space: 8 } },
    children: [
      new TextRun({ text: "AethonMod · Grimorio Eterno", size: 16, color: pal.footerColor, font: arial }),
      new TextRun({ text: "                                                                  ", size: 16 }),
      new TextRun({ text: "Informe v6.189", size: 16, color: pal.footerColor, font: arial }),
    ],
  }));
  return [new Table({
    width: { size: 100, type: WidthType.PERCENTAGE }, layout: TableLayoutType.FIXED, borders: allNoBorders,
    rows: [new TableRow({
      height: { value: 16838, rule: "exact" },
      children: [new TableCell({ shading: { type: ShadingType.CLEAR, fill: pal.bg }, borders: { top: NB, bottom: NB, left: NB, right: NB }, children: hijos })],
    })],
  })];
}

// ---------- datos auxiliares ----------
const NIVELES_MUESTRA = [1, 10, 50, 100, 250, 500, 1000, 2500, 5000];
const NIVELES_ESTADISTICA = [1, 100, 500, 1000, 5000];
const RE_CAMBIO = /^([^:]+): (.*?) → (.*?) \((.*)\)$/;
const CAMBIOS = FILAS.map((f, i) => ({
  nivel: i + 1,
  filas: f.cambios.map((s) => { const m = RE_CAMBIO.exec(s); return m ? [m[1], m[2], m[3], m[4]] : null; }),
  crudos: f.cambios,
}));
let sinAnalizar = 0;
const listaCambio = (c, k) => { const r = CAMBIOS[k]; if (r.filas[c]) return r.filas[c]; sinAnalizar += 1; return ["Cambio", "—", "—", r.crudos[c]]; };
const TRAMOS = [[1, 100], [101, 250], [251, 500], [501, 1000], [1001, 2500], [2501, 5000]];

// ---------- cuerpo ----------
function cuerpo() {
  const o = [];
  const f100 = fila(100), f500 = fila(500), f5000 = fila(5000);
  const continuas = D.columnas.filter((c) => !DISCRETAS.includes(c.clave) && !["mult_dano_nivel", "vel_factor", "retro_abs", "ojos_bolsa", "ticks_tml", "homing_tope", "reforza_nombre", "reforza_dano", "reforza_vel", "reforza_crit", "reforza_mana", "reforza_retro", "xp_jefe_termino", "hito_anunciado", "es_hito", "cambios", "dano_libro", "dano_ojo", "coste_mana", "ritmo_vel_pct"].includes(c.clave));
  const nombresContinuos = continuas.map((c) => c.encabezado.replace(/ \[.*$/, "")).join(", ");

  // 1. Resumen ejecutivo
  o.push(h1("1. Resumen ejecutivo"));
  o.push(par(`El Grimorio Eterno es el arma que sube de nivel dentro de AethonMod. Este informe audita, nivel por nivel desde el 1 hasta el ${fx(FILAS.length)}, todas las estadísticas que otorga su nivel normal: qué se aumenta, con qué fórmula, con qué frecuencia y hasta qué tope. El análisis reconstruye en Python, con la misma aritmética de float32 que usa C#, las fórmulas leídas directamente de WeaponScaling.cs, GrimoireEternal.cs y OjoEternoMinion.cs, y comprueba el resultado de dos maneras: a mano y contra un programa en C# compilado con las mismas expresiones. Los dos controles coinciden en los ${D.niveles_verificacion.length} niveles de prueba (${D.niveles_verificacion.join(", ")}).`));
  o.push(par(`El resultado central es que el grimorio tiene dos familias de estadísticas muy distintas. Por un lado, el daño mágico (+2,2 % por nivel) y el daño de invocación (+1,5 % por nivel) crecen sin tope: en el nivel 100 suman +${fx(f100.pct_magico)} % y +${fx(f100.pct_invocacion)} %, y en el 5000 llegan a +${fx(f5000.pct_magico)} % y +${fx(f5000.pct_invocacion)} %. Por otro lado, casi todo lo demás se satura muy pronto: el crítico alcanza su tope de ${fx(SAT.crit_total.tope)} % en el nivel ${SAT.crit_total.nivel}, la penetración ${fx(SAT.penetracion.tope)} % en el ${SAT.penetracion.nivel}, los ojos del escuadrón ${fx(SAT.ojos.tope)} en el ${SAT.ojos.nivel}, la velocidad de uso sin peldaño ${fx(SAT.ticks_nivel.tope)} ticks en el ${SAT.ticks_nivel.nivel} y la reducción de daño ${fx(SAT.reduccion.tope)} % en el ${SAT.reduccion.nivel}. Solo el maná máximo, la vida máxima, el robo de vida y las sombras de página siguen subiendo después del nivel 1000.`));
  o.push(par(`De los ${fx(FILAS.length)} niveles, ${fx(D.n_hitos)} son hitos (cambia alguna de las ${DISCRETAS.length} estadísticas escalonadas) y ${fx(D.n_muertos)} son niveles «muertos» para esas estadísticas: en ellos solo crecen las líneas continuas (daño mágico, daño de invocación, crítico hasta el 500 y la experiencia). La Reforza, la escalera de ${D.reforza.length} peldaños que se apoya en el nivel, añade saltos discretos en los niveles ${D.reforza.map((r) => r.nivel).join(", ")} y no tiene peldaños nuevos después del ${D.reforza[D.reforza.length - 1].nivel}. También se detectó código muerto o heredado que conviene revisar: MinionHitCooldown no tiene ninguna llamada, ExtraProjectiles solo aparece en el tooltip y el «+1 slot de minion» de MilestoneRewards no figura entre las estadísticas aplicadas.`));
  o.push(tituloTabla("Cifras clave por nivel (nivel normal del grimorio, sin multiplicadores externos como El Despertar)"));
  const claveRows = [
    ["Daño mágico + (%)", "pct_magico"], ["Daño de invocación + (%)", "pct_invocacion"], ["Crítico mágico + (%)", "crit_total"],
    ["Penetración de armadura (%)", "penetracion"], ["Velocidad de uso con peldaño (ticks)", "ticks_total"], ["Retroceso (multiplicador total)", "retro_mult_total"],
    ["Maná máximo", "mana_max"], ["Vida máxima", "vida_max"], ["Regeneración de maná", "regen_mana"], ["Regeneración de vida", "regen_vida"],
    ["Reducción de daño (%)", "reduccion"], ["Robo de vida (%)", "robo_vida"], ["Ojos del escuadrón", "ojos"], ["Proyectiles extra (solo tooltip)", "extra_proyectiles"],
    ["Saltos de cadena", "cadena"], ["Rango de detección (px)", "rango"], ["Sombras de página", "sombras_cap"], ["XP para el siguiente nivel", "xp_siguiente"],
    ["Peldaño de la Reforza", "reforza_nombre"],
  ];
  o.push(tabla(["Estadística", ...NIVELES_MUESTRA.map(String)],
    claveRows.map(([n, k]) => [n, ...NIVELES_MUESTRA.map((nv) => fx(fila(nv)[k]))]),
    [22, ...NIVELES_MUESTRA.map(() => 78 / NIVELES_MUESTRA.length)], { size: 18, cebRA: true, derecha: NIVELES_MUESTRA.map(() => true) }));
  o.push(par("Cada columna es el valor que acumula el grimorio al llegar a ese nivel. La fila de velocidad de uso incluye el modificador del peldaño de la Reforza vigente; el resto son valores del nivel normal puro.", { size: 20 }));

  // 2. Cómo se sube de nivel
  o.push(h1("2. Cómo se sube de nivel y qué se auditó"));
  o.push(h2("2.1 La curva de experiencia y los hitos anunciados"));
  o.push(par(`Cada nivel exige la experiencia definida por XPBase (${C.XPBase}) elevada al nivel: el nivel n pide XPBase × n^XPExponente (${C.XPBase} × n^${C.XPExponente}). El nivel 100 requiere ${fx(f100.xp_siguiente)} XP para subir al 101 y el nivel 5000 requiere ${fx(f5000.xp_siguiente)} XP. Los «hitos» que el mod anuncia son los niveles múltiplos de HitoCada (${C.HitoCada}); coinciden con los escalones de muchas estadísticas, porque varias de ellas suben en múltiplos de 10, 20 o 100.`));
  o.push(h2("2.2 La escalera de la Reforza"));
  const lineaReforza = (l) => l.split(":")[1];
  o.push(par(`La Reforza es una escalera de ${D.reforza.length} peldaños definida en Weapons/GrimoireEternal.cs (líneas ${lineaReforza(D.reforza[0].linea)}–${lineaReforza(D.reforza[D.reforza.length - 1].linea)}) que se apoya en el nivel del grimorio: al alcanzar el nivel del peldaño, el libro cambia de nombre y recibe modificadores de daño, velocidad, crítico, maná y retroceso. A partir del nivel ${D.reforza[D.reforza.length - 1].nivel} no existen peldaños nuevos.`));
  o.push(tituloTabla(`Los ${D.reforza.length} peldaños de la Reforza (GrimoireEternal.cs)`));
  o.push(tabla(["Nivel", "Peldaño", "Daño", "Velocidad", "Crítico", "Maná", "Retroceso", "Tier", "Valor"],
    D.reforza.map((r) => [String(r.nivel), r.nombre, String(r.dano), String(r.velocidad), String(r.critico), String(r.mana), String(r.retroceso), String(r.tier), String(r.valor)]),
    [8, 20, 10, 10, 9, 9, 11, 7, 16], { size: 18, derecha: [false, false, true, true, true, true, true, true, true] }));
  o.push(par("Daño, velocidad, crítico, maná y retroceso son fracciones (0,25 = +25 %); «tier» es el nivel de rareza interno y «valor» el multiplicador de valor del peldaño.", { size: 20 }));
  o.push(h2("2.3 Alcance: qué entra y qué no entra"));
  o.push(par("Entra todo lo que aplica el nivel normal del grimorio: los modificadores de WeaponScaling.cs que dependen de «level», la escalera de Reforza de GrimoireEternal.cs y la cadencia de los ojos de OjoEternoMinion.cs. Quedan fuera los multiplicadores externos que no dependen del nivel del arma, en particular El Despertar (niveles 0 a 120, se sube en el altar y actúa como multiplicador aparte), y los accesorios del jugador. Tampoco se audita el daño real en combate, que depende de la defensa del enemigo y de la clase del jugador."));
  o.push(h2("2.4 Método y verificación"));
  o.push(par(`El espejo recalcula cada nivel con float32 y guarda ${D.columnas.length} columnas por nivel. La verificación se hizo en dos vías sobre los niveles ${D.niveles_verificacion.join(", ")}: un cálculo a mano de las expresiones del código y una comparación contra un programa en C# compilado con las mismas fórmulas. Resultado: «ESPEJO VERIFICADO A MANO» (${D.verificado_mano ? "correcto en los 12 niveles" : "con fallos"}) y «ESPEJO == C# REAL» (${D.verificado_dotnet ? "correcto en los 12 niveles" : "con fallos"}).`));
  o.push(tituloTabla("Niveles de control y resultado de las dos verificaciones"));
  o.push(tabla(["Nivel", "Cálculo a mano", "Programa en C# real"],
    D.niveles_verificacion.map((n) => [String(n), D.verificado_mano ? "Coincide" : "No coincide", D.verificado_dotnet ? "Coincide" : "No coincide"]),
    [34, 33, 33], { size: 18, cebRA: true }));
  o.push(par(`La única discrepancia conocida entre el espejo y tModLoader está en el redondeo del tiempo de uso: en ${D.desajuste_ticks.length} niveles (del ${D.desajuste_ticks[0]} al ${D.desajuste_ticks[D.desajuste_ticks.length - 1]}) el valor (int)(22 × factor) que aplica el motor difiere en un tick del piso interno del mod; el CSV y el JSON guardan ambas columnas (ticks_nivel y ticks_tml).`));
  o.push(par("Los tres archivos de datos (xlsx, csv y json) comparten las mismas columnas, de modo que cualquier cifra de este informe puede rastrearse hasta la hoja «Niveles 1–5000».", { size: 20 }));

  // 3. Estadísticas una por una
  o.push(h1("3. Estadísticas, una por una"));
  o.push(par(`Esta sección recoge las ${EST.length} estadísticas auditadas, agrupadas por tema. De cada una se da la fórmula tal y como está escrita en el código, su frecuencia de subida, su tope y el valor en los niveles de control ${NIVELES_ESTADISTICA.join(", ")}; después se explica qué hace y en qué archivo y línea vive.`));
  o.push(par("La figura siguiente resume la evolución de las cuatro estadísticas de porcentaje más visibles sobre un eje de niveles logarítmico.", { keepNext: true }));
  o.push(new Paragraph({
    alignment: AlignmentType.CENTER, keepNext: true,
    children: [new ImageRun({ data: fs.readFileSync(FIGURA), transformation: { width: 600, height: 408 }, type: "png" })],
  }));
  o.push(par([run("Figura 1. Daño mágico y de invocación (+ %) y crítico y penetración (%) frente al nivel, con eje X logarítmico.", { size: 20, italics: true })], { after: 200 }));
  const GRUPOS = [
    { titulo: "Daño, crítico y penetración", re: /daño mágico|daño de invocación|cr[ií]tico|penetraci|multiplicador/i,
      texto: "Son los porcentajes que aparecen en el tooltip del arma. Los dos daños son lineales y no tienen tope; el crítico y la penetración son escalonados y se saturan antes del nivel 500." },
    { titulo: "Velocidad de uso, retroceso, maná, vida y defensas", re: /velocidad de uso|retroceso|man[aá]|vida|regen|robo|reducci|coste/i,
      texto: "Este grupo reúne la cadencia del libro y sus recursos. Casi todo son escalones fijos cada 4, 20 o 100 niveles, con topes explícitos en las constantes cuyo nombre termina en Tope." },
    { titulo: "Escuadrón de ojos, proyectiles y utilidad", re: /ojo|proyectil|cadena|rango|seguimiento|cadencia|ritmo|cooldown|rayo|área|area|escuadr/i,
      texto: "Son las estadísticas del escuadrón de ojos eternos que invoca el libro. La mayoría se satura entre los niveles 100 y 150 y después ya no cambia." },
    { titulo: "Progresión, Reforza y economía", re: /xp|reforza|pelda|sombras|fauces|valor|hito|libro|nivel/i,
      texto: "Aquí entran la experiencia, las recompensas de hito, la Reforza y el valor de venta, es decir, la economía del objeto más que su fuerza en combate." },
  ];
  const grupos = GRUPOS.map((g) => ({ ...g, items: [] }));
  const otras = { titulo: "Otras estadísticas", texto: "Estadísticas que no encajan en los grupos anteriores.", items: [] };
  for (const e of EST) { const g = grupos.find((x) => x.re.test(e.nombre)); (g || otras).items.push(e); }
  const todosGrupos = [...grupos, ...(otras.items.length ? [otras] : [])];
  let nGrupo = 0;
  for (const g of todosGrupos) {
    nGrupo += 1;
    o.push(h2(`3.${nGrupo} ${g.titulo} (${g.items.length} estadísticas)`));
    o.push(par(g.texto));
    o.push(tituloTabla(`${g.titulo}: fórmula, frecuencia, tope y valores en los niveles de control`));
    o.push(tabla(["Estadística", "Fórmula en el código (C#)", "Frecuencia", "Tope", ...NIVELES_ESTADISTICA.map(String)],
      g.items.map((e) => [e.nombre, e.formula, e.frecuencia, e.tope, ...NIVELES_ESTADISTICA.map((nv) => fx(fila(nv)[e.cols[0]]))]),
      [15, 29, 15, 15, ...NIVELES_ESTADISTICA.map(() => 26 / NIVELES_ESTADISTICA.length)], { size: 16, derecha: [false, false, false, false, ...NIVELES_ESTADISTICA.map(() => true)] }));
    o.push(par("La fórmula es literal del código fuente; las columnas de la derecha son el valor acumulado al llegar a cada nivel de control.", { size: 20 }));
    for (const e of g.items) {
      const donde = [...new Set((e.prov || []).map((k) => P[k]).filter(Boolean))].join("; ");
      o.push(par([neg(e.nombre + ". "), run(e.palabras), run(donde ? ` Dónde: ${donde}.` : "")], { after: 100 }));
    }
  }

  // 4. Tabla completa de hitos
  o.push(h1("4. Tabla completa de hitos"));
  o.push(par(`Un hito es un nivel en el que cambia alguna de las ${DISCRETAS.length} estadísticas escalonadas (${DISCRETAS.map(nombre).join(", ")}). Hay ${fx(D.n_hitos)} niveles con cambios (${fx(CAMBIOS.reduce((a, c) => a + c.filas.length, 0))} cambios en total) repartidos en los seis tramos siguientes; los otros ${fx(D.n_muertos)} niveles no aparecen porque ninguna de esas estadísticas se mueve. Las estadísticas continuas o de otro tipo (${nombresContinuos}) también cambian de nivel a nivel, pero no generan hito: sus valores están en la hoja «Niveles 1–5000». «Antes» y «Después» son el valor al llegar al nivel anterior y al llegar al nivel de la fila; «Diferencia» es el salto.`));
  TRAMOS.forEach(([a, b], ti) => {
    const niveles = CAMBIOS.filter((c) => c.nivel >= a && c.nivel <= b && c.filas.length > 0);
    const filasT = [];
    const conteo = {};
    for (const c of niveles) for (let k = 0; k < c.crudos.length; k += 1) {
      const [stat, antes, desp, dif] = listaCambio(k, c.nivel - 1);
      filasT.push([String(c.nivel), stat, antes, desp, dif]);
      conteo[stat] = (conteo[stat] || 0) + 1;
    }
    const peldaños = D.reforza.filter((r) => r.nivel >= a && r.nivel <= b).map((r) => `${r.nivel} (${r.nombre})`);
    const resumen = Object.entries(conteo).sort((x, y) => y[1] - x[1]).map(([s, n]) => `${s} ×${n}`).join("; ");
    o.push(h2(`4.${ti + 1} Niveles ${a} a ${b}: ${niveles.length} niveles con cambios, ${filasT.length} cambios`));
    o.push(par(`En este tramo cambian: ${resumen}.${peldaños.length ? ` Peldaños de la Reforza dentro del tramo: ${peldaños.join(", ")}.` : ""} Las filas siguen el orden del nivel; varias filas con el mismo nivel son cambios simultáneos.`));
    o.push(tituloTabla(`Hitos del tramo ${a}–${b}`));
    o.push(tabla(["Nivel", "Estadística", "Antes", "Después", "Diferencia"], filasT, [9, 37, 18, 18, 18],
      { size: 16, derecha: [true, false, true, true, true] }));
  });
  o.push(par("Con esto queda listado todo cambio de las estadísticas escalonadas hasta el nivel 5000. La hoja «Hitos» del libro de Excel recoge las mismas filas con filtros por estadística.", { size: 20 }));

  // 5. Observaciones
  o.push(h1("5. Observaciones"));
  o.push(h2("5.1 Saturaciones tempranas"));
  const tempranas = D.saturaciones.filter((s) => s.nivel < FILAS.length).sort((x, y) => y.nivel - x.nivel);
  const ultima = tempranas[0];
  o.push(par(`${D.saturaciones.length} estadísticas alcanzan su tope y desde ahí no vuelven a cambiar. La más tardía de las que se saturan antes del nivel ${fx(FILAS.length)} es ${nombre(ultima.estadistica)} (${fx(ultima.tope)} en el nivel ${ultima.nivel}), y ${D.saturaciones.filter((s) => s.nivel <= 500).length} ya están al tope en el nivel 500. Las sombras de página (${fx(SAT.sombras_cap.tope)} en el nivel ${SAT.sombras_cap.nivel}) aparecen en la lista solo porque el análisis termina en el ${fx(FILAS.length)}: siguen subiendo un punto por cada 100 niveles.`));
  o.push(tituloTabla("Estadísticas que alcanzan su tope (nivel en que ocurre y valor final)"));
  o.push(tabla(["Estadística", "Tope", "Nivel en que se satura", "Valor en el nivel 5000"],
    tempranas.concat(D.saturaciones.filter((s) => s.nivel >= FILAS.length)).map((s) => [nombre(s.estadistica), fx(s.tope), String(s.nivel), fx(f5000[s.estadistica])]),
    [40, 18, 21, 21], { size: 18, cebRA: true, derecha: [false, true, true, true] }));
  o.push(par("La tabla ordena las saturaciones por nivel. Las estadísticas que no aparecen (daño mágico, daño de invocación, maná máximo, vida máxima, robo de vida, experiencia) siguen creciendo hasta el 5000.", { size: 20 }));
  o.push(h2("5.2 Escalones bruscos"));
  const topCambios = [...CAMBIOS].filter((c) => c.filas.length > 0).sort((x, y) => y.filas.length - x.filas.length).slice(0, 8)
    .map((c) => [String(c.nivel), String(c.filas.length), c.crudos.join("; ")]);
  o.push(par("Los escalones bruscos son los niveles en los que cambian muchas estadísticas a la vez. Los ocho niveles con más cambios simultáneos son:"));
  o.push(tituloTabla("Niveles con más cambios simultáneos (los 8 primeros)"));
  o.push(tabla(["Nivel", "N.º de cambios", "Qué cambia"], topCambios, [10, 14, 76], { size: 16, cebRA: true, derecha: [true, true, false] }));
  const saltoCrit = fila(SAT.crit_total.nivel).crit_total - fila(SAT.crit_total.nivel - 1).crit_total;
  o.push(par(`Conviene leer esta tabla junto con la escalera de la Reforza, porque los peldaños añaden saltos discretos que no siguen la regla de los escalones regulares. Por ejemplo, al llegar al nivel ${SAT.crit_total.nivel} el crítico pasa en un solo nivel de ${fx(fila(SAT.crit_total.nivel - 1).crit_total)} % a ${fx(fila(SAT.crit_total.nivel).crit_total)} % (+${fx(saltoCrit)} puntos), porque el peldaño ${D.reforza[D.reforza.length - 1].nombre} suma +15 % de crítico justo cuando la parte por nivel llega a su tope.`));
  o.push(h2("5.3 Niveles muertos"));
  const muertosPorTramo = TRAMOS.map(([a, b]) => [`${a}–${b}`, FILAS.slice(a - 1, b).filter((f) => !f.es_hito).length]);
  let mejor = { inicio: 0, fin: 0, longitud: 0 }, actual = null;
  const racha = (r) => ({ inicio: r.inicio, fin: r.fin, longitud: r.fin - r.inicio + 1 });
  FILAS.forEach((f, i) => {
    if (!f.es_hito) { if (!actual) actual = { inicio: i + 1, fin: i + 1 }; else actual.fin = i + 1; }
    else if (actual) { if (actual.fin - actual.inicio + 1 > mejor.longitud) mejor = racha(actual); actual = null; }
  });
  if (actual && actual.fin - actual.inicio + 1 > mejor.longitud) mejor = racha(actual);
  const statsTardias = [...new Set(CAMBIOS.filter((c) => c.nivel > 1000 && c.nivel <= 5000).flatMap((c) => c.crudos.map((s) => s.split(":")[0])))];
  o.push(par(`De los ${fx(FILAS.length)} niveles, ${fx(D.n_muertos)} (${fx(100 * D.n_muertos / FILAS.length)} %) no cambian ninguna estadística escalonada; solo crecen las líneas continuas. Por tramos, los niveles muertos son: ${muertosPorTramo.map(([t, n]) => `${t}: ${n}`).join(" · ")}. La racha más larga sin ningún escalón es de ${mejor.longitud} niveles seguidos, del ${mejor.inicio} al ${mejor.fin}.`));
  o.push(par(`Entre los niveles 1001 y 5000 las únicas estadísticas escalonadas que se mueven son ${statsTardias.join(", ")}; todo lo demás ya está al tope desde el nivel 1000 o antes. Para que cada nivel vuelva a notarse hace falta añadir novedades en ese tramo, por ejemplo peldaños de la Reforza cada 50 niveles a partir del 500 o desplazar algún tope (CritTope es el candidato más directo).`));
  o.push(h2("5.4 Código muerto o heredado"));
  o.push(par("El código del mod contiene restos que no tienen efecto o lo tienen solo en el texto del tooltip; se listan para que la modificación posterior no se apoye en ellos."));
  o.push(vineta([neg("MinionHitCooldown. "), run(`Se calcula (valor ${fx(f5000.cooldown_golpe)} en el nivel 5000) pero ninguna parte del código la llama; las constantes CooldownMin, CooldownBase y CooldownDiv solo alimentan esa función.`)]));
  o.push(vineta([neg("ExtraProjectiles. "), run(`Se calcula (ExtraDesde ${C.ExtraDesde}, ExtraCada ${C.ExtraCada}: ${fx(f5000.extra_proyectiles)} en el nivel 5000) pero solo aparece en la descripción del arma; no añade proyectiles reales.`)]));
  o.push(vineta([neg("«+1 slot de minion» en MilestoneRewards. "), run("El texto de las recompensas de hito anuncia un hueco más de minion, pero ninguna de las estadísticas aplicadas por el nivel normal incluye huecos de minion: o se aplica por otra vía no ligada al nivel o es texto heredado.")]));
  o.push(vineta([neg("Tooltip «tope +100 sin sostener». "), run("La descripción del arma conserva una frase de tope que ya no corresponde con las fórmulas vigentes.")])); 
  o.push(vineta([neg(`Redondeo del tiempo de uso (${D.desajuste_ticks.length} niveles). `), run(`Entre los niveles ${D.desajuste_ticks[0]} y ${D.desajuste_ticks[D.desajuste_ticks.length - 1]} el (int)(22 × factor) que aplica tModLoader y el piso interno del mod difieren en un tick; conviene unificar el criterio en el código.`)]));

  // 6. Cómo modificarlo
  o.push(h1("6. Cómo modificarlo"));
  o.push(par("Todas las estadísticas del nivel normal dependen de constantes con nombre en WeaponScaling.cs y de la escalera de la Reforza en GrimoireEternal.cs. Para cambiar una estadística basta con editar la constante indicada, guardar y volver a compilar el mod. Para mantener este informe al día, después del cambio se puede volver a ejecutar python3 tools/auditoria_estadisticas_v6189.py, que relee el código fuente y regenera el CSV y el JSON de los que salen las hojas de cálculo."));
  const MODIFICABLES = [
    ["MagicDamagePerLevel", "Daño mágico por nivel (multiplicador 1 + nivel × 0,022)", "Más o menos daño mágico por nivel; no tiene tope."],
    ["SummonDamagePerLevel", "Daño de invocación por nivel (multiplicador 1 + nivel × 0,015)", "Más o menos daño de invocación por nivel; no tiene tope."],
    ["CritPerLevel", "Crítico por nivel (nivel × 0,002, en % ×100)", "Cambia la pendiente; con CritTope fijo, el tope se alcanza antes o después."],
    ["CritTope", "Tope de la parte por nivel del crítico (100 %)", "Subirlo retrasa la saturación del nivel 500; el total suma además el bono del peldaño de Reforza."],
    ["PenDiv · PenPorEscalon · PenTope", "Penetración: cada 5 niveles +2, hasta 50", "PenDiv cambia la frecuencia; PenTope, el nivel de saturación (125)."],
    ["UseSpeedPerLevel · VelRedTope · MinTicksUso", "Velocidad de uso: 22 × (1 − min(0,003 × nivel, 0,45)), mínimo 7 ticks", "VelRedTope fija la reducción máxima (45 %, 12 ticks en el nivel 137); MinTicksUso, el suelo."],
    ["RetroDiv · RetroPorEscalon · RetroTope", "Retroceso: cada 10 niveles ×0,1, hasta ×1,0", "Más empuje por escalón o tope más alto; se satura en el nivel 100."],
    ["ManaDiv", "Maná máximo: nivel / 4 (división entera)", "Un divisor menor da maná más rápido; no tiene tope."],
    ["VidaDiv · VidaPorEscalon", "Vida máxima: (nivel / 20) × 2", "Más vida por escalón o escalones más frecuentes."],
    ["RegenManaDiv · RegenManaTope", "Regeneración de maná: nivel / 20, hasta 10", "Cambia el ritmo o el tope (se satura en el nivel 200)."],
    ["RegenVidaDiv · RegenVidaPorEscalon · RegenVidaTope", "Regeneración de vida: (nivel / 20) × 0,5, hasta 5", "Cambia la pendiente o el tope (se satura en el nivel 200)."],
    ["RedDiv · RedPorEscalon · RedTope", "Reducción de daño: cada 100 niveles +1 %, hasta 10 %", "Un RedDiv menor da reducción antes; RedTope sube el máximo (se satura en el nivel 1000)."],
    ["RoboDesde · RoboDiv · RoboPorEscalon", "Robo de vida: floor(nivel / 7) × 0,1 %, desde el nivel 7", "Cambia la frecuencia (7) o la cantidad (0,1 %); no tiene tope."],
    ["OjosBase · OjosDesdeNivel · OjosCada · EscuadronEterno", "Ojos del escuadrón: un ojo cada 10 niveles desde el 10", "EscuadronEterno es el tope (11, nivel 100); OjosCada, la frecuencia."],
    ["ManaCostBase · ManaCostTope", "Coste de maná por ojo: 15 + nivel, hasta 100", "Cuesta más o menos por ojo; el tope se alcanza en el nivel 85."],
    ["CooldownMin · CooldownBase · CooldownDiv", "MinionHitCooldown (función sin llamadas en el código)", "Editarlo no cambia nada hasta que se conecte a una llamada."],
    ["ExtraDesde · ExtraCada", "ExtraProjectiles (solo texto del tooltip)", "Editarlo cambia el tooltip, no los proyectiles reales."],
    ["AreaTope", "Área de las columnas del escuadrón (píxeles): tope 100", "Solo tiene efecto si se sube el tope (nivel 100)."],
    ["ContactoDiv · ContactoPorEscalon · ContactoTope", "Daño del rayo: cada 15 niveles +0,5, hasta ×5", "Cambia la pendiente o el tope (×5 en el nivel 150)."],
    ["VelOjoDiv · VelOjoPorEscalon · VelOjoTope", "Velocidad de los ojos: escalones hasta 200 (px) en el nivel 120", "Cambia la pendiente o el tope."],
    ["RangoBase · RangoDiv · RangoPorEscalon · RangoTope", "Rango de detección: 500 + 100 por cada 10 niveles, hasta 1500", "Rango más amplio o tope más alto (se satura en el nivel 100)."],
    ["CadenaCada · CadenaTopeExtra · CadenaBase", "Saltos de cadena: base 2 + 1 por cada 20 niveles, hasta +5", "Más saltos por escalón o tope más alto (7 en el nivel 100)."],
    ["HomingDesde · HomingResta · HomingRango · HomingAcelTope · HomingVelTope", "Seguimiento de los ojos (aceleración y velocidad máximas) desde el nivel 100", "Cambia cuándo empieza el seguimiento y su intensidad; se satura en el nivel 1000."],
    ["RitmoCadencia · RitmoMin · RitmoVelPor · RitmoVelTope", "Cadencia y ritmo de disparo de los ojos (OjoEternoMinion.cs)", "Cadencia mínima 73 y ritmo 50 %; se saturan en los niveles 98 y 100."],
    ["SombrasNivelDiv", "Sombras de página: 1 por cada 100 niveles", "Un divisor menor da más sombras por nivel."],
    ["FaucesCada · FaucesTope", "FaucesGlobalNPC: 1 por cada 30 niveles, hasta 8", "Cambia la frecuencia o el tope (nivel 210)."],
    ["XPBase · XPExponente", "Experiencia para subir: XPBase × nivel^XPExponente", "Curva de experiencia más suave o más empinada."],
    ["HitoCada", "Frecuencia de los hitos anunciados (cada 50 niveles)", "Hitos más frecuentes o más espaciados."],
    ["ValorBaseLibro", "Valor base del libro", "Cambia el precio; se combina con el valor del peldaño."],
  ];
  let faltantes = 0;
  const filasModif = MODIFICABLES.map(([k, que, efecto]) => {
    const claves = k.split(" · ");
    const valores = claves.map((c) => (C[c] !== undefined ? String(C[c]) : (faltantes += 1, "(no encontrada)")));
    const donde = [...new Set(claves.map((c) => P[c]).filter(Boolean))].join("; ");
    return [k, donde || "(ver hoja «Cómo funciona»)", valores.join(" · "), que, efecto];
  });
  const ult = D.reforza[D.reforza.length - 1];
  filasModif.push(["Escalera de la Reforza", `Weapons/GrimoireEternal.cs:${lineaReforza(D.reforza[0].linea)}–${lineaReforza(ult.linea)}`, `${D.reforza.length} peldaños (niveles ${D.reforza.map((r) => r.nivel).join(", ")})`, "Niveles y modificadores de cada peldaño", "Añadir peldaños entre el 500 y el 5000 crea escalones nuevos donde hoy no hay novedades."]);
  o.push(tituloTabla("Qué constante tocar para cambiar cada estadística"));
  o.push(tabla(["Constante", "Dónde (archivo:línea)", "Valor actual", "Qué controla", "Efecto al cambiarla"], filasModif, [19, 19, 11, 25, 26], { size: 16, cebRA: true }));
  o.push(par("Las rutas son relativas a la carpeta AethonMod/Content/ del mod. Los datos completos (5000 filas por 100 columnas en el CSV, las cuatro hojas del libro de Excel y el JSON) acompañan a este informe.", { size: 20 }));
  console.log("constantes no encontradas:", faltantes, "| cambios sin analizar:", sinAnalizar, "| estadísticas:", EST.length);
  return o;
}

// ---------- documento ----------
const pagina = { width: 11906, height: 16838 };
const margenCuerpo = { top: 1417, bottom: 1417, left: 1701, right: 1417 };
const pie = () => new Footer({ children: [new Paragraph({ alignment: AlignmentType.CENTER, children: [new TextRun({ children: [PageNumber.CURRENT], size: 18, color: "808080", font: FUENTE })] })] });
const encabezado = () => new Header({ children: [new Paragraph({ alignment: AlignmentType.RIGHT, children: [new TextRun({ text: "Auditoría de estadísticas del Grimorio Eterno · AethonMod v6.189", size: 18, color: "808080", font: FUENTE })] })] });

const doc = new Document({
  creator: "Z.ai", title: "Auditoría de estadísticas del Grimorio Eterno (AethonMod v6.189)",
  styles: {
    default: {
      document: { run: { font: { ascii: FUENTE, hAnsi: FUENTE, eastAsia: FUENTE, cs: FUENTE }, size: 24, color: "000000" }, paragraph: { spacing: { line: 312 } } },
      heading1: { run: { font: { ascii: FUENTE_H, hAnsi: FUENTE_H }, size: 32, bold: true, color: "0B1C2C" }, paragraph: { spacing: { before: 360, after: 160, line: 312 } } },
      heading2: { run: { font: { ascii: FUENTE_H, hAnsi: FUENTE_H }, size: 28, bold: true, color: "0B1C2C" }, paragraph: { spacing: { before: 280, after: 120, line: 312 } } },
      heading3: { run: { font: { ascii: FUENTE_H, hAnsi: FUENTE_H }, size: 24, bold: true, color: "0B1C2C" }, paragraph: { spacing: { before: 200, after: 100, line: 312 } } },
    },
  },
  sections: [
    { properties: { page: { size: pagina, margin: { top: 0, bottom: 0, left: 0, right: 0 } } }, children: portada() },
    { properties: { type: SectionType.NEXT_PAGE, page: { size: pagina, margin: { top: 1440, bottom: 1440, left: 1701, right: 1417 }, pageNumbers: { start: 1, formatType: NumberFormat.UPPER_ROMAN } } },
      footers: { default: pie() }, children: [new TableOfContents("Índice", { hyperlink: true, headingStyleRange: "1-2" }),
        par("Si el índice aparece vacío o desactualizado, haz clic derecho sobre él y elige «Actualizar campo» (o pulsa F9) al abrir el documento en Word.", { size: 18, color: "808080", before: 240 })] },
    { properties: { type: SectionType.NEXT_PAGE, page: { size: pagina, margin: margenCuerpo, pageNumbers: { start: 1, formatType: NumberFormat.DECIMAL } } },
      headers: { default: encabezado() }, footers: { default: pie() }, children: cuerpo() },
  ],
});

Packer.toBuffer(doc).then((buf) => {
  fs.mkdirSync(path.dirname(SALIDA), { recursive: true });
  fs.writeFileSync(SALIDA, buf);
  console.log("OK docx ->", SALIDA, (buf.length / 1e6).toFixed(1), "MB");
});
