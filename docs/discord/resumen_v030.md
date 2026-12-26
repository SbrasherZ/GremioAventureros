# ✨ GuildMaster Respawn — Release `v0.3.0` (Pre-alfa)

¡Llegó la **`v0.3.0`** con un salto gráfico cinematográfico, atmósfera viva, animaciones mejoradas, **estaciones 3D interactivas**, **9 Mascotas Isekai por 6 Tiers**, el **Asedio de 2 Fases con Murallas Progresivas `0–5`**, **escalado secreto de invasiones por mazmorras descuidadas** y un **rebalanceo económico real en plata y oro**!

## 🎨 Gráficos y Atmósfera Cinematográfica
- **Tonemapping ACES + Bloom calibrado** para un estilo anime/isekai mucho más vibrante y limpio.
- **Gradación dinámica por hora del día**: amanecer cálido, mediodía equilibrado, atardecer dorado y noche fría.
- **Partículas ambientales en el salón**: motas doradas flotando en haces de sol y brasas cálidas que **escalan con el prestigio/rango del gremio** (*Refugio Humilde* → *Leyenda Imperial*).

## 💃 Mejoras de Animación y FX
- **Celebraciones (`Celebrate`)**: los aventureros festejan levantando ambos brazos con rebote corporal y gesto facial alegre.
- **Seguimiento de mirada (`LookTarget`)**: la cabeza gira suavemente hacia el objetivo (`±42°`).
- **Partículas de cariño (`PetHeartBurst`)** al acariciar mascotas del gremio.

## 🛡️ Asedio de 2 Fases (`Modo Descanso ↔ Modo Combate`), Murallas `0–5` y Escalado Secreto
- **Murallas progresivas (5 modelos 3D en Blender)** mejorables desde el **Escritorio del Jefe → Pueblo**:
  - `Nv 0`: Sin muralla (`0 HP`)
  - `Nv 1`: Empalizada simple (`400 HP`, `1.000c`)
  - `Nv 2`: Empalizada reforzada (`800 HP`, `3.000c`, `15 Rep`)
  - `Nv 3`: Muro de piedra (`1.400 HP`, `8.000c`, `30 Rep`)
  - `Nv 4`: Sillares (`2.200 HP`, `20.000c`, `50 Rep`)
  - `Nv 5`: **Muralla Imperial (`3.500 HP`, `50.000c`, `80 Rep`)** (`+25% HP` con licencia *Bóveda Blindada*).
- **Medidor Secreto de Invasión (`SecretInvasionPool`)**: cada día que dejas una mazmorra sin completar en el tablón tiene una probabilidad creciente (**10 días = 10% diario**) de sumar enemigos y **élites peligrosos** a la próxima invasión, incluso si tu gremio es de rango F.
- **Fase 1 — Defensa del Portón** (`F3 → Invasión → ¡Defender el Portón en Persona!`): 3 oleadas en **Modo Combate** real con aliados del gremio. Los enemigos priorizan **romper el portón y cruzar la línea invisible**; sin brechas ganas **Victoria Perfecta (`+150c`, `+20 Rep` y `0c` de reparación)**.
- **Fase 2 — Defensa de la Ciudad**: si se cuelan invasores (o caes afuera), reapareces en la plaza defendiendo las casas y tiendas del pueblo. Cada golpe suma a la **Factura de Reparaciones** del Gremio y afecta a los propietarios. Al terminar, pulsa **`L`** para volver al **Modo Descanso**.

## 🐾 9 Mascotas Isekai por 6 Tiers de Rareza (`F3 → Mascotas`)
- Adopta tu mascota 3D hecha en Blender (con **aura luminosa para Raro+**, vínculo `0–100` y caricias con **`E`** que dan `+5` vínculo y `+4` felicidad a todo el plantel):
  - **[Común]** *Cachorro de Taberna* (`1.500c`, `+3% EXP`) · *Gato del Gremio* (`1.500c`, `+4% Cobre`)
  - **[Poco Común]** *Lobo Bebé* (`4.500c`, `+5% Crít / +4 Def`) · *Zorro del Bosque* (`4.500c`, `+5% Cobre / +4% EXP`)
  - **[Raro]** *Slime Celeste Real* (`15.000c`, `+8% EXP / +6 Def`)
  - **[Épico]** *Zorro de Brasas* (`45.000c`, `+10% Crít / +8% Cobre`) · *Búho Arcano* (`50.000c`, `+18% Regen Maná / +10% EXP`)
  - **[Legendario]** *Grifo Dorado* (`150.000c`, `+12% EXP / +12% Cobre / +22 Def`)
  - **[Mítico]** *Dragón Bebé del Gremio* (`400.000c`, `+18% EXP / +18% Cobre / +12% Crít / +35 Def`)

## ⚖️ Rebalanceo Económico Incremental (`v0.3.0`)
- Precios ajustados para metas reales a mediano/largo plazo (mostrados en **oro/plata/cobre**):
  - **Estaciones y muebles**: *Muñeco* `800c`, *Trofeo* `1.000c`, *Maniquí* `1.200c`, *Fogón* `1.200c`, *Bóveda* `1.500c`, *Yunque Rúnico* `2.000c`, *Podio de Subastas* `3.000c`.
  - **Ayudante de Taberna**: `1.500c`.
  - **Licencias (`F3`)**: *Taberna Gourmet* `1.500c` → *Altar Maestro* `3.500c` → *Forja Real* `6.000c` → *Subastas Nobles* `12.000c` → *Bóveda Blindada* `25.000c` → *Gremio Imperial* `60.000c`.

## 🔨 Estaciones Físicas Interactivas (`[E]`) + Taberna Viva + Tutorial
- **Yunque Rúnico** (`F9`), **Fogón de Cocina** (`F5`), **Podio de Subastas** (`F7`) y **Taberna Viva** integrada en `F5`.
- **Tutorial inicial actualizado** cubriendo el inicio vacío, muebles esenciales, murallas en el Escritorio del Jefe, hambre/sed, núcleos y atajos (`F1`–`F11`, `L`).
