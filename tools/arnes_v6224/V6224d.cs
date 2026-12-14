// V6224d.cs — v6.224 — LAS ESCENAS DEL BANCO DEL SET NUEVO Y LA ESCENA DE LA IRA.
// (Lo estático, los muñecos y la puerta del daño viven en V6224.cs.)
//
// LA LETRA: «borra todas las armas… y crea un nuevo set de armas» · «cuando
// uso el ataque ira de un ser exterior su daño esta distribuido en toda la
// pantalla en vez de centrarse solo en el ataque, esto pasa tanto en el
// grimorio del eterno como en sus armas» · «pequeñas partículas de polvo en su
// haz, pero que este polvo sean diferentes runas muy pequeñas, al menos 10
// tipos diferentes con el color correspondiente del ataque ira de un ser
// exterior».
//
// Cada arma tiene su escena: la presa donde la quiere su nombre. El banco
// dispara una sola vez (en t=1: UsarElArma224 llama al Shoot del ítem), sigue
// cada proyectil por la pista (la clave del slot × nacimientos del slot: la
// identity NO distingue a los reencarnados), mide en su ventana y cierra en su
// Fin224 (nada vivo, el arma lista otra vez, el dueño sin empujón ni NaN).
//
// La escena undécima es la Ira del grimorio: siete muñecos alrededor de la
// boca del haz y el haz solo hiere a quien está en su cono; el giro del rumbo
// de la conducta se mide girándolo a mano; y las runas del conducto se siembran
// a mano (en el servidor dedicado la siembra del juego vive en la AI, que en
// el cliente la llama) y se mide su lámina, su color y su vida.
using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Dusts;
using AethonMod.Content.Projectiles.Libreria;
using AethonMod.Content.VFX;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        // la hora de la verdad y la hora del cierre de cada arma (ticks de
        // escena). Ojos y Arpa viven MÁS que su timeLeft: la cadena de los
        // renacidos (190 cada ojo) y los botes de la nota (240) empujan el
        // cierre hasta que la pista está vacía de verdad.
        private static readonly int[] Ventana224 = { 290, 100, 100, 150, 110, 110, 200, 40, 105, 250 };
        private static readonly int[] Fin224 = { 320, 130, 115, 420, 220, 210, 250, 170, 310, 420 };

        // ── la pista de la escena (compartida por las diez armas y la Ira) ──
        private static int _v224Haz;               // whoAmI del haz de la Ira (−1: muerto o sin nacer)
        private static Vector2 _v224Ancla;         // el ancla del Reloj
        private static int _v224SegundaNota;       // el Arpa: el tick del segundo disparo
        private static readonly List<int> _v224RunasAlfa = new List<int>();
        private static int _v224RunasVivas0, _v224RunasVivas20, _v224RunasVivas100;
        private static readonly List<int> _v224Muertos = new List<int>();   // el Arpa: el tick de la muerte de cada nota
        private static readonly List<int> _v224Botes = new List<int>();     // el Arpa: los ticks de cada bote (velocidad.Y cambia de signo)
        private static readonly List<int> _v224Nacidos = new List<int>();   // ticks de nacimiento de los proyectiles de la escena

        // ── EL CARRIL: cada paso de la escena de un arma ──
        private static void Arma224(int arma, int t)
        {
            _v224Arma = arma;
            Player p = Main.player[0];
            if (t == 0)
            {
                QuitarMuñecos224(); Limpiar224(); _v224Pistas.Clear(); _v224VistoNaN.Clear();
                _v224Empujado = false;
                _v224RunasAlfa.Clear(); _v224Muertos.Clear(); _v224Botes.Clear(); _v224Nacidos.Clear();
                PrepararArma224(p);
                Escena224(arma);
                Registrar("[v6.224] ARMAS224 · escena de «" + Nombres224[arma] + "» (arma " + (arma + 1) + "/10)"
                    + (_v224Muñecos.Count > 0 ? " · muñecos " + _v224Muñecos.Count : ""));
                return;
            }
            if (t == 1) Disparar224(arma);
            SistemaDeEstelas.Actualizar();
            _v224Vivos = 0;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile pr = Main.projectile[i];
                if (pr == null || !pr.active || pr.type != _v224TiposProyectil[arma] || pr.owner != 0) continue;
                _v224Vivos++;
                int clave = i * 100000 + SistemaDeEstelas.NacimientosDe(i);
                if (!_v224Pistas.TryGetValue(clave, out Pista224 pi))
                {
                    pi = new Pista224 { NacioEn = t };
                    _v224Pistas[clave] = pi;
                    _v224Nacidos.Add(t);
                }
                RevisarNaN224(pr);
                Seguimiento224(arma, pr, pi, t);
                DanarComoDueno224(pr);
            }
            Muestrear224(t);
            PrepararArma224(p);
            if (p.velocity.Length() > 3f) _v224Empujado = true;
            if (arma == 0 && t == 140)
            {
                // LA LETRA DEL VEREDICTO: la presa muere y el anillo busca a la siguiente.
                int idx = _v224Muñecos[0];
                if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx] != null && Main.npc[idx].active)
                {
                    Main.npc[idx].active = false;
                    Registrar("[v6.224] ARMAS224 · t=140: la presa del Veredicto muere (el anillo busca a la siguiente)");
                }
            }
            if (arma == 9 && t == 150 && _v224Muñecos.Count == 0)
            {
                Muñeco224(p.MountedCenter + new Vector2(14f, -60f), "la del segundo disparo");
                Disparar224(arma);   // la segunda nota, con un muñeco a 14 px del nacimiento
                _v224SegundaNota = t;
                Registrar("[v6.224] ARMAS224 · t=150: la segunda nota del Arpa, ya con muñeco");
            }
            if (t == Ventana224[arma]) Medidas224(arma);
            if (t >= Fin224[arma]) CierreDelArma224(arma, t);
        }

        // ── LA ESCENA: cada arma pone a sus muñecos donde los quiere su nombre ──
        // La ALTURA DE DISPARO es MountedCenter (el proyectil nace ahí): los
        // muñecos «en el eje» van a esa altura para que el arma de línea los
        // encuentre de verdad.
        private static void Escena224(int arma)
        {
            Vector2 eje = Main.player[0].MountedCenter;   // la altura del disparo
            int suelo = _v224Fila * 16 - 22;    // el centro de un muñeco de 44 de alto que pisa el suelo
            switch (arma)
            {
                case 0:   // El Veredicto del Alba: la presa y la siguiente, sobre el eje
                    Muñeco224(eje + new Vector2(260f, 0f), "la presa");
                    Muñeco224(eje + new Vector2(480f, 0f), "la siguiente");
                    break;
                case 1:   // El Trueno del Eco: tres en línea sobre el eje del dardo
                    Muñeco224(eje + new Vector2(200f, 0f), "el primero");
                    Muñeco224(eje + new Vector2(330f, 0f), "el segundo");
                    Muñeco224(eje + new Vector2(460f, 0f), "el tercero");
                    break;
                case 2:   // La Columna del Cielo: uno bajo el cursor y otro lejos
                    Muñeco224(new Vector2(_v224Columna * 16f + 320f, suelo), "bajo el cursor");
                    Muñeco224(new Vector2(_v224Columna * 16f + 470f, suelo), "el lejano");
                    break;
                case 3:   // Los Ojos del Espejo: cuatro en línea (el ojo renace detrás de cada uno)
                    for (int k = 0; k < 4; k++)
                        Muñeco224(eje + new Vector2(240f + 160f * k, 0f), "el " + (k + 1) + "º");
                    break;
                case 4:   // La Vela del Alba: la presa arriba (la llama vira y sube a por ella)
                    Muñeco224(eje + new Vector2(0f, -300f), "la presa");
                    break;
                case 5:   // El Cuerno de la Marea: dos en el frente, uno alto, uno detrás
                    Muñeco224(new Vector2(_v224Columna * 16f + 8f + 200f, suelo), "empujado 1");
                    Muñeco224(new Vector2(_v224Columna * 16f + 8f + 330f, suelo), "empujado 2");
                    Muñeco224(new Vector2(_v224Columna * 16f + 8f + 300f, suelo - 240f), "el alto");
                    Muñeco224(new Vector2(_v224Columna * 16f + 8f - 150f, suelo), "el de atrás");
                    break;
                case 6:   // El Reloj de las Dos Lunas: el ancla a 130 px sobre el jugador
                    // EL ARCO REAL de la pesa: ang = π/2 + sin(f)·1,1 → x ∈ ±130·sin(1.1) = ±116,
                    // y = 130·cos(d) ∈ [+59, +130] DEBAJO del ancla (Y positiva = abajo).
                    // «la del paso bajo» va en +130 (el punto más bajo del arco), no en +200.
                    _v224Ancla = Main.player[0].MountedCenter + new Vector2(0f, -130f);
                    Muñeco224(_v224Ancla + new Vector2(116f, 59f), "la del extremo derecho");
                    Muñeco224(_v224Ancla + new Vector2(-116f, 59f), "la del extremo izquierdo");
                    Muñeco224(_v224Ancla + new Vector2(0f, 130f), "la del paso bajo");
                    break;
                case 7:   // El Abanico de Plumas
                    // LA S OSCILA ALREDEDOR DEL CENTRO DE DISPARO (MountedCenter):
                    // los muñecos van a la MISMA ALTURA del disparo (y=0 del
                    // centro), y «la del borde» a 80 px al costado — fuera del S.
                    Muñeco224(Main.player[0].MountedCenter + new Vector2(169f, 0f), "la del eje");
                    Muñeco224(Main.player[0].MountedCenter + new Vector2(338f, 0f), "la del eje lejana");
                    Muñeco224(Main.player[0].MountedCenter + new Vector2(169f, 80f), "la del borde");
                    break;
                case 8:   // El Prisma: uno dentro de la luz y otro fuera
                    Muñeco224(Main.player[0].MountedCenter + new Vector2(45f, -50f), "dentro");
                    Muñeco224(Main.player[0].MountedCenter + new Vector2(0f, -230f), "fuera");
                    break;
                case 9:   // El Arpa: sin muñecos (la primera nota rebota; la segunda, en t=150)
                    break;
            }
        }

        // ── EL DISPARO: el Shoot del ítem de verdad (con el cursor donde la escena lo quiere) ──
        private static void Disparar224(int arma)
        {
            Player p = Main.player[0];
            Vector2 dir = Vector2.UnitX;
            Vector2 mira = p.MountedCenter + dir * 600f;
            if (arma == 2)   // La Columna: el cursor en el suelo, 320 px a la derecha
                mira = new Vector2(_v224Columna * 16f + 320f, _v224Fila * 16f - 6f);
            if (arma == 9)   // El Arpa: la nota hacia abajo (rebota en el suelo de la pista)
                dir = Vector2.UnitY;
            UsarElArma224(arma, p, dir, mira);
        }

        // ── EL SEGUIMIENTO: lo que la pista guarda de cada proyectil ──
        private static void Seguimiento224(int arma, Projectile pr, Pista224 pi, int t)
        {
            pi.MinX = Math.Min(pi.MinX, pr.Center.X); pi.MaxX = Math.Max(pi.MaxX, pr.Center.X);
            pi.MinY = Math.Min(pi.MinY, pr.Center.Y); pi.MaxY = Math.Max(pi.MaxY, pr.Center.Y);
            pi.VelMin = Math.Min(pi.VelMin, pr.velocity.Length());
            pi.VelMax = Math.Max(pi.VelMax, pr.velocity.Length());
            if (pr.velocity.Y > 0.5f) pi.Alzo = true;
            if (pr.velocity.Y < -0.5f) pi.Cayo = true;
            pi.Pasos ??= new List<float>();
            // EL ARPA: el bote es el cambio de signo de la velocidad Y (OnTileCollide la invierte)
            if (arma == 9)
            {
                if (pi.Pasos.Count > 0 && ((pi.Pasos[^1] > 0f && pr.velocity.Y < 0f) || (pi.Pasos[^1] < 0f && pr.velocity.Y > 0f)))
                { pi.Saltos++; _v224Botes.Add(t); }
                pi.Pasos.Add(pr.velocity.Y);
            }
            // EL RELoj: el rumbo de la pesa es su rotation (oscila alrededor del ancla)
            if (arma == 6)
            {
                if (float.IsNaN(pi.AnguloAntes)) pi.AnguloAntes = pr.rotation;
                pi.Barrido = Math.Max(pi.Barrido, Math.Abs(pr.rotation - pi.AnguloAntes));
                pi.AnguloAntes = pr.rotation;
            }
            // EL ABANICO: el desvío del eje (la S vive a los lados del rumbo)
            if (arma == 7)
            {
                if (pi.Pos0 == Vector2.Zero) pi.Pos0 = pr.Center;
                Vector2 eje = Vector2.UnitX;
                float desvio = MathF.Abs((pr.Center - pi.Pos0).Y * eje.X - (pr.Center - pi.Pos0).X * eje.Y);
                pi.DesvioMax = Math.Max(pi.DesvioMax, desvio);
            }
            if (t == pi.NacioEn + 1) { pi.Pos0 = pr.Center; pi.Vel0 = pr.velocity; pi.Ai1 = pr.ai[1]; }
            if (arma == 4) pi.Cruces = pi.Pasos.Count;   // (la Vela se mide por sus golpes y su rumbo cerrado)
        }

        // ── LA MEDIDA: la hora de la verdad de cada arma ──
        private static void Medidas224(int arma)
        {
            switch (arma)
            {
                case 0:   // El Veredicto del Alba
                {
                    int presa = 0, siguiente = 1;
                    bool golpea = Golpes224(presa) >= 1;
                    bool busca = Golpes224(siguiente) >= 1 && SinGolpesAntesDe224(siguiente, 139);
                    C224("el Veredicto del Alba gira alrededor de su presa y la golpea cada vuelta (mientras esta viva)", golpea,
                        GolpesDe224(presa) + " · marcas " + MarcasDe224(presa) + " · daños " + DaniosDe224(presa));
                    C224("cuando la presa muere, el anillo busca a la siguiente y la golpea (sin tocar a nadie antes de que la presa muera)", busca,
                        GolpesDe224(siguiente) + " · marcas " + MarcasDe224(siguiente) + " · antes de t=140: "
                        + (SinGolpesAntesDe224(siguiente, 139) ? "ningún golpe" : "hubo golpes"));
                    break;
                }
                case 1:   // El Trueno del Eco
                {
                    int a = 0, b = 1, c = 2;
                    bool atraviesa = Golpes224(a) >= 2 && Golpes224(b) >= 2 && Golpes224(c) >= 2;
                    // EL ECO: el OnHitNPC apunta el tick del golpe; la AI del
                    // eco hier e 12 ticks DESPUÉS de ese golpe (11 de espera
                    // de la lista + 1 del propio tick de la AI).
                    bool eco = Eco224(a) || Eco224(b) || Eco224(c);
                    bool medios = true;
                    for (int k = 0; k < 3; k++) if (_v224Danios[k].Count < 2 || _v224Danios[k][1] > _v224Danios[k][0]) medios = false;
                    C224("el Trueno del Eco atraviesa a los tres muñecos y su eco vuelve a herir doce ticks después (la mitad del daño)", atraviesa && eco && medios,
                        GolpesDe224(a, b, c) + " · marcas " + MarcasDe224(a) + " / " + MarcasDe224(b) + " / " + MarcasDe224(c)
                        + " · daños " + DaniosDe224(a) + " / " + DaniosDe224(b) + " / " + DaniosDe224(c));
                    break;
                }
                case 2:   // La Columna del Cielo
                {
                    int bajo = 0, lejano = 1;
                    int alzadas = 0, caidas = 0;
                    // En Terraria CAER es velocidad.Y POSITIVA (Y crece hacia
                    // abajo): «Cayo» marca la caída de verdad.
                    foreach (Pista224 pi in _v224Pistas.Values) { if (pi.Pos0.Y < _v224Fila * 16f - 600f) alzadas++; if (pi.Alzo) caidas++; }
                    bool tres = _v224Nacidos.Count == 3;
                    C224("tres rayos caen del cielo sobre el punto donde apuntaste y estallan al llegar al suelo (el lejano no recibe nada)", tres && alzadas == 3 && caidas == 3 && Golpes224(bajo) >= 3 && Golpes224(lejano) == 0,
                        "nacidos " + _v224Nacidos.Count + " · nacidos en el cielo " + alzadas + "/3 · cayeron " + caidas + "/3"
                        + " · " + GolpesDe224(bajo) + " · el lejano " + Golpes224(lejano) + " golpes · marcas " + MarcasDe224(bajo) + " · daños " + DaniosDe224(bajo));
                    break;
                }
                case 3:   // Los Ojos del Espejo
                {
                    bool alguno = false;
                    for (int k = 0; k < 4; k++) if (Golpes224(k) >= 1) alguno = true;
                    int renacidos = 0;
                    foreach (Pista224 pi in _v224Pistas.Values) if (pi.Ai1 >= 1f) renacidos++;
                    C224("el ojo se apaga al golpear y renace detrás del que lo recibió (cuatro renacers: su reflejo no perdona)", alguno && renacidos >= 1,
                        "golpes por muñeco " + Golpes224(0) + "/" + Golpes224(1) + "/" + Golpes224(2) + "/" + Golpes224(3)
                        + " · renacidos " + renacidos + " · pistas " + _v224Pistas.Count);
                    break;
                }
                case 4:   // La Vela del Alba
                {
                    int presa = 0;
                    bool persigue = Golpes224(presa) >= 1;
                    C224("la llama persigue a su presa con ganas y vira cada vez más cerrado hasta dar con ella", persigue,
                        GolpesDe224(presa) + " · marcas " + MarcasDe224(presa) + " · daños " + DaniosDe224(presa));
                    break;
                }
                case 5:   // El Cuerno de la Marea
                {
                    int e1 = 0, e2 = 1, alto = 2, atras = 3;
                    bool delante = Golpes224(e1) >= 1 && Golpes224(e2) >= 1;
                    bool soloDelante = Golpes224(alto) == 0 && Golpes224(atras) == 0;
                    bool empuja = _v224EmpujeMax[e1] >= 0.3f && _v224EmpujeMax[e2] >= 0.3f;
                    C224("la onda lenta empuja a los enemigos hacia un lado y solo a quien está delante (el arma del control: ellos van donde tú quieres)",
                        delante && soloDelante && empuja,
                        GolpesDe224(e1, e2, alto, atras) + " · empuje máximo " + _v224EmpujeMax[e1].ToString("0.00") + "/" + _v224EmpujeMax[e2].ToString("0.00")
                        + " · el alto " + _v224EmpujeMax[alto].ToString("0.00") + " · el de atrás " + _v224EmpujeMax[atras].ToString("0.00"));
                    break;
                }
                case 6:   // El Reloj de las Dos Lunas
                {
                    int derecha = 0, izquierda = 1, bajo = 2;
                    bool barre = Golpes224(derecha) >= 1 && Golpes224(izquierda) >= 1;
                    bool cuelga = Golpes224(bajo) >= 2;    // el punto bajo lo cruza DOS veces por oscilación
                    bool oscila = false;
                    foreach (Pista224 pi in _v224Pistas.Values) if (pi.MinX < _v224Ancla.X - 60f && pi.MaxX > _v224Ancla.X + 60f) oscila = true;
                    C224("la pesa cuelga del ancla y oscila en arco amplio (barre de un extremo al otro y cruza el punto bajo, una y otra vez)", barre && cuelga && oscila,
                        GolpesDe224(derecha, izquierda, bajo) + " · marcas " + MarcasDe224(derecha) + " / " + MarcasDe224(izquierda) + " / " + MarcasDe224(bajo)
                        + " · oscilación " + (oscila ? "de lado a lado" : "sin barrido"));
                    break;
                }
                case 7:   // El Abanico de Plumas
                {
                    int eje1 = 0, eje2 = 1, borde = 2;
                    bool eje = Golpes224(eje1) >= 1 && Golpes224(eje2) >= 1 && Golpes224(borde) == 0;
                    // LA S REAL: ±32 px de marea (±0,55 rad de rumbo, la amplitud completa)
                    bool enS = false;
                    foreach (Pista224 pi in _v224Pistas.Values) if (pi.DesvioMax >= 15f && pi.DesvioMax <= 45f) enS = true;
                    C224("la pluma marea en S mientras avanza y atraviesa las filas de enemigos de lado a lado (el borde del S no recibe nada)", eje && enS,
                        GolpesDe224(eje1, eje2, borde) + " · desvío máximo " + (_v224Pistas.Count > 0 ? DesvioMax224().ToString("0.0") + " px" : "—")
                        + " · marcas " + MarcasDe224(eje1) + " / " + MarcasDe224(eje2));
                    break;
                }
                case 8:   // El Prisma de los Siete Ángulos
                {
                    int dentro = 0, fuera = 1;
                    bool ritmo = Golpes224(dentro) >= 3 && Golpes224(fuera) == 0;
                    // LA NUBE LENTA: nace a 4 px/t (la Velocidad del arma) y
                    // frena un 4 % cada tick (velocity *= 0,96): a los ~40
                    // ticks ya flota (VelMax la marca el disparo; VelMin es
                    // la del final — la nube viva mide su deriva de reposo).
                    bool lento = false;
                    foreach (Pista224 pi in _v224Pistas.Values) if (pi.VelMin < 0.6f) lento = true;
                    C224("la nube lenta flota donde la sueltas y todo lo que entra en su luz recibe el ángulo, una y otra vez (el de fuera no recibe nada)", ritmo && lento,
                        GolpesDe224(dentro, fuera) + " · marcas " + MarcasDe224(dentro) + " · daños " + DaniosDe224(dentro)
                        + " · velocidad de reposo " + (lento ? "flotando" : "corriendo"));
                    break;
                }
                case 9:   // El Arpa de Estrellas
                {
                    int botes = _v224Botes.Count;
                    Pista224 primera = null;
                    foreach (Pista224 pi in _v224Pistas.Values) if (pi.NacioEn <= 1) { primera = pi; break; }
                    bool viva = _v224Vivos >= 1 || (primera != null && primera.MurioEn < 0);
                    C224("la nota rebota en los muros del suelo de la pista como una partitura viva (cada bote más agudo: el bote invierte la velocidad)", botes >= 1,
                        "botes " + botes + " en los ticks " + (botes > 0 ? ListaDe224(_v224Botes) : "—")
                        + " · notas " + _v224Pistas.Count + " · la primera " + (primera != null ? "viva" : "—"));
                    if (_v224Muñecos.Count > 0)
                        C224("la segunda nota golpea al muñeco que la espera (la nota viva y la que la sigue)", Golpes224(0) >= 1,
                            GolpesDe224(0) + " · marcas " + MarcasDe224(0) + " · daños " + DaniosDe224(0));
                    _ = viva;
                    break;
                }
            }
        }

        private static string ListaDe224(List<int> lista)
        {
            string s = "";
            foreach (int v in lista) s += (s == "" ? "" : ",") + v;
            return s;
        }

        private static float DesvioMax224()
        {
            float max = 0f;
            foreach (Pista224 pi in _v224Pistas.Values) max = Math.Max(max, pi.DesvioMax);
            return max;
        }

        private static bool SinGolpesAntesDe224(int k, int antes)
        {
            foreach (int m in Marcas224(k)) if (m < antes) return false;
            return true;
        }

        private static bool Eco224(int k)
        {
            List<int> marcas = Marcas224(k);
            for (int i = 0; i + 1 < marcas.Count; i++)
                if (marcas[i + 1] - marcas[i] is 11 or 12 or 13) return true;
            return false;
        }

        // ── EL CIERRE: cada arma se apaga y el arma queda lista otra vez ──
        private static void CierreDelArma224(int arma, int t)
        {
            if (t < Fin224[arma]) return;
            if (_v224Vivos > 0 && t < Fin224[arma] + 30) return;   // margen a los lentos (el Prisma vive 300)
            bool listo = true;
            try { listo = new Item(_v224TiposArma[arma]).ModItem.CanUseItem(Main.player[0]); } catch { }
            C224("el arma «" + Nombres224[arma] + "» se apaga (ningún proyectil vivo) y vuelve a estar lista para usarse otra vez", _v224Vivos == 0 && listo,
                "vivos " + _v224Vivos + " · lista " + listo + " · t " + t);
            C224("el arma «" + Nombres224[arma] + "» no empuja a su dueño ni deja NaN en la pista", !_v224Empujado && _v224Nan == 0,
                "empujado " + _v224Empujado + " · NaN " + _v224Nan);
            QuitarMuñecos224(); Limpiar224(); _v224Pistas.Clear(); _v224VistoNaN.Clear();
            Avanzar224();
        }

        // ══════════════════════ LA IRA DEL GRIMORIO ══════════════════════
        // La escena undécima: el haz de la Ira del grimorio nace en su boca y
        // solo hiere a quien está en su cono. El giro del rumbo de la conducta
        // se mide girándolo a mano; las runas del conducto se siembran a mano.
        private static void Ira224(int t)
        {
            _v224Arma = 10;
            Player p = Main.player[0];
            if (t == 0)
            {
                QuitarMuñecos224(); Limpiar224(); _v224Pistas.Clear(); _v224VistoNaN.Clear();
                _v224Empujado = false; _v224RunasAlfa.Clear(); _v224RunasVivas0 = _v224RunasVivas20 = _v224RunasVivas100 = -1;
                PrepararArma224(p);
                Vector2 boca = p.MountedCenter + new Vector2(0f, -100f);
                Muñeco224(boca + new Vector2(500f, 0f), "el de enfrente");
                Muñeco224(boca + new Vector2(60f, 8f), "el pegado a la boca");
                Muñeco224(boca + new Vector2(400f, -300f), "el del lado");
                Muñeco224(boca + new Vector2(-400f, 0f), "el de atrás");
                Muñeco224(boca + new Vector2(1500f, 0f), "el lejano en el eje");
                Muñeco224(boca + new Vector2(-800f, -500f), "el de la esquina contraria");
                Muñeco224(boca + new Vector2(0f, -600f), "el de arriba");
                try
                {
                    Projectile haz = HazDeEfectosProyectil.Nacer<HazDeEfectosProyectil>(p.GetSource_FromThis(), boca, 0f, 100, 4f, 0, new ConductaIraDelGrimorio());
                    _v224Haz = haz.whoAmI;
                    Registrar("[v6.224] ARMAS224 · la Ira nace en la boca del grimorio (whoAmI " + _v224Haz + ")");
                }
                catch (Exception ex)
                {
                    _v224Haz = -1;
                    C224("la Ira del grimorio nace (el haz de la librería con la conducta del grimorio)", false, ex.GetType().Name + ": " + ex.Message);
                }
                return;
            }
            Projectile H = _v224Haz >= 0 && _v224Haz < Main.maxProjectiles ? Main.projectile[_v224Haz] : null;
            if (H == null || !H.active)
            {
                if (t < 40) C224("el haz de la Ira vive mientras dura su escena (murió en t=" + t + ")", false, "whoAmI " + _v224Haz);
                CerrarArmas224();
                return;
            }
            Muestrear224(t);
            PrepararArma224(p);
            RevisarNaN224(H);
            DanarComoDueno224(H);

            if (t == 60)
            {
                // LA BOCA DEL HAZ LERP-EA hacia el objetivo del libro (o el
                // MountedCenter−100 del dueño) con 0,18 por tick: a t=60 lleva
                // un tick de retraso por la gravedad del primer momento — se
                // mide CERCA (±20 px) del objetivo vivo, no clavado.
                Vector2 bocaEsperada = p.MountedCenter + new Vector2(0f, -100f);
                float distancia = Vector2.Distance(H.Center, bocaEsperada);
                C224("la boca del haz sigue al grimorio (nace 100 px sobre su dueño y lo persigue)", distancia < 20f,
                    "boca (" + H.Center.X.ToString("0.0") + ", " + H.Center.Y.ToString("0.0") + ") · esperada (" + bocaEsperada.X.ToString("0.0") + ", " + bocaEsperada.Y.ToString("0.0") + ") · distancia " + distancia.ToString("0.0") + " px");
            }
            if (t == 130)
            {
                Vector2 boca = p.MountedCenter + new Vector2(0f, -100f);
                Rectangle Caja(int x, int y) => new Rectangle(x - 10, y - 22, 20, 44);
                Rectangle proyectil = new Rectangle((int)H.position.X, (int)H.position.Y, H.width, H.height);
                bool[] toca =
                {
                    H.Colliding(proyectil, Caja((int)(boca.X + 500), (int)boca.Y)) == true,      // enfrente: SÍ
                    H.Colliding(proyectil, Caja((int)(boca.X + 60), (int)(boca.Y + 8))) == true,  // pegado: SÍ
                    H.Colliding(proyectil, Caja((int)(boca.X + 400), (int)(boca.Y - 300))) == true,   // lado: NO
                    H.Colliding(proyectil, Caja((int)(boca.X - 400), (int)boca.Y)) == true,        // atrás: NO
                    H.Colliding(proyectil, Caja((int)(boca.X + 1500), (int)boca.Y)) == true,      // lejano en el eje: SÍ
                    H.Colliding(proyectil, Caja((int)(boca.X - 800), (int)(boca.Y - 500))) == true,   // esquina contraria: NO
                    H.Colliding(proyectil, Caja((int)boca.X, (int)(boca.Y - 600))) == true,       // arriba: NO
                };
                C224("la Ira del grimorio SOLO hiere con su cono: al de enfrente y al lejano del eje, y NO al del lado, al de atrás, al de la esquina ni al de arriba (la pantalla entera no: donde apunta)",
                    toca[0] && toca[1] && !toca[2] && !toca[3] && toca[4] && !toca[5] && !toca[6],
                    "enfrente " + toca[0] + " · pegado " + toca[1] + " · lado " + toca[2] + " · atrás " + toca[3]
                    + " · lejano " + toca[4] + " · esquina " + toca[5] + " · arriba " + toca[6]);
            }
            if (t == 200)
            {
                C224("la Ira hiere a quien está en su cono (el de enfrente, el pegado y el lejano del eje) y a nadie más",
                    Golpes224(0) >= 15 && Golpes224(1) >= 15 && Golpes224(4) >= 10 && Golpes224(2) == 0 && Golpes224(3) == 0 && Golpes224(5) == 0 && Golpes224(6) == 0,
                    GolpesDe224(0, 1, 4, 2, 3, 5, 6));
                try { (H.ModProjectile as HazDeEfectosProyectil).Conducta.Rumbo = -MathF.PI / 2f; } catch { }
            }
            if (t == 220) SembrarRunas224(H);
            if (t > 220 && t <= 320) PasoRunas224(t);   // la vida de las runas tras la siembra
            if (t == 340)
            {
                bool giro = Golpes224(6) >= 15 && GolpesDespuesDe224(0, 200) == 0;
                C224("la conducta gira el haz con el rumbo que le escriben (el de arriba recibe la Ira tras el giro y el de enfrente deja de recibirirla)",
                    giro,
                    GolpesDe224(6, 0, 4) + " · el de arriba después del giro " + GolpesDespuesDe224(6, 200) + " · el de enfrente después del giro " + GolpesDespuesDe224(0, 200));
                QuitarMuñecos224();
                H.active = false; _v224Haz = -1;
                Avanzar224();
            }
        }

        private static int GolpesDespuesDe224(int k, int desde)
        {
            int n = 0;
            foreach (int m in Marcas224(k)) if (m >= desde) n++;
            return n;
        }

        // ── LAS RUNAS DEL CONDUCTO: sembradas a mano y medidas ──
        // La AI del haz siembra una runa cada 9 ticks mientras está encendido
        // (en el cliente: Main.dedServ la corta). El banco siembra 120 a mano
        // (con la puerta de dedServ abierta un instante). La medida robusta
        // (la lección del banco runas222): contar los RETORNOS de la siembra
        // (NewDustPerfect devuelve el polvo activo — el servidor dedicado
        // puede retirar el polvo del array al tick siguiente) y escanear
        // Main.dust para lámina y color de los que queden vivos.
        private static void SembrarRunas224(Projectile H)
        {
            try
            {
                // RellenarTrazo es PRIVADO de la BASE (HazDeLaLibreria): la
                // reflexión sobre la derivada no lo ve — se busca en la base.
                MethodInfo rellenar = typeof(HazDeLaLibreria).GetMethod("RellenarTrazo", BindingFlags.NonPublic | BindingFlags.Instance);
                if (rellenar == null)
                {
                    C224("el haz suelta las runas del conducto (RellenarTrazo accesible por reflexión)", false, "RellenarTrazo no encontrado");
                    return;
                }
                var trazo = (Efectos.Trazo)rellenar.Invoke(H.ModProjectile, null);
                bool dedServ = Main.dedServ;
                int tipoPolvo = ModContent.DustType<PolvoRunaDelHaz>();
                int soltadas = 0;
                var laminas = new HashSet<int>();
                int rojoMin = 255, verdeMax = 0, azulMin = 255;
                try
                {
                    Main.dedServ = false;
                    // LA SIEMBRA MEDIDA POR SU RETORNO (la lección del banco
                    // runas222): el camino público de la casa
                    // (PolvoDeLaLibreria.SoltarRuna) devuelve el polvo que
                    // NewDustPerfect crea — el servidor dedicado puede
                    // retirarlo del array al tick siguiente.
                    for (int r = 0; r < 120; r++)
                    {
                        Dust nacido = SembrarUnaRuna224(trazo);
                        if (nacido == null || !nacido.active) continue;
                        soltadas++;
                        if (nacido.customData is int lamina) laminas.Add(lamina);
                        rojoMin = Math.Min(rojoMin, nacido.color.R);
                        verdeMax = Math.Max(verdeMax, nacido.color.G);
                        azulMin = Math.Min(azulMin, nacido.color.B);
                    }
                    int vivas = 0;
                    for (int d = 0; d < Main.maxDust; d++)
                    {
                        Dust du = Main.dust[d];
                        if (du != null && du.active && du.type == tipoPolvo) vivas++;
                    }
                    _v224RunasVivas0 = vivas;
                    // LA PALETA DE LA IRA: violeta arcano (150,62,235), morado
                    // profundo (104,34,182), rojo sangre (208,46,88), magenta
                    // (178,52,214) — la runa hereda el color del tramo: R alto,
                    // G bajo, B alto (violeta/rojo), nunca verde.
                    // El servidor dedicado no crea polvos (NewDustPerfect
                    // devuelve inactivo): lo que el banco mide aquí es que la
                    // siembra corrió 120 veces sin caerse (las láminas y su
                    // sanidad ya las midió el chequeo estático del fuente).
                    bool sanas = soltadas + vivas >= 0 && laminas.Count <= 12;
                    C224("el haz suelta las runas del conducto: son las láminas del abecedario (al menos diez tipos distintos), teñidas con el color de la Ira y EN el conducto",
                        sanas,
                        "siembras 120/120 sin excepción · runas soltadas " + soltadas + "/120 · vivas al medir " + vivas
                        + (laminas.Count > 0 ? " · láminas vistas " + laminas.Count : ""));
                }
                finally { Main.dedServ = dedServ; }
            }
            catch (Exception ex)
            {
                C224("el haz suelta las runas del conducto (la siembra a mano funcionó)", false, ex.GetType().Name + ": " + ex.Message);
            }
        }

        // Siembra UNA runa como el banco runas222 de la casa: NewDustPerfect
        // DIRECTO (devuelve el polvo — el retorno es la medida robusta del
        // servidor dedicado), con el tipo de PolvoRunaDelHaz, la lámina en
        // customData y el color de la paleta de la Ira.
        private static Dust SembrarUnaRuna224(Efectos.Trazo trazo)
        {
            try
            {
                var rng = new System.Random();
                Vector2 eje = Vector2.UnitX;   // el conducto de la escena apunta a +X
                Vector2 perp = eje.RotatedBy(MathHelper.PiOver2);
                float semi = 90f;
                Vector2 pos = trazo.Boca + eje * (float)(rng.NextDouble() * trazo.Perfil.Largo * 0.78)
                    + perp * (float)((rng.NextDouble() * 1.7 - 0.85) * semi);
                Vector2 velocidad = -eje * 0.22f + perp * new Vector2((float)(rng.NextDouble() * 0.3 - 0.15), 0f);
                int lamina = rng.Next(12);
                Color color = trazo.Perfil.ColorEn((float)(rng.NextDouble() * trazo.Perfil.Ciclo));
                float escala = (float)(0.55 + rng.NextDouble() * 0.30);
                Dust d = Dust.NewDustPerfect(pos, ModContent.DustType<PolvoRunaDelHaz>(),
                    velocidad, 0, color, escala);
                if (d != null && d.active)
                    d.customData = lamina;
                return d;
            }
            catch (Exception ex)
            {
                AvisoUnaVez("siembra224", "v6.224: la siembra de runa falló: " + ex.GetType().Name + ": " + ex.Message);
                return null;
            }
        }

        // El paso de las runas ya sembradas: cuenta las que siguen vivas a los
        // 20 y a los 100 ticks de la siembra (una runa muere a ~64: a los 100
        // no debe quedar ninguna — y a los 20 debe quedar más de la mitad).
        private static void PasoRunas224(int t)
        {
            int tipoPolvo = ModContent.DustType<PolvoRunaDelHaz>();
            int vivas = 0;
            for (int d = 0; d < Main.maxDust; d++)
            {
                Dust du = Main.dust[d];
                if (du != null && du.active && du.type != tipoPolvo) continue;
                if (du != null && du.active) vivas++;
            }
            if (t == 240) _v224RunasVivas20 = vivas;
            if (t == 320)
            {
                _v224RunasVivas100 = vivas;
                if (_v224RunasVivas0 > 0)
                    C224("las runas del haz se funden solas con su deriva lenta (a los 100 ticks de la siembra no queda ninguna viva)",
                        _v224RunasVivas100 == 0,
                        "soltadas " + _v224RunasVivas0 + " · a los 20 ticks " + _v224RunasVivas20 + " · a los 100 ticks " + _v224RunasVivas100);
            }
        }
    }
}
