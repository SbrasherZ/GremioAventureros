# Licencia de VRoid para el Gremio (borrador de revisión)

Consultado el 2026-11-22. **No es asesoría legal**: es lectura de los textos públicos por alguien que no es abogado. Antes de vender en Steam, que el autor decida si pide confirmación escrita (ver opciones).

## Veredicto

- **Lo que bajamos con CC0 explícito (cuerpos base, HairSample, AvatarSample 1-4): seguro con una reserva chica.** pixiv dice «has waived all copyright» en sus propias páginas. La reserva: el FAQ y las Guidelines no mencionan esa excepción.
- **Modelos hechos dentro de VRoid Studio: permitidos para juegos comerciales.** No usamos esto hoy.
- **Nuestro creador que combina y deforma mallas en tiempo real: zona gris.** El texto prohíbe justo esa función, pero apunta a contenido de VRoid Studio con licencia propia, no a un CC0 publicado por pixiv. Sin respuesta escrita de pixiv no se puede dar por seguro.

## Casos

| Caso | Veredicto | Cita y fuente |
|---|---|---|
| a) Assets ya bajados con CC0 de pixiv (`Base_Male/Female` = página «New model»; `HairSample_*`; `AvatarSample_1-4` = nuestros D-G) | **Seguro, con reserva** | «pixiv Inc. has waived all copyright and related or neighboring rights to this model.» [AvatarSample_1](https://vroid.pixiv.help/hc/en-us/articles/360012381793) y [New model](https://vroid.pixiv.help/hc/en-us/articles/900000088126). Lista de CC0: [FAQ 4402614652569](https://vroid.pixiv.help/hc/en-us/articles/4402614652569) |
| b) Modelos que se armen en VRoid Studio (versión actual) | **Seguro** para uso comercial y juegos | «The models created with VRoid Studio Stable Ver. can be used for commercial purposes.» [FAQ 4405813333657](https://vroid.pixiv.help/hc/en-us/articles/4405813333657). Las Guidelines listan «games, applications, software» [vroid.com/en/studio/guidelines](https://vroid.com/en/studio/guidelines). Términos art. 12: «licensed to use Output Items for any purpose» |
| c) Creador runtime que combina mallas y las deforma | **Zona gris** (el texto la nombra; el alcance sobre CC0 no está claro) | FAQ ③: «You cannot create an application that can generate or output 3D models» con mallas «deformed or combined». Términos art. 13, 3.er párrafo: la prohibición cubre «Provided Content, or 3D models or Output Items containing Provided Content». La excepción es solo para uso personal |

## Por qué (a) pesa más que el FAQ, y dónde queda la duda

- Las Guidelines dicen: «All content provided by pixiv, including the base models when creating a new avatar, is not CC0.» Habla del contenido que trae **VRoid Studio actual**. Los cuerpos y muestras que usamos son de la beta vieja y pixiv los publica aparte como CC0. Las imágenes del FAQ de «Base models» (CC0) muestran la mujer y el hombre con uniforme azul oscuro y pelo corto, iguales a los nuestros.
- «Provided Content» se define como contenido «provided by the Company on VRoid Studio, including provided meshes such as model bodies» (términos, art. 2). Un archivo que pixiv declara CC0 encaja mal ahí, pero ningún texto lo dice de forma expresa.
- CC0 es una renuncia de derechos de autor, no una licencia revocable. Lo razonable es que valga para los archivos tal como se publicaron. No cubre la marca «VRoid» ni da a entender respaldo de pixiv.
- Lo que sí sería problema es mezclar material de VRoid Studio actual (presets, ropa, texturas del programa) en el creador.

## Lo que NO pude confirmar

- No leí los términos de **VRoid Hub** completos (solo el ejemplo de uso comercial). Tampoco leí las páginas de AvatarSample_2/3/4, Shino ni Fumiriya: se repite la lista de CC0 del FAQ, pero la cláusula exacta de cada una no la vi.
- Contradicción interna: los `.vrm` de los AvatarSample dicen «Other» con la licencia de VRoid Hub y no CC0 (nota en `Terceros/LEEME.md`). Si pixiv llegara a darle prioridad al archivo, el uso comercial sigue permitido, pero queda la cláusula de la Hub.
- Si las páginas citadas cambian o se borran: no hay copia propia. Conviene guardar PDF o captura de cada una con su fecha.
- Los textos en inglés son traducciones; manda el japonés. No consulté jurisprudencia ni a un abogado.
- Si pixiv aplicaría el art. 13 a nuestro creador: no hay precedente que encontrara.
- «Base_Male/Female» de OpenGameArt: la página de OpenGameArt no la releí en esta revisión; el vínculo es por las notas de `LEEME.md` y la coincidencia visual.
- **Añadido tras guardar las páginas (2026-11-22, ver `docs/investigacion/licencia_vroid/LEEME.md`):** AvatarSample_2/3/4, Shino y Fumiriya dicen CC0 expreso con la misma frase; los términos de VRoid Studio muestran revisión del 24-jun-2026 (arts. 2, 11, 12 y 13 sin cambios). Matices: los `.zip` de OpenGameArt los reexportó un tercero («hecko», VRoid Studio 0.14.0), no los publicó pixiv; la equivalencia letra D–G con AvatarSample_1–4 es deducción nuestra; la ficha «New model» no nombra Base_Male/Base_Female. El correo ya lo dice.

