# Estado del proyecto

Actualizado: 2026-11-17. Es el punto de partida para retomar en una conversación nueva. El detalle de cada tanda está en [TRABAJO_NOCTURNO.md](TRABAJO_NOCTURNO.md).

## Dónde estamos
Pre-alfa. El prototipo corre en Unity y el autor lo probó por primera vez el 2026-11-17: le gustó cómo se ve. Pruebas: 163 de reglas y 35 en modo Play, en verde. Hecho: estadísticas (siete, desde 1, 20 puntos al crear y 2 por nivel; `borradores/estadisticas.md`), panel de build en la arena (tecla C), correr con Shift y paso rápido con Espacio, prueba de balance entre las ocho clases. Hecho: golpes pesados que mandan a volar por el forcejeo en los dos sentidos, vuelo y derribo, peso en kilos, Fuerza ajustable en la arena (O/P), arcos y ballestas sin guardia; 25 modelos de Blender en `Juego/Assets/Models` (sin colocar en el juego). Tras la primera prueba del autor en la arena: un pesado por enemigo, el escudo detiene disparos de frente, carga con escudo del jefe, agarre de mazas y dagas corregido y vigor de los enemigos administrado según su pericia. Hecha la primera tanda de animación procedural (codos, rodillas y tobillos con IK en goblins y jefe, pies plantados, inclinación al recibir golpes), sin revisar a ojo por el autor. Hecho también el lote 1 de IA de enemigos (pericia, memoria corta, parry solo a pesados, finta del jugador; guía en `borradores/ia_enemigos.md`), sin probar a mano por el autor. Todo está en commits.

Construido:
- Sala del gremio y 18 tipos de mueble procedurales, con estilo por gremio; modo construcción con piezas funcionales y decorativas.
- Aventureros NPC como figuras generadas, con clase, nivel (tope 100), rasgos, relaciones y arma real en mano; grupos de hasta 4; misión de ascenso.
- 18 familias de armas procedurales, dos manos.
- Contratos diarios de la Corona, misiones nocturnas, rango del gremio, préstamos, recepcionista con políticas.
- Día de 24 minutos; el gremio no cierra.
- Recursos con nombre que los aventureros venden al gremio; venta a la Corona o en vitrinas.
- Poblado: carpas, venta de parcelas, casas por etapas.
- Partes de misión narrados, muro de hazañas.
- Viewers desde un chat simulado (F2); guardado con migración (formato 8).
- Arena de combate en escena aparte (tecla K): básico, pesado, guardia, parry, paso rápido, ocho equipos, slime, goblin, lobo y jefe con variaciones.

## Lo que el autor todavía no revisó
- La interfaz completa en pantalla: se construyó sin verla; puede haber textos cortados o encimados. Teclas: L partes, M hazañas, I poblado y recursos, H/J recepcionista, F2 chat, N partida nueva, B construcción.
- Las 16 decisiones de [HABILIDADES.md](HABILIDADES.md).
- Los once borradores de `borradores/`, cada uno con sus decisiones al final.
- Las preguntas "Para revisar" de cada tanda en la bitácora.

## Siguiente, en orden
0. **Hecho el 2026-11-17, falta que el autor lo pruebe en Unity**: los ajustes del punto 1 (dos tandas: disparo y magia; peso, forcejeo, golpe de escudo, paso rápido, parry, estoque). Pendientes que dejó: la arena no tiene Fuerza ni Constitución (se usan constantes de 10); los empujes ya existentes (golpes del jugador, golpe rojo del jefe) no pasan por el forcejeo; el equipo por defecto (espada y escudo) ahora es Pesada.
1. **Ajustes del combate en la arena** tras la prueba del autor (ver "Combate: ajustes tras la primera prueba" en DISENO.md): sin autoapuntado; disparar no gasta vigor y la recarga es más larga; maná para quien usa magia, con básico mágico débil y gratis; varita, orbe y grimorio como armas distintas (básicos rápidos, lanzar rápido, menos costo de maná); golpe de escudo con empuje según peso; el peso de la armadura afecta el paso rápido; estoque también para el Guerrero.
   - **Parry: propuesta pendiente de confirmación del autor** (solo contra pesados; ventana más estrecha si el arma propia es mucho más liviana; no desvía hechizos; recompensa: enemigo desestabilizado y contraataque reforzado).
2. **Primeras habilidades jugables en la arena**: las cinco de base de Guerrero, Tirador y Hechicero según HABILIDADES.md, como recetas de componentes; las del Tirador deben adaptarse al arma (arco, ballesta, de repetición).
3. **Revisión visual de la interfaz** y corrección de superposiciones.
4. **Oficios y recolección**, cadena corta: leñador y minero, herrero y tallador; construir y fabricar piden madera, piedra y hierro; recolección con tiempo límite y primeras expediciones.
5. **Balance**: la compra de armas sobrantes desangra la caja en un día largo (decidir: comprar más barato o que la recepcionista venda el almacén).

## Ideas anotadas, sin implementar
En [borradores/estilos_de_arma.md](borradores/estilos_de_arma.md): triángulo de daño y penetración de armadura; cuatro formas de empuñar; Espadachín; maestría dual oculta para cualquier clase; ballesta de mano y de muñeca; hoja oculta; sigilo con indicios y por nivel de habilidad; pasivas generales (Percepción, Sistema inmune, Ignífugo); puntos débiles, crítico y rotura de armadura; derribos y gigantes; terreno que frena; enemigos con clase.

Animación procedural (aprobado por el autor el 2026-11-17, ver DECISIONES.md): primero una tanda chica de IK de dos huesos y reacciones al golpe guiadas por el forcejeo, **antes de las habilidades**; después locomoción procedural y FABRIK para colas, cuellos y tentáculos con los enemigos nuevos; ragdoll solo cosmético.

Decidido para una actualización posterior al lanzamiento: armas de cristal de núcleo y la clase Artillero.

## Notas
- Las dos sesiones de investigación del primer día (venta y plataformas; red y servidores) ya no están a mano, pero sus resultados quedaron completos en `investigacion/`.
- Forma de trabajo y reglas técnicas: ver `CLAUDE.md` en la raíz.
