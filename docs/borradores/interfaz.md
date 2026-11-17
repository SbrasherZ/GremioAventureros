> **Borrador para revisión del autor — 2026-11-17.** Nada de esto está decidido. Teclas, tamaños y números son provisionales.

# Interfaz

Especificación en texto de las pantallas, pensada para **primera persona** y para **verse bien en un stream**. Se apoya en DISENO.md (ventana de estado dentro del mundo, placa compartible, tasación, viewers desde el chat, combate, recursos), DECISIONES.md (textos en tablas de traducción, español e inglés), HABILIDADES.md §6.4 (6 ranuras + maestría) y en los borradores `rasgos_y_partes.md` (parte, estrés, apego, acciones del Jefe), `construcciones.md` (modo construcción, ambiente), `armaduras_y_equipo.md` (10 ranuras, dos manos, tier mínimo, Mellado), `economia.md` (tasación, caja, préstamos) y `mundo_y_lore.md` §6.4 (la Ventana: solo la ven los invocados).

Contenido:
1. Reglas generales
2. Teclas
3. Ventana de estado (y ficha de NPC)
4. Placa de aventurero
5. Inventario con dos manos
6. Ficha de un ítem: antes y después de tasar
7. Tablón de misiones y solicitud de grupo
8. Paneles del Jefe
9. HUD de combate
10. Registro y parte de misión
11. Participación de los viewers
12. Qué va primero
13. Decisiones para el autor y observaciones

---

## 1. Reglas generales

### 1.1 Legible en un stream
El stream llega comprimido, a 1080p o 720p, muchas veces en una ventana chica o en un teléfono. Reglas:
- **Resolución de referencia 1920 × 1080**. Texto normal **≥ 22 px**, títulos ≥ 30 px, números grandes del HUD ≥ 36 px. Nada de texto de menos de 18 px en pantalla de juego.
- **Escala de interfaz** 80-150 % en opciones (los streamers suelen subirla).
- **Contraste alto**: texto claro sobre fondo oscuro translúcido (opacidad ≥ 75 %), contorno de 2 px en el texto que va sobre el mundo 3D (nombres, burbujas).
- **Nunca solo color**: la rareza lleva color **y** nombre; los estados, ícono **y** número; la estimación baja/media/alta, color **y** palabra (daltonismo y compresión de video).
- **Zonas libres configurables**: la esquina inferior derecha queda libre por defecto (cámara del streamer) y el panel de viewers se puede mover a cualquier esquina. Una opción "zona de cámara" marca un rectángulo donde la interfaz no dibuja nada.
- **Movimiento suave**: nada que parpadee rápido; las notificaciones entran y salen en ≥ 0,3 s y duran ≥ 4 s (tiempo para leerlas en voz alta).

### 1.2 Modo streamer
Una opción (y la tecla F8) que oculta en pantalla lo que no debe salir en el stream:
- el **código de gremio** si el gremio es privado (se ve como `•••-•••` con un botón para copiarlo sin mostrarlo);
- los **nombres de origen** (apellido del linaje), salvo los que el jugador ya reveló;
- los **mensajes privados** (solo un aviso "mensaje de X").

### 1.3 Pocos clics
- Todo lo frecuente tiene **tecla** y se puede hacer **sin soltar la vista** del mundo (aprobar una solicitud, tasar, poner una vela).
- Las acciones con dinero importante piden **una confirmación** (comprar una ampliación, pedir un préstamo, vender un ítem tasado sobre 1 o). Las demás, ninguna.
- Arrastrar y soltar **y** clic derecho para la acción por defecto (equipar, vender, usar).

### 1.4 Todo traducible
- Ningún texto en el código ni en imágenes: todo por **clave** (`ui.status.title`, `ui.board.reward`). Lo exige la decisión de idiomas.
- **Nada de concatenar** frases: siempre una plantilla con huecos (`"{name} subió a nivel {level}"`), porque el orden cambia entre idiomas.
- **Plurales y género** resueltos por la tabla (como las plantillas de parte, `rasgos_y_partes.md` §8).
- Espacio previsto para textos **30 % más largos** que el español (otros idiomas futuros); los botones crecen, no cortan.
- Números y monedas según el idioma (`1.234,5` / `1,234.5`); la moneda con ícono **y** letra (`1 p 20 c`).
- Fuente con todos los acentos y signos de apertura (¿ ¡ ñ).

