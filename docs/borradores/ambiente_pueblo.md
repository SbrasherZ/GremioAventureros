# Ambiente del pueblo (aprobado; tanda 1 programada el 2026-12-02)

Pedido del autor, 2026-12-01: «Todo se ve puesto ahí sin más, sin integración y sin sentirse envolvente, haz una propuesta con elementos decorativos acorde a la temática… que no se sienta vacío y que llene de vida el lugar, no agregues sombras a los elementos decorativos». Correcciones sobre la primera vuelta: «lo de las parcelas libres dejalas libres… Ponele flores, arbustos, etc. Pero también hay que ver qué hacer con los árboles, porque sería fácil cortar los árboles del lugar para obtener madera… sobre la avenida principal acordate de las edificaciones que se pueden construir en ese círculo. Fijate bien que integra todo antes de proponer».

Maqueta pintada sobre la captura real, con la misma cámara: `docs/galeria/pueblo/propuesta_ambiente_antes_despues.jpg` (`herramientas/maqueta_pueblo.py`). Los cuadros punteados de la plaza son los 9 solares.

## Lo que ya hay y se respeta (leído en el código)
- **La plaza** (radio 46 m) tiene 9 **solares** del gremio (11 × 11 m, a 34 m del centro, al este, norte y oeste; `TownPlan.GenerateGuildSites`). Ahí el Jefe construye parque (con fuente, árboles y setos), feria (puestos con toldos y banderines), campo de entrenamiento y templo. El sur queda libre: es la entrada de la avenida principal y la placita con pozo, tablón, bancos y faroles (`Furniture.Square`).
- **Los adornos de afuera los compra y pone el Jefe** (construcción; hoy solo el farol de maná). La propuesta de escudo y construcción ya lista para afuera: fuente, estatua del gremio, banco de plaza, maceta, farol con estandarte, puesto, arco de entrada con escudo (`borradores/escudo_y_construccion.md`).
- **Las casas** ya traen cerco, seto o muro bajo según la semilla.
- **El pasto y las flores** de las parcelas libres y del borde de las calles ya existen (`Territory`, con los modelos de Poly Haven); los árboles de afuera empiezan pasando la muralla.
- **Talar** solo existe en los encargos del bosque, con riesgo de lobos (`Felling`): en el pueblo hoy no se tala nada.

## Propuesta
**El mundo pone, solo y sin sombra, lo natural y el desgaste. El Jefe pone lo construido.** Así no se duplica lo que ya se compra y la plaza sigue siendo suya.

1. **Suelo**: bordes de calle gastados con tierra y pasto mezclados; huella más clara por donde más se camina; senderito de tierra a cada puerta; pasto que cambia de tono por manchas.
2. **Parcelas libres, libres**: flores silvestres en manchas, arbustos chicos, pasto alto. Nunca árboles ni cultivos. Al venderse una parcela, se limpia sola.
3. **Árboles**: ~~en el borde de cada calle~~ (autor, 2026-12-02: quedan feos en la calle) dentro de las parcelas libres, con la copa entera adentro; se quitan al comprarse la parcela. En los bordes de calle, plantas bajas.
4. **Avenida principal**: flores y plantas bajas a los dos lados hasta el portón (sin árboles, 2026-12-02); la calzada libre (pasan grupos y el Jefe a caballo algún día). Lo demás (estandartes, faroles, arco) lo pone el Jefe.
5. **Plaza**: solo suelo (anillos y rayos de piedra de otro tono, juntas con musgo donde toca la tierra). Los solares quedan libres; lo que se construye ahí ya trae su decorado.
6. **Al pie de las casas**: flores, matas y alguna maceta según el barrio, sin tocar el cerco que ya tienen.
7. **Borde**: el bosque baja en manchones hasta la última calle, con rocas y troncos.
8. **Vida** (después): humo de chimeneas, palomas, mariposas, hojas, luciérnagas, ventanas encendidas, todo según la estación.

## Los árboles del pueblo y la madera (para decidir)
**Propuesta**: los árboles del pueblo son del gremio y **no se talan** (no muestran la acción). La madera sale del bosque de los encargos, con su riesgo de lobos: ese es el juego. Más adelante, con el multijugador, talar uno puede pasar a ser un **delito** (karma, multa, la Guardia del Pueblo), y solo el Jefe podría sacar un árbol para despejar un lugar, sin madera a cambio.

## Reglas
- Ningún decorado proyecta sombra. Se dibujan por tandas como el bosque (`GreeneryField`), con distancia y nivel de gráficos.
- Sale de la semilla del gremio: cada pueblo distinto, siempre el mismo para el mismo gremio. Solo los troncos de los árboles chocan.
- Modelos: todos los de vegetación ya están (árboles, arbustos, flores, pasto, rocas y troncos). Lo de la vida y lo que pone el Jefe es aparte.

## Orden
1. Suelo, parcelas libres, árboles de calle y de la avenida, borde del bosque. Con lo que ya hay.
2. Al pie de las casas.
3. Vida.
4. Las piezas de afuera para el Jefe (va con la construcción).
