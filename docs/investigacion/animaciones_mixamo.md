# Animaciones de Mixamo que podríamos usar (2026-11-26)

Pedido del autor: «hay algunas cosas que pueden servir para habilidades también o para reacciones; hacé una búsqueda exhaustiva» y «nos ahorraría muchos tokens en crear animaciones». Descargada y conectada una sola (la levantada *From Back*, el mismo día); el resto, sin bajar ni probar.

## En corto

- **Sirve y ahorra mucho** para reacciones, espada y escudo, mandoble, hacha, arco, magia, puños, oficios y vida en el gremio. Lo que hoy es una sesión de Blender con varias vueltas pasa a ser bajar, conectar y revisar.
- **No cubre** lanza, ballesta, katana, estoque, grimorio u orbe en la mano, picar mineral, herrería, cocina ni comer. La daga es escasa.
- **Son para el cuerpo en tercera persona** (compañeros, rivales, viewers, NPC, vista previa). El Jefe en primera persona no las muestra: sus gestos son poses de `FirstPersonRig`.

## Cómo se revisó y sus límites

Recorrí el catálogo de animaciones de mixamo.com (26 páginas de 96, más unas 70 búsquedas por palabra porque la paginación repite y saltea): **2.379 clips distintos por nombre y descripción** y 37 packs. La selección es **por nombre y descripción**: solo miré la vista previa de las levantadas. No vi ninguna sobre nuestros cuerpos (armadura, faldas, tacones, armas en la mano).

## Licencia