### 1.5 Estilo: la Ventana
Los paneles del aventurero son **la Ventana** del lore (`mundo_y_lore.md` §6.4): marco translúcido azul claro con borde que brilla, como una ventana de estado de isekai. Se dibujan **en pantalla** (no como objeto 3D en el mundo) para que se lean. Los paneles del Jefe usan otro marco: **papel y madera** (libros de cuentas, el tablón), para que se distinga de un vistazo "esto es mío" de "esto es del gremio".

---

## 2. Teclas

Todas reasignables. Contextuales: en modo construcción, las mismas teclas hacen otras cosas.

| Acción | Tecla | Contexto |
|---|---|---|
| Moverse | W A S D | |
| Saltar | Espacio | |
| Esquivar (tocar) / correr (mantener) | Shift | |
| Ataque básico / pesado (mantener) | Clic izquierdo | Combate |
| Parry (tocar) / bloquear (mantener) | Clic derecho | Combate |
| Habilidades | 1 2 3 4 5 6 | Combate |
| Habilidad de maestría (rango S) | 7 | Combate |
| Habilidad del arma principal / secundaria | Z / X | Combate |
| Consumible rápido / cambiar consumible | Q / rueda | |
| Marcar objetivo | T o clic de rueda | Combate |
| Interactuar | E | |
| **Ventana de estado** | Tab | |
| Inventario | I | |
| Placa | P | |
| Registro de misiones y partes | J | |
| Tablón (si se está cerca) / mapa del reino | M | |
| Panel del gremio (Jefe) | G | Jefe |
| Modo construcción (Jefe) | B | Jefe |
| Aprobar / rechazar la solicitud en pantalla | Enter / Retroceso | Jefe, con una solicitud abierta |
| Chat del juego | Intro (T si está libre) | |
| Modo streamer | F8 | |
| Captura de placa | F9 | |
| Ayuda de teclas | F1 | |
| Menú | Esc | |

---

## 3. Ventana de estado (y ficha de NPC)

**Qué muestra**: quién es el personaje, en una sola pantalla. Es la imagen más "isekai" del juego y la que más va a aparecer en clips.

```
╔══════════════════════════════ ESTADO ══════════════════════════════╗
║  MIRTA                          LADRÓN · vía Filo        [E] Hierro ║
║  «Primera del reino en …»       Nivel 24  ███████████░░░░  68 %     ║
║  Gremio: Los Barriles Rotos     Linaje: ••••• (privado)             ║
╠══════════════════╦═══════════════════════════╦══════════════════════╣
║ ESTADÍSTICAS     ║ HABILIDADES (5/5)         ║ PASIVAS   12 de 30   ║
║ Fuerza       12  ║ 1 Puñalada Doble  ★★★★☆  ║ Ventaja        ■■■□□ ║
║ Destreza     41  ║ 2 Daga Arrojadiza ★★★☆☆  ║ Pulso Frío     ■■□□□ ║
║ Inteligencia  5  ║ 3 Velo de Humo    ★★☆☆☆  ║ Reflejos       ■□□□□ ║
║ Sabiduría     5  ║ 4 Salto Ventajoso ★☆☆☆☆  ║ Regla activa:        ║
║ Constitución 18  ║ 5 Emboscada       ★☆☆☆☆  ║  Desaparecer         ║
║ Carisma       5  ║                           ║                      ║
║ Suerte       16  ║ Sellos: Amplio, Ahorro    ║ [Instructor: gratis] ║
║ Puntos libres: 3 ║                           ║                      ║
╠══════════════════╩═══════════════════════════╩══════════════════════╣
║ VIDA 210/210   VIGOR 130   Defensa 17 %  Res. mágica 17 %  Crít 9 % ║
║ ESTADOS: Bien alimentado 22:10 · Fatiga 34 (Normal) · Descanso +12 %║
║ «Tu filo recuerda el calor de la magia.»          (pista de oculta) ║
╚═════════════════════════════════════════════════════════════════════╝
```

