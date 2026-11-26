# Previsualizador de bosques

Genera imágenes PNG y un resumen de texto de los mapas procedurales de bosque (`Core/Forest.cs`) a partir de las recetas de `Juego/Assets/Resources/Encargos/`, sin abrir Unity.

## Cómo correrlo

Desde la raíz del repositorio:

```powershell
dotnet run --project herramientas/bosque
```

## Salida

Escribe en `herramientas/bosque/salida/`:
- Un PNG `{id_mapa}_{semilla}.png` por cada receta con bioma `forest` y semillas `1`, `2` y `3` (8 píxeles por celda, norte arriba).
- `bosques.txt` con porcentaje transitable, distancia al campamento, cantidad de props y conteo de puntos (`Spots`) por imagen.

## Leyenda

- **Suelo**:
  - **Espesura (`Thicket`)**: verde oscuro
  - **Bosque profundo (`Woods`)**: verde oscuro medio (transitable, con troncos en su interior)
  - **Pasto (`Grass`)**: verde claro
  - **Sendero (`Trail`)**: beige claro
  - **Camino (`Path`)**: marrón
  - **Agua poco profunda / vado / arroyo (`Shallow`)**: celeste
  - **Río profundo (`Deep`)**: azul oscuro
  - **Puente (`Bridge`)**: madera ocre
  - **Campo (`Field`)**: amarillo
  - **Casa (`Building`)**: marrón rojizo
  - **Cerco (`Fence`)**: marrón oscuro
- **Props**:
  - **Árbol (`Tree`)**: círculo verde muy oscuro grande con punto central oscuro
  - **Pino (`Pine`)**: rombo verde azulado oscuro grande con punto central oscuro
  - **Arbusto (`Bush`)**: punto verde oliva
  - **Roca (`Rock`)**: punto gris
  - **Casa (`House`)**: marco marrón oscuro
  - **Poste de cerco (`FencePost`)**: punto marrón oscuro
- **Lugares (`Spots`)**:
  - **Entrada (`Entrance`)**: cuadrado blanco
  - **Campamento (`Camp`)**: cuadrado rojo
  - **Patrulla (`Patrol`)**: cuadrado naranja
  - **Granja (`Farm`)**: cuadrado amarillo
  - **Puente (`Bridge`)**: cuadrado hueco blanco
  - **Claro extra (`Clearing`)**: cuadrado verde menta
- **Recursos (puntos pequeños con borde oscuro)**:
  - **Hierbas (`Herb`)**: verde brillante
  - **Madera (`Wood`)**: ámbar / marrón cálido
  - **Piedra (`Stone`)**: gris claro
  - **Pesca (`Fish`)**: cian
  - **Objeto (`Item`)**: magenta
