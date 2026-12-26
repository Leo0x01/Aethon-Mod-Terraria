// =============================================================================
// HazConcentradoShader.fx — AethonModPrueba (v6.55.0 · v6.55.1 PROBADO · v6.56.8 EL CONJURO
// · v6.191 EL CUERPO ENTERO)
// EL HAZ CONCENTRADO — el shader de la casa para el arma de jugador.
//
// LA LECCIÓN DE LA v6.56.8 (la cura de «la banda plana»): la v6.56.7 reescribió
// el pixel shader con nueve muestreos y capas nuevas — validó contra el parser
// de MojoShader pero en la GPU del jugador el haz se veía como UNA BANDA PLANA
// sin textura, sin glow, de borde duro. LA CURA: este archivo vuelve AL
// ESQUELETO EXACTO DE LA v6.55.1 — el bytecode que el jugador VIO renderizar
// correcto durante toda la era 607df36 (mismo orden de operaciones, mismos
// constructos: texld·mul·mad·add·frc·sincos·rsq·rcp, SEIS muestreos) — y las
// mejoras nuevas se agregan como DELTAS MÍNIMOS sobre ese esqueleto probado.
// La regla que queda: EL .fx DEL RC2 SE CAMBIA CON CIRUGÁ — cada delta se
// compila, se valida contra MojoShader, se inspecciona el GLSL transpilado y
// se verifica en el simulador 1:1 ANTES de empaquetar. Nada de reescrituras
// completas del pixel shader.
//
// LA TÉCNICA (de la casa, estudiada y re-escrita 100 %): un haz de plasma
// vivo nace de las texturas procedurales propias (CarnePlasma · SegundoRuido
// · RampaGlow · BitsChispa) con doble scroll cruzado, deformación sinusoidal
// del muestreo y las chispas en doble AND.
//
// v6.56.8 — LA PALETA DEL MOD EN EL SHADER (la letra: «los colores del mod
// son principalmente morado, rojo, negro»): el COLOR VIAJA por el vértice
// (input.Color — la paleta morado/rojo que el C# manda por nodo), y el shader
// la Parte en TRES TONOS DEL CONJURO:
//   · EL CUERPO — tonoBase: el color vuelta VIOLETA PROFUNDO (el «negro» del
//     conjuro vive aquí: un violeta casi noche que funde el cuerpo del haz).
//   · LAS VENAS — tonoVena: donde el segundo ruido enciende, el tono salta a
//     ROJO VIVO. El segundo ruido YA NO MULTIPLICA (mataba media textura a
//     negro): ahora SELECCIONA el color — el plasma hierve en rojo sobre el
//     cuerpo violeta. DOS COLORES VIVOS EN UN SOLO PRODUCTO.
//   · EL NÚCLEO — la vena blanca de siempre, ahora BLANCO-VIOLETA y con el
//     umbral respirando (el corazón del conducto late).
//
// v6.56.8 — LAS CAPAS NUEVAS (todas per-pixel, la ley del pixel vs el quad —
// códice §5.4: una curva no puede producir picos):
//   · EL PULSO VIAJERO — bandas de brillo que corren de la boca a la punta al
//     ritmo de la carne (sin((x·5 + uTime·7)·2π)): el conducto EXHALA energía.
//   · EL HALO — la falda geométrica pow³ que muere exactamente en el borde
//     del polígono del strip, texturada con la carne a su propio flujo: el
//     resplandor difuso (el «desenfoque») que la v6.56.6 buscó con quads —
//     aquí es UNA muestra y una curva. La franja del filo se tiñe de ROJO
//     (borde² → tonoVena) sin muestrear tres veces.
//
// v6.190 — LOS DOS DELTAS DE AQUELLA LETRA («mejora la animacion y los efectos
//  visuales del rayo concentrado 2, en sus bordes exterrioes debe tener un
//  resplandor y ponle a todo el rayo concentrado 2 un flitro pixelart») y LO
//  QUE COSTARON (la letra de la v6.191: «quita el filtro de pixeles y revisa
//  bien el codigo ya que solo aparece la mitad del rayo concentrado 2,
//  compara con la version de commit anteriores el 6.188»):
//   · LA REJILLA PIXEL-ART (floor(uv·72/26) antes de muestrear) — MUERE: las
//     UV vuelven a ser CONTINUAS, como en toda la era del conjuro. Y ERA LA
//     DUEÑA DEL «SOLO APARECE LA MITAD»: llevaba la deriva temporal DENTRO
//     del floor() — floor(y·26 + uTime·0.20)/26 — y floor(a + c) ≠ floor(a) + c:
//     en vez de correr la fase de los píxeles corría la COORDENADA DE TEXTURA.
//     La RampaGlow (el resplandor del cuerpo) se muestreaba en
//     V = floor(13 + uTime·0.2)/26, que recorre 0.423 → 0.269 a lo largo del
//     láser sin pasar NUNCA por su centro 0.50. tools/sim_rc2_v6191.py lo mide
//     en el eje del haz, tick por tick: la v6.188 es plana (luminancia media
//     1.14–1.24, alcance 0.60 del conducto todo el láser) y la v6.190 se
//     APAGA (87 % → 51 % en el tick 900 → 18 % al final; alcance 0.60 → 0.32).
//     No era más delgada — su ancho a media altura era el 101–104 % del de la
//     v6.188 —: se apagaba por tramos a medida que el láser corría.
//   · LA ENVOLVENTE ESTRECHA — la v6.190 apretó el cuerpo a (0.08·0.30 ·
//     0.92·0.70) para darle la franja exterior a la corona: el cuerpo a plena
//     intensidad pasó del 56 % al 40 % del strip y su penumbra viva (el halo
//     pow³ del filo) quedó ENCIMA de la corona tenue. Vuelve la de la v6.188.
//   · EL DIFF: entre 8f530109 (v6.188) y bb7d2e36 (v6.190) el C# del RC2 NO
//     cambió; solo este archivo y su .fxc (tools/forense_fxc_v6191.py lee los
//     literales del binario que el juego carga).
//
// v6.191 — LA CURA: EL CUERPO ENTERO Y LA FALDA AFUERA.
//   · EL CUERPO ES EL SHADER DE LA v6.188 AL PÍXEL: el strip del shader se
//     dibuja K veces más ancho (C#: RayoConcentradoDosProjectile.StripWidthShader
//     × ExpansionResplandor) y el shader lee TODO en la coordenada del CUERPO
//     yb = 0.5 + (y − 0.5)·K — 0..1 DENTRO del cuerpo, <0 / >1 en la falda.
//     Envolvente (0.0/0.22 · 1.0/0.78), pluma, texturas, halo pow³: los de la
//     v6.188, con el MISMO ancho en pantalla.
//   · LA FALDA DE RESPLANDOR EXTERIOR (la letra de la v6.190) vive FUERA del
//     cuerpo y NO le roba un píxel: nace en el filo (0 en el filo → nace en
//     el 12 % exterior), cae al cuadrado hasta el borde del strip, teñida con
//     el ROJO de las venas, texturada con la carne, late con el pulso y sigue
//     la pluma del filo. El filo de la v6.188 (el halo pow³) sigue intacto.
//
// PIPELINE (la lección de la v6.55.1): el juego carga SOLO la versión
// compilada (.fxc — tModLoader registra FxcReader para ".fxc"; los .fx NO
// se compilan solos). Este .fxc se construye con tools/fx20_build.py: los
// dos entry points se compilan a SM3 (vkd3d-shader 2.x) y el binario de
// efecto se ensambla con el layout exacto de fxc /T fx_2_0, validado
// contra el parser real de FNA (MojoShader) — y el GLSL transpilado se
// INSPECCIONA a mano (la lección de la .56.8). Si algo fallara en runtime,
// el proyectil tiene el fallback de tiras texturizadas de la casa.
// =============================================================================