| Qué se puede hacer | Cómo |
|---|---|
| Repartir puntos de estadística | Clic en la estadística o flechas + Enter. Los puntos quedan **pendientes** hasta "Confirmar" (no se pueden deshacer después sin el templo) |
| Ver qué hace cada estadística, habilidad o pasiva | Pasar el ratón: ficha con la receta legible (forma, costo, enfriamiento) |
| Ordenar la barra de habilidades | Arrastrar (solo fuera de la mazmorra, HABILIDADES.md §6.4) |
| Ver el árbol de pasivas | Clic en "Pasivas" (pantalla aparte) |
| Abrir la placa | P o clic en la placa |
| Revelar el apellido a alguien | Clic en "Linaje" → elegir a quién (decidido: privado y revelable) |

**Prioridad v1**: nombre, clase, rango, nivel, estadísticas con reparto, habilidades, recursos y estados. Las pasivas pueden ser una lista simple al principio.

**Ficha de NPC (modo Jefe)**: la misma pantalla en solo lectura, más un bloque que el aventurero no ve de sí mismo:

```
║ RASGOS: Temeraria · Generosa       ESTRÉS ████████░░ 62 (Tenso)    ║
║ APEGO AL GREMIO ██████░░░░ 58      Invocada por el chat de @…       ║
║ RELACIONES: Paco (Amigos +52) · Lu (Rivales −44) · debe 1 a Darko  ║
║ [Día libre]  [Asignar a…]  [Ver partes]                            ║
```

En la pre-alfa (sin combate en primera persona) **la ficha de NPC es la versión que más se usa**: va primero.

---

## 4. Placa de aventurero

### 4.1 En el juego
Una tarjeta con la forma y el material de la placa del rango (`mundo_y_lore.md` §8.2: fresno, hierro, bronce, plata, oro, lunar, cristal).

```
┌───────────────── [ HIERRO ] ─────────────────┐
│  MIRTA                               RANGO E  │
│  Ladrón · vía Filo · Nivel 24                 │
│  Gremio Los Barriles Rotos  [emblema]         │
│  Mejor arma: Sable de la Ceniza (Raro)        │
│  Título: Primera del reino en …               │
│  Misiones 48 · Jefes 6 · Ascensos 1           │
└───────────────────────────────────────────────┘
```

### 4.2 Versión compartible (imagen)
- **F9** o botón "Compartir" en la placa: guarda un PNG de **1200 × 675** (formato de vista previa de redes) en una carpeta del juego y lo copia al portapapeles.
- Contenido: la placa (material del rango), el personaje de cuerpo entero con su equipo y **su mejor arma renderizada** (DISENO.md), el emblema y la capa del gremio, nombre de aventurero, clase y vía, rango, nivel, título, nombre del gremio y del juego.
- **Nunca** el nombre de origen ni el código del gremio privado.
- Fondo según el reino del gremio (paleta de `mundo_y_lore.md` §3).
- **Prioridad**: alfa de prueba. Es una pieza de marketing barata (una escena con cámara fija y un render a textura).

---

## 5. Inventario con dos manos

```
┌──────────── EQUIPO ────────────┐┌──────────── BOLSA (24/30) ────────────┐
│        [ Cabeza ]              ││ [Sable ?] [Poción x3] [Gel x5] [  ]   │
│ [Amuleto]    [Capa]            ││ [Daga R ] [Antídoto ] [    ] [  ]     │
│ [Mano     ] [Torso ] [Mano     ]││ [Peto M ⚠][Pan x4   ] [    ] [  ]     │
│ [principal]          [secundar.]││ ...                                    │
│  Sable de      [Manos]  Daga de ││ Filtros: Todo · Armas · Armadura ·    │
│  la Ceniza              hierro  ││          Consumibles · Recursos       │
│ [Anillo] [Piernas] [Anillo]     ││ Orden: Rareza · Valor tasado · Nuevo  │
│ Defensa 17 % · Res. mág. 17 %   │└────────────────────────────────────────┘
│ Ataque −0 % · Movimiento −0 %   │  Monedas: 3 p 45 c     Carga: 18/40
└────────────────────────────────┘
```

