// ════════════════════════════════════════════════════════════════════
//  PostProcessShader.fx — v6.194 (T11) — LA MISMA CÁMARA PARA TODO EL MOD
//
//  LA IDEA (la que el dueño aceptó): «Un solo PostProcessStack — hoy cada
//  efecto abre/cierra lotes; un stack ordenado (bloom suave propio →
//  aberración → viñeta leve del interior) unificado daría coherencia de
//  "misma cámara" a todo el mod. Es la mejora visual con mejor relación
//  esfuerzo/impacto.»
//
//  UN SOLO PASE full-screen con TRES capas ordenadas (el orden es la
//  coherencia: lo suave primero, el filo después, el marco al final):
//    1. EL BLOOM SUAVE PROPIO: la pantalla baja a brillo puro (luma al
//       cuadrado, umbral suave) y se vuelve a componer con alfa bajo —
//       el resplandor de la casa (violeta) sin tocar los negros.
//    2. LA ABERRACIÓN CROMÁTICA: el canal R y el B se muestrean con un
//       pixel de desfase OPUESTO hacia/fuera del centro — el filo de
//       lente de la cámara del mundo interior (suave, 1,2 px máx).
//    3. LA VIÑETA DEL INTERIOR: el marco oscuro que respira en las
//       esquinas (el libro visto desde dentro — leve, nunca tapa).
// ════════════════════════════════════════════════════════════════════

sampler uPantalla : register(s0);

// el tamaño de la pantalla (para el muestreo de la aberración)
float2 uTamano;

// las intensidades (el sistema las anima: la viñeta late con el interior)
float uBloom;        // 0 apagado · ~0,35 la casa
float uAberracion;   // 0 apagada · ~1,2 px la casa
float uVineta;       // 0 sin marco · ~0,28 el interior
float uTinteR;       // el tinte del bloom (violeta de la casa)
float uTinteG;
float uTinteB;
float uTiempo;       // el reloj (la viñeta respira)

// ── LA LUMA (para el umbral del bloom) ──
static const float3 PESOS = float3(0.299, 0.587, 0.114);

float4 PSMismaCamara(float2 coords : TEXCOORD0) : COLOR0
{
    // ══ 2. LA ABERRACIÓN CROMÁTICA (primero en el pipeline de muestreo:
    //    cada canal se lee de SU sitio) ══
    float2 alCentro = coords - 0.5;
    // el desfase en UV por eje (px → fracción de CADA eje: isótropo —
    // v6.195: antes era un float único y el eje Y quedaba al radio de aspecto)
    float2 plano = uAberracion / uTamano;
    float r = tex2D(uPantalla, coords + alCentro * plano).r;
    float g = tex2D(uPantalla, coords).g;
    float b = tex2D(uPantalla, coords - alCentro * plano).b;
    float4 color = float4(r, g, b, 1.0);

    // ══ 1. EL BLOOM SUAVE PROPIO (el resplandor de la casa) ══
    if (uBloom > 0.001)
    {
        float luma = dot(color.rgb, PESOS);
        // el umbral suave: solo lo que BRILLA (por encima de 0,55) pasa
        float brillo = saturate((luma - 0.55) / 0.45);
        brillo = brillo * brillo;   // cuadrático: los medios no se lavan
        float3 tinteBloom = float3(uTinteR, uTinteG, uTinteB);
        // EL BLUR de la casa: cuatro muestras cruzadas anchas (el bloom
        // suave — no un glow de borde duro)
        float2 paso = 3.0 / uTamano;
        float3 acum = float3(0, 0, 0);
        acum += tex2D(uPantalla, coords + float2(paso.x, 0)).rgb;
        acum += tex2D(uPantalla, coords - float2(paso.x, 0)).rgb;
        acum += tex2D(uPantalla, coords + float2(0, paso.y)).rgb;
        acum += tex2D(uPantalla, coords - float2(0, paso.y)).rgb;
        acum *= 0.25;
        float lumaBlur = dot(acum, PESOS);
        float brilloBlur = saturate((lumaBlur - 0.55) / 0.45);
        brilloBlur = brilloBlur * brilloBlur;
        float3 aporte = (acum * brilloBlur) * tinteBloom * uBloom;
        color.rgb += aporte;
    }

    // ══ 3. LA VIÑETA DEL INTERIOR (el marco que respira) ══
    if (uVineta > 0.001)
    {
        float dist = length(alCentro) * 1.4142;   // 0 en el centro · 1 en la esquina
        // la respiración: el marco late MUY suave (±6 % en 7 s)
        float respira = 1.0 + 0.06 * sin(uTiempo * 0.9);
        float marco = smoothstep(0.55, 1.05, dist * respira);
        color.rgb *= 1.0 - marco * uVineta;
        // y el tinte violeta EN el marco (la luz que no llega a las
        // esquinas del libro se vuelve tinta)
        color.rgb += float3(0.05, 0.02, 0.09) * marco * uVineta;
    }

    return color;
}

technique MismaCamara
{
    pass P0
    {
        // v6.195: el perfil REAL del binario que vive en el .fxc (la cadena
        // de la casa compila ps_3_0 — los cuatro muestreos del bloom más
        // los tres de la aberración no caben en ps_2_0)
        PixelShader = compile ps_3_0 PSMismaCamara();
    }
}
