using System.Collections.Generic;
using Gremio.Nucleo;
using UnityEngine;
using UnityEngine.InputSystem;

// Gremio de prueba en cajas grises, armado por código para no depender de editar la escena.
// shortcut: todo en un solo script y con OnGUI; separar en escena, prefabs y UI real cuando el bucle esté validado.
public class ArranqueGremio : MonoBehaviour
{
    const float Velocidad = 5f, Sensibilidad = 0.1f, AlcanceMostrador = 3f, AlcanceConstruir = 8f;
    static readonly Vector3 Circulo = new Vector3(0, 0, -4);

    // Forma, tamaño, color y texto de cada construcción (mismo orden que el enum Construccion).
    static readonly (PrimitiveType forma, Vector3 escala, Color color, string efecto)[] Piezas =
    {
        (PrimitiveType.Cube, new Vector3(1.5f, 0.8f, 1.5f), new Color(0.55f, 0.35f, 0.2f), "+2 de cupo: se invocan más aventureros"),
        (PrimitiveType.Cube, new Vector3(2f, 2.2f, 0.2f), new Color(0.35f, 0.22f, 0.1f), "+20 % de recompensa en las misiones"),
        (PrimitiveType.Sphere, new Vector3(0.9f, 0.9f, 0.9f), new Color(0.5f, 0.3f, 1f), "+15 % de acierto al tasar espadas y mazmorras"),
        (PrimitiveType.Cube, new Vector3(3f, 1.1f, 0.8f), new Color(0.5f, 0.12f, 0.12f), "+5 % de margen sobre los contratos de la Corona"),
    };
    static readonly string[] Nombres = { "Aldric", "Mira", "Tobias", "Sen", "Kaede", "Haruto", "Lyra", "Dorian", "Yuki", "Bram", "Elise", "Ren" };
    static readonly string[] Dificultades = { "baja", "media", "alta" }; // índices de EstimarDificultad

    readonly CasaGremio gremio = new CasaGremio { Oro = 500 };
    readonly System.Random azar = new System.Random();
    readonly List<string> registro = new List<string>();
    CharacterController jugador;
    Transform camara, mostrador;
    float inclinacion;

    // Grupo para una mazmorra, uno a la vez: se arma junto al mostrador, se cierra con 4 o a los TiempoFormacion,
    // y espera al Jefe hasta TiempoAprobacion; después se disuelve para que nadie quede esperando para siempre.
    const float TiempoFormacion = 12f, TiempoAprobacion = 40f;
    readonly List<AventureroNpc> grupo = new List<AventureroNpc>();
    Mision grupoMision;
    bool grupoCerrado;
    float grupoDesde; // Time.time al entrar el primero; al cerrarse se reinicia para la espera del Jefe
    int grupoEstimado; // dificultad que estimó el recepcionista, una sola vez al cerrarse

    bool construyendo;
    Construccion elegida;
    GameObject fantasma;
    float giroFantasma;

    static readonly Vector3 Expositor = new Vector3(-6, 0, 6);
    Espada espada; // la seleccionada del almacén; null si está vacío
    GameObject modeloEspada;
    int seleccion;

    void MostrarEspada(Espada nueva)
    {
        if (modeloEspada) Destroy(modeloEspada);
        espada = nueva;
        if (espada == null) return;
        modeloEspada = ModeloEspada.Crear(espada);
        modeloEspada.transform.position = Expositor + Vector3.up * 1.6f;
    }

    bool EnExpositor => Vector3.Distance(jugador.transform.position, Expositor) < 4f;