- **Las dos manos** se ven lado a lado, como en el cuerpo. Un arma de dos manos **ocupa las dos casillas** (la secundaria se muestra unida y gris). Al soltar un arma a dos manos con algo en la secundaria, eso vuelve a la bolsa con un aviso.
- Arrastrar a una mano o **clic derecho** = equipar en la principal; **Shift + clic derecho** = equipar en la secundaria. Si las dos van con armas de una mano, se muestra el estilo: "Dos armas" y su efecto (`armaduras_y_equipo.md` §8).
- Penalización total de la armadura siempre visible (ataque y movimiento).
- Marcas en cada casilla: `?` sin tasar, `⚠` Mellado, candado = tier mínimo mayor que el del personaje, borde del color de la rareza **con su letra** (C, P, R, E, L, M).
- Comparación automática al pasar el ratón por un ítem: "+4 % defensa, −2 % ataque".
- **Prioridad**: alfa (con combate). En la pre-alfa, el inventario del NPC se ve en su ficha como lista.

---

## 6. Ficha de un ítem: antes y después de tasar

DISENO.md: el ítem no muestra su precio; lo revela un Tasador. Antes de tasar se ve **lo que se ve a simple vista**; después, lo que sabe un experto.

```
ANTES                                   DESPUÉS (tasado por Ordaz, Oficial)
┌───────────────────────────────┐      ┌───────────────────────────────────┐
│ Sable de acero  (sin tasar)   │      │ Sable de la Ceniza       RARO     │
│ [modelo 3D girando]           │      │ [modelo 3D girando]               │
│ Familia: Sable · Una mano     │      │ Familia: Sable · Una mano · Tier E│
│ Material: Acero               │      │ Material: Acero templado          │
│ Rareza: ?                     │      │ Daño base 34 · Vel. normal        │
│ Daño base: ~30-40             │      │ + Quemadura al golpear (12 %)     │
│ Indicios: runas que brillan   │      │ + 2 Destreza                      │
│   débilmente                  │      │ Valor ≈ 24 p  (±25 %)             │
│ Durabilidad 91 %              │      │ Historia: hallado en la Bodega de │
│ Historia: hallado por Mirta   │      │   los Tres Barriles; derrotó a    │
│   en la Bodega de los Tres    │      │   Gruñaz el Desdentado            │
│   Barriles                    │      │ Durabilidad 91 %                  │
│ [Tasar en el cristal: 4 %]    │      │ [Vender 40 % ≈ 9,6 p] [Subastar]  │
│ [Buscar tasador]              │      │ [Comparar] [Desguazar]            │
└───────────────────────────────┘      └───────────────────────────────────┘
```

- **Antes**: nombre genérico (familia + material), modelo 3D, daño base en rango aproximado, durabilidad, la historia que el dueño conoce, e **indicios** visuales de rareza (las runas que brillan, `armaduras_y_equipo.md` §5.2): da pie a que el chat apueste.
- **Después**: nombre generado completo, rareza con color y palabra, efectos con sus valores, valor **aproximado con su margen** (más preciso según el tasador), quién tasó y cuándo, tier mínimo.
- **El momento de la tasación** (lo que más rinde en stream): animación corta de 2 s del cristal leyendo el ítem; si la rareza es Épico o más, un destello y un sonido distinto. Tecla E frente al cristal con el ítem en la mano.
- **Prioridad**: pre-alfa (las espadas, la tasación y la venta ya existen; falta la ficha bien hecha).

---

## 7. Tablón de misiones y solicitud de grupo

### 7.1 El tablón (aventurero y Jefe)
Se abre con E frente al tablón físico; M lo abre a distancia en el gremio.

