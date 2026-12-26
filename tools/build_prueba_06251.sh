#!/usr/bin/env bash
# build_prueba_06251.sh — construye LA VERSIÓN DE PRUEBA JUGABLE 0.6.251 (la que
# se le da a un amigo): la misma 6.251 pero SIN nada de lo que se entrega al
# empezar — ni bolsas, ni esencias, ni regalos; cero items del mod en el
# inventario del jugador nuevo — y SIN recetas: todas las del mod mueren menos
# dos, el muñeco negro (5 maderas + 5 esencias) y el altar de ofrendas (20
# piedra + 2 estrellas caídas + 1 diamante); el libro consagrado se consagra
# en el altar, como siempre. Nada ocurre «de arranque»: el camino es el
# canónico — en la primera noche llega la bruma con el grimorio dormido
# (La Llegada), el jugador lo toma y desde entonces las criaturas sueltan
# esencias.
#
# La build es INDEPENDIENTE: se copia el fuente a una carpeta aparte, se vacía
# el kit de pruebas (JugadorDePruebas), se añade el sistema SinRecetasDePrueba,
# se pone la versión 0.6.251 y se compila con un XDG propio (no pisa el
# AethonMod.tmod de la versión real).
#   bash /home/z/my-project/scripts/build_prueba_06251.sh
set -u
W=/home/z/my-project/.work_aethon
ORIGEN=$W/Aethon-Mod-Terraria/AethonMod
DESTINO=$W/prueba06251/AethonMod
XDG=$W/xdg-prueba
export XDG_DATA_HOME=$XDG
export DOTNET_ROOT=$W/sdk
export PATH=$W/sdk:$PATH
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
RUNTIME=$W/xdg-run
mkdir -p "$RUNTIME" && chmod 700 "$RUNTIME"
export XDG_RUNTIME_DIR=$RUNTIME

TMOD=$XDG/Terraria/tModLoader/Mods/AethonMod.tmod
LOG=$W/build_prueba06251.log
NATIVES=$W/tml/tModLoader-Logs/Natives.log

echo "[prueba] copiando el fuente…"
rm -rf "$DESTINO"
mkdir -p "$(dirname "$DESTINO")"
( cd "$ORIGEN/.." && tar -cf - --exclude='obj' --exclude='bin' --exclude='.vs' AethonMod ) | ( cd "$(dirname "$DESTINO")" && tar -xf - )

echo "[prueba] vaciando el kit de entregas (JugadorDePruebas)…"
cat > "$DESTINO/Content/Players/JugadorDePruebas.cs" <<'FIN'
using Terraria;
using Terraria.ModLoader;

namespace AethonMod.Content.Players
{
    /// <summary>
    /// JugadorDePruebas — VERSIÓN DE PRUEBA JUGABLE (0.6.251).
    ///
    /// LA REGLA DE ESTA BUILD: nada se entrega al empezar. Ni las 9999
    /// esencias, ni el cofre del arsenal con sus veintinueve bolsas, ni las
    /// armas de regalo, ni los dummies. CERO items del mod en el inventario
    /// del jugador nuevo: aquí el único camino es el canónico — en la
    /// primera noche llega la bruma con el grimorio dormido (La Llegada,
    /// LaCaidaSistema), el jugador lo toma y desde entonces las criaturas
    /// sueltan esencias (EsenciaCorruptaDrops), con las que se fabrican el
    /// muñeco negro y el altar de la Consagración.
    ///
    /// (En la versión real de la casa este mismo archivo reparte el kit de
    /// pruebas: aquí su OnEnterWorld no entrega NADA.)
    /// </summary>
    public class JugadorDePruebas : ModPlayer
    {
        public override void OnEnterWorld()
        {
            // LA PRUEBA JUGABLE NO REGALA NADA (la letra de esta build):
            // vacío a propósito.
        }
    }
}
FIN

echo "[prueba] matando TODAS las recetas del mod (sólo quedan el muñeco negro y el altar)…"
cat > "$DESTINO/Content/Systems/SinRecetasDePrueba.cs" <<'FIN'
using Terraria;
using Terraria.ModLoader;

namespace AethonMod.Content.Systems
{
    // ======================================================================
    //  SinRecetasDePrueba — VERSIÓN DE PRUEBA JUGABLE (0.6.251): TODAS las
    //  recetas del mod mueren menos las DOS del camino de verdad:
    //
    //   · EL MUÑECO NEGRO (5 maderas + 5 esencias del Eterno): el muñeco de
    //     entrenamiento que recibe los ataques del grimorio.
    //   · EL ALTAR DE LA CONSAGRACIÓN (20 piedra + 2 estrellas caídas + 1
    //     diamante): en el altar se consagra el Tomo de hechizos (el que
    //     vende el Mago) pagando sus esencias, y nace EL LIBRO CONSAGRADO
    //     (la consagración es el sistema propio del altar,
    //     IUAltarDeOfrendas.ConsagrarElTomo — no es una receta, así que
    //     queda intacta).
    //
    //  Todo lo demás (las bolsas, las armas, las alas, las investigaciones…)
    //  ya no se fabrica en esta build.
    // ======================================================================
    public class SinRecetasDePrueba : ModSystem
    {
        public override void PostAddRecipes()
        {
            int muñeco = ModContent.ItemType<global::AethonMod.Content.Items.Llamados.MunecoNegro>();
            int altar = ModContent.ItemType<global::AethonMod.Content.Items.Altar.AltarDeOfrendas>();
            int matadas = 0;
            for (int i = 0; i < Recipe.maxRecipes; i++)
            {
                Recipe r = Main.recipe[i];
                if (r?.Mod?.Name != "AethonMod") continue;   // sólo las recetas DE ESTE mod
                if (r.createItem.type == muñeco || r.createItem.type == altar) continue;
                if (!r.Disabled) { r.DisableRecipe(); matadas++; }
            }
        }
    }
}
FIN

echo "[prueba] poniendo la versión 0.6.251…"
sed -i 's/^version = .*/version = 0.6.251/' "$DESTINO/build.txt"
sed -i 's/^displayName = .*/displayName = Aethon, the Eternal Grimoire — Playtest/' "$DESTINO/build.txt"
grep -E "^version|^displayName" "$DESTINO/build.txt"

echo "[prueba] compilando…"
mkdir -p "$(dirname "$TMOD")"
rm -f "$TMOD"; rm -f "$LOG"; : > "$NATIVES" 2>/dev/null
cd "$W/tml"
setsid nohup bash start-tModLoader.sh -build "$DESTINO" > "$LOG" 2>&1 < /dev/null &
for i in $(seq 1 240); do
  sleep 5
  if grep -q -E "Build failed|failed with|error CS" "$LOG" "$NATIVES" 2>/dev/null; then
    echo "[prueba] FALLÓ:"
    grep -h -E "error CS|Build failed|failed" "$LOG" "$NATIVES" 2>/dev/null | sed -E 's#^.*/AethonMod/##' | sort -u | head -20
    exit 1
  fi
  if [ -f "$TMOD" ] && grep -q "Compilation finished" "$LOG" 2>/dev/null; then
    echo "[prueba] LISTO: $(stat -c%s "$TMOD") B"
    md5sum "$TMOD" | cut -d' ' -f1
    exit 0
  fi
done
echo "[prueba] se acabó el tiempo sin compilación"
exit 2
