// AethonArnes/V6217.cs — LOS BANCOS DE LA v6.217 (solo sandbox; NUNCA se publica).
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.NPCs;
using AethonMod.Content.Projectiles.Jefes;
using AethonMod.Content.VFX;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private const string S217 = "SONDA de la v6.217";
        private static int _desmontarEn = int.MaxValue;
        private static bool _rc2Listo, _rc2En20, _rc2Cerrado, _vacioCerrado, _mbCerrado;
        private static int _rc2Total, _rc2PendienteAntes, _acDesde, _acFirmada, _acPendiente, _acNacidos, _acPaso, _rc2Bien, _rc2Dobles, _rc2SinDisparo, _rc2Ultimo = -100000, _rc2Separacion = int.MaxValue;
        private static readonly List<string> _rc2Acts = new(), _rc2Ojos = new(), _rc2Notas = new();
        private static readonly Dictionary<int, int> _rc2PorOjo = new();
        private static int _acCumplidos, _acSuprimidos;
        private static int _relojMin = int.MaxValue, _relojMax, _relojLeido, _relojControl = -1, _relojRegenHasta = -1, _relojVisto, _desmonteVisto, _anillosVisto, _dash217, _dash217Visto;
        private static int _mbXMal, _mbTele, _mbGanchoError;
        private static float _mbY, _mbXAntes, _mbIzq, _mbDer, _mbCru;
        private static int[] _vacioIdx = new int[5];
        private static Vector2[] _vacioPos = new Vector2[5];
        private static int[] _vacioVida = new int[5];
        private static bool[] _vacioInmune = new bool[5], _vacioDirecta = new bool[5], _vacioRed = new bool[5];
        private static int[] _vacioMarcado = new int[5], _vacioVivos = new int[5];
        private static int _vacioTicks, _vacioAnclaTicks, _vacioRecorridos, _vacioTestigoArde, _vacioTestigoRegen, _vacioTestigoVidaMin = int.MaxValue, _vacioError;
        private static string _vacioErrorTexto = "";
        private static float[] _ojoAngAntes;
        private static int _ojoTicks, _ojoN;
        private static float _ojoHuecoSuma, _ojoHuecoMax, _ojoRadio, _ojoRot, _ojoRadioMedio;
        private static float _ojoRelojInicio, _ojoRelojFin;

        public static void ReiniciarV6217()
        {
            _desmontarEn = int.MaxValue;
            _rc2Listo = _rc2En20 = _rc2Cerrado = _vacioCerrado = _mbCerrado = false;
            _rc2Total = _rc2PendienteAntes = _acDesde = _acFirmada = _acPendiente = _acNacidos = _acPaso = _rc2Bien = _rc2Dobles = _rc2SinDisparo = 0;
            _rc2Ultimo = -100000; _rc2Separacion = int.MaxValue; _acCumplidos = _acSuprimidos = 0;
            _rc2Acts.Clear(); _rc2Ojos.Clear(); _rc2Notas.Clear(); _rc2PorOjo.Clear();
            _relojMin = int.MaxValue; _relojMax = _relojLeido = _relojVisto = _desmonteVisto = _anillosVisto = _dash217 = _dash217Visto = 0;
            _relojControl = _relojRegenHasta = -1;
            _mbXMal = _mbTele = _mbGanchoError = 0; _mbIzq = _mbDer = _mbCru = 0f;
            _vacioTicks = _vacioAnclaTicks = _vacioRecorridos = _vacioTestigoArde = _vacioTestigoRegen = _vacioError = 0;
            _vacioTestigoVidaMin = int.MaxValue; _vacioErrorTexto = "";
            for (int i = 0; i < 5; i++) { _vacioIdx[i] = -1; _vacioMarcado[i] = _vacioVivos[i] = 0; _vacioRed[i] = false; }
            _ojoAngAntes = null; _ojoTicks = _ojoN = 0; _ojoHuecoSuma = _ojoHuecoMax = _ojoRadio = _ojoRot = _ojoRadioMedio = 0f;
            _ojoRelojInicio = _ojoRelojFin = 0f;
            _mbManaTrasGirar = _mbManaTrasDiagonal = -1; _aliadoLeido = 0; _presTestigo = -1; _presMuertes = _npcVivos = _npcConBuff = _aliadoVivos = _aliadoConBuff = _presVisto = _aliadoApagado = 0;
            _orbitaAntes = null; _orbitaReloj = 0f; _relojNatural217 = -1f; Array.Clear(_aiOjos, 0, _aiOjos.Length);
            Array.Clear(_preIaNatural, 0, _preIaNatural.Length); Array.Clear(_preIaReloj, 0, _preIaReloj.Length);
            Array.Clear(_postIaReloj, 0, _postIaReloj.Length); Array.Clear(_postIaV, 0, _postIaV.Length); Array.Clear(_postIaDist, 0, _postIaDist.Length);
        }

        private static void PrepararSinJefeV6217()
        {
            _idxJefe = -1;
            _rastros = new Rastro[Main.maxProjectiles];
            SondaDelMotorDeHaces();   // v6.222 — la medida del GetLerpValue del juego y del semiancho del haz del jefe (una vez por corrida)
            _preparado = true;
        }

        // ═══ P2: CADA HAZ DEL DIOS QUE NACE QUEDA ANOTADO ═══
        // v6.222 — el haz del dios ya no es el viejo Rayo Concentrado: nace
        // por IraDelJefe.Disparar(dios, ojo, origen, daño, reloj, carga) y
        // devuelve el proyectil (null en un cliente multijugador).
        private static void InstalarContadorRC2()
        {
            try
            {
                MethodInfo m = typeof(IraDelJefe).GetMethod("Disparar", BindingFlags.Public | BindingFlags.Static);
                if (m == null) throw new Exception("Disparar no encontrado");
                Func<Func<NPC, NPC, Vector2, int, int, int, Projectile>, NPC, NPC, Vector2, int, int, int, Projectile> gancho = (orig, dios, ojo, origen, daño, reloj, carga) =>
                {
                    Projectile haz = orig(dios, ojo, origen, daño, reloj, carga);
                    try { AnotarRC2(dios, ojo, haz != null && haz.active); }
                    catch (Exception ex) { AvisoUnaVez("rc217", "v6.217: el anotador del haz del dios falló: " + ex.Message); }
                    return haz;
                };
                Terraria.ModLoader.MonoModHooks.Add(m, gancho);
                _rc2Listo = true;
                Registrar("v6.222 · el contador del haz del dios instalado sobre IraDelJefe.Disparar");
            }
            catch (Exception ex) { Registrar("v6.217 · EL CONTADOR DEL HAZ DEL DIOS NO SE INSTALÓ: " + ex.GetType().Name + ": " + ex.Message); }
        }

        private static int Lee217(object objeto, string nombre, int porDefecto)
        {
            if (objeto == null) return porDefecto;
            for (Type t = objeto.GetType(); t != null; t = t.BaseType)
            {
                FieldInfo f = t.GetField(nombre, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null) { object v = f.GetValue(objeto); return v == null ? porDefecto : Convert.ToInt32(v); }
            }
            return porDefecto;
        }

        private static void AnotarRC2(NPC dios, NPC ojo, bool nacio)
        {
            if (dios == null || !nacio) return;
            if (dios.whoAmI != _idxJefe || !(dios.ModNPC is AethonSellado)) return;
            // El ojo del sello dispara con Spawn(dios, ojo, …): el dios va de
            // PRIMERO, así que el disparo se atribuye por el SEGUNDO. (La
            // primera vuelta del contador miraba el primero y le cargaba al
            // dios el disparo del ojo.)
            bool delOjo = ojo != null && ojo != dios && ojo.ModNPC is SirvienteDeOjoDelSello;
            // LA LEY DEL MOD (v6.217): ningún RC2 del dios nace pegado a otro
            // — cuerpo y ojos por igual.
            if (_rc2Ultimo > -100000) _rc2Separacion = Math.Min(_rc2Separacion, _tick - _rc2Ultimo);
            _rc2Ultimo = _tick;
            if (delOjo)
            {
                int c; _rc2PorOjo.TryGetValue(ojo.whoAmI, out c);
                _rc2PorOjo[ojo.whoAmI] = c + 1;
                _rc2Ojos.Add("t=" + _tick + " el ojo de la Ira nº " + ojo.whoAmI + " dispara SU RC2 (el fin de su ceremonia)");
                return;
            }
            _rc2Total++;
            int paso = Lee217(dios.ModNPC, "_mPaso", -1);
            _rc2Notas.Add("t=" + _tick + " el CUERPO del dios dispara SU RC2, firmado por "
                + (paso == 20 ? "el paso 20 del ataque 20 (la piscina)" : "la sentencia del umbral")
                + " · ataque=" + Lee217(dios.ModNPC, "_mAtaque", -1) + " paso=" + paso
                + " firmada=" + Lee217(dios.ModNPC, "_mSentenciaYaFirmada", 0)
                + " pendiente=" + Lee217(dios.ModNPC, "_mSentenciaPendiente", 0));
            if (_rc2En20) { _acNacidos++; _acPaso = paso; }
        }

        private static void SeguirRC2(NPC jefe)
        {
            if (_rc2Cerrado) return;
            if (jefe != null && jefe.active && jefe.ModNPC is AethonSellado sellado)
            {
                bool en20 = Lee217(sellado, "_mAtaque", -1) == 20;
                if (en20 && !_rc2En20)
                {
                    _rc2En20 = true; _acDesde = _tick; _acNacidos = 0; _acPaso = -1;
                    _acFirmada = Lee217(sellado, "_mSentenciaYaFirmada", 0);
                    _acPendiente = Lee217(sellado, "_mSentenciaPendiente", 0);
                    _acCumplidos = Lee217(sellado, "RC2Cumplidos", 0);
                }
                else if (!en20 && _rc2En20)
                {
                    _rc2En20 = false;
                    // SIN disparo hay tres motivos legítimos: el umbral ya había
                    // firmado al entrar, otro disparo del dios acaba de nacer (la
                    // ley lo cumple sin disparar) o un cambio de fase cortó el
                    // ataque antes de su paso 20 (que llega a los ~20 t).
                    _acSuprimidos = Lee217(sellado, "RC2Cumplidos", 0) - _acCumplidos;
                    string sinDisparo = _acFirmada != 0 ? "el umbral ya había firmado"
                        : (_acSuprimidos > 0 ? "otro disparo del dios acababa de nacer (cumplido sin disparar)"
                        : (_tick - _acDesde < 30 ? "cortada por un cambio de fase a los " + (_tick - _acDesde) + " t, antes del paso 20" : "SIN MOTIVO"));
                    if (_acNacidos > 1) _rc2Dobles++;
                    else if (_acNacidos == 1 || !sinDisparo.Equals("SIN MOTIVO")) _rc2Bien++;
                    else _rc2SinDisparo++;
                    _rc2Acts.Add("  ataque 20: t " + _acDesde + "→" + _tick + " (" + (_tick - _acDesde) + " t) · al entrar firmada=" + _acFirmada + " pendiente=" + _acPendiente + " · RC2 nacidos=" + _acNacidos + " · el disparo en el paso=" + _acPaso
                        + (_acNacidos == 0 ? " · sin disparo: " + sinDisparo : ""));
                }
                int pendiente = Lee217(sellado, "_mSentenciaPendiente", 0);
                if (pendiente != _rc2PendienteAntes)
                {
                    _rc2Notas.Add("t=" + _tick + " _mSentenciaPendiente " + _rc2PendienteAntes + "→" + pendiente + " ataque=" + Lee217(sellado, "_mAtaque", -1) + " paso=" + Lee217(sellado, "_mPaso", -1));
                    _rc2PendienteAntes = pendiente;
                }
            }
            if (_tick >= _total) { _rc2Cerrado = true; VeredictoRC2(); }
        }

        private static void VeredictoRC2()
        {
            int ojos = 0, ojosBien = 0, ojosDisparos = 0;
            foreach (KeyValuePair<int, int> kv in _rc2PorOjo) { ojos++; ojosDisparos += kv.Value; if (kv.Value == 1) ojosBien++; }
            int cumplidos = -1;
            if (_idxJefe >= 0 && _idxJefe < Main.maxNPCs && Main.npc[_idxJefe] != null && Main.npc[_idxJefe].active && Main.npc[_idxJefe].ModNPC is AethonSellado diosVivo)
                cumplidos = Lee217(diosVivo, "RC2Cumplidos", -1);
            Registrar("v6.217 · RC2 · EL VEREDICTO: activaciones del ataque 20=" + _rc2Acts.Count + " · bien (UN disparo; o ninguno si el umbral ya firmó, si otro disparo del dios acaba de nacer o si un cambio de fase cortó el ataque)=" + _rc2Bien + " · con 2 o más=" + _rc2Dobles + " · sin disparo=" + _rc2SinDisparo + " · RC2 del CUERPO del dios=" + _rc2Total + " · RC2 de los ojos de la Ira=" + ojosDisparos + " · separación mínima entre dos disparos (cuerpo u ojos)=" + (_rc2Separacion == int.MaxValue ? "—" : "" + _rc2Separacion + " t (la ley pide 90 o más)") + " · disparos que NO nacieron porque otro del dios acababa de salir=" + cumplidos + " · ojos de la Ira que dispararon=" + ojos + " (con UN disparo: " + ojosBien + ") · contador instalado=" + _rc2Listo);
            foreach (string l in _rc2Acts) Registrar(l);
            foreach (string l in _rc2Notas) Registrar(l);
            foreach (string l in _rc2Ojos) Registrar(l);
            if (ojos > 0 && ojos != ojosBien) FalloSonda(S217, "un ojo de la Ira disparó el RC2 más de una vez");
            if (!_rc2Listo || _rc2Acts.Count == 0) { FalloSonda(S217, "el banco no pudo ejercitar el ataque 20 (contador=" + _rc2Listo + ", activaciones=" + _rc2Acts.Count + ")"); return; }
            if (_rc2Dobles > 0) FalloSonda(S217, "HUBO activaciones del ataque 20 con dos RC2 (" + _rc2Dobles + ")");
            if (_rc2SinDisparo > 0) FalloSonda(S217, "activaciones del ataque 20 sin ningún RC2 (" + _rc2SinDisparo + ")");
            if (_rc2Separacion < 90) FalloSonda(S217, "dos RC2 nacieron pegados: " + _rc2Separacion + " t de separación (la ley del mod pide 90 como mínimo)");
            if (cumplidos < 0) FalloSonda(S217, "no se pudo leer RC2Cumplidos del dios");
        }

        // ═══ P3b: EL RELOJ DEL CLIENTE (en un server nadie le baja el reloj al buff) ═══
        private static void RelojDelCliente(Player p)
        {
            int t = _tick, buffMontura = ModContent.BuffType<global::AethonMod.Content.Mounts.EstadoAndarEstelar>();
            if (_relojControl < 0 && p.FindBuffIndex(buffMontura) >= 0)
            {
                _relojControl = t; _desmontarEn = _total - 240;
                p.AddBuff(BuffID.Regeneration, 600);
                Registrar("v6.217 · EL RELOJ DEL CLIENTE: el arnés baja cada tick el reloj de los buffs del muñeco y borra los que llegan a 0 (la ley de Player.UpdateBuffs, que en un server solo corre para Main.myPlayer). Control: Regeneración de 600 t, debe apagarse sola. La bajada a mano será en el tick " + _desmontarEn);
            }
            for (int j = 0; j < p.buffType.Length; j++)
            {
                if (p.buffType[j] <= 0) continue;
                if (p.buffTime[j] <= 0) { p.DelBuff(j); continue; }
                if (!BuffID.Sets.TimeLeftDoesNotDecrease[p.buffType[j]]) p.buffTime[j]--;
            }
            int k = p.FindBuffIndex(buffMontura);
            if (k >= 0) { _relojLeido++; if (p.buffTime[k] < _relojMin) _relojMin = p.buffTime[k]; if (p.buffTime[k] > _relojMax) _relojMax = p.buffTime[k]; }
            if (p.HasBuff(BuffID.Regeneration)) _relojRegenHasta = t;
            if (_relojVisto == 0 && _relojControl >= 0 && t >= _relojControl + 3600 + 600)
            {
                _relojVisto = t;
                bool viva = p.mount.Active && p.FindBuffIndex(buffMontura) >= 0;
                Registrar("v6.217 · LA MONTURA TRAS " + (t - _relojControl) + " t (" + ((t - _relojControl) / 60) + " s) con el reloj bajando: montado=" + p.mount.Active + " · su buff sigue=" + (p.FindBuffIndex(buffMontura) >= 0) + " · reloj del buff " + _relojMin + ".." + _relojMax + " t (" + _relojLeido + " lecturas) · el control se apagó en el tick " + (_relojRegenHasta < 0 ? "?" : "" + (_relojRegenHasta - _relojControl)) + " relativo");
                if (!viva) FalloSonda(S217, "LA MONTURA SE DESACTIVÓ sola a los " + (t - _relojControl) + " t");
                VeredictoPresencia217();
                if (_relojRegenHasta > _relojControl + 600 + 5) FalloSonda(S217, "el control (Regeneración, 600 t) no se apagó: el reloj emulado no baja");
            }
            if (t == _desmontarEn) { Registrar("v6.217 · LA BAJADA A MANO: mount.Dismount() tras " + (t - _relojControl) + " t montado"); p.mount.Dismount(p); }
            if (_desmonteVisto == 0 && _desmontarEn < int.MaxValue && t >= _desmontarEn + 30)
            {
                _desmonteVisto = t;
                bool baja = !p.mount.Active && p.FindBuffIndex(buffMontura) < 0;
                Registrar("v6.217 · tras bajarla a mano: montado=" + p.mount.Active + " · su buff sigue=" + (p.FindBuffIndex(buffMontura) >= 0));
                if (!baja) FalloSonda(S217, "la montura no se apaga al bajarla a mano");
            }
            if (_anillosVisto == 0 && t >= 120) { _anillosVisto = t; SondaAnillosV6217(p); }
            PresenciaV6217(p, t);
            DiagnosticoDelAliado217(p, t);
            if (_dash217 > 0 && _dash217Visto == 0 && t >= _dash217 + 60)
            {
                _dash217Visto = t;
                bool sigue = global::AethonMod.Content.Mounts.MonturaAndarEstelar.VueloDash;
                Registrar("v6.217 · la embestida se apaga sola: 60 t después de activarla VueloDash=" + sigue + " · DashCorto=" + global::AethonMod.Content.Mounts.MonturaAndarEstelar.DashCorto);
                if (sigue) FalloSonda(S217, "la embestida no termina sola");
            }
        }

        private static int _mbManaTrasGirar = -1, _mbManaTrasDiagonal = -1;
        private static void Mana217(Player p, int cantidad)
        {
            p.statManaMax2 = 400;
            p.statMana = cantidad;
        }

        // ── LA PRESENCIA ESTELAR (la carta: los aliados y los NPC no hostiles
        //    la reciben). El aliado fantasma del arnés se mantenía vivo un
        //    tick por segundo; el reparto del mod ocurre cada 30 t. Ahora se
        //    le tiene vivo y al lado CADA tick, y se añade un conejo (NPC no
        //    hostil) como segundo testigo. ──
        private static int _presTestigo = -1, _presMuertes, _npcVivos, _npcConBuff, _aliadoVivos, _aliadoConBuff, _presVisto, _aliadoApagado;
        private static void PresenciaV6217(Player p, int t)
        {
            if (_presenciaJugador < 0 || _presenciaBuff <= 0) return;
            Player aliado = Main.player[_presenciaJugador];
            if (aliado != null)
            {
                if (!aliado.active || aliado.dead) _aliadoApagado++;
                aliado.active = true; aliado.dead = false;
                if (aliado.statLife <= 0) aliado.statLife = 1000;
                aliado.Center = p.Center + new Vector2(60f, 0f); aliado.velocity = Vector2.Zero;
                if (t > 150)
                {
                    _aliadoVivos++;
                    if (TieneElBuff217(aliado.buffType, aliado.buffTime, _presenciaBuff)) { _aliadoConBuff++; if (_presVisto == 0) _presVisto = t; }
                }
            }
            if (_presTestigo < 0 && t == 120)
            {
                _presTestigo = NPC.NewNPC(p.GetSource_FromThis(), (int)p.Center.X + 100, (int)p.Center.Y, NPCID.Bunny);
                Registrar("v6.217 · el testigo de la Presencia Estelar: nace un conejo (NPC no hostil) a 100 px del jinete · hueco=" + _presTestigo);
            }
            if (_presTestigo < 0 || _presTestigo >= Main.maxNPCs) return;
            NPC n = Main.npc[_presTestigo];
            if (!n.active)
            {
                if (t % 30 == 0) { _presTestigo = NPC.NewNPC(p.GetSource_FromThis(), (int)p.Center.X + 100, (int)p.Center.Y, NPCID.Bunny); _presMuertes++; }
                return;
            }
            n.Center = p.Center + new Vector2(100f, 0f); n.velocity = Vector2.Zero;
            n.lifeMax = Math.Max(n.lifeMax, 100000); n.life = n.lifeMax;   // un conejo de 5 de vida muere al primer golpe del jefe
            if (t > 150)
            {
                _npcVivos++;
                if (TieneElBuff217(n.buffType, n.buffTime, _presenciaBuff)) _npcConBuff++;
            }
        }

        private static int _aliadoLeido;

        private static void DiagnosticoDelAliado217(Player p, int t)
        {
            if (_aliadoLeido != 0 || t < 300 || _presenciaJugador < 0 || _presenciaBuff <= 0) return;
            _aliadoLeido = t;
            Player aliado = Main.player[_presenciaJugador];
            if (aliado == null) return;
            string Largo(int[] a) => a == null ? "nulo" : "" + a.Length;
            string LargoB(bool[] a) => a == null ? "nulo" : "" + a.Length;
            var mp = p.GetModPlayer<global::AethonMod.Content.Mounts.JugadorAndarEstelar>();
            Registrar("v6.217 · DIAGNÓSTICO DEL ALIADO t=" + t + " · buff de la Presencia=" + _presenciaBuff
                + " · BuffID.Count=" + BuffID.Count + " · hueco del aliado=" + _presenciaJugador + " · hueco del jinete=" + p.whoAmI
                + " · el jinete reparte: Andando=" + mp.Andando + " montado=" + (p.mount.Active && p.mount.Type == ModContent.MountType<global::AethonMod.Content.Mounts.MonturaAndarEstelar>())
                + " red=" + Main.netMode
                + " · JINETE: buffType=" + Largo(p.buffType) + " buffTime=" + Largo(p.buffTime) + " buffImmune=" + LargoB(p.buffImmune)
                + " · ALIADO: buffType=" + Largo(aliado.buffType) + " buffTime=" + Largo(aliado.buffTime) + " buffImmune=" + LargoB(aliado.buffImmune)
                + " · las condiciones del reparto sobre el aliado: es el jinete=" + (_presenciaJugador == p.whoAmI)
                + " activo=" + aliado.active + " muerto=" + aliado.dead
                + " distancia=" + (int)Vector2.Distance(aliado.Center, p.Center) + " px (el tope es 1250)"
                + " buffImmune más corto que el buff=" + (aliado.buffImmune == null || aliado.buffImmune.Length <= _presenciaBuff));
            // EL TESTIGO DEL HUECO VIEJO: el objeto del arranque (hueco 2, sin
            // conectar) y el mismo AddBuff que usa el reparto. Debe reventar:
            // por eso el reparto solo llega a jugadores conectados de verdad.
            // El aliado (hueco 1) ya nace como un jugador conectado.
            // Solo lectura: provocar la excepción a propósito la dejaba en el
            // log del servidor y el lanzador cuenta toda excepción del log.
            Player viejo = Main.player[2];
            int largoViejo = viejo?.buffImmune?.Length ?? -1;
            Registrar("v6.217 · EL HUECO VIEJO (hueco 2, sin conectar): buffImmune=" + largoViejo + " casillas y el buff de la Presencia es el " + _presenciaBuff
                + (largoViejo <= _presenciaBuff
                    ? " → AddBuff reventaría (IndexOutOfRange): por eso el reparto del mod, que está protegido, lo salta"
                    : " → el reparto del mod sí le llegaría")
                + " · el aliado (hueco 1) trae el buff de la Presencia=" + TieneElBuff217(aliado.buffType, aliado.buffTime, _presenciaBuff));
        }

        private static bool TieneElBuff217(int[] tipos, int[] tiempos, int buff)
        {
            if (tipos == null || tiempos == null) return false;
            for (int b = 0; b < tipos.Length && b < tiempos.Length; b++)
                if (tipos[b] == buff && tiempos[b] > 0) return true;
            return false;
        }

        private static void VeredictoPresencia217()
        {
            Player aliado = Main.player[_presenciaJugador];
            bool tiene = aliado != null && TieneElBuff217(aliado.buffType, aliado.buffTime, _presenciaBuff);
            Registrar("v6.217 · LA PRESENCIA ESTELAR EN LOS ALIADOS Y LOS NPC: el jugador aliado, vivo y a 60 px del jinete cada tick, tiene el buff=" + tiene
                + " · ticks con el buff=" + _aliadoConBuff + " de " + _aliadoVivos + " (el primero en el tick " + _presVisto + ")"
                + " · ticks en que el juego lo tenía apagado o muerto antes de recogerlo=" + _aliadoApagado
                + " · el conejo testigo (NPC no hostil, a 100 px): ticks con el buff=" + _npcConBuff + " de " + _npcVivos + " vivos · muertes del conejo=" + _presMuertes);
            if (_aliadoVivos < 300 || _aliadoConBuff < _aliadoVivos * 9 / 10) FalloSonda(S217, "el aliado vivo y a 60 px no recibe la Presencia Estelar: " + _aliadoConBuff + " de " + _aliadoVivos + " ticks");
            if (_npcVivos < 300 || _npcConBuff < _npcVivos * 9 / 10) FalloSonda(S217, "el NPC no hostil no recibe la Presencia Estelar: " + _npcConBuff + " de " + _npcVivos + " ticks");
        }

        // ── LA ÓRBITA Y EL RELOJ DEL JUEGO: la órbita de los ojos gira con
        //    Main.GlobalTimeWrappedHourly. Se lee cuánto avanza ese reloj en
        //    el servidor del arnés y, aparte, se adelanta 2 s de golpe: los
        //    ojos deben girar 2 s × 0,30 rad/s = 0,600 rad. ──
        private static int[] _aiOjos = new int[Main.maxProjectiles];
        private static float[] _preIaNatural = new float[Main.maxProjectiles];
        private static float[] _preIaReloj = new float[Main.maxProjectiles];
        private static float[] _postIaReloj = new float[Main.maxProjectiles];
        private static float[] _postIaV = new float[Main.maxProjectiles];
        private static float[] _postIaDist = new float[Main.maxProjectiles];
        private static float[] _orbitaAntes;
        private static float _orbitaReloj, _relojNatural217 = -1f;
        private static float RelojEmulado217(int t) => t < 360 ? 0f : (t - 360) / 60f + (t >= 480 ? 2f : 0f);

        private static void PruebaDelRelojDeLaOrbita(Player p, int t)
        {
            if (t == 359)
            {
                _relojNatural217 = Main.GlobalTimeWrappedHourly;
                return;
            }
            if (t == 480)
            {
                _orbitaAntes = AngulosDeLosOjos(p); _orbitaReloj = Main.GlobalTimeWrappedHourly;
                return;
            }
            if (t != 493) return;
            float[] ahora = AngulosDeLosOjos(p);
            float relojAhora = Main.GlobalTimeWrappedHourly;
            float justo = (relojAhora - _orbitaReloj) * 0.30f;   // lo que manda el mod: ω = 0,30 rad/s
            float giro = 0f; int n = 0;
            if (_orbitaAntes != null && ahora != null && _orbitaAntes.Length == ahora.Length)
                for (int i = 0; i < ahora.Length; i++)
                {
                    float d = ahora[i] - _orbitaAntes[i];
                    while (d > MathHelper.Pi) d -= MathHelper.TwoPi;
                    while (d < -MathHelper.Pi) d += MathHelper.TwoPi;
                    giro += d; n++;
                }
            float media = n > 0 ? giro / n : 0f;
            Registrar("v6.217 · LA ÓRBITA RESPONDE AL RELOJ: el reloj natural del servidor sin cabezas a t=359 era " + _relojNatural217.ToString("0.000")
                + " (no corre: por eso el banco le presta uno) · con el reloj prestado saltando de " + _orbitaReloj.ToString("0.000") + " a " + relojAhora.ToString("0.000")
                + " s, " + n + " ojos giraron de media " + media.ToString("0.000") + " rad (lo justo: " + justo.ToString("0.000") + " = " + (relojAhora - _orbitaReloj).ToString("0.00")
                + " s × 0,30 rad/s) · dayRate=" + Main.dayRate + " · GameUpdateCount=" + Main.GameUpdateCount);
            if (n < 2 || Math.Abs(media - justo) > 0.08f) FalloSonda(S217, "la órbita no sigue el reloj del juego: giró " + media.ToString("0.000") + " rad en " + n + " ojos");
        }

        private static MethodInfo _puesto217;

        private static float DistanciaAlPuesto217(Projectile pr, Player p)
        {
            try
            {
                _puesto217 ??= typeof(global::AethonMod.Content.Projectiles.SirvienteDeOjoEterno).GetMethod("SlotDeFormacion",
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                object o = _puesto217.Invoke(pr.ModProjectile, new object[] { p, null });
                return o is Vector2 s ? Vector2.Distance(s, pr.Center) : -1f;
            }
            catch { return -1f; }
        }

        private const bool _prestamoEnPreAI = true;

        internal static void AntesDeLaIaDelOjo(Projectile pr)
        {
            if (_modo != "mbanco" || !_preparado || pr.owner != 0) return;
            _preIaNatural[pr.whoAmI] = Main.GlobalTimeWrappedHourly;
            int tipo = ModContent.ProjectileType<global::AethonMod.Content.Projectiles.SirvienteDeOjoEterno>();
            // EL RELOJ PRESTADO: Main.GlobalTimeWrappedHourly es el tiempo total
            // de la partida (Main.DoUpdate lo fija CADA tick desde GameTime), y
            // en el servidor sin cabezas ese tiempo no corre: el reloj se queda
            // en 0. Aquí se le presta uno de verdad a cada ojo ANTES de cualquier
            // IA (PreAI corre antes de las IA del mod): 1/60 por tick desde
            // t=360 y un salto de 2 s en t=480.
            if (_tick >= 360 && _tick <= 493 && pr.type == tipo)
                Main.GlobalTimeWrappedHourly = RelojEmulado217(_tick);
        }

        internal static void DespuesDeLaIaDelOjo(Projectile pr)
        {
            if (_modo != "mbanco" || !_preparado || pr.owner != 0) return;
            int tipo = ModContent.ProjectileType<global::AethonMod.Content.Projectiles.SirvienteDeOjoEterno>();
            if (pr.type != tipo) return;
            _postIaReloj[pr.whoAmI] = Main.GlobalTimeWrappedHourly;
            _postIaV[pr.whoAmI] = pr.velocity.Length();
            _postIaDist[pr.whoAmI] = DistanciaAlPuesto217(pr, Main.player[0]);
        }

        private static void DiagnosticoDeOjos217(Player p, int t)
        {
            if (!(t == 330 || t == 360 || t == 390 || t == 420 || t == 450 || t == 480 || t == 482 || t == 484
                || t == 486 || t == 488 || t == 490 || t == 492 || t == 493))
                return;
            int tipoOjo = ModContent.ProjectileType<global::AethonMod.Content.Projectiles.SirvienteDeOjoEterno>();
            MethodInfo puesto = typeof(global::AethonMod.Content.Projectiles.SirvienteDeOjoEterno).GetMethod("SlotDeFormacion",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            StringBuilder sb = new StringBuilder();
            sb.Append("v6.217 · DIAGNÓSTICO DE LOS OJOS t=").Append(t).Append(" · reloj=")
              .Append(Main.GlobalTimeWrappedHourly.ToString("0.000")).Append(" · montado=")
              .Append(p.mount.Active && p.mount.Type == ModContent.MountType<global::AethonMod.Content.Mounts.MonturaAndarEstelar>());
            int k = 0;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile pr = Main.projectile[i];
                if (pr == null || !pr.active || pr.type != tipoOjo || pr.owner != p.whoAmI) continue;
                string dato = "sin puesto";
                try
                {
                    object o = puesto.Invoke(pr.ModProjectile, new object[] { p, null });
                    if (o is Vector2 s)
                    {
                        Vector2 dc = pr.Center - p.MountedCenter, ds = s - p.MountedCenter;
                        float retraso = MathHelper.WrapAngle((float)Math.Atan2(dc.Y, dc.X) - (float)Math.Atan2(ds.Y, ds.X));
                        dato = "error=" + Vector2.Distance(s, pr.Center).ToString("0.00") + " px · retraso=" + MathHelper.ToDegrees(retraso).ToString("0.0")
                            + "° · radios=" + dc.Length().ToString("0.0") + "/" + ds.Length().ToString("0.0");
                    }
                }
                catch (Exception ex) { dato = "el puesto no se pudo leer: " + ex.InnerException?.Message; }
                sb.Append(" · ojo ").Append(k).Append(" (hueco ").Append(i).Append(", idx ").Append((int)pr.minionPos).Append("): ")
                  .Append(dato).Append(" · v=").Append(pr.velocity.Length().ToString("0.00")).Append(" · IA llamada ")
                  .Append(_aiOjos[i]).Append(" veces · modo=").Append(pr.ai[0]).Append(" · t=").Append(pr.ai[1]).Append(" · vida=").Append(pr.timeLeft)
                  .Append(" · activo=").Append(pr.active)
                  .Append(" · reloj antes de la IA=").Append(_preIaNatural[i].ToString("0.000"))
                  .Append(" / al prestarlo=").Append(_preIaReloj[i].ToString("0.000"))
                  .Append(" / tras la IA=").Append(_postIaReloj[i].ToString("0.000"))
                  .Append(" · v tras la IA=").Append(_postIaV[i].ToString("0.00"))
                  .Append(" · dist al puesto tras la IA=").Append(_postIaDist[i].ToString("0.00"));
                k++;
            }
            Registrar(sb.ToString());
        }

        private static float[] AngulosDeLosOjos(Player p)
        {
            int tipoOjo = ModContent.ProjectileType<global::AethonMod.Content.Projectiles.SirvienteDeOjoEterno>();
            List<Projectile> ojos = new();
            for (int i = 0; i < Main.maxProjectiles; i++) { Projectile pr = Main.projectile[i]; if (pr != null && pr.active && pr.type == tipoOjo && pr.owner == p.whoAmI) ojos.Add(pr); }
            Vector2 centro = p.MountedCenter;
            float[] ang = new float[ojos.Count];
            for (int i = 0; i < ojos.Count; i++) ang[i] = (float)Math.Atan2(ojos[i].Center.Y - centro.Y, ojos[i].Center.X - centro.X);
            return ang;
        }

        private static void SondaDashV6217(Player p)
        {
            if (_dash217 > 0) return;
            _dash217 = _tick;
            p.statMana -= 200;
            global::AethonMod.Content.Mounts.MonturaAndarEstelar.VueloDash = true;
            global::AethonMod.Content.Mounts.MonturaAndarEstelar.DashRumbo = Vector2.UnitX;
            global::AethonMod.Content.Mounts.MonturaAndarEstelar.DashCorto = 22;
            Registrar("v6.217 · el dash: activado UNA vez por código (rumbo D) · maná tras el pago=" + p.statMana + " (de 400)");
            if (p.statMana != 200) FalloSonda(S217, "el pago del dash no es 200 exactos: " + p.statMana);
            if (global::AethonMod.Content.Mounts.MonturaAndarEstelar.DashRumbo != Vector2.UnitX) FalloSonda(S217, "el rumbo del dash no quedó fijado");
        }

        private static void SondaAnillosV6217(Player p)
        {
            try
            {
                MethodInfo rm = typeof(global::AethonMod.Content.Mounts.JugadorAndarEstelar).GetMethod("RadioDelSistema", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                float radio = rm == null ? 0.46f * 540f * DestelloAethon.ESCALA : (float)rm.Invoke(null, null);
                float tiempo = Main.GlobalTimeWrappedHourly;
                MethodInfo dibujar = typeof(DestelloAethon).GetMethod("Dibujar", BindingFlags.Public | BindingFlags.Static);
                int quadsDestello = -1;
                if (dibujar != null)
                {
                    ParameterInfo[] ps = dibujar.GetParameters();
                    object[] args = new object[ps.Length];
                    for (int i = 0; i < ps.Length; i++)
                        args[i] = ps[i].ParameterType == typeof(Vector2) ? p.Center : ps[i].ParameterType == typeof(Vector2[]) ? global::AethonMod.Content.Mounts.MonturaAndarEstelar.Rastro : ps[i].Name == "t" ? tiempo : Convert.ChangeType(1, ps[i].ParameterType);
                    VFXCore.Begin(); dibujar.Invoke(null, args); quadsDestello = VFXCore.QuadCount; VFXCore.FlushAdditive(null, false);
                }
                int[] quads = new int[4];
                for (int tier = 1; tier <= 3; tier++)
                {
                    VFXCore.Begin();
                    LibreriaDeSigilos.SistemaAnillos(p.Center, radio, tiempo, p.whoAmI * 7 + 5, tier, 0f, 0f, 0.80f);
                    quads[tier] = VFXCore.QuadCount;
                    VFXCore.FlushAdditive(null, false);
                }
                float a0 = radio * 1.62f, a1 = radio * 2.06f;
                Registrar("v6.217 · LOS ANILLOS: RadioDelSistema()=" + radio.ToString("0.000") + " px (0,46 × 540 × 0,22) · el destello solo=" + quadsDestello + " quads · LibreriaDeSigilos.SistemaAnillos con tier 1/2/3=" + quads[1] + "/" + quads[2] + "/" + quads[3] + " quads · anillo 1: semieje " + a0.ToString("0.0") + "×" + (a0 * 0.34f).ToString("0.0") + " px, inclinación −0,55 rad, giro +0,26 rad/s, 6 runas · anillo 2: " + a1.ToString("0.0") + "×" + (a1 * 0.41f).ToString("0.0") + " px, −0,35 rad, −0,305 rad/s, 8 runas");
                if (!(quads[1] > 0 && quads[2] > quads[1] && quads[3] > quads[2])) FalloSonda(S217, "el sistema de anillos no dibuja dos anillos en el tier 2: " + quads[1] + "/" + quads[2] + "/" + quads[3]);
                if (Math.Abs(radio - 54.648f) > 0.01f) FalloSonda(S217, "el radio del sistema no es el de la montura: " + radio);
            }
            catch (Exception ex) { FalloSonda(S217, "la sonda de los anillos no pudo medir: " + ex.GetType().Name + ": " + ex.Message); }
        }

        // ═══ P3a + P5: EL BANCO DEL DASH Y DE LA ÓRBITA ═══
        private static void LlamarAlGancho217(Player p, string toque)
        {
            try
            {
                global::AethonMod.Content.Mounts.MonturaAndarEstelar montura = new List<global::AethonMod.Content.Mounts.MonturaAndarEstelar>(ModContent.GetContent<global::AethonMod.Content.Mounts.MonturaAndarEstelar>())[0];
                var g = Terraria.GameInput.PlayerInput.Triggers.Current;
                bool der = toque.Contains("Right"), izq = toque.Contains("Left"), arr = toque.Contains("Up");
                bool servidor = Main.dedServ; int mi = Main.myPlayer;
                try
                {
                    Main.dedServ = false; Main.myPlayer = p.whoAmI;
                    FijaGatillo217(g, "Right", der); FijaGatillo217(g, "Left", izq); FijaGatillo217(g, "Up", arr);
                    montura.UpdateEffects(p);
                }
                finally
                {
                    Main.dedServ = servidor; Main.myPlayer = mi;
                    FijaGatillo217(g, "Right", false); FijaGatillo217(g, "Left", false); FijaGatillo217(g, "Up", false);
                }
            }
            catch (Exception ex) { if (_mbGanchoError == 0) Registrar("v6.217 · la llamada directa al gancho falló: " + ex.GetType().Name + ": " + ex.Message); _mbGanchoError++; }
        }

        private static void FijaGatillo217(object g, string nombre, bool valor)
        {
            MemberInfo[] m = g.GetType().GetMember(nombre, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (m.Length == 0) throw new Exception("el gatillo " + nombre + " no existe");
            if (m[0] is FieldInfo f) f.SetValue(g, valor);
            else ((PropertyInfo)m[0]).SetValue(g, valor);
        }

        internal static void LosOjosDelMuñeco(Projectile pr)
        {
            if (_modo != "mbanco" || !_preparado || pr.owner != 0) return;
            int tipo = ModContent.ProjectileType<global::AethonMod.Content.Projectiles.SirvienteDeOjoEterno>();
            int n = 0;
            for (int i = 0; i < Main.maxProjectiles; i++) { Projectile q = Main.projectile[i]; if (q != null && q.active && q.type == tipo && q.owner == 0) n++; }
            // EL RELOJ PRESTADO vive AHORA en el gancho PreAI (AntesDeLaIaDelOjo):
            // este gancho AI corre DESPUÉS de la IA del mod, así que prestarlo
            // aquí llegaba tarde para el primer ojo de cada tick (se quedaba
            // clavado en el puesto del reloj 0 y la rueda enseñaba un hueco).
            // Aquí solo se toma nota del reloj que encuentra la IA del mod.
            _preIaReloj[pr.whoAmI] = Main.GlobalTimeWrappedHourly;
            _aiOjos[pr.whoAmI]++;
            Main.player[0].ownedProjectileCounts[tipo] = n;
        }

        private static void VentanaDeOjos(Player p)
        {
            int tipoOjo = ModContent.ProjectileType<global::AethonMod.Content.Projectiles.SirvienteDeOjoEterno>();
            List<Projectile> ojos = new();
            for (int i = 0; i < Main.maxProjectiles; i++) { Projectile pr = Main.projectile[i]; if (pr != null && pr.active && pr.type == tipoOjo && pr.owner == p.whoAmI) ojos.Add(pr); }
            int n = ojos.Count;
            if (n < 2) return;
            Vector2 centro = p.MountedCenter;
            float[] ang = new float[n]; float rMin = float.MaxValue, rMax = 0f, suma = 0f;
            for (int i = 0; i < n; i++) { Vector2 d = ojos[i].Center - centro; ang[i] = (float)Math.Atan2(d.Y, d.X); float r = d.Length(); rMin = Math.Min(rMin, r); rMax = Math.Max(rMax, r); suma += r; }
            _ojoTicks++; _ojoN = Math.Max(_ojoN, n);
            if (_ojoTicks == 1) _ojoRelojInicio = Main.GlobalTimeWrappedHourly;
            _ojoRelojFin = Main.GlobalTimeWrappedHourly;
            _ojoRadio = Math.Max(_ojoRadio, rMax - rMin); _ojoRadioMedio = suma / n;
            float[] orden = (float[])ang.Clone(); Array.Sort(orden);
            float hueco = 0f;
            for (int i = 0; i < n; i++) { float h = i + 1 < n ? orden[i + 1] - orden[i] : orden[0] + MathHelper.TwoPi - orden[n - 1]; hueco = Math.Max(hueco, h); }
            _ojoHuecoSuma += hueco; _ojoHuecoMax = Math.Max(_ojoHuecoMax, hueco);
            if (_ojoAngAntes != null && _ojoAngAntes.Length == n)
            {
                float rota = 0f;
                for (int i = 0; i < n; i++) { float d = ang[i] - _ojoAngAntes[i]; while (d > MathHelper.Pi) d -= MathHelper.TwoPi; while (d < -MathHelper.Pi) d += MathHelper.TwoPi; rota += d; }
                _ojoRot += rota / n;
            }
            _ojoAngAntes = ang;
        }

        private static void CierreDeOjos(bool montado)
        {
            if (_ojoTicks == 0) { FalloSonda(S217, "la órbita de los ojos no se pudo medir"); return; }
            float media = _ojoHuecoSuma / _ojoTicks, radPorSegundo = _ojoRot / (_ojoTicks / 60f), ideal = MathHelper.TwoPi / _ojoN;
            Registrar("v6.217 · LOS OJOS " + (montado ? "CON LA MONTURA" : "A PIE (contraste: el abanico de la casa)") + ": " + _ojoTicks + " t, " + _ojoN + " ojos · el hueco mayor de la rueda: media " + media.ToString("0.000") + " rad (" + MathHelper.ToDegrees(media).ToString("0") + "°, el justo sería " + MathHelper.ToDegrees(ideal).ToString("0") + "°), máximo " + _ojoHuecoMax.ToString("0.000") + " · radios " + _ojoRadioMedio.ToString("0.0") + "±" + (_ojoRadio / 2f).ToString("0.0") + " px · giro " + radPorSegundo.ToString("0.000") + " rad/s · el reloj del juego avanzó "
                + (_ojoRelojFin - _ojoRelojInicio).ToString("0.000") + " en " + _ojoTicks + " t (a 60 t/s serían "
                + (_ojoTicks / 60f).ToString("0.000") + ")");
            if (montado)
            {
                if (media > ideal + 0.10f || _ojoHuecoMax > ideal + 0.25f) FalloSonda(S217, "los ojos orbitan con huecos: hueco " + media.ToString("0.000") + " rad de " + ideal.ToString("0.000") + " justos");
                if (_ojoRadio > 6f) FalloSonda(S217, "los ojos no comparten una sola órbita: radios diseminados " + _ojoRadio.ToString("0.0") + " px");
                // el giro solo se exige si el reloj del juego avanzó en el servidor
            if (_ojoRelojFin - _ojoRelojInicio > 1f && Math.Abs(radPorSegundo - 0.30f) > 0.10f)
                FalloSonda(S217, "la órbita no gira: " + radPorSegundo.ToString("0.000") + " rad/s");
            }
            _ojoTicks = 0; _ojoN = 0; _ojoHuecoSuma = _ojoHuecoMax = _ojoRadio = _ojoRot = 0f; _ojoAngAntes = null;
        }

        private static void PasoMBanco()
        {
            Player p = Main.player[0];
            int t = _tick;
            if (t == 40)
            {
                p.active = true; p.dead = false;
                p.statLifeMax = p.statLifeMax2 = 1000000; p.statLife = 1000000;
                p.statManaMax = p.statManaMax2 = 400; p.statMana = 400;
                p.Center = _centro - new Vector2(0f, 560f); p.velocity = Vector2.Zero; p.fallStart = (int)(p.position.Y / 16f);
                p.mount.SetMount(ModContent.MountType<global::AethonMod.Content.Mounts.MonturaAndarEstelar>(), p);
                _mbY = p.position.Y; _mbXAntes = p.Center.X;
                Registrar("MBANCO v6.217: el muñeco se monta a 560 px de altura · montado=" + p.mount.Active + " · el arnés le fija la Y y deja el eje X al juego");
                return;
            }
            if (t <= 40) return;
            p.controlLeft = p.controlRight = p.controlUp = p.controlDown = p.controlJump = false;
            if (p.mount.Active) { p.position.Y = _mbY; p.velocity.Y = 0f; }
            float dx = p.Center.X - _mbXAntes; _mbXAntes = p.Center.X;
            if (Math.Abs(p.Center.X - _centro.X) > 1500f) { p.position.X = _centro.X - p.width / 2f; p.velocity.X = 0f; dx = 0f; _mbXAntes = p.Center.X; _mbTele++; }
            for (int i = 0; i < Main.maxNPCs; i++) { NPC n = Main.npc[i]; if (n != null && n.active && !n.friendly && !n.townNPC && Vector2.DistanceSquared(n.Center, p.Center) < 810000f) n.active = false; }
            int tipoOjo = ModContent.ProjectileType<global::AethonMod.Content.Projectiles.SirvienteDeOjoEterno>();
            if (t == 60)
            {
                for (int i = 0; i < 6; i++)
                {
                    int id = Projectile.NewProjectile(p.GetSource_FromThis(), p.Center + new Vector2(40f * i, -90f), Vector2.Zero, tipoOjo, 10, 0f);
                    if (id >= 0 && id < Main.maxProjectiles) Main.projectile[id].owner = p.whoAmI;
                }
                Registrar("MBANCO v6.217: nacen 6 ojos del muñeco (proyectil " + tipoOjo + ")");
            }
            // EL MANÁ: el juego re-clampa el del muñeco a su máximo viejo (20)
            // en cuanto puede; se pone justo antes de cada llamada al gancho,
            // como hace la sonda de la montura.
            if (t == 100 || t == 108 || t == 200 || t == 208) { Mana217(p, 400); LlamarAlGancho217(p, "Right"); }
            if (t == 104 || t == 204) { Mana217(p, 400); LlamarAlGancho217(p, ""); }
            if (t == 112) { Mana217(p, 200); LlamarAlGancho217(p, "Left"); _mbManaTrasGirar = p.statMana; }
            if (t == 116) { Mana217(p, 200); LlamarAlGancho217(p, "LeftUp"); _mbManaTrasDiagonal = p.statMana; }
            if (t == 108)
            {
                Vector2 r = global::AethonMod.Content.Mounts.MonturaAndarEstelar.DashRumbo;
                Registrar("v6.217 · EL DASH por el doble-toque de D (los gatillos del teclado del propio mod, t=100 y t=108): VueloDash=" + global::AethonMod.Content.Mounts.MonturaAndarEstelar.VueloDash + " · maná=" + p.statMana + " (de 400) · rumbo=(" + r.X.ToString("0.00") + ", " + r.Y.ToString("0.00") + ")");
                if (!global::AethonMod.Content.Mounts.MonturaAndarEstelar.VueloDash || p.statMana != 200 || r.X < 0.99f) FalloSonda(S217, "el doble-toque no activó la embestida o el pago no es 200 (maná " + p.statMana + ")");
            }
            if (t == 112)
            {
                Vector2 r = global::AethonMod.Content.Mounts.MonturaAndarEstelar.DashRumbo;
                Registrar("v6.217 · DURANTE la embestida se pulsa A (t=112): el rumbo pasa a (" + r.X.ToString("0.00") + ", " + r.Y.ToString("0.00") + ")");
                if (r.X > -0.99f) FalloSonda(S217, "la embestida bloquea el mando: sigue el rumbo viejo tras pulsar la otra dirección");
                if (_mbManaTrasGirar != 200) FalloSonda(S217, "girar la embestida volvió a cobrar maná: " + _mbManaTrasGirar);
            }
            if (t == 116)
            {
                Vector2 r = global::AethonMod.Content.Mounts.MonturaAndarEstelar.DashRumbo;
                Registrar("v6.217 · DURANTE la embestida se pulsa A+W (t=116): el rumbo pasa a (" + r.X.ToString("0.00") + ", " + r.Y.ToString("0.00") + ")");
                if (Math.Abs(r.X + 0.707f) > 0.06f || Math.Abs(r.Y + 0.707f) > 0.06f) FalloSonda(S217, "la embestida no acepta la diagonal");
                if (_mbManaTrasDiagonal != 200) FalloSonda(S217, "la diagonal de la embestida volvió a cobrar maná: " + _mbManaTrasDiagonal);
            }
            if (t >= 119 && t <= 128) p.controlLeft = true;
            if (t >= 121 && t <= 126) { _mbIzq += dx; if (dx >= -10.5f) _mbXMal++; }
            if (t >= 135 && t <= 300) p.controlRight = true;
            if (t >= 280 && t <= 292) { _mbCru += dx; if (dx <= 0f || dx > 10.3f) _mbXMal++; }
            if (t >= 211 && t <= 219) { _mbDer += dx; if (dx <= 10.5f) _mbXMal++; }
            if (t == 160)
            {
                bool sigue = global::AethonMod.Content.Mounts.MonturaAndarEstelar.VueloDash || global::AethonMod.Content.Mounts.MonturaAndarEstelar.DashCorto > 0;
                Registrar("v6.217 · a t=160 (52 t tras nacer): la embestida ya terminó sola=" + !sigue + " · maná=" + p.statMana);
                if (sigue) FalloSonda(S217, "la embestida no termina sola");
            }
            if (t == 208)
            {
                bool activa = global::AethonMod.Content.Mounts.MonturaAndarEstelar.VueloDash;
                Registrar("v6.217 · LA REACTIVACIÓN (doble-toque D en t=200 y t=208, maná puesto a 400 justo antes de cada toque): VueloDash=" + activa + " · maná=" + p.statMana);
                if (!activa || p.statMana != 200) FalloSonda(S217, "la embestida no se puede reactivar tras terminar (maná " + p.statMana + ")");
            }
            if (t == 245)
            {
                bool sigue = global::AethonMod.Content.Mounts.MonturaAndarEstelar.VueloDash;
                Registrar("v6.217 · a t=245 la segunda embestida terminó sola=" + !sigue + " · maná=" + p.statMana);
                if (sigue) FalloSonda(S217, "la segunda embestida no termina sola");
            }
            if (t >= 360 && t <= 480) VentanaDeOjos(p);
            if (t == 481) CierreDeOjos(true);
            PruebaDelRelojDeLaOrbita(p, t);
            DiagnosticoDeOjos217(p, t);
            if (t == 500) { p.mount.Dismount(p); Registrar("v6.217 · el muñeco se baja (Dismount): montado=" + p.mount.Active); }
            if (t >= 600 && t <= 720) VentanaDeOjos(p);
            if (t == 722) CierreDeOjos(false);
            if (!_mbCerrado && t >= 730)
            {
                _mbCerrado = true;
                float izq = _mbIzq / 6f, der = _mbDer / 9f, cru = _mbCru / 13f;
                Registrar("v6.217 · EL EJE X DEL JUEGO (desplazamiento por tick): con A durante la embestida " + izq.ToString("0.00") + " (negativo = va hacia la izquierda, por encima del crucero de 9,9) · con D durante la segunda embestida " + der.ToString("0.00") + " · con D tras la embestida " + cru.ToString("0.00") + " · ticks fuera de ley=" + _mbXMal + " · teletransportes del banco=" + _mbTele + " · errores del gancho=" + _mbGanchoError);
                if (_mbXMal > 0) FalloSonda(S217, "el movimiento durante/después de la embestida no es el esperado: " + _mbXMal + " ticks fuera de ley");
                if (_mbGanchoError > 0) FalloSonda(S217, "la llamada directa al gancho del mod falló " + _mbGanchoError + " veces: el banco del teclado no es concluyente");
            }
            if (t >= 750) { CierreMBanco(); Terminar(_sondaFallos > 0 ? 6 : 0); }
        }

        private static void CierreMBanco()
        {
            try { Informe(null); }
            catch { StringBuilder sb = new StringBuilder(); sb.AppendLine("AETHON — ARNÉS v6.217 · modo mbanco"); sb.AppendLine("NaN=" + _nan + " · VIOLACIONES DEL LOTE: " + _firmasViolacion.Count + " · fallos de sonda=" + _sondaFallos); foreach (string l in _lineas) sb.AppendLine(l); Directory.CreateDirectory(Salida); File.WriteAllText(Path.Combine(Salida, _nombre + "_informe.txt"), sb.ToString()); }
        }

        // ═══ P6: LA INMUNIDAD AL VACÍO ═══
        private static void PasoVacio()
        {
            Player p = Main.player[0];
            int t = _tick;
            int quemadura = ModContent.BuffType<global::AethonMod.Content.Buffs.QuemaduraVacioExterior>();
            int anclaTipo = ModContent.ProjectileType<global::AethonMod.Content.Projectiles.AuraJuicio2Ancla>();
            p.active = true; p.dead = false;
            if (t == 45) p.armor[3] = new Item(ModContent.ItemType<global::AethonMod.Content.Items.Accessories.AuraDeJuicio2>());
            p.Center = _centro; p.velocity = Vector2.Zero;
            if (t <= 59) return;
            string[] nombres = { "Aethon Sellado", "Aethon Recuerdo (AethonRecuerdo)", "Aethon Recuerdo (Oscuro)", "El Recuerdo Completo", "el testigo (limo azul)" };
            int[] tipos = { ModContent.NPCType<AethonSellado>(), ModContent.NPCType<AethonRecuerdo>(), ModContent.NPCType<AethonRecuerdoOscuro>(), ModContent.NPCType<AethonRecuerdoCompleto>(), NPCID.BlueSlime };
            Vector2[] sitio = { new Vector2(150f, -220f), new Vector2(-170f, -260f), new Vector2(-60f, -330f), new Vector2(60f, -330f), new Vector2(130f, -30f) };
            if (t == 60)
            {
                for (int i = 0; i < 5; i++)
                {
                    Vector2 xy = _centro + sitio[i];
                    _vacioIdx[i] = NPC.NewNPC(p.GetSource_FromThis(), (int)xy.X, (int)xy.Y, tipos[i]);
                    _vacioPos[i] = xy - new Vector2(0f, 40f);
                }
            }
            if (t == 62)
            {
                for (int i = 0; i < 5; i++)
                {
                    NPC n = Main.npc[_vacioIdx[i]];
                    if (n == null || !n.active) { FalloSonda(S217, nombres[i] + " no nació en el banco"); continue; }
                    _vacioInmune[i] = n.buffImmune[quemadura];
                    n.AddBuff(quemadura, 300, false); bool puesta = n.HasBuff(quemadura);
                    _vacioDirecta[i] = puesta || n.HasBuff(quemadura);
                    _vacioVida[i] = n.lifeMax;
                    Registrar("v6.217 · VACÍO · " + nombres[i] + ": buffImmune[Quemadura del Vacío]=" + _vacioInmune[i] + " · AddBuff(Quemadura, 300) " + (_vacioDirecta[i] ? "FUE ACEPTADO (mal)" : "rechazado"));
                }
            }
            for (int i = 0; i < 5; i++)
            {
                NPC n = Main.npc[_vacioIdx[i]];
                if (n == null || !n.active)
                {
                    if (i < 4 && t % 60 == 0) { Vector2 xy = _centro + sitio[i]; _vacioIdx[i] = NPC.NewNPC(p.GetSource_FromThis(), (int)xy.X, (int)xy.Y, tipos[i]); }
                    continue;
                }
                n.Center = _vacioPos[i]; n.velocity = Vector2.Zero;
                _vacioVivos[i]++;
                if (t == 120 && i < 4)
                {
                    for (int s = 0; s < n.buffType.Length; s++) if (n.buffType[s] == 0) { n.buffType[s] = quemadura; n.buffTime[s] = 300; break; }
                }
                global::AethonMod.Content.Globals.VacioGlobalNPC v = n.GetGlobalNPC<global::AethonMod.Content.Globals.VacioGlobalNPC>();
                if (i < 4)
                {
                    bool marcado = v.DentroDelCampo || v.DuenoVacio > 0 || v.IntensidadQuemadura > 0f || v.VisualQuemadura > 0f || v.CercaniaLocal > 0f || n.lifeRegen < 0;
                    if (marcado) _vacioMarcado[i]++;
                    if (t >= 150 && n.HasBuff(quemadura)) _vacioRed[i] = true;
                }
                else
                {
                    if (n.HasBuff(quemadura)) _vacioTestigoArde++;
                    if (n.lifeRegen < 0) _vacioTestigoRegen++;
                    _vacioTestigoVidaMin = Math.Min(_vacioTestigoVidaMin, n.life);
                }
            }
            if (iAncla(t, anclaTipo, p)) { _vacioAnclaTicks++; if (t % 30 == 0) _vacioRecorridos++; }
            _vacioTicks++;
            if (!_vacioCerrado && t >= 660)
            {
                _vacioCerrado = true;
                for (int i = 0; i < 4; i++)
                {
                    Registrar("v6.217 · VACÍO · " + nombres[i] + ": inmune=" + _vacioInmune[i] + " · AddBuff directo " + (_vacioDirecta[i] ? "aceptado (mal)" : "rechazado") + " · ticks con marca del aura=" + _vacioMarcado[i] + " de " + _vacioVivos[i] + " vivos · la quemadura metida a la fuerza " + (_vacioRed[i] ? "SIGUE (mal)" : "se borró sola") + " · vida " + _vacioVida[i] + "→" + (Main.npc[_vacioIdx[i]] != null && Main.npc[_vacioIdx[i]].active ? "" + Main.npc[_vacioIdx[i]].life : "?"));
                    if (!_vacioInmune[i]) FalloSonda(S217, nombres[i] + " no es inmune a la quemadura del vacío");
                    if (_vacioDirecta[i] || _vacioMarcado[i] > 0 || _vacioRed[i]) FalloSonda(S217, "el aura del vacío afectó a " + nombres[i]);
                }
                Registrar("v6.217 · VACÍO · el testigo: ticks ardiendo=" + _vacioTestigoArde + " · con lifeRegen negativo=" + _vacioTestigoRegen + " · vida mínima=" + (_vacioTestigoVidaMin == int.MaxValue ? -1 : _vacioTestigoVidaMin) + " · el ancla del aura viva " + _vacioAnclaTicks + " t de " + _vacioTicks + " · recorridos de su IA=" + _vacioRecorridos + " · errores=" + _vacioError + " " + _vacioErrorTexto);
                // v6.233 — la convención del guion: el RESUMEN con el veredicto.
                // Cuatro figuras (inmune, AddBuff rechazado, sin marca del aura y
                // la quemadura forzada se borró) más el testigo (tiene que arder).
                int bien217 = 0, mal217 = 0;
                for (int i = 0; i < 4; i++)
                {
                    bool ok = _vacioInmune[i] && !_vacioDirecta[i] && _vacioMarcado[i] == 0 && !_vacioRed[i];
                    if (ok) bien217++; else mal217++;
                }
                if (_vacioTestigoArde > 0) bien217++; else mal217++;
                Registrar("v6.217 · VACIO · RESUMEN: " + (bien217 + mal217) + " comprobaciones · BIEN " + bien217
                    + " · MAL " + mal217 + " · resultado: " + (mal217 == 0 ? "VERDE" : "ROJO"));
                if (_vacioTestigoArde < 30 || _vacioTestigoRegen < 30) FalloSonda(S217, "el testigo no ardió: el banco no ejerció el aura (" + _vacioErrorTexto + ")");
                if (_vacioRecorridos == 0) FalloSonda(S217, "el ancla del aura no llegó a vivir");
            }
            if (t >= 720)
            {
                try { Informe(null); }
                catch { StringBuilder sb = new StringBuilder(); sb.AppendLine("AETHON — ARNÉS v6.217 · modo vacio"); sb.AppendLine("NaN=" + _nan + " · VIOLACIONES DEL LOTE: " + _firmasViolacion.Count + " · fallos de sonda=" + _sondaFallos); foreach (string l in _lineas) sb.AppendLine(l); Directory.CreateDirectory(Salida); File.WriteAllText(Path.Combine(Salida, _nombre + "_informe.txt"), sb.ToString()); }
                Terminar(_sondaFallos > 0 ? 6 : 0);
            }
        }

        private static bool iAncla(int t, int anclaTipo, Player p)
        {
            bool vista = false;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile pr = Main.projectile[i];
                if (pr == null || !pr.active || pr.type != anclaTipo) continue;
                vista = true;
                if (t % 30 != 0) continue;
                int mi = Main.myPlayer;
                try { Main.myPlayer = p.whoAmI; pr.AI(); }
                catch (Exception ex) { if (_vacioError == 0) _vacioErrorTexto = ex.GetType().Name + ": " + ex.Message; _vacioError++; }
                finally { Main.myPlayer = mi; }
            }
            return vista;
        }
    }

    public class OjosV6217 : GlobalProjectile
    {
        public override bool PreAI(Projectile projectile)
        {
            ArnesSistema.AntesDeLaIaDelOjo(projectile);
            return true;
        }

        public override void AI(Projectile projectile)
        {
            ArnesSistema.LosOjosDelMuñeco(projectile);
        }

        public override void PostAI(Projectile projectile)
        {
            ArnesSistema.DespuesDeLaIaDelOjo(projectile);
        }
    }
}