```
┌──────────────────────── TABLÓN · Los Barriles Rotos ── día 37 ────────────────────┐
│ Filtro: [Mi rango ±1]  Tipo: [Todos]  Orden: [Paga]                     6 de 6    │
├────┬───────────────────────────────┬──────────┬─────────┬────────┬────────────────┤
│Tier│ Contrato                      │ Tipo     │ Paga    │ Estim. │ Madurez        │
├────┼───────────────────────────────┼──────────┼─────────┼────────┼────────────────┤
│ F  │ Bodega de los Tres Barriles   │ Limpiar  │ 5 p 40 c│ MEDIA  │ Agitada (×1,15)│
│ E  │ Cueva de Goteo del Norte      │ Limpiar  │ 15 p    │ ALTA ▲ │ Hostil  (×1,35)│
│ F  │ Escolta: carro de sal a Alcor │ Escolta  │ 4 p     │ BAJA   │ —              │
│ E  │ Ascenso de Paco (busca 1 más) │ Ascenso  │ 12 p    │ ALTA   │ —              │
│ ...                                                                               │
├───────────────────────────────────────────────────────────────────────────────────┤
│ Informe del vigía Ordaz: Bioma cueva · Slimes, setas · Jefe: probable · "Huele mal"│
│ [Tomar solo]  [Armar grupo]  [Unirme a un grupo]                                   │
└───────────────────────────────────────────────────────────────────────────────────┘
```

- La **estimación** (baja, media, alta) es la del gremio, no la verdad (DISENO.md); el ícono ▲ indica "el recepcionista no está seguro".
- Paga **por cabeza** si se toma en grupo de 4 y total; el rango ±1 cambia la paga (`economia.md` §1.1) y se muestra.
- **Prioridad**: pre-alfa (ya existe en forma básica).

### 7.2 La solicitud de grupo (el Jefe aprueba)
Cuando un grupo (NPC o jugadores) pide un contrato, al Jefe le llega una **tarjeta**. Aparece como notificación (esquina superior) y se abre con Enter. Es la decisión más repetida del modo Jefe: debe resolverse en 2-3 segundos.

```
┌──────────────── SOLICITUD · Cueva de Goteo del Norte (E) ───────────────┐
│ Estimación: ALTA ▲      Paga 15 p (3 p c/u, gremio 3 p)    Jefe: probable│
│ ┌────────────┬───────────┬─────┬────┬───────────────┬──────┬───────────┐ │
│ │ Mirta      │ Ladrón    │ E 24│ R  │ Temeraria·Gen.│ 62 ⚠ │ Fatiga 34 │ │
│ │ Paco       │ Caballero │ E 19│ P  │ Leal·Torpe    │ 20   │ Fatiga 12 │ │
│ │ xXDarkoXx  │ Hechicero │ F 15│ C  │ Cobarde·Glotón│ 45   │ Fatiga 50 │ │
│ └────────────┴───────────┴─────┴────┴───────────────┴──────┴───────────┘ │
│ Poder del grupo vs. dificultad:  [██████████|░░░░]  ← banda de error    │
│ Relaciones: Mirta y Paco son Amigos (+1)                               │
│ [Enter] Aprobar   [Retroceso] Rechazar   [N] Recomendar no ir           │
│ [S] Vender seguro (8 %)   [A] Asignar acompañante…   Se va en 0:45      │
└─────────────────────────────────────────────────────────────────────────┘
```

- Columnas: nombre (en el color del viewer si viene del chat), clase, rango y nivel, rareza del arma, rasgos, **estrés**, fatiga.
- **Poder contra dificultad** como una barra con **banda de error** (no un porcentaje exacto): el Jefe estima, no sabe (DISENO.md). La banda se achica con mejor recepcionista, cristales y biblioteca (`construcciones.md` §4).
- Acciones del Jefe con NPC de `rasgos_y_partes.md` §1.3: aprobar, rechazar, recomendar no ir, asignar acompañante; más vender el seguro (`economia.md` §6.5).
- **Temporizador**: si el Jefe no responde, la solicitud se aprueba sola al vencer (configurable: aprobar o rechazar por defecto), para que el stream no se trabe cuando el streamer habla con el chat.
- **Prioridad**: pre-alfa (es el centro del modo Jefe).

---

## 8. Paneles del Jefe

### 8.1 Barra superior (siempre visible en modo Jefe)
```
 Caja 82 p 40 c (+12 p hoy) │ Deuda 30 p (retiene 30 %) │ Carta F ▓▓▓░░ │ Día 37 · 14:20 │ Cupo 14/18 · Cola 3 │ Solicitudes 2
```
Cada bloque es un botón que abre su pestaña del panel del gremio (G).