    // El expositor es el almacén del gremio: Z/X eligen, T tasa, V vende al mercader.
    void UsarExpositor(Keyboard teclado)
    {
        var almacen = gremio.Almacen;
        int total = almacen.Count;
        if (EnExpositor && total > 0)
        {
            if (teclado.zKey.wasPressedThisFrame) seleccion += total - 1;
            if (teclado.xKey.wasPressedThisFrame) seleccion++;
            seleccion %= total;
            var e = almacen[seleccion];
            if (teclado.tKey.wasPressedThisFrame)
                Anotar(gremio.Tasar(e, azar) ? $"Tasada: {e.Nombre} ≈{Moneda.Texto(e.ValorTasado.Value)}"
                    : e.ValorTasado != null ? $"{e.Nombre} ya estaba tasada"
                    : $"Falta dinero para tasar ({Moneda.Texto(CasaGremio.CostoTasacion)})");
            else if (teclado.vKey.wasPressedThisFrame)
                Anotar($"El mercader pagó {Moneda.Texto(gremio.Vender(e))} por {e.Nombre}");
        }
        seleccion = Mathf.Clamp(seleccion, 0, Mathf.Max(0, almacen.Count - 1));
        var actual = almacen.Count > 0 ? almacen[seleccion] : null;
        if (actual != espada) MostrarEspada(actual);
        if (modeloEspada) modeloEspada.transform.Rotate(0, 40 * Time.deltaTime, 0);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Arrancar() => new GameObject("Gremio").AddComponent<ArranqueGremio>();

    void Start()
    {
        if (Camera.main) Destroy(Camera.main.gameObject);

        Caja("Piso", new Vector3(0, -0.5f, 0), new Vector3(20, 1, 20));
        Caja("Pared N", new Vector3(0, 2, 10), new Vector3(20, 4, 0.5f));
        // Pared sur en dos tramos: el hueco de 3 m en el centro es la puerta al territorio.
        Caja("Pared S izq", new Vector3(-5.75f, 2, -10), new Vector3(8.5f, 4, 0.5f));
        Caja("Pared S der", new Vector3(5.75f, 2, -10), new Vector3(8.5f, 4, 0.5f));
        Caja("Pared E", new Vector3(10, 2, 0), new Vector3(0.5f, 4, 20));
        Caja("Pared O", new Vector3(-10, 2, 0), new Vector3(0.5f, 4, 20));
        mostrador = Caja("Mostrador", new Vector3(0, 0.6f, 7), new Vector3(6, 1.2f, 1)).transform;

        var circulo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        circulo.name = "Circulo de invocacion";
        circulo.transform.position = Circulo;
        circulo.transform.localScale = new Vector3(3, 0.02f, 3);
        circulo.GetComponent<Renderer>().material.color = new Color(0.2f, 0.9f, 1f);
        Destroy(circulo.GetComponent<Collider>());

        var cuerpo = new GameObject("Jefe");
        cuerpo.transform.position = new Vector3(0, 1.1f, 0);
        jugador = cuerpo.AddComponent<CharacterController>();
        camara = new GameObject("Camara", typeof(Camera), typeof(AudioListener)).transform;
        camara.SetParent(cuerpo.transform, false);
        camara.localPosition = new Vector3(0, 0.7f, 0);
        Cursor.lockState = CursorLockMode.Locked;

        InvocarHastaElCupo();

        Caja("Expositor", Expositor + Vector3.up * 0.5f, new Vector3(1, 1, 1));
    }

    static GameObject Caja(string nombre, Vector3 posicion, Vector3 escala)
    {
        var caja = GameObject.CreatePrimitive(PrimitiveType.Cube);
        caja.name = nombre;
        caja.transform.position = posicion;
        caja.transform.localScale = escala;
        return caja;
    }

    static GameObject CrearPieza(Construccion tipo)
    {
        var p = Piezas[(int)tipo];
        var pieza = GameObject.CreatePrimitive(p.forma);
        pieza.name = tipo.ToString();
        pieza.transform.localScale = p.escala;
        pieza.GetComponent<Renderer>().material.color = p.color;
        return pieza;
    }

    // Lore: cada aventurero nuevo llega de otro mundo por el círculo de invocación.
    void InvocarHastaElCupo()
    {
        while (gremio.Aventureros.Count < gremio.Cupo)
        {
            int n = gremio.Aventureros.Count;
            string nombre = n < Nombres.Length ? Nombres[n] : $"Invocado {n + 1}";
            var aventurero = new Aventurero(nombre);
            gremio.Aventureros.Add(aventurero);
            var npc = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            npc.name = nombre;
            Vector2 lugar = Random.insideUnitCircle * 4f;
            npc.transform.position = Circulo + new Vector3(lugar.x, 1, lugar.y);
            npc.AddComponent<AventureroNpc>().Iniciar(this, aventurero);
            Anotar($"{nombre} fue invocado desde otro mundo");
        }
    }

    void PublicarMisiones(Rango rango)
    {
        int nivel = (int)rango;
        float mejora = (float)gremio.MultiplicadorRecompensa;
        gremio.Tablon.Add(new Mision($"Encargo de rango {rango}", rango, false, (int)(100 * (nivel + 1) * mejora)));
        // El explorador de la Corona fija tier y dificultad, y el precio sigue a ambos.
        // Diseño: contrato F de 5p con 4p al grupo y 1p al gremio (margen 25 %). Con la Comision base (20 %), la recompensa
        // media de 400 da contrato 480: el grupo cobra lo mismo y el gremio 80c; con una Taberna (25 %) queda igual al ejemplo.
        double dificultad = Mision.DificultadMin + (Mision.DificultadMax - Mision.DificultadMin) * azar.NextDouble();
        gremio.Tablon.Add(new Mision($"Limpiar mazmorra de rango {rango}", rango, true, (int)(400 * (nivel + 1) * dificultad * mejora), dificultad));
    }

    bool EnMostrador => Vector3.Distance(jugador.transform.position, mostrador.position) < AlcanceMostrador;

    void Update()
    {
        ActualizarGrupo();
        var teclado = Keyboard.current;
        var raton = Mouse.current;
        if (teclado == null || raton == null) return;

        Vector2 giro = raton.delta.ReadValue() * Sensibilidad;
        inclinacion = Mathf.Clamp(inclinacion - giro.y, -80, 80);
        camara.localEulerAngles = new Vector3(inclinacion, 0, 0);
        jugador.transform.Rotate(0, giro.x, 0);

        float x = (teclado.dKey.isPressed ? 1 : 0) - (teclado.aKey.isPressed ? 1 : 0);
        float z = (teclado.wKey.isPressed ? 1 : 0) - (teclado.sKey.isPressed ? 1 : 0);
        jugador.SimpleMove(jugador.transform.TransformDirection(new Vector3(x, 0, z).normalized) * Velocidad);

        UsarExpositor(teclado);
        if (teclado.bKey.wasPressedThisFrame) CambiarModo(!construyendo);
        if (construyendo) Construir(teclado, raton);
        else if (EnMostrador) Atender(teclado);
    }

    void Atender(Keyboard teclado)
    {
        if (teclado.cKey.wasPressedThisFrame && gremio.ValorRecursos > 0)
        {
            int deudaAntes = gremio.Deuda;
            int cobrado = gremio.VenderRecursos();
            Anotar($"La Corona pagó {Moneda.Texto(cobrado)}" + Retencion(deudaAntes));
        }
        else if (teclado.pKey.wasPressedThisFrame)
        {
            if (gremio.PedirPrestamo()) Anotar($"La Corona prestó {Moneda.Texto(CasaGremio.Prestamo)}; se deben {Moneda.Texto(gremio.Deuda)}");
            else Anotar($"La Corona no presta otra vez hasta saldar la deuda ({Moneda.Texto(gremio.Deuda)})");
        }

        if (!grupoCerrado) return;
        if (teclado.eKey.wasPressedThisFrame)
        {
            gremio.Autorizar(grupo[0].Datos, grupoMision); // todos pasaron PuedeAceptar al sumarse; esto la saca del tablón
            var partida = new List<AventureroNpc>(grupo);
            float duracion = Random.Range(6f, 14f);
            foreach (var npc in partida) npc.Partir(grupoMision, duracion, partida);
            Anotar($"Aprobado: grupo de {partida.Count} a {grupoMision.Nombre}");
            grupo.Clear();
            grupoCerrado = false;
        }
        else if (teclado.qKey.wasPressedThisFrame) DisolverGrupo("rechazado por el Jefe");
    }

    static Vector3 LugarDeEspera(int i) => new Vector3(4f + 1.3f * i, 1, 5.5f); // a un costado del mostrador, en fila

    // Un NPC que eligió una mazmorra se suma al grupo en formación (o lo empieza) y espera junto al mostrador.
    void SumarAlGrupo(AventureroNpc npc, Mision mision)
    {
        if (grupo.Count == 0)
        {
            grupoMision = mision;
            grupoDesde = Time.time;
            Anotar($"{npc.Datos.Nombre} arma un grupo para {mision.Nombre}");
        }
        grupo.Add(npc);
        npc.Esperar(LugarDeEspera(grupo.Count - 1));
        if (grupo.Count == Mision.MaxGrupo) CerrarGrupo();
    }

    void CerrarGrupo()
    {
        grupoCerrado = true;
        grupoDesde = Time.time;
        grupoEstimado = gremio.EstimarDificultad(grupoMision, gremio.Precision, azar);
        Anotar($"Grupo de {grupo.Count} pide permiso para {grupoMision.Nombre}");
    }

    void DisolverGrupo(string motivo)
    {
        foreach (var npc in grupo) npc.Descansar();
        grupo.Clear();
        grupoCerrado = false;
        Anotar($"Grupo disuelto: {motivo}");
    }

    void ActualizarGrupo()
    {
        if (grupo.Count == 0) return;
        if (!gremio.Tablon.Contains(grupoMision)) DisolverGrupo("la mazmorra ya no está en el tablón");
        else if (!grupoCerrado && Time.time - grupoDesde > TiempoFormacion) CerrarGrupo();
        else if (grupoCerrado && Time.time - grupoDesde > TiempoAprobacion) DisolverGrupo("el Jefe no respondió");
    }

    void CambiarModo(bool activo)
    {
        construyendo = activo;
        if (fantasma) Destroy(fantasma);
        if (activo) Elegir(elegida);
    }

    void Elegir(Construccion tipo)
    {
        elegida = tipo;
        if (fantasma) Destroy(fantasma);
        fantasma = CrearPieza(tipo);
        fantasma.name = "Vista previa";
        Destroy(fantasma.GetComponent<Collider>()); // para no chocar con la vista previa
    }

    void Construir(Keyboard teclado, Mouse raton)
    {
        Key[] teclas = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };
        for (int i = 0; i < teclas.Length; i++)
            if (teclado[teclas[i]].wasPressedThisFrame) Elegir((Construccion)i);
        if (teclado.rKey.wasPressedThisFrame) giroFantasma += 90;

        // Punto del piso al que mira la cámara, ajustado a una grilla de medio metro.
        var rayo = new Ray(camara.position, camara.forward);
        bool valido = new Plane(Vector3.up, Vector3.zero).Raycast(rayo, out float distancia) && distancia < AlcanceConstruir;
        fantasma.SetActive(valido);
        if (!valido) return;

        Vector3 punto = rayo.GetPoint(distancia);
        float alto = Piezas[(int)elegida].escala.y / 2;
        fantasma.transform.SetPositionAndRotation(
            new Vector3(Mathf.Round(punto.x * 2) / 2, alto, Mathf.Round(punto.z * 2) / 2),
            Quaternion.Euler(0, giroFantasma, 0));

        if (!raton.leftButton.wasPressedThisFrame) return;
        if (!gremio.Construir(elegida)) { Anotar($"Falta dinero para {elegida} ({Moneda.Texto(CasaGremio.Costo(elegida))})"); return; }

        var pieza = CrearPieza(elegida);
        pieza.transform.SetPositionAndRotation(fantasma.transform.position, fantasma.transform.rotation);
        Anotar($"Construido: {elegida}");
        InvocarHastaElCupo();
    }

