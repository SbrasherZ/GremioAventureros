# Previsualizador de cuevas

Genera imágenes PNG y un resumen de texto de las cuevas procedurales (`Core/Cave.cs`) sobre planes del director (`DungeonDirector.Plan`), sin abrir Unity.

## Cómo correrlo

Desde la raíz del repositorio:

```powershell
dotnet run --project herramientas/cueva
```

## Salida

Escribe en `herramientas/cueva/salida/`:
- 16 imágenes `cueva_{rango}_{dificultad}_{semilla}.png` (semillas 1 a 4 para `F 1.0`, `F 1.3`, `C 1.0` y `A 1.3`; 8 píxeles por celda; el norte arriba y la boca abajo).
- `cuevas.txt` con `plan.Describe()`, dimensiones, diseño (`Layout`), perfil de anchura (`Girth`), pendiente (`Slope`), espaciado (`Spacing`), tema (`Theme`), profundidad mínima y máxima, pasaje más largo en celdas, distancia total caminando de la boca al jefe por la espina, conteo de cada tipo de rasgo (`Features`), vetas por mineral con unidades totales, cámaras, pasajes, lazos, bifurcaciones con cierre y si hay arroyo.

## Leyenda de colores

- **Roca**: negro casi puro `(20, 18, 22)`
- **Suelo (biomas en parches)**: gris cálido (pelado), verde azulado (hongos), violeta (cristal), verde oscuro (musgo), marrón (derrumbe)
- **Sombreado por altura**: el suelo y el agua se oscurecen en las zonas más bajas y se aclaran en las más altas (rampa suave de brillo según `HeightAt(x, z)`)
- **Agua**: azul `(60, 110, 190)`
- **Vetas de mineral en la pared**:
  - **Cobre (`mineral_cobre`)**: naranja brillante `(255, 130, 30)`
  - **Hierro (`mineral_hierro`)**: azul pálido `(145, 215, 255)`
  - **Carbón (`carbon`)**: cuadrado negro con borde blanco
- **Rasgos del camino y cámaras**:
  - **Alcobas (`Alcove`)**: sin marca extra, se ven cavadas en la roca del pasaje
  - **Estalagmitas (`Stalagmites`)**: puntos oscuros sobre roca rodeada de suelo
  - **Rocas caídas (`FallenRocks`)**: barra marrón
  - **Huesos (`Bones`)**: punto blanco
  - **Telarañas (`Webs`)**: equis gris clara
  - **Charco de goteo (`DripPool`)**: punto azul claro
  - **Escalón (`Ledge`)**: marca roja
  - **Puente estrecho (`NarrowBridge`)**: barra cian
  - **Lugar de trampa (`TrapSpot`)**: cuadrado hueco amarillo
  - **Lugar de puzle (`PuzzleSpot`)**: cuadrado hueco magenta
- **Centros de cámara** (cuadrado 5×5): blanco (entrada), rojo (combate), verde (segura), dorado (cofre), rojo oscuro con borde blanco (jefe), magenta (núcleo)
- **Línea central de pasajes** (1 píxel): gris claro (tubo), naranja (cañón), amarillo (paso estrecho), cian (arroyo); punteada y más brillante cuando marca `Closes`
