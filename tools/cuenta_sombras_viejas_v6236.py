# v6.236 — cuántas sombras de la página había ANTES en el telón del mundo
# interior (la v6.235 repetía la población de cada capa en cada PERÍODO del
# ancho de la pantalla) frente a las de AHORA (la población entera, máximo 11).
PER_LEJOS, PER_MEDIO, PER_CERCA = 900.0, 760.0, 640.0


def reparto_viejo(total):
    """La tabla CapaDeSombras de la v6.235."""
    if total <= 1:
        return total, 0, 0
    if total == 2:
        return 1, 1, 0
    if total == 3:
        return 2, 1, 0
    if total == 4:
        return 2, 1, 1
    if total == 5:
        return 3, 1, 1
    lejos = max(6, round(total * 0.50))
    medio = max(4, round(total * 0.30))
    cerca = max(2, total - lejos - medio)
    suma = lejos + medio + cerca
    while suma > total:
        if lejos > 6 and lejos >= medio and lejos >= cerca:
            lejos -= 1
        elif medio > 4:
            medio -= 1
        elif cerca > 2:
            cerca -= 1
        else:
            break
        suma -= 1
    return lejos, medio, cerca


def vivas_viejas(total, w=1920.0):
    """Los bucles de la v6.235: reps = w/per + 4 periodos, del −2 al reps−2."""
    lejos, medio, cerca = reparto_viejo(total)
    suma = 0
    for cupo, per in ((lejos, PER_LEJOS), (medio, PER_MEDIO), (cerca, PER_CERCA)):
        reps = int(w / per) + 4
        periodos = reps - 2 - (-2) + 1          # el bucle «for rep = -2 .. reps-2»
        visibles = min(periodos, int(w / per) + 2)   # los que tocan la pantalla
        suma += cupo * visibles
    return suma, (lejos, medio, cerca)


NUEVO = {1: (1, 0, 0), 2: (1, 1, 0), 3: (2, 1, 0), 4: (2, 1, 1), 5: (3, 1, 1), 6: (3, 2, 1),
         7: (4, 2, 1), 8: (4, 2, 2), 9: (5, 2, 2), 10: (5, 3, 2), 11: (6, 3, 2)}

for total in (1, 6, 11, 20, 30):
    viejas, capas = vivas_viejas(total)
    nuevo = NUEVO.get(min(total, 11))
    print(f"población {total:>2}: antes ~{viejas:>3} sombras dibujadas en pantalla (reparto {capas}) · "
          f"ahora {sum(nuevo)} (reparto {nuevo})")