    // Un NPC llegó al mostrador. Los encargos los toma solo; una mazmorra lo suma al grupo, que pasa por el Jefe.
    public void PedirMision(AventureroNpc npc)
    {
        var a = npc.Datos;
        if (!gremio.Tablon.Exists(m => gremio.PuedeAceptar(a, m)))
        {
            gremio.Tablon.RemoveAll(m => grupo.Count == 0 || m != grupoMision); // no le borra la mazmorra al grupo que se arma
            PublicarMisiones(a.Rango);
        }

        var opciones = gremio.Tablon.FindAll(m => gremio.PuedeAceptar(a, m));
        var mision = opciones[azar.Next(opciones.Count)];
        if (mision.EsMazmorra)
        {
            if (grupo.Count == 0 || (!grupoCerrado && mision == grupoMision)) { SumarAlGrupo(npc, mision); return; }
            mision = opciones.Find(m => !m.EsMazmorra);
            if (mision == null) { npc.Descansar(); return; }
        }
        gremio.Autorizar(a, mision); // opciones ya filtradas por PuedeAceptar
        npc.Partir(mision, Random.Range(6f, 14f));
    }

    public void VolverDeMision(AventureroNpc npc)
    {
        if (npc.Grupo != null) { VolverGrupo(npc); return; }
        var a = npc.Datos;
        var m = npc.Mision;
        // No debería pasar (el rango no cambia fuera), pero Resolver lanzaría excepción.
        if (m == null || !gremio.PuedeAceptar(a, m)) { Anotar($"{a.Nombre} volvió sin poder cumplir la misión"); return; }

        int oroAntes = gremio.Oro, deudaAntes = gremio.Deuda;
        var resultado = gremio.Resolver(a, m, azar);
        int ganancia = gremio.Oro - oroAntes; // antes del botín, que también mueve la caja
        string pago = resultado == Resultado.Exito
            ? $" · la Corona pagó {Moneda.Texto(ganancia + m.Recompensa)}, quedan {Moneda.Texto(ganancia)} al gremio" + Retencion(deudaAntes)
            : "";
        var hallada = resultado == Resultado.Exito ? gremio.RepartirBotin(a, m, azar) : null;
        Anotar($"{a.Nombre} · {m.Nombre} · {resultado}" + pago + (hallada != null ? $" · halló {hallada.Nombre} [{hallada.Rareza}]" : ""));
    }