Gratis y sin regalías para juegos comerciales, sin crédito obligatorio ([preguntas frecuentes de Adobe](https://helpx.adobe.com/au/creative-cloud/faq/mixamo-faq.html)). **No es CC0** y los archivos sueltos no se pueden redistribuir ([foro de Adobe](https://community.adobe.com/questions-696/mixamo-faq-licensing-royalties-ownership-eula-and-tos-589400)): hoy el repositorio no tiene remoto; si algún día se publica, los FBX quedan fuera. Cada descarga se aprueba y se anota en `Juego/Assets/Terceros/LEEME.md`. Descargar pide la sesión del autor.

## 1. Reacciones (lo más urgente)

| Para qué | Clips | Nota |
|---|---|---|
| **Levantarse** | **Getting Up** (4): *From Back*, *From Being Knocked Down On The Ground*, *From Stomach*, *Standing From A Lying Prone*. Además *Stand Up* (From Back), *Standing Up* (From Lying On Stomach), *Kip Up* | *From Back* empieza acostado boca arriba, igual que termina nuestra caída; 251 fotogramas (unos 8 s a 30 fps), se recorta y acelera. *Knocked Down* dura 82 (unos 2,7 s) pero empieza ya sentado sobre las manos: pide enlace |
| Derribo | *Falling Down*, *Knocked Down* (boca abajo), *Knocked Out* (boca arriba o abajo), *Sweep Fall*, *Stumble Backwards*, *Shoulder Hit And Fall*, *Livershot Knockdown*, *Slipping*, *Tripping* | |
| En el aire | *Getting Thrown*, *Flying Back Death*, *Getting Hit Backwards*, *Falling Idle* → *Falling To Landing* / *To Roll* / *Hard Landing* | |
| Muerte (variedad) | *Standing React Death* Forward / Backward / Left / Right; *Standing Death* (con arco, 7); *Sword And Shield Death* (2); *Two Handed Sword Death* (2); *Dying* (10); *Crouch Death*, *Prone Death* | Resuelve «todos caen igual»: se elige por dirección del golpe y arma |
| Golpe recibido | *Standing React Large / Small From* Front, Back, Left, Right (con variantes de arco y hacha); *Head Hit* ligero, medio y fuerte; *Rib / Kidney / Stomach / Side Hit*; *Receiving An Uppercut* | Unos 80 clips: golpes por dirección y fuerza |
| Aturdido, herido, cansado | *Dizzy Idle*, *Stunned*, **Male Injured Pack** (20), *Injured Idle / Walk / Run*, *Running Tired*, *Laying Breathless* | Muestra la poca vida sin barra |
| Bloqueo y parada | *Sword And Shield Block* (idle, subir, bajar, agachado, *Blocked / Unblocked Impact*); *Great Sword Blocking* e *Impact*; *Standing Block Idle / Start / End / React Large*; alto, bajo, izquierda, derecha | |
| Esquiva | *Standing Dodge* ×4, *Dive Roll*, *Sprinting Forward Roll*, *Dodging Back / Right*, pasos de boxeo | Ya hay dash aprobados: solo si se quiere variedad |

## 2. Habilidades, por familia de gesto

Familias del inventario de habilidades (40 habilidades en 14 gestos).

| # | Gesto | Candidatos |
|---|---|---|
| 1 | Tajo horizontal | *Standing Melee Attack Horizontal / Backhand*, *Sword And Shield Slash* (5), *Great Sword Slash* (5) |
| 2 | Giro de 360° | *Standing Melee Attack 360 High / Low*, *Great Sword High Spin Attack* |
| 3 | Golpe vertical pesado | *Standing Melee Attack Downward*, *Great Sword Jump Attack*, *Standing Melee Run Jump Attack* |
| 4 | Carga de hombro o escudo | *Charge*, *Sword And Shield Attack* (4; falta ver si alguno golpea con el escudo) |
| 5 | Pisotón | *Stomp*, *Stomping*, *Standing 2H Magic Area Attack 01* |
| 6 | Grito, alzar arma | *Standing Taunt Battlecry*, *Standing Taunt Chest Thump*, *Roar*, *Rallying*, *Sword And Shield / Great Sword Power Up* |
| 7 | Guardia y contragolpe | Los de bloqueo más el tajo que siga |
| 8 | Ki: puños, palma, barrida | *Jab Cross*, *Hook*, *Uppercut*, *Punch Combo*, *Quad Punch*, *Flying Knee Punch Combo*, *Roundhouse / Side / Hurricane / Flying Kick*, *Leg Sweep*, *Fight Idle*, *Bouncing Fight Idle* |
| 9 | Estocada y salto con tajo | *Double Dagger Stab*, *Stabbing* (3), *Stealth Assassination*, *Thrust Slash*, *Upward Thrust*, *Standing Melee Run Jump Attack* |
| 10 | Lanzar | *Throw*, *Throw Object*, *Throwing*, *Frisbee Throw* |
| 11 | Disparo de arco | **Pro Longbow Pack** (39): *Draw Arrow*, *Aim Idle*, *Aim Recoil* (disparo), *Aim Overdraw* (carga), caminar apuntando, *Dodge* ×4. Falta tirar al cielo |
| 12 | Conjuro al frente | *Standing 1H Magic Attack 01*, *2H Magic Attack 01-02*, *Casting Spell*, *Magic Spell Casting* |
| 13 | Suelo y canalización | *2H Magic Area Attack 01* (al suelo) y *02* (atraer y reventar), *2H Magic Attack 03-04* (sostenido), *1H / 2H Cast Spell 01* (hacia arriba), *05* (alzar y palmada) |
| 14 | Mano abierta, curar | *Magic Heal*, *1H Magic Attack 02* (barrido), *Praying* (5) |

**Cuidado con dos reglas del autor** (chat de animaciones de habilidades, que tiene gestos propios a medio hacer): los lanzadores pelean con grimorio abierto u orbe en la izquierda, y el ladrón agarra la daga siempre al revés. Mixamo no trae ninguna de las dos: ahí sirven de base o hay que seguir con las nuestras. Coordinar antes de traer magia o dagas.

## 3. Posturas, andar y armas

- **Mandoble** (*Great Sword Pack*, 51): sacar y guardar, reposos, caminar, correr, girar, agacharse, patadas, combos.
- **Espada y escudo** (*Pro Sword and Shield Pack*, 51) y **hacha o maza** (*Pro Melee Axe Pack*, 47, incluye *One Hand / Two Hand Club Combo*, guardar el arma).
- **Espada suelta**: *Draw / Sheath Sword*, *One Hand / Two Hand Sword Combo*, *Slash Advance*.
- **Magia** (*Pro Magic Pack*, 56; *Magic Locomotion* 16; *Magic Spell* 13). **Arco**: *Longbow Locomotion* y *Aiming*.
- **Antorcha** (para la cueva y la noche): reposos, caminar, correr, agacharse, inspeccionar, encender, pelear con ella.
- **Sigilo**: *Sneak Walk*, *Crouched Sneaking*, *Crouch Walk* en 4 direcciones, *Hiding*, coberturas.

## 4. Oficios y recolección

**Farming Pack** (25): cavar, plantar, cosechar, regar, ordeñar, carretilla, cargar caja. Además *Pick Fruit* (3), *Pick Up Item*, *Gathering Objects*, **Fishing Cast / Idle** (carpa dorada), *Opening / Closing A Lid* (cofres), *Pulling Lever*, *Button Pushing*, *Open Door*, *Carrying*, *Rummaging*, *Searching Pockets*, *Kneeling Inspecting*. Para picar y talar no hay clip propio: probar *Standing Melee Attack Downward / Horizontal* con la herramienta en la mano.

## 5. Vida en el gremio y menú de expresiones

Sentados (unos 40: hablar, beber, reír, aplaudir, festejar, gritar, discutir, pulgar arriba, dormitar, pelear con el arma), *Stand To Sit* / *Sit To Stand*, hablar (7), saludar (*Waving* 4, *Standing Greeting*), reverencias, saludo militar, aplaudir, festejar, *Victory*, derrota, llorar, triste, enojado, asentir, negar, encogerse de hombros, pensar, aburrido, bostezar, apoyarse en la pared, dormir (*Sleeping Idle*, *Laying Sleeping*), *Bartending* (taberna), tirar dados, beso, borracho (*Male Drunk Pack*, 12), *Warrior Idle*, poses de hombre y mujer.

## 6. Movilidad y enemigos

- Trepar escalera, cuerda y pared, colgarse de cornisas, saltar cajas, nadar, arrastrarse (útil si el bosque o la cueva ganan altura o agua).
- Enemigos humanoides futuros (no sirven a nuestros goblins de hoy, que no tienen esqueleto): *Scary / Not So Scary Zombie Pack* (no muertos), *Creature Pack* y *Creature NPC* (monstruos bípedos).

## Orden de descarga sugerido

1. **Getting Up** *From Back* (arregla la levantada).
2. Reacciones: muertes por dirección, golpes *React Large / Small* y *Knocked Down*.
3. **Pro Sword and Shield**, **Great Sword** y **Pro Melee Axe** (cuatro clases de cuerpo a cuerpo).
4. **Pro Longbow** y **Pro Magic** (tirador y lanzadores).
5. **Farming**, pesca y vida en el gremio.

Un pack baja de una vez con todos sus clips. Formato: «FBX for Unity», «Without Skin», 30 fps. Antes de bajar muchos conviene probar **uno** en el juego (retargeting Humanoid, manos con arma, faldas y armadura).
