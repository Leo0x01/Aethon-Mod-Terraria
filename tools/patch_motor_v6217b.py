#!/usr/bin/env python3
# patch_motor_v6217b.py — v6.217 — LA LEY DEL RAYO CONCENTRADO: un disparo por ciclo.
#
# El banco del arnés pilló el doble que faltaba: al entrar en la fase 3 el ojo de
# la Ira (OjoDelSelloMinion) firma SU rayo 2 t antes de que acabe el rugido, y al
# acabar el rugido la sentencia del umbral firma otro. La regla: ningún RC2 del
# dios nace si otro del MISMO dios nació hace menos de 90 t (1,5 s). Vale en los
# tres sitios que lo disparan: la sentencia del umbral, el disparo del ataque 20
# y el ojo del sello. Todo o nada: si un ancla no casa, no se escribe nada.
import pathlib
import sys

M = pathlib.Path('/home/z/my-project/mod/Aethon-Mod-Terraria/AethonMod/Content/NPCs')
MOTOR = M / 'AethonSelladoMotorDivino.cs'
OJO = M / 'OjoDelSelloMinion.cs'

CAMPOS = '''        private bool _mSentenciaYaFirmada;
'''

CAMPOS_NUEVO = '''        private bool _mSentenciaYaFirmada;
        // v6.217 — LA LEY DEL RAYO CONCENTRADO: UN disparo por ciclo. Aquí
        // queda el tick en que nació el último RC2 del dios —el del umbral,
        // el de la piscina o el del ojo del sello—. Si otro nació hace menos
        // de VENTANA_RC2, el que iba a salir ya está cumplido y no nace.
        // Era lo que pasaba al entrar en la fase 3: el ojo de la Ira firmaba
        // SU rayo 2 t antes de que acabara el rugido y la sentencia del
        // umbral firmaba otro pegado a él (dos rayos seguidos).
        private uint _mUltimoRC2Tick;
        private bool _mHayRC2;
        private const uint VENTANA_RC2 = 90u;   // 1,5 s
        /// <summary>Cuántos disparos no nacieron porque otro del dios acababa
        /// de salir (la prueba de que la ley trabaja; la lee el arnés).</summary>
        internal int RC2Cumplidos;
        /// <summary>True si un RC2 de este dios nació hace menos de VENTANA_RC2.</summary>
        internal bool RC2RecienNacido
            => _mHayRC2 && Main.GameUpdateCount - _mUltimoRC2Tick < VENTANA_RC2;
        /// <summary>Lo llama todo punto que hace nacer un RC2 de este dios.</summary>
        internal void AnotarRC2() { _mUltimoRC2Tick = Main.GameUpdateCount; _mHayRC2 = true; }
        /// <summary>Lo llama el que no dispara porque el rayo del ciclo ya nació.</summary>
        internal void AnotarRC2Cumplido() { RC2Cumplidos++; }
'''

FIRMA_VIEJO = '''                // el daño de la sentencia crece con la fase (1,25 × 1,35^fase)
                float mod = faseSentencia >= 3 ? 1.35f * 1.45f : 1.35f;
                Sello.RayoConcentradoDelDiosProjectile.Spawn(NPC, NPC, NPC.Center,
                    DañoDivino(mod), (int)NPC.ai[1]);
                SonarJefe("Sellado_Presagio", 1.0f);
'''

FIRMA_NUEVO = '''                // v6.217 — UN disparo por ciclo: si un RC2 del dios acaba de
                // nacer (el ojo del sello, al terminar su ceremonia), la
                // sentencia del umbral ya está cumplida y no sale un segundo
                // rayo pegado al primero. La sacudida y la viñeta del cambio
                // de fase siguen igual.
                if (!RC2RecienNacido)
                {
                    // el daño de la sentencia crece con la fase (1,25 × 1,35^fase)
                    float mod = faseSentencia >= 3 ? 1.35f * 1.45f : 1.35f;
                    Sello.RayoConcentradoDelDiosProjectile.Spawn(NPC, NPC, NPC.Center,
                        DañoDivino(mod), (int)NPC.ai[1]);
                    AnotarRC2();
                    SonarJefe("Sellado_Presagio", 1.0f);
                }
                else AnotarRC2Cumplido();   // la ley: el rayo de este ciclo ya nació
'''