    // El primero del grupo que termina trae a todos: se resuelve una sola vez y en una sola línea del registro.
    void VolverGrupo(AventureroNpc npc)
    {
        var miembros = npc.Grupo;
        var m = npc.Mision;
        foreach (var otro in miembros)
        {
            otro.Grupo = null;
            if (otro != npc) otro.Regresar(); // npc lo hace su propio Update
        }

        var datos = miembros.ConvertAll(n => n.Datos);
        var oroAntes = datos.ConvertAll(d => d.Oro);
        var armados = datos.FindAll(d => d.Arma != null); // antes de resolver: la derrota borra el arma
        int cajaAntes = gremio.Oro, deudaAntes = gremio.Deuda;
        var (resultado, derrotados) = gremio.Resolver(datos, m, azar); // todos pasaron PuedeAceptar al sumarse y el rango no cambió desde entonces
        string texto = $"Grupo de {datos.Count} · {m.Nombre} · {resultado}";
        if (resultado == Resultado.Exito)
        {
            int ganancia = gremio.Oro - cajaAntes; // antes del botín, que también mueve la caja
            texto += $" · la Corona pagó {Moneda.Texto(ganancia + m.Recompensa)}, quedan {Moneda.Texto(ganancia)} al gremio" + Retencion(deudaAntes);
            var detalle = new List<string>();
            for (int i = 0; i < datos.Count; i++)
            {
                string linea = $"{datos[i].Nombre} +{Moneda.Texto(datos[i].Oro - oroAntes[i])}"; // medido antes de su botín
                var hallada = gremio.RepartirBotin(datos[i], m, azar);
                detalle.Add(hallada != null ? $"{linea} y halló {hallada.Nombre} [{hallada.Rareza}]" : linea);
            }
            texto += " · " + string.Join(", ", detalle);
        }
        else
        {
            var perdieron = derrotados.FindAll(armados.Contains);
            if (perdieron.Count > 0) texto += " · pierden su arma: " + string.Join(", ", perdieron.ConvertAll(d => d.Nombre));
        }
        Anotar(texto);
    }

