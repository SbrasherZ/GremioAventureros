# Pruebas de Core sin Unity

Compila `Juego/Assets/Scripts/Core` y corre con .NET 8 las pruebas EditMode que no necesitan el motor. No hace falta tener Unity instalado ni los `.csproj` que Unity genera.

```
dotnet test herramientas/pruebas_core -c Release
```

Una clase o una prueba sola:

```
dotnet test herramientas/pruebas_core -c Release --filter "FullyQualifiedName~SaveTests"
```

La corrida completa tarda varios minutos: casi todo se va en los mapas (`ForestTests`, `ErrandRunTests`, `ErrandRankETests`, `ReliefTests`, `CaveTests`). Sin esas cinco clases tarda cerca de un minuto:

```
dotnet test herramientas/pruebas_core -c Release --filter "FullyQualifiedName!~.ForestTests&FullyQualifiedName!~.ErrandRunTests&FullyQualifiedName!~.ErrandRankETests&FullyQualifiedName!~.ReliefTests&FullyQualifiedName!~.CaveTests"
```

Qué queda afuera, y solo se prueba en Unity:

- Los archivos de la lista `NeedsUnity` de `PruebasCore.csproj` (modelos, animación, sonido, gráficos).
- Las pruebas sueltas entre `#if UNITY_5_3_OR_NEWER` y `#endif`: las que crean objetos del motor y tres que comparan el último bit de un `float` (el Mono de Unity redondea distinto que .NET).
- PlayMode.

`UnityShim.cs` tiene los reemplazos mínimos para que compile: la carpeta `Assets`, leer los JSON de `Resources` y el idioma de los textos. Una prueba nueva de reglas entra sola; si usa el motor, va entre `#if UNITY_5_3_OR_NEWER`.

`herramientas/pruebas_fuera_de_unity` sigue sirviendo para compilar también Game y Editor en la PC que tiene Unity.