### 8.2 Panel del gremio (G), por pestañas
| Pestaña | Qué muestra | Qué se puede hacer | Prioridad |
|---|---|---|---|
| **Caja** | Saldo; ingresos y gastos de hoy y de los últimos 7 días por rubro (contratos, recursos, taberna, tasación, sueldos, mantenimiento, construcción) en barras | Ver el detalle de cada movimiento | Pre-alfa |
| **Deuda** | Préstamo actual, interés, retención, plazo y lo que falta | Pedir préstamo (con confirmación), pagar por adelantado | Pre-alfa (ya existe) |
| **Carta del gremio** | Rango F a S; barra al siguiente; qué pide la Corona (núcleos sellados, contratos sin vencer, desbordes); historial | — | Pre-alfa |
| **Aventureros** | Lista de NPC del gremio: estado (en el gremio, en misión con cuenta atrás, herido), rango, nivel, rasgos, estrés, apego | Abrir ficha; día libre; asignar; filtrar por "Tensos" | Pre-alfa |
| **Personal** | Empleados, puesto, sueldo, nivel de oficio, turno | Contratar (de la lista de aventureros o NPC), despedir, cambiar sueldo | Pre-alfa (recepcionistas) |
| **Almacén** | Recursos guardados con precio de la Corona | Por recurso: vender a la Corona, ofrecer a artesanos con precio, fijar recompensa por hallazgo (`economia.md` §7.4) | Pre-alfa |
| **Comisiones e impuestos** | Comisión de contratos (10-30 %), precios de la taberna, impuestos del pueblo | Mover controles | Comisión: pre-alfa; impuestos: fase 4 |
| **Muro de caídos** | Lista de caídos con su parte final | Poner una vela, grabar placa | Pre-alfa |

### 8.3 Modo construcción (B)
```
┌ CONSTRUIR ── Sala: Taberna (ambiente 6/10) ───────────────── Caja 82 p ┐
│ Salas: [Recepción][Taberna][Almacén][Herrería 🔒E][Enfermería 🔒E]…     │
│ Piezas: [Mesa 3 p][Silla 50 c][Barra 25 p][Barril 1 p][Muro 5 p]…      │
│ R rotar · clic colocar · X quitar (devuelve 50 %) · Ctrl+Z deshacer     │
│ Vista: cenital ⇄ primera persona (V)                                    │
└─────────────────────────────────────────────────────────────────────────┘
```
- Vista **cenital** por defecto (se lee mejor en stream y es más cómoda para pintar salas), con cambio a primera persona.
- La pieza fantasma muestra en verde o rojo la huella, la zona de uso y, si no se puede, **el motivo en texto** (`construcciones.md` §2).
- Las piezas bloqueadas por rango del gremio muestran el candado **y** el rango.
- **Prioridad**: pre-alfa (existe con cuatro piezas).

---

## 9. HUD de combate

```
                         ┌─ GOLEM DE BARRO GIGANTE ─────────────┐
                         │ ██████████████████░░░░░░░  Fase 2    │
                         └──────────────────────────────────────┘
 Paco   ███████░░                          
 Lu     █████████                    ·  ⊕  ·                    
 Darko  ███░░░░░░ (Veneno)           objetivo marcado ◇          
                                                                
 [Fortaleza 6s][Veneno 2 ×3s]                                   
 VIDA  ██████████████░░░░  168/210                              
 VIGOR ██████████░░░░░░░░   72/130                              
 MANÁ  ████████░░░░░░░░░░   40/100     [1][2][3][4][5][6] [Z][X] [Q ×3]
                                        ·  4s     ·  12s   
```

