# Venta y plataformas: tiendas, códigos de streamer, licencias y reglas de streaming

Fecha de consulta de todas las fuentes: **2026-11-17**. Marcas: **[CONFIRMADO]** = leído en la página oficial; **[NO CONFIRMADO]** = fuente secundaria, de memoria o no encontrado. Los precios son en USD; las comisiones no incluyen impuestos de venta/IVA salvo donde se indica.

## 1. Tiendas: comisión, mínimo y neto por venta

| Tienda | Comisión | Precio mínimo | Fuente |
|---|---|---|---|
| **Steam** | 30 % hasta 10 M USD por juego, 25 % hasta 50 M, 20 % después. **[NO CONFIRMADO en fuente oficial]**: salió en prensa (Fortune, PC Gamer), no en el Steamworks que pude leer. Alta: 100 USD por juego (oficial). | Precio base ≥ equivalente de 0,99 USD; el precio con descuento puede bajar ~50 % de eso (≈0,49) **[CONFIRMADO]** | [Onboarding](https://partner.steamgames.com/doc/gettingstarted/onboarding), [Pricing](https://partner.steamgames.com/doc/store/pricing), [Fortune](https://fortune.com/2018/12/01/steam-valve-developer-revenue-agreement/) |
| **itch.io** | 10 % por defecto, configurable de 0 a 100 % **[CONFIRMADO]**; más procesador PayPal/Stripe ≈ 2,9 % + 0,30 USD | Sin mínimo; recomiendan ≥ 2 USD por el costo fijo **[CONFIRMADO]** | [Payments](https://itch.io/docs/creators/payments) |
| **Epic Games Store** | 12 % (88/12); 0 % sobre los primeros 1 M USD por año (el contador se reinicia cada 1 de enero). **[NO CONFIRMADO en fuente oficial]**: la página oficial dio 403; el dato viene de un resumen de búsqueda de esa misma página. Tampoco confirmé si el 12 % ya incluye el procesamiento de pago ni si hay que ser aprobado por curaduría. | No confirmado | [Revenue share](https://store.epicgames.com/distribution/revenue-programs/revenue-share) (403), [Business Wire 2018](https://www.businesswire.com/news/home/20181204005689/en/Epic-Games-Store-Launch-88-Revenue-Share) |
| **Web propia + Stripe** | 2,9 % + 0,30 USD (tarjeta doméstica EE. UU.), +1,5 % tarjeta internacional, +1 % por conversión de moneda. **Tú** respondes por IVA/impuestos (Stripe Tax: 0,5 % por transacción **[CONFIRMADO]**) | Ninguno oficial | [Stripe pricing](https://stripe.com/pricing) |
| **Web propia + Paddle** (merchant of record: cobra y declara impuestos) | 5 % + 0,50 USD **[CONFIRMADO]**; pide contactarlos para productos bajo 10 USD | Ninguno oficial | [Paddle pricing](https://www.paddle.com/pricing) |
| Lemon Squeezy | 5 % + 0,50 USD, pero **cierra el 31-mar-2027 y no acepta altas**: descartado | — | [Lemon Squeezy](https://www.lemonsqueezy.com/pricing) |

### Neto por venta (antes de impuestos y de impuesto sobre la renta; redondeado a centavos)

Fórmulas: Steam = 0,70·P; Epic = 0,88·P; itch = 0,871·P − 0,30; Stripe = 0,971·P − 0,30 (tarjeta doméstica); Paddle = 0,95·P − 0,50. Comprobación: itch a 10 USD da 8,41, igual que la página oficial.

| Precio | Steam | Epic | itch.io | Web+Stripe | Web+Paddle |
|---|---|---|---|---|---|
| 1,50 | 1,05 | 1,32 | 1,01 | 1,16 | 0,93 |
| 3,00 | 2,10 | 2,64 | 2,31 | 2,61 | 2,35 |
| 5,00 | 3,50 | 4,40 | 4,06 | 4,56 | 4,25 |
| 15,00 | 10,50 | 13,20 | 12,77 | 14,27 | 13,75 |
| 20,00 | 14,00 | 17,60 | 17,12 | 19,12 | 18,50 |

Lectura: el costo fijo de 0,30–0,50 USD castiga solo a 1,50 USD en la web propia (queda 62–77 %); Steam se lleva un % parejo. Stripe parece lo más barato pero no incluye impuestos ni soporte de contracargos; Steam sí los gestiona. Los porcentajes de itch, Stripe y Paddle se sumaron a mano; los netos Steam/Epic dependen de los datos no confirmados de arriba.

## 2. Código de streamer con descuento

**Steam (oficial, [Keys](https://partner.steamgames.com/doc/features/keys))**
- Las claves sirven para vender en otras tiendas o en retail, solo de contenido ya en Steam.
- **Paridad:** "no des a los clientes de Steam un peor trato que a quienes compran claves". Se permite descontar en otra tienda en otras fechas si Steam recibe un trato comparable en un plazo razonable. Es decir: una tienda web propia con precio de 1,50 USD obliga a que Steam también pueda estar a 1,50 USD.
- Límites: 5.000 claves de lanzamiento por defecto (más, caso por caso); primer juego espera 3 semanas desde el AppID. Pueden negarlas si el foco es solo vender claves.
- Regalos de claves: iguales ofertas deben existir en Steam salvo regalos de menos de 100 claves; más requiere ticket.
- Productos free-to-play no pueden pedir claves por defecto.
- Las claves de override de estado de release y las de dev-comp **nunca** se venden.
- **No confirmado:** si Valve cobra comisión sobre claves vendidas fuera (un comentario anónimo dice 0 %); si Steam tiene cupones/códigos nativos por streamer; el texto del Steam Distribution Agreement no es público. Steam además "no soporta publicidad paga ni modelos de afiliados" ([Pricing](https://partner.steamgames.com/doc/store/pricing)), así que **no hay código de streamer nativo en Steam [CONFIRMADO]**.

**Epic:** tiene Support-A-Creator, un programa de afiliados: el creador comparte un enlace o su código y gana parte de cada venta atribuida ([Business Wire 2018](https://www.businesswire.com/news/home/20181204005689/en/Epic-Games-Store-Launch-88-Revenue-Share)). Ejemplo oficial: 5 USD de crédito por cada 100 USD de compras al tipo base financiado por Epic ([Epic Help](https://www.epicgames.com/help/c-37599050/c-32343914/a19923252)). Códigos de tienda duran 14 días salvo juegos de la EGS. **No confirmado:** que un juego de terceros pueda ofrecer *descuento al comprador* (solo vi comisión al creador) y las condiciones vigentes para desarrolladores.

**itch.io:** el código es una "condición de venta": un código genera una URL privada con el descuento, con tope de canjes opcional ([Sales](https://itch.io/docs/creators/sales)). Sirve como "código de streamer" sin código escrito: una URL por streamer. Venta de claves Steam por itch: no se pueden vender a más que el precio del proyecto y no se permite listar solo una clave externa ([Download keys](https://itch.io/docs/creators/download-keys)).

**Web propia:** cupones de Stripe/Paddle permiten un código por streamer y atribuir ventas. Es la única vía con control total, pero choca con la paridad de Steam si el juego también está allí.

**Cómo lo resuelven otros juegos:** no lo verifiqué con fuentes oficiales. Lo único documentado es el modelo de afiliado de Epic.

## 3. Dos licencias (base barata + mejora cara)

- **Steam:** cada DLC tiene su propio AppID, puede ser gratuito o de pago, y se comprueba con `BIsSubscribedApp` o `CheckAppOwnership` ([DLC](https://partner.steamgames.com/doc/store/application/dlc)). No encontré un ajuste que haga que el DLC exija el juego base; el DLC se entrega vía paquetes. Ediciones/bundles: **no cubiertos en esa página**; los bundles no generan claves ([Keys](https://partner.steamgames.com/doc/features/keys)).
- **Modelo natural:** juego base = Aventurero (barato); DLC o paquete "Jefe" = mejora cara. Alternativa: dos aplicaciones separadas (cada una paga 100 USD de alta).
- **itch.io:** "sub-products" (DLC) existen; no reciben clave externa de Steam ([Download keys](https://itch.io/docs/creators/download-keys)). Detalle de cómo se modelan: **no confirmado**.
- **Epic:** soporta complementos (add-ons); no verifiqué la página oficial. **No confirmado.**
- **Web propia:** dos productos o dos claves de licencia: control total, sin límites de plataforma.

## 4. Reglas de Twitch, Kick y YouTube

**Twitch**
- Login: [dev.twitch.tv/docs/authentication](https://dev.twitch.tv/docs/authentication/) ofrece flujos implícito, código de autorización y **device code, recomendado para "set-top boxes, games o Electron"** [CONFIRMADO]. Hay que registrar la app y llamar a `/validate` si se mantiene sesión.
- Extensiones ([políticas](https://dev.twitch.tv/docs/extensions/guidelines-and-policies/)): no pueden mostrar publicidad ni patrocinios; prohíben Bits para "pay-to-play", loot boxes comprables y apuestas; no se pueden intercambiar ítems por dinero; **enlaces a sitios cuyo fin principal es vender productos están prohibidos** (4.6.3) y no se puede obligar al espectador a descargar software (4.8). Consecuencia: una extensión de Twitch **no puede** vender la licencia ni linkear a la tienda.
- Developer Services Agreement: la página no cargó el texto, **no confirmado** qué dice sobre promociones con códigos o datos de usuario.

**Kick:** su API pública usa OAuth 2.1 con PKCE (`id.kick.com`, `api.kick.com/public/v1`), según librerías de terceros. No hallé términos de desarrollador oficiales: **todo no confirmado**.

**YouTube:** OAuth 2.0 de Google; cuota por defecto 10.000 unidades diarias, más requiere auditoría de cumplimiento; prohíben evadir cuotas con varios proyectos ([Developer Policies](https://developers.google.com/youtube/terms/developer-policies), [Cuotas](https://developers.google.com/youtube/v3/guides/quota_and_compliance_audits)). Reglas de monetización/promoción con códigos: **no confirmadas**.

**Pendientes de revisar a mano:** términos de Twitch sobre promociones; políticas de Kick; si YouTube Live limita juegos que usen el chat como input. Recomiendo no basar la identidad del jugador solo en la plataforma de streaming: usar cuenta Steam/propia y vincular Twitch opcionalmente.

## 5. Juegos comparables

- **Stream Raiders** (Captain.tv): fuentes contradictorias. Captain.tv se presenta como "juegos gratis para jugar con tu audiencia" ([yespress.io](https://yespress.io/captain-tv)); un agregador lista 19,99 USD y un "Viewer Pack" de 3,99 USD ([PlayPile](https://playpile.gg/games/stream-raiders)) con fecha de lanzamiento que no concuerda. **Precio y modelo exactos: no confirmados**; la página de Steam que intenté abrir correspondía a otro juego. Su mecánica: el streamer da un código, los viewers entran desde la web del juego ([Keymailer](https://keymailer.co/g/games/4770da7c)).
- Otros comparables (Streamers vs. Viewers, etc.): **no investigados** por falta de fuente confiable.

## Recomendación

**Tienda: Steam como canal principal.**
- Maneja impuestos, reembolsos y contracargos y los viewers ya tienen cuenta y confianza.
- La comisión es proporcional: a 1,50 USD queda 1,05 USD, mientras que Stripe o Paddle tienen costo fijo y trabajo de impuestos.
- Epic deja más neto (88 %), pero no hay evidencia de que sus viewers estén ahí ni confirmé que acepten un juego chico.

**Esquema de precios (el que propongo, con números):**

| Licencia | Precio | Neto en Steam |
|---|---|---|
| Aventurero (juego base) | 2,99 USD | 2,09 USD |
| Jefe (DLC/mejora) | 14,99 USD | 10,49 USD |

- 1,50 USD queda en 1,05 neto y es el piso donde el costo de soporte y reembolsos se come el margen. Los 5 USD del Jefe no pagan el servidor ni la curaduría que el Jefe consume.
- Alternativa Aventurero gratis: Steam no entrega claves a juegos gratis por defecto y se pierde la señal de compra; solo conviene si el Jefe cuesta ≥ 15 USD y hay otra fuente de ingreso.

**Código de streamer:** no hay forma nativa en Steam. Opciones, de más simple a más compleja:
1. Sin código: el streamer vende por afinidad, y el beneficio es cosmético (título/estandarte en su gremio). Cero fricción.
2. Descuento de Steam a todos en eventos, que cumple la paridad.
3. Tienda web con cupón por streamer: solo si el precio de Steam queda igual o menor (paridad), así que el cupón no serviría para abaratar *debajo* de Steam.

Empezaría con la opción 1 y validaría el cupón después con el contrato de Steam en mano.

**Riesgos:** los datos de Steam (30 %/tiers) y Epic (12 %/1 M) vienen de prensa o resumen, no de la fuente oficial; el contrato de Steam no es público. Conviene confirmarlos al crear la cuenta de Steamworks antes de fijar precios.
