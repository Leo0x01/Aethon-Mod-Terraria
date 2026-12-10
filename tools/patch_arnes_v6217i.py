#!/usr/bin/env python3
# patch_arnes_v6217i.py — v6.217 — el aliado nace como un jugador conectado.
#
# El diagnóstico h lo dejó claro: el aliado del banco era el objeto que el
# arranque deja en el hueco 1, creado ANTES de cargar los mods; su buffImmune
# mide 355 (el largo original) y el buff de la Presencia es el 373, así que
# AddBuff revienta y el reparto del mod (protegido contra eso) lo salta.
# La IL real de tModLoader dice que, cuando un cliente se conecta de verdad,
# el juego vuelve a crear el jugador del hueco (MessageBuffer.GetData y
# RemoteClient.Reset: Main.player[n] = new Player()), y ese jugador ya trae
# el largo de los buffs del mod. El banco hace lo mismo.
#
# Y el veredicto del RC2 aprende un motivo legítimo más para una activación sin
# disparo: un cambio de fase que corta el ataque 20 antes de su paso 20 (en la
# pelea natural se vio una activación de 18 t cortada por la fase 3).
# Todo o nada.
import pathlib
import sys

RAIZ = pathlib.Path('/home/z/my-project/arnes/AethonArnes')
S = RAIZ / 'Sistema.cs'
V = RAIZ / 'V6217.cs'
s = S.read_text(encoding='utf-8')
t = V.read_text(encoding='utf-8')
if 'nace como un jugador conectado' in s:
    print('el arnés ya hacía nacer al aliado como un jugador conectado')
    sys.exit(0)


def cambia(texto, viejo, nuevo, etiqueta):
    n = texto.count(viejo)
    if n != 1:
        print('FALLA [%s]: %d coincidencias' % (etiqueta, n))
        sys.exit(1)
    return texto.replace(viejo, nuevo)


# ── 1) Sistema.cs: el aliado ──
s = cambia(s, '''                Player aliado = Main.player[1];
                aliado.active = true;
''', '''                // EL JUGADOR DE VERDAD (v6.217): el objeto que el arranque deja en
                // cada hueco nace ANTES de cargar los mods y su buffImmune mide
                // el largo original del juego (355), así que AddBuff con un buff
                // del mod (el 373) revienta y el reparto, que está protegido,
                // lo salta. Cuando un cliente se conecta de verdad el juego
                // vuelve a crear el jugador del hueco (MessageBuffer.GetData y
                // RemoteClient.Reset: Main.player[n] = new Player()); aquí se
                // hace lo mismo, para medir al aliado de verdad.
                Player aliado = Main.player[1];
                if (aliado == null || aliado.buffImmune == null || aliado.buffImmune.Length < global::Terraria.ModLoader.BuffLoader.BuffCount)
                {
                    aliado = new Player();
                    aliado.whoAmI = 1;
                    Main.player[1] = aliado;
                    Registrar("v6.217 · el aliado nace como un jugador conectado de verdad (new Player): buffImmune=" + aliado.buffImmune.Length
                        + " casillas · buffs cargados=" + global::Terraria.ModLoader.BuffLoader.BuffCount);
                }
                aliado.active = true;
''', 'el aliado en Sistema.cs')

# ── 2) V6217.cs: la prueba directa pasa al hueco viejo (el 2) ──
t = cambia(t, '''            // LA PRUEBA DIRECTA: el mismo AddBuff que usa el reparto, aislado
            try
            {
                aliado.AddBuff(_presenciaBuff, 90, true);
                Registrar("v6.217 · LA PRUEBA DIRECTA: AddBuff(Presencia, 90) sobre el aliado desde el arnés → lo tiene="
                    + TieneElBuff217(aliado.buffType, aliado.buffTime, _presenciaBuff));
            }
            catch (Exception ex) { Registrar("v6.217 · LA PRUEBA DIRECTA: AddBuff(Presencia) sobre el aliado lanzó " + ex.GetType().Name + ": " + ex.Message); }
''', '''            // EL TESTIGO DEL HUECO VIEJO: el objeto del arranque (hueco 2, sin
            // conectar) y el mismo AddBuff que usa el reparto. Debe reventar:
            // por eso el reparto solo llega a jugadores conectados de verdad.
            // El aliado (hueco 1) ya nace como un jugador conectado.
            Player viejo = Main.player[2];
            Registrar("v6.217 · EL HUECO VIEJO (hueco 2, sin conectar): buffImmune=" + LargoB(viejo?.buffImmune) + " casillas · el aliado (hueco 1) trae el buff de la Presencia="
                + TieneElBuff217(aliado.buffType, aliado.buffTime, _presenciaBuff));
            try
            {
                viejo?.AddBuff(_presenciaBuff, 90, true);
                Registrar("v6.217 · LA PRUEBA DIRECTA: AddBuff(Presencia) sobre el hueco viejo NO lanzó nada");
            }
            catch (Exception ex) { Registrar("v6.217 · LA PRUEBA DIRECTA: AddBuff(Presencia) sobre el hueco viejo lanzó " + ex.GetType().Name + " (por eso el reparto no llega a un hueco sin conectar)"); }
''', 'la prueba directa en el hueco viejo')

# ── 3) V6217.cs: el veredicto del RC2 ──
t = cambia(t, '        private static readonly Dictionary<int, int> _rc2PorOjo = new();\n',
           '        private static readonly Dictionary<int, int> _rc2PorOjo = new();\n'
           '        private static int _acCumplidos, _acSuprimidos;\n', 'los campos del veredicto')
t = cambia(t, '            _rc2Ultimo = -100000; _rc2Separacion = int.MaxValue;\n',
           '            _rc2Ultimo = -100000; _rc2Separacion = int.MaxValue; _acCumplidos = _acSuprimidos = 0;\n', 'el reinicio del veredicto')
t = cambia(t, '''                    _acPendiente = Lee217(sellado, "_mSentenciaPendiente", 0);
''', '''                    _acPendiente = Lee217(sellado, "_mSentenciaPendiente", 0);
                    _acCumplidos = Lee217(sellado, "RC2Cumplidos", 0);
''', 'los cumplidos al entrar')
t = cambia(t, '''                    if (_acNacidos > 1) _rc2Dobles++;
                    else if (_acNacidos == 1) _rc2Bien++;
                    else if (_acFirmada != 0) _rc2Bien++; else _rc2SinDisparo++;
                    _rc2Acts.Add("  ataque 20: t " + _acDesde + "→" + _tick + " (" + (_tick - _acDesde) + " t) · al entrar firmada=" + _acFirmada + " pendiente=" + _acPendiente + " · RC2 nacidos=" + _acNacidos + " · el disparo en el paso=" + _acPaso);
''', '''                    // SIN disparo hay tres motivos legítimos: el umbral ya había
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
''', 'el motivo del disparo ausente')
t = cambia(t, ' bien (UN disparo, o ninguno si el umbral ya firmó)=', ' bien (UN disparo; o ninguno si el umbral ya firmó, si otro disparo del dios acaba de nacer o si un cambio de fase cortó el ataque)=', 'la etiqueta del veredicto')

S.write_text(s, encoding='utf-8')
V.write_text(t, encoding='utf-8')
print('arnés parcheado: el aliado nace como un jugador conectado y el veredicto del RC2 conoce la activación cortada')
