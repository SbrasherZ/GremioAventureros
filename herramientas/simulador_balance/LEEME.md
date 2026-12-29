# Simulador de balance

Herramienta de consola que mide las peleas y 90 días de gremio con las reglas reales de `Juego/Assets/Scripts/Core`. No necesita Unity y no cambia nada del juego.

## Cómo se corre

Hace falta el SDK de .NET 8. Desde esta carpeta:

```
dotnet run -c Release -- todo --salida ../../../salida_balance
```

`todo` tarda unos 2 minutos con 4 núcleos (`--semillas 8` baja a menos de 1). También se puede pedir una parte:

| Modo | Qué escribe |
|---|---|
| `peleas` | `peleas.md` y `peleas_resumen.csv`: clase contra clase por nivel, tiempo de pelea, rareza, enemigos y sensibilidad |
| `forja` | `forja.csv`: costo y venta a la Corona de forjar cada rareza |
| `riesgo` | `riesgo.csv`: éxito, caída y herida grave que muestra el mostrador contra lo que sale en la tirada |
| `tienda` | `tienda.csv`: cuántos compran un arma al precio que sugiere el juego |
| `gremio` | `gremio.md` y `gremio_dias.csv`: 5 estilos de Jefe, 20 semillas, 90 días |
| `extras` | variantes de tablones, hordas y rechazos, y sensibilidad del descanso (no entra en `todo`) |

Opciones: `--salida DIR`, `--semillas N`, `--dias N`, `--peleas N`, `--estilos prudente,misiones`. La misma semilla da siempre el mismo resultado. No guardes la salida dentro del repo.

## Probar un cambio sin tocar el juego

`probar_cambio.sh` copia Core a una carpeta temporal, cambia ahí un texto y corre el simulador. El texto viejo tiene que aparecer una sola vez en el archivo:

```
./probar_cambio.sh /tmp/prueba gremio --semillas 8 --estilos prudente -- Guild.Town.cs 'DefaultPlotPrice = 10000' 'DefaultPlotPrice = 5000'
```

## Qué es real y qué es supuesto

**Real (sale de Core):** estadísticas sugeridas por clase, daño, crítico, velocidad, defensa, aguante, vigor, maná, ki, habilidades, tablas de golpes de enemigos y compañeros; en el gremio, `Guild.Advance`, contratos, elección de misión, probabilidad y resultado, pagos, botín, experiencia, felicidad, hambre, tiendas, parcelas, hordas y rango.

**Supuesto:** está todo en `Assumptions.cs` y, cada estilo de Jefe, en `Style` (`GuildSim.cs`).

Peleas (las marcadas con * se mueven en la prueba de sensibilidad):

- Aciertan 80 % de los golpes cuerpo a cuerpo * y 75 % de los tiros y hechizos *.
- El escudo detiene entero el 30 % de lo que acertaría *.
- Empiezan a 10 m * y se acercan a 4,5 m por segundo. Después nadie vuelve a tomar distancia.
- Un golpe recibido de cerca corta el 25 % de los tiros o hechizos *.
- 10 % de los golpes entra por la espalda; 25 % los del Ladrón.
- Los dos llevan armadura de hierro, del peso que corresponde a lo que empuñan *.
- 0,2 s entre soltar una flecha y tensar la siguiente; quien se queda sin aguante descansa hasta la mitad.
- El Sanador se cura por debajo de 60 % de vida. A los 180 s gana quien tenga más vida.
- El arma del compañero no cuenta (así es el juego); el informe prueba también que cuente.
- No están: pasivas, reacciones elementales, estados de armas, contragolpes, guardias, empujones, sigilo ni golpes a varios a la vez.

Gremio:

- Pasos de 15 minutos de juego. Entre dos misiones pasa 1 hora * y el 35 % de las veces dan una vuelta de 1,5 h.
- Un grupo busca gente 1 hora como máximo; quien es invitado acepta 7 de cada 10 veces en total.
- El Jefe atiende una solicitud cada 20 s reales. Pide compañía si ve pocas chances y, si siguen siendo pocas, rechaza.
- Dos charlas por día por persona, al azar.
- El Jefe que pide mercadería repone el trigo hasta 7 unidades por persona, con un máximo de 100 por día y lo que entre en el almacén, y rellena el mostrador todo el tiempo que está.
- Quien construye deja siempre 300 de cobre en la caja. Aparta 4 parcelas del distrito exterior para tiendas.
- La horda, si el Jefe la enfrenta, se da por ganada y sin premio.
- Reino Selvarda (paga neutra, construir cuesta 20 % menos), modo normal, sin espectadores, sin tutorial.
- No están: salidas del Jefe en persona, su oficio y su bolsa, platos servidos en la taberna, cartas, subastas, torneos, mascotas, licencias, feria, entrenamiento ni rezos.

Estilos:

| Estilo | Mostrador | Recepcionista | Hace |
|---|---|---|---|
| prudente | 8 a 18 h | 1 turno, Cautelosa | rechaza menos de 50 %; 1 tablón, 1 taberna, 4 mesas, 2 cristales |
| comerciante | 8 a 18 h | 1 turno, Cautelosa | compra recursos al 20 %, compra y pone a la venta armas, madera y piedra |
| misiones | 8 a 22 h | 2 turnos, Confiada | rechaza menos de 25 %; 3 tablones, 4 tabernas, 15 mesas |
| constructor | 9 a 18 h | 2 turnos, Confiada | 6 tablones, 4 tabernas, 30 mesas, obras y muralla |
| descuidado | 18 a 20 h | ninguna | no construye, no pide mercadería, vende una vez por semana, no enfrenta hordas |

## Archivos

`Assumptions.cs` supuestos · `FightSim.cs` peleas · `GuildSim.cs` gremio y estilos · `Program.cs` modos e informes · `probar_cambio.sh` prueba de cambios.