    string Retencion(int deudaAntes)
    {
        int retenido = deudaAntes - gremio.Deuda;
        return retenido > 0 ? $" (retuvo {Moneda.Texto(retenido)} por la deuda)" : "";
    }

    void Anotar(string linea)
    {
        registro.Add(linea);
        if (registro.Count > 8) registro.RemoveAt(0);
    }

    void OnGUI()
    {
        GUILayout.BeginArea(new Rect(10, 10, 440, 620), GUI.skin.box);
        GUILayout.Label($"Caja: {Moneda.Texto(gremio.Oro)}   Deuda: {Moneda.Texto(gremio.Deuda)}"
            + (gremio.ValorRecursos > 0 ? $"   Depósito: {Moneda.Texto(gremio.ValorRecursos)}" : ""));
        GUILayout.Label($"Cupo {gremio.Aventureros.Count}/{gremio.Cupo}   Tasación {gremio.Precision:P0}   Margen Corona {gremio.Comision:P0}   Recompensas x{gremio.MultiplicadorRecompensa:0.0}");
        GUILayout.Space(8);

        if (construyendo)
        {
            GUILayout.Label("MODO CONSTRUCCIÓN");
            for (int i = 0; i < Piezas.Length; i++)
            {
                var tipo = (Construccion)i;
                string marca = tipo == elegida ? ">" : "  ";
                GUILayout.Label($"{marca} {i + 1}. {tipo} ({Moneda.Texto(CasaGremio.Costo(tipo))}, tienes {gremio.Cantidad(tipo)}): {Piezas[i].efecto}");
            }
        }
        else
            foreach (var a in gremio.Aventureros)
                GUILayout.Label($"{a.Nombre}  rango {a.Rango}  {Moneda.Texto(a.Oro)}  {a.Arma?.Nombre ?? "sin arma"}");

        if (grupo.Count > 0)
        {
            GUILayout.Space(8);
            GUI.contentColor = Color.yellow;
            string miembros = string.Join("\n", grupo.ConvertAll(n => $"   {n.Datos.Nombre}  rango {n.Datos.Rango}  {n.Datos.Arma?.Nombre ?? "sin arma"}"));
            GUILayout.Label(grupoCerrado
                ? $"SOLICITUD: grupo de {grupo.Count} para «{grupoMision.Nombre}» (dificultad ~{Dificultades[grupoEstimado]}, recompensa {Moneda.Texto(grupoMision.Recompensa)} a repartir)\n{miembros}\nE aprobar / Q rechazar en el mostrador ({TiempoAprobacion - (Time.time - grupoDesde):0} s)"
                : $"Grupo en formación para «{grupoMision.Nombre}» ({grupo.Count}/{Mision.MaxGrupo})\n{miembros}");
            GUI.contentColor = Color.white;
        }

        GUILayout.Space(8);
        foreach (var linea in registro) GUILayout.Label(linea);
        GUILayout.EndArea();

        // Ficha de la espada seleccionada del almacén, al estilo ventana de estado.
        GUILayout.BeginArea(new Rect(Screen.width - 380, 10, 370, 330), GUI.skin.box);
        if (espada == null) GUILayout.Label("Almacén vacío: aquí llegan las espadas que les sobran a los aventureros.");
        else
        {
            GUILayout.Label($"Almacén {seleccion + 1}/{gremio.Almacen.Count}");
            GUI.contentColor = ModeloEspada.ColorRareza[(int)espada.Rareza];
            GUILayout.Label($"{espada.Nombre}\n[{espada.Rareza}]");
            GUI.contentColor = Color.white;
            GUILayout.Label($"Daño {espada.Dano}");
            foreach (var (tipo, valor) in espada.Efectos)
                GUILayout.Label($"+{valor} % {GeneradorEspadas.NombresEfecto[tipo]}");
            if (espada.Pasiva != null) GUILayout.Label($"Pasiva: {espada.Pasiva}");
            if (espada.Activa != null) GUILayout.Label($"Activa: {espada.Activa}");
            GUILayout.Label(espada.ValorTasado == null ? "Valor: sin tasar" : $"Valor tasado: ≈{Moneda.Texto(espada.ValorTasado.Value)}");
            if (EnExpositor) GUILayout.Label($"Z/X: elegir   T: tasar ({Moneda.Texto(CasaGremio.CostoTasacion)})   V: vender");
        }
        GUILayout.EndArea();

        string ayuda = construyendo ? "1-4: elegir   R: girar   Clic: colocar   B: salir"
            : EnMostrador ? (grupoCerrado ? "E: aprobar grupo   Q: rechazar   " : "")
                + (gremio.ValorRecursos > 0 ? "C: vender recursos a la Corona   " : "") + "P: préstamo   B: construir"
            : EnExpositor ? "Z/X: elegir espada   T: tasar   V: vender   B: construir"
            : "WASD y ratón. Los aventureros toman encargos solos y arman grupos para las mazmorras; en el mostrador apruebas los grupos y pides préstamos.   B: construir";
        GUI.Label(new Rect(10, Screen.height - 30, 700, 25), ayuda);
    }
}