PISCINA_VIEJO = '''            if (_mPaso == 20 && EsHost && Main.netMode != NetmodeID.MultiplayerClient && !esDelUmbral)
            {
                // ══ EL RC2 DEL GRIMORIO, DISPARADO POR EL DIOS ══
                Sello.RayoConcentradoDelDiosProjectile.Spawn(NPC, NPC, NPC.Center,
                    DañoDivino(1.35f), (int)NPC.ai[1]);
                SonarJefe("Sellado_Rugido", 0.8f, pitch: -0.2f);
'''

PISCINA_NUEVO = '''            // v6.217 — y tampoco nace pegado a otro del mismo dios (la ley del
            // RC2: un disparo por ciclo — véase VENTANA_RC2).
            if (_mPaso == 20 && EsHost && Main.netMode != NetmodeID.MultiplayerClient && !esDelUmbral)
            {
                if (RC2RecienNacido) AnotarRC2Cumplido();   // la ley: el rayo de este ciclo ya nació
                else
                {
                    // ══ EL RC2 DEL GRIMORIO, DISPARADO POR EL DIOS ══
                    Sello.RayoConcentradoDelDiosProjectile.Spawn(NPC, NPC, NPC.Center,
                        DañoDivino(1.35f), (int)NPC.ai[1]);
                    AnotarRC2();
                    SonarJefe("Sellado_Rugido", 0.8f, pitch: -0.2f);
'''

OJO_VIEJO = '''                        Projectiles.Jefes.RayoConcentradoDelDiosProjectile.Spawn(
                            dios, NPC, NPC.Center, (int)(dios.damage * 1.30f),
                            (int)dios.ai[1]);   // el reloj del dios viaja en ai[1] (RelojCoreo)
                        Terraria.Audio.SoundEngine.PlaySound(
                            SoundID.Item122.WithPitchOffset(-0.9f).WithVolumeScale(0.9f), NPC.Center);
'''

OJO_NUEVO = '''                        // v6.217 — LA LEY DEL RAYO CONCENTRADO (un disparo por
                        // ciclo): si el dios acaba de firmar SU sentencia (el
                        // umbral de fase), la ceremonia del ojo ya está
                        // cumplida y no nace un segundo rayo pegado al primero.
                        global::AethonMod.Content.NPCs.AethonSellado sellado =
                            dios.ModNPC as global::AethonMod.Content.NPCs.AethonSellado;
                        if (sellado == null || !sellado.RC2RecienNacido)
                        {
                            Projectiles.Jefes.RayoConcentradoDelDiosProjectile.Spawn(
                                dios, NPC, NPC.Center, (int)(dios.damage * 1.30f),
                                (int)dios.ai[1]);   // el reloj del dios viaja en ai[1] (RelojCoreo)
                            if (sellado != null) sellado.AnotarRC2();
                            Terraria.Audio.SoundEngine.PlaySound(
                                SoundID.Item122.WithPitchOffset(-0.9f).WithVolumeScale(0.9f), NPC.Center);
                        }
                        else sellado.AnotarRC2Cumplido();   // la ley: el rayo de este ciclo ya nació
'''


def cambia(texto, viejo, nuevo, etiqueta):
    n = texto.count(viejo)
    if n != 1:
        print('FALLA [%s]: %d coincidencias' % (etiqueta, n))
        sys.exit(1)
    return texto.replace(viejo, nuevo)


motor = MOTOR.read_text(encoding='utf-8')
if 'RC2RecienNacido' in motor:
    print('el motor ya tenía la ley del RC2')
else:
    for nombre in ('RC2RecienNacido', 'AnotarRC2', 'VENTANA_RC2', '_mUltimoRC2Tick', 'RC2Cumplidos'):
        if nombre in motor:
            print('FALLA: el motor ya usa el nombre', nombre)
            sys.exit(1)
    motor = cambia(motor, CAMPOS, CAMPOS_NUEVO, 'campos')
    motor = cambia(motor, FIRMA_VIEJO, FIRMA_NUEVO, 'sentencia del umbral')
    motor = cambia(motor, PISCINA_VIEJO, PISCINA_NUEVO, 'disparo del ataque 20')
    MOTOR.write_text(motor, encoding='utf-8')
    print('motor parcheado: campos + sentencia del umbral + disparo del ataque 20')

ojo = OJO.read_text(encoding='utf-8')
if 'RC2RecienNacido' in ojo:
    print('el ojo ya tenía la ley del RC2')
else:
    ojo = cambia(ojo, OJO_VIEJO, OJO_NUEVO, 'el disparo del ojo del sello')
    OJO.write_text(ojo, encoding='utf-8')
    print('ojo del sello parcheado')
