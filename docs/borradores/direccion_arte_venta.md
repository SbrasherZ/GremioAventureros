# Dirección de arte y venta en un jugador (2026-11-21, propuesta del diseñador líder)

Meta del autor: venderlo primero como juego de un jugador, con la promesa de un online de rol, y que se vea cuidado, no «hecho por IA».

## Tres horizontes
1. **Porción jugable** (plazo del plan pago, 10/12 a confirmar): mostrador, contratos legibles, ciclo completo. Es para probar, no para vender.
2. **Demo pública**: arte coherente en lo que más se ve (mostrador, aventureros de cerca, tablón), animaciones de NPC decentes, sonido, tutorial. Sirve para la página de Steam y para streamers.
3. **Lanzamiento**: contenido para varias horas.

## Presupuesto de arte por lo que más se mira
Primera persona: no se ve el cuerpo del jugador, se ve **el mostrador, las caras y torsos de quienes te hablan, el tablón, la oficina**. Ahí va el esfuerzo primero:
1. Animaciones de NPC: reposo, caminar, hablar con gestos, sentarse, comer, saludar. Hoy los huesos VRoid copian un esqueleto procedural: se verá duro. Opción a evaluar: clips de animación humanoides gratuitos de uso comercial (por ejemplo Mixamo, o paquetes CC0 como los de Quaternius; **verificar licencia de cada uno y pedir la aprobación del autor antes de descargar**), reasignados al esqueleto Humanoid de VRoid, y dejar lo procedural solo para las reacciones de combate.
2. Peinados y ropa civil, antes que más armaduras.
3. Una sola regla visual: paleta, formas, materiales y luz (un documento corto con 5 imágenes de referencia).
4. Sonido y música: pesan mucho en la sensación de «juego cuidado».

## Qué hace que algo parezca «hecho por IA» y cómo evitarlo
- Estilos mezclados, materiales brillantes por defecto, formas genéricas: una regla visual y un repaso de materiales.
- Movimiento rígido o flotante: clips reales y pies plantados.
- Texto genérico: las 312 frases de charla y los 200 partes narrados los escribieron sesiones de IA. Pasar a mano las frases que más se ven (mostrador, tutorial, globos) y dar a cada rasgo una voz distinta.
- Interfaz de plantilla: una identidad propia de interfaz (marca, íconos, tipografía).
- Honestidad con la plataforma: Steam pide declarar el contenido hecho con IA; verificar el texto vigente antes de publicar.

## Ojo con el género
Los simuladores de tienda y de gestión que se venden bien (por ejemplo los de caja y mostrador) ganan por **claridad del bucle y encanto**, no por animación de estudio grande. «A la altura» aquí es: bucle claro y satisfactorio, mostrador con presencia, personajes con carácter, estilo único. Conviene mostrar el bucle en un tráiler de 30 s antes de pulir todo.

## Riesgos
- **Prometer el online en la tienda** es arriesgado: Steam recomienda vender lo que ya está en la caja. Hoja de ruta pública sí, promesa en el tráiler no.
- Licencia VRoid (ver `diagnostico_lider.md`): resolver antes de apoyar el arte en esa base.
- El plazo de Claude: con cuota de Gemini se puede seguir programando, pero los chats de diseño y revisión cuestan.

## Chat de Twitch y `!globo`
- Idea: `!globo hola a todos` y el NPC del viewer lo dice sobre la cabeza. Cuando está cerca del jugador o paseando.
- Pros: presencia inmediata del viewer, buen material para clips, cuesta poco (ya hay globos de texto y comandos de chat).
- Contras: moderación (insultos, spam), y contradice «los espectadores no reciben más funciones» del 2026-11-20.
- Mejoras: máximo de 80 caracteres, enfriamiento de 20 s por viewer, lista de palabras bloqueadas y modo streamer que lo apaga; el globo lleva el color del viewer; un NPC cercano puede responder con su charla social (momento de clip). Va junto con la conexión real a Twitch, en solo lectura.