matrix uTransformMatrix;
float uTime;
float uEscalaV;

texture uTexturaCarne;
sampler texCarne = sampler_state
{
    texture = <uTexturaCarne>;
    magfilter = LINEAR;
    minfilter = LINEAR;
    mipfilter = LINEAR;
    AddressU = wrap;
    AddressV = wrap;
};

texture uTexturaSegunda;
sampler texSegunda = sampler_state
{
    texture = <uTexturaSegunda>;
    magfilter = LINEAR;
    minfilter = LINEAR;
    mipfilter = LINEAR;
    AddressU = wrap;
    AddressV = wrap;
};

texture uTexturaRampa;
sampler texRampa = sampler_state
{
    texture = <uTexturaRampa>;
    magfilter = LINEAR;
    minfilter = LINEAR;
    mipfilter = LINEAR;
    AddressU = wrap;
    AddressV = wrap;
};

texture uTexturaBits;
sampler texBits = sampler_state
{
    texture = <uTexturaBits>;
    magfilter = LINEAR;
    minfilter = LINEAR;
    mipfilter = LINEAR;
    AddressU = wrap;
    AddressV = wrap;
};

struct VertexShaderInput
{
    float2 Coord : TEXCOORD0;
    float4 Position : POSITION0;
    float4 Color : COLOR0;
};

