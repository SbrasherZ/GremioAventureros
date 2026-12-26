# Auditoría de recursos 3D — v0.3.1

Medido con Blender 5.2.1 sobre los FBX, sin guardar nada. Se midieron 27 modelos de 1.086; el resto se evaluó por peso y ajustes de importación. No se comprobó deformación en movimiento ni cortes entre piezas.

## 1. Mediciones

| Modelo | Triángulos | Mallas | Materiales | Claves de forma | Huesos |
|---|---:|---:|---:|---:|---:|
| Mascotas (8 modelos) | 1.152–1.544 | 1 | 3–4 | 0 | **0** |
| Muralla v1 / v3 / v5 | 1.156 / 156 / 400 | 1 | 2–3 | 0 | 0 |
| Mostrador de misiones | 4.580 | 1 | **9** | 0 | 0 |
| Tablón / Yunque / Maniquí | 928 / 604 / 656 | 1 | 4 | 0 | 0 |
| Altar de purificación | 1.668 | 1 | 4 | 0 | 0 |
| Mesa | 3.560 | **27** | 6 | 0 | 0 |
| Silla | 2.104 | **18** | 4 | 0 | 0 |
| Fuente | 2.560 | 10 | 2 | 0 | 0 |
| Cofre de jefe / Santuario | 440 / 860 | 1 | 3–4 | 0 | 0 |
| Vestido de maga | **48.196** | 1 | 7 | 91 | 59 |
| Pecho de cuero común | **30.899** | 1 | 4 | 25 | 59 |
| Duende | 20.326 | 5 | 5 | 9 | 37 |
| Cuerpo femenino / masculino | 22.150 / 10.508 | 1 | 10 | 126 / 111 | 59 / 55 |
| Pelo alborotado | 24.788 | 1 | 3 | 0 | **97** |

Todos los modelos medidos tienen UV. Las escalas son razonables en metros.

## 2. Lectura

- **Personaje vestido**: cuerpo, pelo, vestido y accesorios pueden superar 95.000 triángulos. Aceptable en primer plano, caro con una multitud. El costo real por cuadro no se midió.
- **Mesa y silla**: 27 y 18 mallas sueltas por mueble. Si el código no las une al colocarlas, multiplican el trabajo por objeto. Comprobar en Unity.
- **Muebles, mascotas y murallas**: la geometría es barata; su problema es de forma, no de rendimiento.
- **Peso**: FBX de armaduras 1.496 MB en 601 archivos. Los mayores: `banador_slingshot_f` 28,5 MB, `UAL2` 23,7, `UAL1` 22,7, `banador_competicion` 16,7, `corse` 16, `bustier` 15,2.
- El peso alto en prendas pequeñas coincide con muchas claves de forma: revisar cuáles no mueven nada.

## 3. Clasificación

| Recurso | Categoría | Motivo |
|---|---|---|
| Armaduras y vestidos | **Optimización** | Calidad visual buena; reducir texturas, claves vacías y agregar versión lejana |
| Cuerpos y pelo | **Optimización** | Versión lejana; menos huesos de pelo a distancia |
| Trajes de baño y lencería | **Optimización** | Peso desproporcionado para su función |
| Mesa, silla, fuente | **Optimización** | Unir mallas por material |
| Mostrador de misiones | **Optimización** | 9 materiales; juntar algunos |
| Duendes y lobos | **Retexturización** | La malla del duende alcanza; el acabado plástico no |
| Edificios y suelo | **Retexturización** | Bajar detalle fotográfico hacia el estilo de los personajes |
| Altar, tablón, yunque, maniquí | **Corrección menor** | Legibles; bordes, desgaste y material |
| Cofre de jefe, santuario | **Corrección menor** | Mirar en juego; la geometría es muy simple |
| Murallas v1, v3, v5 | **Reestructuración** | Módulos con volumen, base, adarve y deterioro |
| Casas del asedio | **Rehacer** | Son cubos creados por código |
| Mascota slime | **Corrección menor** | Silueta correcta y coherente |
| Perro, gato, lobo, zorro, búho | **Rehacer** | Esferas unidas, sin huesos ni animación |
| Dragón y grifo | **Rehacer, primero** | Alas de placa plana; el dragón es la compra más cara del juego |

Para las mascotas conviene partir de modelos gratuitos de uso comercial con esqueleto y animaciones, como ya se hace con los personajes, y adaptar el material.

## 4. Animación de mascotas

Hoy se desplazan con una curva en forma de ocho, deslizándose y sin tener en cuenta muebles. Aun con mejores modelos se verán mal sin caminar, reposo y ruta.

## 5. Importación

- 1.002 FBX importan animación genérica; muchos son objetos fijos. Desactivarla donde no haga falta (revisar por carpeta, no todo de una vez).
- Los modelos nuevos del gremio quedan legibles por CPU para sus colisiones: duplica memoria. Evaluar formas simples.

## 6. Licencias

- La mayoría está registrada en `Juego/Assets/Terceros/LEEME.md`. El duende es CC-BY y sus créditos se incluyen.
- Hay 4 clips `MX_*` de Mixamo en un repositorio **público**. Usarlos dentro del juego y repartir los archivos sueltos son cosas distintas: verificar las condiciones vigentes de Adobe y, ante la duda, sacarlos del repositorio público.
