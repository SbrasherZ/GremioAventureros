# Diagnóstico del diseñador líder (2026-11-21)

Hecho leyendo `DISENO`, `HOJA_DE_RUTA`, `ESTADO` (partes), `pendientes_del_autor`, las «Abiertas» de `DECISIONES` y el estado de git y de los chats. **No jugué el juego ni corrí las pruebas**: es una lectura de documentos y de código por tamaño.

## Números
- Código: Core 38 archivos / 21 mil líneas; Game 59 / 37 mil; pruebas 24 mil líneas. 112 commits.
- Árbol sin commit: 110 archivos (31 modificados, 79 nuevos) de varias sesiones a la vez.
- 17 chats abiertos en este proyecto, ninguno coordinador; varios con trabajo sin revisar.
- Documentos: 3,7 MB; `ESTADO.md` mide 100 KB y 400 líneas, y es un registro, no un estado.

## Lo que está fuerte
1. Reglas puras en `Core/` con azar inyectado, guardado con versión y más de 600 pruebas: base rara de tener y barata de ampliar.
2. Combate con peso, forcejeo, parry solo a pesados y enemigos con «pericia» oculta: es identidad propia y premia leer al enemigo.
3. Ciudad viva (necesidades, amistades, parejas, recuerdos, puerta que se abre según el aprecio): es lo que ningún otro juego de gremio tiene y lo que un streamer puede contar.
4. Cuevas con sigilo y caverna gigante: encajan con el gusto de «leer el entorno».

## Lo que preocupa (ordenado)
1. **Deriva de alcance.** El plan del 17/11 era arena → habilidades → mazmorra corta → ciclo completo → «el autor juega la porción entera». Desde el 19/11 casi todo fue pueblo, parcelas, comercio, lore y armadura. Habilidades: solo Guerrero y Tirador; faltan 5 clases. El paso 7 (jugarlo entero) no ocurrió.
2. **El Jefe sigue con pocas decisiones** (lo dice el propio diseño). Los sistemas nuevos hacen que los NPC actúen solos; el jugador mira. Falta que cada sistema le dé un dilema.
3. **La pieza que vende no existe:** el viewer. «La experiencia minuto a minuto del viewer no está diseñada» y el chat de Twitch es simulado. Es el diferencial de producto y lo menos probado.
4. **Diseño online enorme** (5 reinos, karma, PvP, gemas, 7 metales, dioses) escrito antes de que exista el bucle de un jugador. El código quedó sin tocar tras el lore: deuda de diseño, no de juego.
5. **Árbol sin commit y varias sesiones sobre el mismo repositorio:** un `git checkout` o una pelea de merge pierde días. Choca con la regla de «un solo subagente de código» y con Unity de una sola instancia.
6. **Documentación ilegible para retomar:** cada chat nuevo gasta decenas de miles de tokens en orientarse.
7. **Riesgo de licencia VRoid** (ya anotado): el creador que combina mallas de VRoid Studio cae en zona gris de su FAQ. Resolver antes de apoyar arte en eso.
8. **Coherencia de arte:** cuerpo anime VRoid + ropa pintada + armadura de Blender con Cloth + armas por código + cajas grises. Falta una regla visual única.
9. **Plazo:** la memoria dice plan pago hasta el 2026-12-10 (19 días). A confirmar con el autor si sigue vigente.

## Propuesta
**Congelar el ancho** (sin sistemas nuevos de pueblo, comercio ni lore) y cerrar **la porción vertical «Un día en el gremio»**, jugable de punta a punta:
1. Llegan viewers por el chat (primero simulado, luego chat real de Twitch de solo lectura).
2. Solicitudes en el mostrador con dilema real para el Jefe (aprobar, esperar, rechazar, comisión).
3. El Jefe sale en persona con 2 compañeros a una cueva corta con jefe, con 3 a 5 habilidades usables.
4. Vuelve, informe en el mostrador, botín, y una consecuencia visible (alguien sube de rango, muere, se va contento o enojado).
5. El autor la juega entera y anota qué sobra.

Orden sugerido: (a) consolidar commits y carriles de chats; (b) reescribir `ESTADO.md` corto; (c) jugarla y anotar; (d) cerrar huecos del bucle; (e) chat de Twitch real con un streamer amigo.

## Carriles de chats propuestos
- **A. Combate y mazmorra** (arena, habilidades, jefe de la cueva).
- **B. Gremio y pueblo** (solo corregir lo existente).
- **C. Arte** (armadura, pelo, ropa, coherencia visual).
- **D. Lore y documentos** (en pausa hasta cerrar la porción).
- **Coordinador** (este chat): prioridades, commits, `ESTADO.md`, decisiones.
