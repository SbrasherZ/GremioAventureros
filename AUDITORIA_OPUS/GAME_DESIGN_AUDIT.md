# Auditoría de diseño — v0.3.1

Basada en código, documentos y ejecución de reglas. **No se jugó la partida**: ritmo, diversión y sensación de combate requieren comprobación manual. Los defectos citados como C1, C2… están en `CODE_AUDIT.md`.

## 1. Veredicto

La idea es fuerte y propia: dirigir en primera persona un gremio isekai cuyos aventureros pueden ser los espectadores. El problema de la 0.3.x es otro: sumó unos quince sistemas en un día y casi ninguno está unido al bucle principal. Hoy hay más juego anunciado que juego funcionando.

## 2. Bucle principal

Atender el mostrador → aceptar contratos → formar grupo → salir o enviar → botín → equipo, muebles y rango.

| Aspecto | Estado | Certeza |
|---|---|---|
| Bucle base (mostrador, contratos, salidas, botín) | Existe, conectado y con pruebas | Confirmado por lectura |
| Economía | Rota por invasión, torneo, subasta y cocina (C3–C6) | Confirmado, ejecutado |
| Progresión de rango | Umbrales 0/40/150/450/1.200/3.000/7.000, saltables con clics | Confirmado, ejecutado |
| Amenaza y defensa | No hay invasión que llegue sola: el jugador la activa con F3 | Confirmado por lectura |
| Consecuencias | Ganar o perder el asedio no deja resultado (C1) | Confirmado, ejecutado |
| Colección | Bestiario perdido y 9 títulos imposibles | Confirmado |

## 3. Sistemas

| Sistema | Valoración | Qué hacer |
|---|---|---|
| Creación e identidad de personajes | Lo mejor del juego: variedad de cuerpo, pelo, ropa y armadura | Conservar y mostrar antes |
| Combate y exploración | Base profunda (parada, elementos, jefes por fases, élites) | Probar jugando; completar élites y modificadores |
| Contratos y salidas | Sólido | Corregir el modificador anunciado (C13) |
| Asedio | **Prototipo**: tus aventureros aparecen como goblins, las casas son cubos, los enemigos se mueven sin colisiones | Rehacer el tramo o apagarlo |
| Marea de mazmorra (F11) | Un clic: +25 de reputación y +500 de cobre | Unirlo a la amenaza real |
| Torneo, subasta, cocina | Minijuegos sin costo ni riesgo | Darles límite, costo y destinatario |
| Mascotas | Compra cara sin efecto | Conectar un bono claro por mascota |
| Eventos del mundo | Solo cielo | Un efecto visible por evento |
| Altar, runas, templado | Base interesante, probabilidad sin reglas cerradas | Decidir el tope de rareza |
| Relaciones, estados de ánimo, NPC | Buen potencial de historias | Mostrar causas en pantalla |
| Chat de streamers | La ventaja diferencial | Proteger entradas antes de abrirlo |

## 4. Equilibrio

Mediciones con las reglas reales:

- 100 invasiones rápidas el día 1: de 500 a 30.168 de cobre y 5.000 de reputación.
- 20 torneos: +5.000 de cobre, +600 de reputación.
- 20 banquetes: +1.500 de cobre, +60 de reputación.
- Una puja del chat: 2.000.000.000 de cobre.

Mientras existan, no tiene sentido ajustar precios ni recompensas: cualquier número queda anulado.

**Regla recomendada**: toda fuente de cobre o reputación necesita costo, límite temporal o riesgo, y las tres si es muy rentable.

## 5. Primera experiencia

Respuestas a partir del código; todo este apartado necesita una prueba con una persona nueva.

| Pregunta | Respuesta | Certeza |
|---|---|---|
| ¿Se entiende qué hacer? | Hay textos guía y ayuda de pausa, pero once teclas F compiten desde el inicio | Probable |
| ¿La ayuda es correcta? | No del todo: F3 figura como modo desarrollo y abre Licencias | Confirmado |
| ¿Los menús se comportan igual? | No: los nuevos no frenan al jugador ni comparten estilo | Confirmado por lectura |
| ¿Qué puede confundir? | Bonos que no se notan, títulos que no llegan, premio de asedio que desaparece | Confirmado |
| ¿Qué atrae primero? | Crear al personaje, el salón y los visitantes | Subjetivo |
| ¿Cuándo aparece el aburrimiento? | No se puede afirmar sin jugar | Manual |

**Recomendación**: que torneo, cocina, subasta, altar y mascotas se abran desde su objeto en el salón. El mundo ya tiene mostrador, tablón, yunque y altar: usarlos refuerza la primera persona y elimina el problema de las teclas.

## 6. Potencial

**Creativo: alto.** Fantasía clara, tono propio y una razón para que una comunidad vuelva: ver a su personaje vivir en el gremio.

**Calidad de ejecución: desigual.** Personajes, reglas base y guardado están muy por encima de los añadidos de la 0.3.x.

- **Fortalezas**: identidad de personajes, participación del chat, gestión más acción, profundidad de reglas.
- **Limitan el potencial**: amplitud sin conexión, economía rota, choque de estilos visuales, interfaz provisional.
- **Lo más original**: el espectador como aventurero con relaciones, heridas y reputación.

No se hacen pronósticos de ventas.

## 7. Qué recortar o congelar

Recomendación subjetiva, para que decida el autor:

1. No agregar sistemas hasta cerrar la Etapa A y B.
2. Ocultar asedio en vivo, torneo y subasta por chat hasta corregirlos.
3. Quitar de la pantalla todo bono que no exista.
4. Concentrar la próxima alfa en una promesa: **"tu chat vive en tu gremio y una invasión lo pone a prueba"**.
