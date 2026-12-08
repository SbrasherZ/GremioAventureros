# Compilar y probar sin Unity

Para cuando Unity está abierto u ocupado por otro chat (2026-12-07, pasada de limpieza).

- `python compilar.py` (desde `Juego/`): compila los 6 ensamblados (Core, Game, pruebas EditMode y PlayMode, Assembly-CSharp y Editor) con el Roslyn del SDK de .NET, leyendo los `.csproj` que genera Unity. Muestra errores y advertencias. Agrega las pruebas nuevas que el `.csproj` todavía no lista y salta archivos borrados.
- `bash probar.sh [Filtro]`: compila y corre las pruebas EditMode por reflexión (`corredor/`, consola .NET 10 con el NUnit de Unity). Filtro = parte del nombre del fixture. Cada prueba tiene 20 s.
- Las pruebas que llaman al motor fallan con `SecurityException: ECall`, `TypeInitializationException` o rutas de `Application.dataPath`: es normal. Sirve para comparar antes y después (`grep ^PASS`), no reemplaza correr en Unity. PlayMode no corre acá.
- El 2026-12-07 pasaban 1021 de 1328.