- **Abajo a la izquierda**: vida, vigor y el tercer recurso (maná, o ki para el Luchador, que empieza en 0). Encima, bonos y estados: ícono + segundos + acumulaciones.
- **Abajo al centro**: 6 ranuras de habilidad (7 en S) con enfriamiento en número grande, costo en color del recurso, gris si no alcanza; Z y X para las habilidades de las armas; Q para el consumible.
- **Izquierda**: los compañeros del grupo (hasta 3), con nombre, vida y su estado negativo más grave. Útil para el Sanador y para que el chat sepa quién es quién.
- **Arriba al centro**: barra del jefe con su nombre generado y la fase.
- **Centro**: retícula mínima; el objetivo marcado lleva un rombo (puntería marcada, HABILIDADES.md).
- **Avisos del enemigo**: el brillo rojo de los imbloqueables y el destello de parry enemigo son **del mundo** (efectos en el enemigo), no de la interfaz (`enemigos.md` §1.2).
- **Esquina inferior derecha libre** (cámara).
- Opcionales en opciones: números de daño, nombres sobre enemigos.
- **Prioridad**: alfa.

---

## 10. Registro y parte de misión

### 10.1 El parte al volver
Cuando un grupo vuelve, el parte (`rasgos_y_partes.md` §5) aparece como **tarjeta** sobre el mostrador y en el registro:

```
┌── PARTE · Bodega de los Tres Barriles (F) · ÉXITO ───────────────┐
│ Mirta, Paco y xXDarkoXx cumplieron. El tablón tiene un papel     │
│ menos y la taberna, cuatro clientes más.                         │
│ Paco pisó la placa de presión. Las dos placas de presión.        │
│ ─────────────────────────────────────────────────────────────── │
│ Paga 1 p c/u · Gremio 1 p · +565 exp · Dificultad real: 1,15     │
│ (el vigía dijo MEDIA) · Botín: Sable ? · Recursos: Gel x6, ...   │
│ [Leer en grande]  [Ver grupo]  [Tasar botín]                     │
└──────────────────────────────────────────────────────────────────┘
```

- Primero la **frase** (lo que se lee en voz alta), después los números.
- **Dificultad real contra estimada**: "el vigía se equivocó" es un momento (`mazmorras_y_misiones.md` §6).
- **Leer en grande**: muestra solo las dos líneas en letra muy grande unos segundos, para que el streamer las lea.

### 10.2 El registro (J)
- Lista por día, de lo más nuevo a lo más viejo; filtros por resultado, aventurero y viewer.
- **Noticiero del día**: al pasar el día, una tarjeta con las 3 cosas más llamativas (un ascenso, un ítem Legendario, una caída, una crisis). Material de stream y de clip.

**Prioridad**: pre-alfa (es la pieza 3 del orden de la fase 1).

---

## 11. Participación de los viewers

Los viewers no juegan en 3D: su experiencia es **lo que ve en el stream** (DISENO.md: tres comandos). La interfaz tiene que hacer visible cada cosa que hacen.

| Momento | Qué se ve |
|---|---|
| `!invocar` | Destello en el círculo; aparece su NPC con **su nombre de usuario en su color del chat**; cartel 4 s: "¡**Fulano** fue invocado! Ladrón · Cobarde, Glotón" (`rasgos_y_partes.md` §2.3) |
| `!mision` | Burbuja sobre su NPC con la frase de su rasgo al ver el tablón; sale del gremio; aparece en el panel con cuenta atrás |
| `!grupo` | Se suma a la tarjeta de solicitud con su nombre resaltado |
| Vuelve | La línea del parte con **su nombre resaltado**; si subió de nivel o ascendió, cartel propio |
| Ítem raro | Cartel "**Fulano** encontró algo que brilla…" (antes de tasar: expectativa) |
| Cae o queda malherido | Cartel sobrio; su nombre al muro si cayó (`rasgos_y_partes.md` §7.5) |

**Panel "Aventureros del chat"** (movible, plegable):
```
┌ CHAT · 7 activos ───────────────────┐
│ Fulano     Ladrón F3  En misión 2:31│
│ xXDarkoXx  Hechic. F15 Gremio  (62⚠)│
│ Mengana    Sanad. F1   Llegó ahora  │
│ Cola de comandos: 2 · próximo 0:05  │
└─────────────────────────────────────┘
```
- **Cola visible y límite por viewer** (uno cada X segundos): el chat entiende por qué su comando no actuó al instante.
- **Moderación** del Jefe: expulsar o silenciar a un viewer del gremio (clic derecho en el panel), filtro de nombres ofensivos (hoja de ruta: moderación).
- **Más adelante**: una capa para OBS (fuente de navegador) con el panel y los carteles, para streamers que prefieren no tenerlos dentro del juego.

