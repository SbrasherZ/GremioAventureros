# Sonido mínimo (propuesta, 2026-11-27)

Sin aprobar y **sin descargar nada**. Solo audio CC0 con uso comercial libre. No se escuchó ningún audio: las elecciones salen de nombres y descripciones.

**Marcas de licencia**
- **V** = CC0 leída en la página del paquete.
- **NV** = no verificada: OpenGameArt y freesound rechazan la lectura automática (error 403). El CC0 y los detalles salen del resumen del buscador. **Antes de bajar, abrir la página y mirar el campo de licencia.**

| Uso | Opción | Paquete o sonido, autor | Licencia y peso | Archivo concreto |
|---|---|---|---|---|
| Música del gremio | Recomendada | [Medieval: The Old Tower Inn](https://opengameart.org/content/medieval-the-old-tower-inn), RandomMind | CC0 **NV**; unos 8,8 MB el WAV en bucle (dato de terceros) | La versión en bucle |
| | Alternativa | [Medieval: Minstrel Dance](https://opengameart.org/content/medieval-minstrel-dance), RandomMind | CC0 **NV**; sin dato | La versión en bucle |
| Música de cueva | Recomendada | [Dark Cavern Ambient](https://opengameart.org/content/dark-cavern-ambient), Paul Wortmann | CC0 **NV**; sin dato | El OGG 002 (bucle continuo) |
| | Alternativa | El ambiente de cueva que el juego ya genera por código | Propio; 0 MB | Nada que bajar |
| Golpe cuerpo a cuerpo | Recomendada | [Impact Sounds](https://kenney.nl/assets/impact-sounds), Kenney (130 archivos) | CC0 **V**; sin dato | `impactPunch_heavy_*` * |
| | Alternativa | [RPG Audio](https://kenney.nl/assets/rpg-audio), Kenney (50 archivos) | CC0 **V**; sin dato | `knifeSlice`, `chop` * |
| Flecha (impacto) | Recomendada | Impact Sounds, Kenney (el mismo paquete) | CC0 **V** | `impactWood_medium_*` *; el disparo sigue con el silbido actual |
| | Alternativa | [Weapon Textures](https://opengameart.org/content/medieval-sound-effects-weapon-textures), autor sin confirmar | CC0 **NV**; sin dato | El disparo de arco largo (no figura un impacto de flecha) |
| Hechizo | Recomendada | [Basic Spell Impacts](https://lentikula.itch.io/freecc0-basic-spell-impacts-sfx), lentikula | CC0 **V**; zip de 13 MB, pago voluntario | 2 o 3 WAV, a elegir de oído |
| | Alternativa | [Magic Spell SFX](https://opengameart.org/content/magic-spell-sfx), JaggedStone | CC0 **NV**; 7 OGG | A elegir de oído |
| Golpe recibido | Recomendada | Impact Sounds, Kenney (el mismo paquete) | CC0 **V** | `impactSoft_heavy_*` * (golpe sordo, sin voz) |
| | Alternativa | [Hurt Sound Effects](https://opengameart.org/content/hurt-sound-effects), EZduzziteh | CC0 **NV**; sin dato | Quejidos, a elegir de oído |
| Volvió un grupo | Recomendada | [Music Jingles](https://kenney.nl/assets/music-jingles), Kenney (85 archivos) | CC0 **V**; sin dato | Un `jingles_PIZZI*` alegre * |
| | Alternativa | [Just a random fanfare](https://opengameart.org/content/just-a-random-fanfare), autor sin confirmar | CC0 **NV**; sin dato | La fanfarria |
| Murió un aventurero | Recomendada | Impact Sounds, Kenney (el mismo paquete) | CC0 **V** | `impactBell_heavy_*` *, una sola campanada grave |
| | Alternativa | [Campana de iglesia](https://freesound.org/people/TSP-Talk/sounds/847110/), TSP-Talk | CC0 **NV**; sin dato | Ese sonido (es un tañido de campana, no un doble fúnebre) |

\* Nombre de archivo esperado, **sin confirmar**: las páginas de Kenney no listan el contenido. Se confirma al abrir el zip.

## Descargas

- **5 en total** con las recomendadas: Impact Sounds, Music Jingles, Basic Spell Impacts, la música del gremio y la de cueva.
- Solo 3 tienen la licencia verificada. Las 2 músicas esperan que las abras en el navegador.
- Si las músicas medievales no pasan, hay CC0 verificado pero sin tema medieval ni de cueva confirmado: [Music Loop Bundle de Tallbeard](https://tallbeard.itch.io/music-loop-bundle) (zips de 28 a 152 MB; pide no usarlo en NFT ni IA) y [Short Music Loops de CoMiGo](https://comigo.itch.io/music-loops) (4,8 MB en MP3).
- Sonniss queda fuera (no es CC0). Cada audio que se apruebe se anota en `Juego/Assets/Terceros/LEEME.md`.

## Cómo se conectaría

La música del gremio suena en bucle en el gremio y se funde con la de cueva al entrar a la cueva (los goteos generados siguen); las dos obedecen al volumen del menú.
Cada golpe suena en el momento del impacto (cuerpo a cuerpo, flecha, hechizo), y el golpe recibido cuando el dañado es el jugador; reemplazan a los generados por código solo donde suenen mejor.
La tonada suena una vez al volver un grupo y la campana al registrarse una muerte; si vuelve un grupo con bajas, suena solo la campana.
