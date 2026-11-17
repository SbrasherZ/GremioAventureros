# Red, servidores y persistencia para la fase online

Fecha de consulta de todas las fuentes: **2026-11-17**. Convenciones: **[CONF]** = confirmado en la fuente citada; **[SIN CONFIRMAR]** = dato de terceros, contradictorio o no encontrado (verificar antes de decidir). Precios en USD salvo que se indique; Hetzner en EUR sin IVA.

## Hallazgo clave: dos de las opciones pedidas ya no existen
- **Unity Multiplay Hosting está deprecado desde el 2026-04-01**: no se pueden crear servidores ni asignaciones nuevas [CONF, [aviso oficial de Unity](https://status.unity.com/info_notices/362941)]. Unity licenció el software a Rocket Science ("Multiplay by Rocket Science"); sus precios no son públicos [SIN CONFIRMAR, [búsqueda](https://gameye.com/unity-multiplay-alternative/) de un competidor]. Descartado.
- **Hathora cerró su hosting de juegos el 2026-05-05** tras ser adquirida por Fireworks AI [SIN CONFIRMAR: solo lo dicen blogs de competidores, p. ej. [Gameye](https://www.gameye.com/gameye-vs-hathora/), [Crux](https://crux.supercraft.host/blog/hathora-shut-down-where-to-go-after-may-2026/); no se vio comunicado oficial]. Tratarlo como descartado. Lección: dos proveedores desaparecieron en 2026, así que **no atar el juego a un hosting concreto**.
- Siguen vigentes Relay, Lobby y Cloud Save de Unity Gaming Services (UGS) [CONF, [precios UGS](https://unity.com/products/gaming-services/pricing)].

## 1. Librerías de red

| | Netcode for GameObjects (NGO) | FishNet | Mirror | Photon Fusion 2 |
|---|---|---|---|---|
| Unity 6 | Probable, **sin confirmar**: el README de GitHub lista "Unity 6 (LTS)" ([repo](https://github.com/Unity-Technologies/com.unity.netcode.gameobjects)), pero la doc 2.0 solo cita 2021.3/2022.3/2023.2 ([doc](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.0/manual/index.html)) | **Sí, totalmente soportado** [CONF, [tabla oficial](https://fish-networking.gitbook.io/docs/overview/readme/features/unity-compatibility)] | Sí desde el 2024-10-05 [CONF, [changelog](https://mirror-networking.gitbook.io/docs/manual/general/changelog/2024-change-log)] | **Sin confirmar** (solo vi confirmación de PUN 2); revisar release notes de Fusion 2 |
| Servidor dedicado autoritativo | Sí en la práctica (build headless), la doc consultada no lo menciona [SIN CONFIRMAR] | Sí, en el núcleo gratis [CONF, [doc](https://fish-networking.gitbook.io/docs/manual/server-hosting/edgegap-official-partner)] | Sí (hosting propio) [SIN CONFIRMAR en doc oficial] | Sí, modo "Dedicated Server" ([doc](https://doc.photonengine.com/fusion/current/getting-started/fusion-intro)), pero la nube de Photon es relay/rooms; servidor autoritativo propio exige tu alojamiento |
| Licencia / costo | Gratis, de Unity (licencia exacta **sin confirmar**) | Núcleo gratis, sin límite de CCU. Pro (predicción, etc.) **50 USD** en [Asset Store](https://assetstore.unity.com/packages/tools/network/fishnet-pro-networking-evolved-287711); la [doc](https://fish-networking.gitbook.io/docs/master/pro-projects-and-support) cita otras cifras (60 USD): contradictorio | MIT, gratis, sin CCU [CONF, [GitHub](https://github.com/MirrorNetworking/Mirror)] | **Cobra por CCU**: 100 CCU gratis (tope duro, 1 app, uso comercial permitido), 500 CCU 125/mes, 1.000 CCU 250/mes, 2.000 CCU 500/mes ([precios](https://doc.photonengine.com/photon/current/pricing), [blog](https://blog.photonengine.com/?p=5466)); más allá: Premium a presupuesto |
| Jugadores por instancia | Para 4 y 16-32 sobra; sin cifra oficial [SIN CONFIRMAR] | Ídem; sin cifra oficial | Ídem | Ídem; Photon recomienda <500 mensajes/s por sala (guía, no límite) |
| Documentación | Oficial extensa, pero el sitio cambió de dominio y hay páginas desactualizadas (opinión) | Buena, con guías de hosting (Edgegap, Gameye) (opinión) | Amplia, algunas páginas aún recomiendan Unity 2020/2021 | Buena, atada a Photon |

Nota: tu versión `6000.5.2f1` puede no ser la "LTS" que citan las tablas; probar el paquete elegido en ella antes de comprometerse [SIN CONFIRMAR].

**Lectura:** Fusion cobra por CCU y es el que peor encaja con compra única y presupuesto mensual limitado. NGO, FishNet y Mirror son gratis. FishNet es el único con soporte Unity 6 explícito y verificado, servidor dedicado de primera y alianza oficial con Edgegap.

## 2. Alojamiento de instancias bajo demanda

| Opción | Precio | ¿Escala a cero? | Fuente |
|---|---|---|---|
| **Edgegap – Edge Cloud (bajo demanda)** | 0,00115 USD/vCPU-min (~0,069/vCPU-h), facturado por minuto; egress 0,10 USD/GB; 0,25–4 vCPU por despliegue; máx. 24 h seguidas por contenedor | **Sí**: 0 servidores = 0 USD (mínimo 1 USD si hubo algún despliegue) | [CONF, edgegap.com/pricing](https://edgegap.com/pricing.md) |
| Edgegap – prueba gratis | 1 despliegue, 1,5 vCPU, 60 min | — | ídem |
| Edgegap – Private Fleet | 0,0261 USD/vCPU-h; host 16 vCPU a 280/mes (12 m), 323,75 (6 m) o 350 (mensual); 6 TB de egress incluidos por host | **No** (cargo fijo) | ídem |
| Gameye | 0,07 USD/vCPU-h con ancho de banda incluido | Sí (bajo demanda) | [SIN CONFIRMAR, lo cita un blog](https://gameye.com/pricing/); verificar en su web |
| AWS GameLift | c5.large 0,109 USD/h | No, por instancia | [SIN CONFIRMAR vía buscador](https://aws.amazon.com/gamelift/pricing/instance-pricing) |
| PlayFab Multiplayer Servers | Sin tarifa oficial por core-hora encontrada; un ejemplo de terceros: VM D2v2 0,252 USD/h | Parcial (con VMs en standby) | [SIN CONFIRMAR](https://devdocs.xbox.com/services/playfab/multiplayer/servers/billing-for-thunderhead) |
| Multiplay (Rocket Science) | No público | — | ver arriba |
| **VPS propio (Hetzner)** | Cost-Optimized desde 5,99 €/mes, Regular desde 5,49 €, General Purpose (vCPU dedicadas) desde 36,99 € ([hetzner.com/cloud](https://www.hetzner.com/cloud/)). Hubo alzas de precio en junio de 2026 y falta de stock en algunos planes [SIN CONFIRMAR, blogs](https://www.bitdoze.com/hetzner-cloud-cost-optimized-plans/). Tráfico incluido 20 TB en UE, 1 TB en EE.UU. [SIN CONFIRMAR] | **No** por sí solo: pagas la máquina encendida; apagar instancias libera CPU pero no dinero, salvo que lo orquestes tú (API de Hetzner, por horas) | ver enlaces |

Detalle importante: **el gremio como instancia persistente** choca con el límite de 24 h por contenedor de Edgegap on-demand; hay que reiniciar y reentrar a los jugadores cada 24 h o pasar a Private Fleet.

## 3. Alternativa barata: la PC del Jefe aloja el gremio
- **Se pierde:** (a) el gremio está cerrado cuando el Jefe no está, justo lo contrario del diseño (NPC llenando el gremio, aventureros entrando a cualquier hora); (b) trampas: el Jefe controla el servidor, así que puede dar botín; incompatible con "servidor autoritativo" y con persistencia fuera de su máquina; (c) ancho de banda de subida y NAT del Jefe (streamer emitiendo a la vez); (d) un Jefe con PC débil no sostiene 16+ jugadores más el stream; (e) cada Jefe sin conexión pierde datos en caliente.
- **Costo del relay:** Unity Relay: 50 CCU promedio mensual gratis, luego 0,16 USD por CCU promedio; ancho de banda gratis 3 GiB por CCU hasta 150 GiB/mes, luego 0,09 USD/GiB (US+EU), 0,16 (Asia+Australia) [CONF, [UGS pricing](https://unity.com/products/gaming-services/pricing)]. Photon: ver tabla arriba.
- **Híbrido razonable:** servidores propios para persistencia/economía (siempre) y, opcionalmente en el futuro, que mazmorras vayan en *host del grupo* solo si lo que ocurre dentro no otorga nada hasta que el servidor valida el resultado. Hoy no lo recomiendo: la validación de botín exige simular o auditar la mazmorra en servidor.

## 4. Persistencia: cuentas, personajes, inventario
| Opción | Precio / límites | Observaciones |
|---|---|---|
| **Supabase** (Postgres + Auth) | Free: 0 USD, 500 MB DB, 50.000 MAU, **se pausa tras 1 semana sin actividad**, máx. 2 proyectos. Pro: desde 25 USD/mes, 8 GB de disco, 100.000 MAU incluidos (luego 0,00325 USD/MAU), 250 GB egress, sin pausa [CONF, [supabase.com/pricing](https://supabase.com/pricing)] | SQL transaccional: ideal para inventario y comercio. El servidor de juego es el único que escribe. |
| **Servidor propio** (Postgres en VPS) | El costo de la máquina (~6–40 €/mes Hetzner, ver arriba) + tu mantenimiento y copias | Mismo modelo de datos que Supabase; puedes migrar |
| **Unity Gaming Services** (Auth, Cloud Save) | Auth gratis; Cloud Save: 5 GiB, 1 M escrituras, 1 M lecturas gratis; luego 0,50 USD/GiB, 0,025 USD/10.000 escrituras, 0,009 USD/10.000 lecturas [CONF, [UGS](https://unity.com/products/gaming-services/pricing)] | Clave-valor, pensado para guardar desde el cliente; mal ajuste para economía autoritativa con transacciones |
| **PlayFab** | Foundation Mode (gratis) **solo para títulos de Xbox** y excluye Multiplayer Servers [CONF, [Microsoft Learn](https://learn.microsoft.com/en-gb/gaming/playfab/get-started/mode-overview)]. Fuera de Xbox: umbral de plan gratis contradictorio (100K jugadores vs. 1.000 cuentas según blogs de competidores); página oficial de precios dio 403 [SIN CONFIRMAR] | Tiene inventario/economía listos, pero opaco en precios y atado a Microsoft |

## 5. Estimación mensual (orden de magnitud)

**Supuestos (propios, a medir con prototipo):** concurrencia pico = N; uso medio mensual = 40 % del pico (picos de noche/fin de semana, vacío de día); 60 % de jugadores en gremios (instancia de 16 jugadores ≈ 1 vCPU) y 40 % en mazmorras (4 jugadores ≈ 0,5 vCPU); eso da ≈ 0,09 vCPU por jugador. Tráfico ≈ 30 kbps por jugador (≈13,5 MB/h). Hosting a precio Edgegap bajo demanda. Todo es **[SIN CONFIRMAR]**: el consumo real de CPU de un servidor Unity headless puede cambiar el resultado ×2 en cualquier dirección.

| | 100 | 1.000 | 10.000 |
|---|---|---|---|
| vCPU pico | 9 | 90 | 900 |
| Edgegap on-demand: CPU (vCPU-h medios × 0,069) | ≈ 180 | ≈ 1.800 | ≈ 18.000 |
| Edgegap: egress (≈ 0,10/GB) | ≈ 40 | ≈ 390 | ≈ 3.900 |
| **Total Edgegap on-demand** | **≈ 220** | **≈ 2.200** | **≈ 22.000** |
| Alternativa Edgegap Private Fleet (hosts de 14,7 vCPU útiles × 280, fijo) | ≈ 280–560 (1–2 hosts) | ≈ 1.700–2.000 (6–7 hosts) | ≈ 17.000–18.000 (61–62 hosts) |
| Alternativa VPS propios (Hetzner, sin orquestación elástica) | decenas de € [SIN CONFIRMAR] | cientos de € | miles de €, requiere ingeniería propia |
| Backend (Supabase Pro; en 10.000 CCU probablemente instancia mayor) | 25 | 25–100 | 100–500 (cálculo gruesa, compute extra sin cotizar) |
| Relay/lobby Unity (si se usara) | ≈ 8 | ≈ 150 | ≈ 1.600 |

Lectura: a 100 CCU el costo no es un problema si hay compra única (ver Precios en DECISIONES); a 1.000 ya son ~2 k USD/mes, y a 10.000 el gasto en cómputo gana al margen de una licencia de 1,50–5 USD salvo que haya mucho recambio de jugadores. Un cupo de 16 y colas ayudan: el costo se ata a las instancias abiertas, no a las cuentas vendidas. Edgegap cita descuentos hasta 40 % en planes de empresa [SIN CONFIRMAR].

## Recomendación para la fase online
- **Red:** **FishNet** (núcleo gratis, Unity 6 verificado, servidor dedicado autoritativo, sin tasa por CCU). Plan B: Mirror (MIT). Evitar Fusion por cobro por CCU y NGO hasta confirmar Unity 6.
- **Alojamiento:** empezar con **Edgegap Edge Cloud** (cero costo fijo, escala a cero, plantilla oficial con FishNet), con una capa fina propia (`IServerLauncher`) para poder cambiar de proveedor. Si la carga sostenida supera ~500 CCU, pasar a Private Fleet o servidores propios. No usar Multiplay ni Hathora.
- **Backend:** **Supabase Pro (25 USD/mes)** con Postgres; solo el servidor de juego escribe (llave de servicio), el cliente nunca. Durante desarrollo vale el plan gratis aceptando la pausa semanal.
- **Dejar preparado ya, en la fase en solitario:**
  1. Separar lógica de juego (reglas, inventario, misiones) de presentación, sin depender de `MonoBehaviour` en el núcleo, para poder correrla en un build headless.
  2. Inventario y economía como **operaciones validadas** (comprar, vender, entregar botín) con IDs únicos (GUID), no como modificaciones directas de datos.
  3. Capa de guardado detrás de una interfaz (`ISaveRepository`): hoy archivo JSON local, mañana Postgres; datos versionados con migraciones.
  4. Todo el azar (botín, daño) en una sola clase con semilla, ejecutable por el servidor.
  5. Un target de build "Dedicated Server" (Linux) desde el principio, y mantener NPC y mazmorra funcionando en modo "servidor + un cliente local".
  6. Medir CPU y memoria de una instancia de mazmorra en cuanto exista, para reemplazar los supuestos de la sección 5.

## Pendiente de verificar
Soporte NGO en `6000.5.2f1`; soporte Fusion 2 en Unity 6; precios actuales de Gameye y PlayFab (página oficial dio 403); estado oficial de Hathora; precios de Rocket Science Multiplay; tabla de precios de Hetzner tras el alza de junio de 2026; consumo real de CPU de las instancias.