struct VertexShaderOutput
{
    float2 Coord : TEXCOORD0;
    float4 Position : POSITION0;
    float4 Color : COLOR0;
};

VertexShaderOutput VertexShaderFunction(in VertexShaderInput input)
{
    VertexShaderOutput output = (VertexShaderOutput) 0;
    output.Color = input.Color;
    output.Coord = input.Coord;
    output.Position = mul(input.Position, uTransformMatrix);
    return output;
}

// El muestreo transversal ENCIMA: la ventana V se encoge con uEscalaV y
// vive centrada en el corazón de la textura — los rasgos del plasma
// conservan su tamaño en pantalla a cualquier escala del haz.
// v6.191: recibe LA COORDENADA DEL CUERPO (yb), no la del strip — dentro del
// cuerpo es la ventana de la v6.188; en la falda la textura sigue (wrap).
float VentanaV(float coordY)
{
    return 0.5 + (coordY - 0.5) * uEscalaV;
}

float4 PixelShaderFunction(VertexShaderOutput input) : COLOR0
{
    // ================================================================
    // v6.191 — LA COORDENADA DEL CUERPO (yb). El strip del shader mide K
    // veces el ancho del cuerpo de la v6.188 (C#: ExpansionResplandor — el
    // sim comprueba que los dos K sean el mismo) y TODO el cuerpo se lee en
    // yb: el shader de la v6.188 al píxel, con su ancho entero.
    // v6.192 (T5) — K BAJA A 1,8 (la letra: «los bordes se abren tanto que
    // no estan sobre el rayo concentrado, ademas no hay resplandor en los
    // bordes es una banda oscura»): con 2,4 la falda vivía MUY lejos del
    // filo (el 70 % del medio ancho a cada lado) y su encendido tardío
    // (nace 1,0→1,12) dejaba una franja apagada ENTRE el cuerpo y el
    // resplandor — la banda oscura. Con 1,8 la falda dispone del 44 % y
    // NACE PEGADA al filo (nace 1,0→1,03, abajo): resplandor que EMPIEZA
    // en el borde del rayo y se rinde rápido — un glow, no una banda.
    // ================================================================
    float K = 1.8;
    float yb = 0.5 + (input.Coord.y - 0.5) * K;

    // LA ENVOLVENTE TRANSVERSAL (LA DE LA v6.188, literal): el cuerpo llena
    // TODO su ancho — la pluma de 0.22 a cada lado.
    float envV = smoothstep(0.0, 0.22, yb) * smoothstep(1.0, 0.78, yb);

    // LA CAÍDA LONGITUDINAL: el arranque se enciende y el final se rinde
    // (más pronto en los bordes que en el corazón — la pluma del original).
    // saturate(yb): dentro del cuerpo es sin(yb·π) como siempre; en la falda
    // la pluma se rinde a la altura del filo.
    float caida = smoothstep(0.42, 0.0, input.Coord.x - sin(saturate(yb) * 3.14159) * 0.34);

    // v6.56.8 — EL PULSO VIAJERO: bandas de energía que corren de la boca a
    // la punta, al ritmo de la carne que camina (el conducto EXHALA).
    float pulso = 0.80 + 0.28 * sin((input.Coord.x * 5.0 + uTime * 7.0) * 6.2831);

    // LA CARNE — fBm con el scroll doble y la deformación sinusoidal.
    float vCarne = VentanaV(yb + sin((uTime * 4 + input.Coord.x) * 6.2831 - 1.5708) * 0.05 * uEscalaV);
    float4 carne = tex2D(texCarne, float2(frac(uTime * 3 + input.Coord.x * 1.5), vCarne));

    // EL SEGUNDO RUIDO — v6.56.8: YA NO MULTIPLICABA (mataba media textura
    // a negro); ahora es EL SELECTOR DE LAS VENAS: donde su máscara enciende,
    // el tono salta de violeta profundo a ROJO VIVO.
    float4 segundo = tex2D(texSegunda, float2(frac(uTime * 4 + input.Coord.x * 1.2), VentanaV(yb)));
    segundo.a = 1;
    float vena = saturate(segundo.r * 1.6 - 0.05);

    // LA RAMPA — el perfil de calor transversal.
    float4 rampa = tex2D(texRampa, float2(frac(uTime * 2 + input.Coord.x), VentanaV(yb)));

    // EL CUERPO: carne × rampa con la caída y el pulso — la textura ENTERA
    // vive (el segundo ya no la mata: la colorea).
    float4 cuerpo = carne * rampa * caida * pulso;
    float brillo = length(cuerpo.rgb);

    // v6.56.8 — LA PALETA DEL CONJURO (morado · rojo · negro): el color del
    // vértice (la paleta morado/rojo que viaja a lo largo del haz) partido
    // en DOS TONOS: el CUERPO violeta profundo (el «negro» del conjuro) y
    // las VENAS rojas (donde el segundo ruido enciende).
    float3 tonoBase = input.Color.rgb * float3(0.42, 0.30, 0.72);
    float3 tonoVena = input.Color.rgb * float3(1.60, 0.38, 0.75) + float3(0.22, 0.02, 0.04);
    float3 tono = lerp(tonoBase, tonoVena, vena * envV);

    float4 laser = cuerpo * float4(tono, 1.0) * 1.55;
    laser.rgb += pow(brillo, 2) * tonoVena * caida * 0.95;

    // LA FALDA — la funda del núcleo: violeta profundo que RESPIRA ROJO
    // donde las venas corren (el borde del conducto arde con ellas).
    float3 tonoFalda = lerp(tonoBase, tonoVena, vena * envV * 0.55);
    float4 falda = float4(rampa.rgb * tonoFalda * caida * envV * 1.15, 0);

    // v6.56.8 — EL NÚCLEO QUE LATE: el umbral de la vena blanca respira con
    // un seno lento — el corazón del conducto se hincha y afloja.
    float latido = 0.5 + 0.5 * sin(uTime * 4.65);
    float umbral = 0.30 + 0.09 * latido;
    float nucleo = smoothstep(umbral, umbral + 0.30, length(laser.rgb) + brillo * 0.22);

    // LAS CHISPAS — el doble AND: la misma máscara muestreada con DOS
    // flujos distintos; solo donde ambas nubes de blobs coinciden, arde.
    float vBitsA = frac(VentanaV(yb) + sin((input.Coord.x * 2 + uTime) * 6.2831) * 0.01);
    float vBitsB = frac(VentanaV(yb) + sin((input.Coord.x * 0.5 + uTime * 2) * 6.2831) * 0.02);
    float4 bitsA = tex2D(texBits, float2(frac(uTime * 3 + input.Coord.x), vBitsA));
    float4 bitsB = tex2D(texBits, float2(frac(uTime * 5 + input.Coord.x), vBitsB));
    float4 chispa = bitsA * bitsB;
    chispa.rgb *= input.Color.rgb * 0.05 + 0.20;

    // La chispa solo vive donde la carne está VIVA (gate por brillo).
    float gateChispa = smoothstep(0.12, 0.30, brillo) * smoothstep(1.0, 0.62, input.Coord.x);
    chispa *= gateChispa;

    // ================================================================
    // v6.56.8 — EL HALO (EL DESENFOQUE PER-PIXEL): la falda geométrica
    // pow³ que muere EXACTAMENTE en el borde del polígono del strip,
    // texturada con la carne a su propio flujo — UNA sola muestra. LA
    // FRANJA DEL FILO: cerca del borde el tono del halo salta al ROJO de
    // las venas (borde²) — el filo del conjuro arde sin muestrear triple.
    // Nada de quads: el borde del halo es una curva por píxel.
    // v6.191: la geometría se mide sobre el CUERPO (yb) — el filo de la
    // v6.188, en el filo del cuerpo, con su ancho entero.
    // ================================================================
    float geo = saturate(1.0 - abs(yb - 0.5) * 2.0);
    float haloGeo = geo * geo * geo;
    float borde = 1.0 - envV;
    float4 haloTex = tex2D(texCarne, float2(frac(uTime * 1.3 + input.Coord.x * 0.7), VentanaV(yb)));
    // v6.192 (T5) — LA FALDA LEE EL CUERPO ESPEJADO: en el filo (yb=1) el
    // sampler LinearWrap ENVOLVERÍA a la coordenada 0 (el borde oscuro de
    // la textura — la otra mitad de la banda oscura). ybr REFLEJA: la falda
    // muestrea el interior del cuerpo espejado hacia fuera — continuo.
    float ybr = 1.0 - abs(abs(yb) - 1.0);
    float4 faldaTex = tex2D(texCarne, float2(frac(uTime * 1.3 + input.Coord.x * 0.7), VentanaV(ybr)));
    float3 haloTono = lerp(tonoBase, tonoVena, borde * borde * 0.7);
    float3 halo = haloTex.rgb * haloTono * caida * haloGeo * 1.1;

    // ================================================================
    // v6.191 — LA FALDA DE RESPLANDOR EXTERIOR (la letra de la v6.190: «en
    // sus bordes exteriores debe tener un resplandor» — ahora SIN costarle
    // ancho al cuerpo). g mide la distancia al centro en anchos de medio
    // cuerpo: 1 es el FILO del cuerpo, K el borde del strip.
    // v6.192 (T5) — PEGADA, CONTINUA Y LUMINOSA (la letra: «los bordes se
    // abren tanto que no estan sobre el rayo… es una banda oscura»).
    // LA CAUSA (medida, no supuesta — el sim del perfil transversal): con
    // K=2,4 y nace 1,0→1,12 la falda arrancaba DESPUÉS del filo y el filo
    // mismo quedaba a 0,000 de brillo — la franja apagada entre el cuerpo
    // y su resplandor: LA BANDA OSCURA. LA CURA (tres cirugías):
    //   · K 2,4 → 1,8: la falda vive al 44 % del medio ancho (pegada);
    //   · nace 0,78→1,02: la falda NACE CON LA PLUMA del cuerpo (donde la
    //     envolvente del cuerpo empieza a rendirse, yb=0.78) — se
    //     SOLAPAN: el brillo en el filo pasa de 0,000 a 0,78 (medido);
    //   · la caída ^¼ × 0,85: BRILLA junto al filo y se rinde suave.
    // ================================================================
    float g = abs(input.Coord.y - 0.5) * 2.0 * K;
    float nace = smoothstep(0.78, 1.02, g);
    float fueraRaw = saturate((g - 1.0) / (K - 1.0));
    float fuera = pow(fueraRaw, 0.25);
    float faldaGeo = nace * (1.0 - fuera) * (1.0 - fuera);
    float caidaFalda = smoothstep(0.42, 0.0, input.Coord.x - 0.12);
    float3 coronaTono = tonoVena * 1.35 + float3(0.18, 0.05, 0.10);
    float3 faldaExterior = faldaTex.rgb * coronaTono * caidaFalda * faldaGeo
                         * (0.72 + 0.28 * pulso) * 0.85;

    // LA COMPOSICIÓN: chispas + cuerpo + falda — el núcleo entero muere en
    // su envolvente; el halo (el filo de la v6.188) muere en el filo del
    // cuerpo y LA FALDA EXTERIOR vive de ahí hasta el borde del strip.
    float4 color = laser + falda + chispa;
    color.rgb = lerp(color.rgb, float3(1.0, 0.97, 1.0), nucleo * envV);
    color.rgb = color.rgb * envV + halo + faldaExterior;
    color.a = saturate(brillo * 0.6 + nucleo * 0.5);
    return color;
}

technique TecnicaHaz
{
    pass PaseHaz
    {
        PixelShader = compile ps_3_0 PixelShaderFunction();
        VertexShader = compile vs_3_0 VertexShaderFunction();
    }
}