**Prioridad**: pre-alfa (los comandos ya existen con chat simulado).

---

## 12. Qué va primero

| Pantalla | Pre-alfa (Jefe en solitario) | Alfa (combate) | Alfa de prueba (online) |
|---|---|---|---|
| Barra superior y panel del gremio (caja, deuda, carta, aventureros, almacén) | **Sí** | | |
| Solicitud de grupo | **Sí** | | |
| Tablón | **Sí** | | |
| Parte y registro, noticiero | **Sí** | | |
| Panel de viewers y carteles | **Sí** | | |
| Ficha de NPC | **Sí** | | |
| Ficha de ítem y tasación | **Sí** | | |
| Modo construcción con salas | **Sí** | | |
| Modo streamer | **Sí** (desde el primer stream) | | |
| HUD de combate | | **Sí** | |
| Ventana de estado completa (reparto, pasivas) | | **Sí** | |
| Inventario con dos manos | | **Sí** | |
| Placa en el juego | | **Sí** | |
| Placa compartible | | | **Sí** |
| Comercio, subasta, chat entre jugadores | | | **Sí** |

---

## 13. Cierre

### Decisiones para el autor
| # | Decisión | Recomendación |
|---|---|---|
| 1 | Referencia 1080p con texto ≥ 22 px y esquina inferior derecha libre | **Sí.** Es lo que más pesa en cómo se ve el juego en un stream. |
| 2 | Modo streamer que oculta código privado, apellidos y privados | **Sí, desde el primer stream.** Un código de gremio privado filtrado en pantalla es el primer problema que va a tener un streamer. |
| 3 | Dos estilos de panel: la Ventana (aventurero) y papel y madera (Jefe) | **Sí.** Se distingue de un vistazo y encaja con el lore. |
| 4 | Esquivar con Shift (tocar) y saltar con Espacio | **Sí, provisional.** Alternativa estilo Elden Ring: Espacio esquiva. Probar con el prototipo de combate. |
| 5 | Habilidades del arma en Z y X | **Sí.** Separa las dos manos (dos armas) de la barra de clase. |
| 6 | Poder contra dificultad como barra con banda de error, no porcentaje | **Sí.** Mantiene la estimación como decisión del Jefe. |
| 7 | Solicitudes que se resuelven solas al vencer | **Sí**, con la respuesta por defecto configurable. Evita que el gremio se trabe cuando el streamer charla. |
| 8 | Ficha de ítem con "indicios" antes de tasar | **Sí.** Da al chat algo que adivinar y hace de la tasación un momento. |
| 9 | Placa compartible de 1200 × 675 sin nombre de origen ni código | **Sí.** |
| 10 | Construcción en vista cenital por defecto | **Sí**, con cambio a primera persona. |

### Observaciones
- **El voseo y la variante de español**: los textos de ejemplo usan formas neutras salvo algunos de `rasgos_y_partes.md`. Hay que elegir la variante (neutra o rioplatense) antes de escribir la tabla de traducción.
- **Acciones nuevas del Jefe**: recomendar no ir, asignar acompañante, día libre y vender seguro no existen en el prototipo; la tarjeta de solicitud los supone.
- **Interfaz en red**: en la fase online, el Jefe y los aventureros ven la misma solicitud desde lados distintos (el grupo ve "esperando al Jefe"). No está diseñado aquí.
- **Ventana de estado como objeto del mundo**: dibujarla en pantalla rompe un poco la idea de "interfaz dentro del mundo" de DISENO.md, pero es la única forma de que se lea en un stream. El marco y el sonido de "abrir la Ventana" sostienen la ilusión.
- **Mando**: todo está pensado para teclado y ratón. Un mando pide otra distribución (sobre todo para 6 habilidades + 2 de arma); queda para después.
- **Costo**: casi todo es interfaz estándar (Unity UI Toolkit o uGUI). Lo caro es el **cuidado**: la tarjeta de solicitud y el parte deben sentirse rápidos y claros, y eso pide iteración con un stream real.