## Opciones

| Opción | Pros | Contras |
|---|---|---|
| 1. **Escribir a pixiv/VRoid** pidiendo confirmación escrita (borrador abajo) | Gratis. Resuelve la duda de raíz. Una respuesta «sí» es evidencia | Puede tardar, no responder o decir «no»/«pedimos licencia». Hace que pixiv mire el proyecto |
| 2. **Archivar evidencia ya** (PDF de las 6 páginas + fecha + hash de los zips) | Casi gratis, no depende de nadie, sirve si cambian el texto | No quita la zona gris |
| 3. **Limitar el creador a presets** (figuras armadas por nosotros) | Quita la función «generar combinando mallas» | Pierde la identidad del personaje que el autor quiere; los NPC al azar siguen combinando |
| 4. **Cambiar de base** (modelo propio o encargado, o otro CC0 sin cláusula de herramientas) | Corta el riesgo de raíz | Es el más caro: rehacer cuerpo, pelo, claves y texturas anime. No verifiqué ningún candidato |
| 5. Seguir igual | Cero costo | Riesgo comercial asumido sin saber la respuesta |

**Lo más barato y sensato:** 2 ahora y 1 antes de publicar la página de Steam, mientras se sigue desarrollando. Si pixiv responde que no o pide pago, recién ahí evaluar 3 o 4. Mantener el pipeline de Blender separado de la base para que 4 no se cuele en todo el código.

## Borrador de correo (no enviado)

> **To:** pixiv / VRoid support (form: https://www.pixiv.net/support?mode=select_vroid)
> **Subject:** License question: CC0 VRoid sample/base models in a commercial game with a character creator
>
> Hello,
>
> We are an independent studio developing a first-person guild-management game for Steam. We use only models that pixiv publishes as CC0: the old-beta base models ("New model"), HairSample_Male/Female and β Ver AvatarSample_1–4. We modify them in Blender (hair cut into styles, body shape keys) and ship them in the game. We do not use any content from the current VRoid Studio (presets, clothes, textures).
>
> The game has a character creator where the player picks hairstyle, body shape and colours, and the game combines and blends these meshes at runtime.
>
> The VRoid Studio FAQ and Terms (Art. 13) say that applications able to generate 3D models by deforming or combining meshes or textures created in VRoid Studio need a separate license. We would like to confirm:
> 1. Does that restriction apply to models that pixiv itself released under CC0?
> 2. If so, can pixiv grant a license for our use, and what are the terms?
>
> Thank you very much. We would appreciate a written answer we can keep on file.
>
> Kind regards,
> [name / studio / contact]

## Fuentes (consultadas 2026-11-22)

- FAQ «Can I use the models created with VRoid Studio Stable Ver. for commercial purposes?» (sin fecha visible): https://vroid.pixiv.help/hc/en-us/articles/4405813333657
- FAQ «Do VRoid Studio's sample models come with conditions of use?» (sin fecha): https://vroid.pixiv.help/hc/en-us/articles/4402614652569
- β Ver AvatarSample_1 (CC0): https://vroid.pixiv.help/hc/en-us/articles/360012381793
- «New model» (CC0): https://vroid.pixiv.help/hc/en-us/articles/900000088126
- VRoid Studio Guidelines, editado el 21 de diciembre de 2023: https://vroid.com/en/studio/guidelines
- VRoid Studio Terms of Use, revisión del 16 de julio de 2025 (arts. 2, 11, 12, 13): https://policies.pixiv.net/en.html#vroidstudio
- VRoid Hub Terms (leído solo el ejemplo de uso comercial; última revisión visible: 5 de julio de 2021): mismo enlace de policies.pixiv.net

Nota de acceso: WebFetch devolvió 403 en estos sitios; se leyeron con el navegador integrado.
