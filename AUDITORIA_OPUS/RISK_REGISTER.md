# Registro de riesgos — v0.3.1

Probabilidad e impacto son estimaciones del auditor. "Ocurre" significa que ya está comprobado.

| ID | Riesgo | Gravedad | Probabilidad | Impacto | Señal | Respuesta |
|---|---|---|---|---|---|---|
| R1 | Disco E: lleno (2 GB libres) | CRÍTICO | Alta | Proyecto dañado o commits fallidos | Errores al guardar o importar | Liberar espacio ya; decide el autor qué borrar |
| R2 | Repositorio público sin querer | CRÍTICO | Ocurre; falta saber si es intencional | Copia del juego y exposición del correo | Copias o clones ajenos | Pasarlo a privado y publicar builds aparte |
| R3 | Un espectador rompe la economía con `!pujar` | CRÍTICO | Alta en directo | Partida arruinada y mala imagen | Cobre negativo o enorme | Desactivar la orden hasta corregir C5 |
| R4 | Economía infinita | CRÍTICO | Ocurre | Sin progresión | Rango máximo el primer día | Etapa A |
| R5 | Resultados perdidos al volver | CRÍTICO | Ocurre | Desconfianza en el guardado | Bestiario en cero | Etapa A |
| R6 | Publicar una versión sin prueba completa | ALTO | Alta | Regresiones a jugadores | "PASS" sin corrida total | Puerta de salida de la hoja de ruta |
| R7 | Promesas sin efecto en pantalla | ALTO | Ocurre | Reclamos justificados | Compras que no se notan | Conectar u ocultar |
| R8 | Falta de memoria al compilar | ALTO | Media | No poder publicar | `System out of memory` | Cerrar programas, reducir texturas |
| R9 | Varias IA editando a la vez o muy rápido | ALTO | Alta | Sistemas a medias y choques | Decenas de commits por día | Un responsable, tandas chicas y revisión |
| R10 | Trabajo en `master` sin commit | MEDIO | Media | Pérdida de 628 cambios | — | Revisar y guardar por grupos |
| R11 | Corregir la economía altera partidas existentes | MEDIO | Media | Partidas infladas | Cobre muy alto | Decidir si se tolera en alfa; avisar |
| R12 | Aplicar dos veces el premio al arreglar C1 | MEDIO | Media | Otra duplicación | Cobre doble | Prueba de ida y vuelta, y de recarga |
| R13 | Cambiar `DefaultCompany` | MEDIO | Media | Partidas "desaparecidas" | Lista vacía | Migrar la carpeta primero |
| R14 | Clases gigantes | MEDIO | Alta | Cambios lentos y con efectos laterales | Conflictos frecuentes | Extraer por sistema, al tocarlo |
| R15 | Licencia de clips de Mixamo en repositorio público | MEDIO | Incierta | Retiro de archivos | — | Verificar condiciones; repositorio privado |
| R16 | Vestimenta sexualizada y uniformes escolares | MEDIO | Media | Restricción en plataformas | Advertencias | Adultez explícita, revisar piezas y reglas |
| R17 | Guardado sin copia de respaldo | MEDIO | Baja | Pérdida de una partida | Archivo apartado por daño | Conservar la versión anterior |
| R18 | Documentos enormes (`DECISIONES` 587 KB, `ESTADO` 393 KB) | BAJO | Alta | Cada sesión gasta mucho y omite cosas | Reglas olvidadas | Estado de una página y archivo histórico |

## Supuestos sin verificar

- Que los jugadores de la 0.3.0 no tengan partidas que haya que conservar.
- Que el segundo intento de build se detuviera solo por la cancelación del autor.
- Que las pruebas de generación de mapas pasen en Unity: fuera del editor agotaron el tiempo.
