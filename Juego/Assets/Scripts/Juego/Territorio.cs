using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Exterior del gremio armado por código: terreno por semilla, bosques, parcelas y el límite que crece con la población.
// shortcut: todo se genera en el hilo principal al arrancar; pasar a Jobs o al Terrain de Unity si el mapa crece o se regenera en juego.
public class Territorio : MonoBehaviour
{
    public int semilla = 1234;

    const float Tamano = 700f, Paso = 2.5f;        // malla de 281x281 vértices
    const float Lote = 10f, Calle = 4f;           // grilla de 14 m: parcela + calle
    const int MaxHabitantes = 100;                // la zona plana se dimensiona para esta población
    const float Margen = 8f, RadioMinimo = 50f, AltoLimite = 30f;
    const int TramosLimite = 32, MaxArboles = 500;

    [System.Serializable]
    public class Parcela
    {
        public int Indice;
        public Vector3 Centro;
        public bool Ocupada;
    }

    // El gremio venderá estas parcelas; Ocupada se refleja en el color de la marca en la revisión de cada segundo.
    public List<Parcela> Parcelas = new List<Parcela>();
    public float RadioLimite { get; private set; }
    public int Habitantes { get; private set; }

    readonly List<Vector3> lugares = new List<Vector3>(); // centros de parcela posibles, del centro hacia afuera
    readonly List<Renderer> marcas = new List<Renderer>();
    readonly List<BoxCollider> tramos = new List<BoxCollider>();
    Material baseMat, matLibre, matOcupada;
    Mesh cubo;
    float radioPlano, ox, oz;
    int libres;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Arrancar() => new GameObject("Territorio").AddComponent<Territorio>();

    void Start()
    {
        var azar = new System.Random(semilla);
        ox = (float)azar.NextDouble() * 1000f;
        oz = (float)azar.NextDouble() * 1000f;

        float paso = Lote + Calle;
        for (int i = -12; i < 12; i++)
            for (int j = -12; j < 12; j++)
            {
                var c = new Vector3((i + 0.5f) * paso, 0, (j + 0.5f) * paso);
                if (Mathf.Abs(c.x) < 15 && c.z > -40 && c.z < 15) continue; // el gremio y la plaza frente a la puerta sur
                lugares.Add(c);
            }
        // Por distancia (y ángulo para desempatar): el pueblo crece en anillos.
        lugares.Sort((a, b) => a.sqrMagnitude != b.sqrMagnitude ? a.sqrMagnitude.CompareTo(b.sqrMagnitude)
            : Mathf.Atan2(a.z, a.x).CompareTo(Mathf.Atan2(b.z, b.x)));
        lugares.RemoveRange(2 * MaxHabitantes, lugares.Count - 2 * MaxHabitantes);
        radioPlano = Radio(lugares.Count) + 10f;

        cubo = Malla(PrimitiveType.Cube, out baseMat);
        matLibre = Pintura(new Color(0.80f, 0.70f, 0.45f));
        matOcupada = Pintura(new Color(0.55f, 0.30f, 0.20f));

        CrearTerreno();
        CrearBosques(azar);

        for (int i = 0; i < TramosLimite; i++)
        {
            var tramo = new GameObject("Limite", typeof(BoxCollider));
            tramo.transform.SetParent(transform, false);
            tramos.Add(tramo.GetComponent<BoxCollider>());
        }
        AjustarLimite();

        Debug.Assert(Altura(Radio(lugares.Count), 0) == 0f && Altura(0, -Radio(lugares.Count)) == 0f,
            "El límite máximo debe caer en terreno plano");

        // Cada segundo y no en Start: los NPC los crea ArranqueGremio y pueden no existir todavía.
        InvokeRepeating(nameof(Revisar), 0f, 1f);
    }

    float Radio(int cantidad) => cantidad == 0 ? RadioMinimo
        : Mathf.Max(RadioMinimo, lugares[cantidad - 1].magnitude + Lote * 0.7072f + Margen);

    float Ruido(float x, float z, float escala) => Mathf.PerlinNoise(x * escala + ox, z * escala + oz);

    float Altura(float x, float z)
    {
        float d = Mathf.Sqrt(x * x + z * z);
        float colinas = Mathf.SmoothStep(0, 1, (d - radioPlano) / 60f);
        float montes = Mathf.SmoothStep(0, 1, (d - radioPlano - 70f) / 110f);
        float ondas = Ruido(x, z, 0.012f) * 0.7f + Ruido(x, z, 0.04f) * 0.3f;
        float cresta = 1 - Mathf.Abs(Ruido(x, z, 0.007f) * 2 - 1); // ruido "ridged": crestas afiladas en vez de lomas
        return colinas * ondas * 28f + montes * (40f + cresta * cresta * 160f + Ruido(x, z, 0.03f) * 15f);
    }

    // El Lit de URP ignora los colores de vértice, así que el color va en una textura de un texel por vértice.
    void CrearTerreno()
    {
        int n = Mathf.RoundToInt(Tamano / Paso) + 1;
        var vertices = new Vector3[n * n];
        var uv = new Vector2[n * n];
        for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                float px = -Tamano / 2 + x * Paso, pz = -Tamano / 2 + z * Paso;
                float h = Altura(px, pz);
                if (Mathf.Abs(px) < 11 && Mathf.Abs(pz) < 11) h -= 0.05f; // bajo el piso del gremio (cara en y=0): sin z-fighting
                vertices[z * n + x] = new Vector3(px, h, pz);
                uv[z * n + x] = new Vector2((x + 0.5f) / n, (z + 0.5f) / n);
            }

        var triangulos = new int[(n - 1) * (n - 1) * 6];
        int t = 0;
        for (int z = 0; z < n - 1; z++)
            for (int x = 0; x < n - 1; x++)
            {
                int a = z * n + x, b = a + 1, c = a + n, d = c + 1;
                // Sentido horario visto desde arriba (x a la derecha, z hacia arriba): la cara mira a +y.
                triangulos[t++] = a; triangulos[t++] = c; triangulos[t++] = b;
                triangulos[t++] = b; triangulos[t++] = c; triangulos[t++] = d;
            }

        var colores = new Color32[n * n];
        for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                int x0 = Mathf.Max(x - 1, 0), x1 = Mathf.Min(x + 1, n - 1), z0 = Mathf.Max(z - 1, 0), z1 = Mathf.Min(z + 1, n - 1);
                float dx = (vertices[z * n + x1].y - vertices[z * n + x0].y) / ((x1 - x0) * Paso);
                float dz = (vertices[z1 * n + x].y - vertices[z0 * n + x].y) / ((z1 - z0) * Paso);
                colores[z * n + x] = ColorSuelo(vertices[z * n + x], Mathf.Sqrt(dx * dx + dz * dz));
            }
        var textura = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 8 };
        textura.SetPixels32(colores);
        textura.Apply();

        var malla = new Mesh { name = "Terreno", indexFormat = IndexFormat.UInt32 }; // 79k vértices: no cabe en 16 bits
        malla.vertices = vertices;
        malla.uv = uv;
        malla.triangles = triangulos;
        malla.RecalculateNormals();

        var suelo = new GameObject("Terreno", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
        suelo.transform.SetParent(transform, false);
        suelo.GetComponent<MeshFilter>().sharedMesh = malla;
        var material = Pintura(Color.white);
        material.mainTexture = textura;
        suelo.GetComponent<MeshRenderer>().sharedMaterial = material;
        suelo.GetComponent<MeshCollider>().sharedMesh = malla;
    }

    Color ColorSuelo(Vector3 p, float pendiente)
    {
        Color pasto = Color.Lerp(new Color(0.30f, 0.50f, 0.20f), new Color(0.42f, 0.58f, 0.25f), Ruido(p.x, p.z, 0.08f));
        Color roca = Color.Lerp(new Color(0.40f, 0.38f, 0.36f), new Color(0.55f, 0.52f, 0.48f), Ruido(p.x, p.z, 0.05f));
        float aRoca = Mathf.Max(Mathf.InverseLerp(0.5f, 0.9f, pendiente), Mathf.InverseLerp(60f, 90f, p.y));
        float aNieve = Mathf.InverseLerp(145f, 160f, p.y + Ruido(p.x, p.z, 0.04f) * 20f) * (1 - Mathf.InverseLerp(1.2f, 1.8f, pendiente));
        return Color.Lerp(Color.Lerp(pasto, roca, aRoca), new Color(0.95f, 0.96f, 0.98f), aNieve);
    }

    void CrearBosques(System.Random azar)
    {
        Mesh cilindro = Malla(PrimitiveType.Cylinder, out _), esfera = Malla(PrimitiveType.Sphere, out _);
        var troncos = new List<CombineInstance>();
        var copas = new[] { new List<CombineInstance>(), new List<CombineInstance>() }; // 0: arboleda abierta, 1: bosque cerrado
        const float Separacion = 7f;
        float fueraDelPueblo = (radioPlano + 15f) * (radioPlano + 15f);
        for (float z = -Tamano / 2; z < Tamano / 2; z += Separacion)
            for (float x = -Tamano / 2; x < Tamano / 2; x += Separacion)
            {
                float px = x + (float)azar.NextDouble() * Separacion, pz = z + (float)azar.NextDouble() * Separacion;
                float bioma = Ruido(px + 3000f, pz + 3000f, 0.01f);
                if (azar.NextDouble() >= Mathf.InverseLerp(0.55f, 0.8f, bioma) || px * px + pz * pz < fueraDelPueblo) continue;
                float y = Altura(px, pz);
                float pendiente = Mathf.Abs(Altura(px + 1, pz) - y) + Mathf.Abs(Altura(px, pz + 1) - y);
                if (y > 70f || pendiente > 0.7f) continue;
                // shortcut: al llegar al tope se cortan los últimos de la grilla (lado norte); si pasa seguido, bajar la densidad.
                if (troncos.Count >= MaxArboles) break;

                bool cerrado = bioma > 0.68f;
                float alto = 2.5f + (float)azar.NextDouble() * 2.5f, ancho = 3f + (float)azar.NextDouble() * 2.5f;
                var pie = new Vector3(px, y - 0.5f, pz); // hundido: la malla interpola entre vértices y no sigue exacto a Altura
                troncos.Add(new CombineInstance { mesh = cilindro,
                    transform = Matrix4x4.TRS(pie + Vector3.up * alto / 2, Quaternion.identity, new Vector3(0.5f, alto / 2, 0.5f)) });
                var copa = cerrado ? new Vector3(ancho * 0.8f, ancho * 1.8f, ancho * 0.8f) : new Vector3(ancho, ancho * 1.1f, ancho);
                copas[cerrado ? 1 : 0].Add(new CombineInstance { mesh = esfera,
                    transform = Matrix4x4.TRS(pie + Vector3.up * (alto + copa.y * 0.2f), Quaternion.identity, copa) });
            }
        Combinar("Troncos", troncos, new Color(0.35f, 0.22f, 0.12f));
        Combinar("Copas", copas[0], new Color(0.25f, 0.50f, 0.18f));
        Combinar("Copas bosque", copas[1], new Color(0.12f, 0.32f, 0.14f));
    }

    // Una malla y un material por tipo de pieza: tres draw calls para todo el bosque.
    void Combinar(string nombre, List<CombineInstance> partes, Color color)
    {
        if (partes.Count == 0) return;
        var malla = new Mesh { name = nombre, indexFormat = IndexFormat.UInt32 };
        malla.CombineMeshes(partes.ToArray(), true, true);
        var go = new GameObject(nombre, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(transform, false);
        go.GetComponent<MeshFilter>().sharedMesh = malla;
        go.GetComponent<MeshRenderer>().sharedMaterial = Pintura(color);
    }

    static Mesh Malla(PrimitiveType tipo, out Material material)
    {
        var temporal = GameObject.CreatePrimitive(tipo);
        var malla = temporal.GetComponent<MeshFilter>().sharedMesh;
        material = temporal.GetComponent<Renderer>().sharedMaterial;
        DestroyImmediate(temporal); // Destroy esperaría al fin del frame y su collider en el origen podría empujar al Jefe
        return malla;
    }

    Material Pintura(Color color)
    {
        var m = new Material(baseMat) { color = color };
        m.SetFloat("_Smoothness", 0.1f); // el Lit por defecto brilla como plástico
        return m;
    }

    void Revisar()
    {
        Habitantes = FindObjectsByType<AventureroNpc>().Length;
        // shortcut: tope de MaxHabitantes (200 parcelas); más población necesita subir MaxHabitantes y con eso la zona plana.
        int objetivo = Mathf.Min(2 * Habitantes, lugares.Count);
        // Si baja la población las parcelas se quedan: ya están en el mapa y pueden estar vendidas.
        if (objetivo > Parcelas.Count)
        {
            while (Parcelas.Count < objetivo) AgregarParcela();
            AjustarLimite();
        }
        libres = 0;
        for (int i = 0; i < Parcelas.Count; i++)
        {
            marcas[i].sharedMaterial = Parcelas[i].Ocupada ? matOcupada : matLibre;
            if (!Parcelas[i].Ocupada) libres++;
        }
    }

    void AgregarParcela()
    {
        var p = new Parcela { Indice = Parcelas.Count, Centro = lugares[Parcelas.Count] };
        Parcelas.Add(p);
        // Losa sin collider, de 1 a 5 cm sobre el suelo: se ve sin z-fighting y no estorba al caminar.
        var marca = new GameObject($"Parcela {p.Indice}", typeof(MeshFilter), typeof(MeshRenderer));
        marca.transform.SetParent(transform, false);
        marca.transform.position = p.Centro + Vector3.up * 0.03f;
        marca.transform.localScale = new Vector3(Lote, 0.04f, Lote);
        marca.GetComponent<MeshFilter>().sharedMesh = cubo;
        marcas.Add(marca.GetComponent<MeshRenderer>());
    }

    void AjustarLimite()
    {
        RadioLimite = Radio(Parcelas.Count);
        float largo = 2 * Mathf.PI * RadioLimite / TramosLimite * 1.1f; // solapados para no dejar rendijas entre tramos
        for (int i = 0; i < TramosLimite; i++)
        {
            float angulo = i * 2 * Mathf.PI / TramosLimite;
            var hacia = new Vector3(Mathf.Cos(angulo), 0, Mathf.Sin(angulo));
            // LookRotation(hacia) deja el eje x local tangente al círculo, que es el largo del tramo.
            tramos[i].transform.SetPositionAndRotation(hacia * (RadioLimite + 0.5f) + Vector3.up * (AltoLimite / 2 - 5f), Quaternion.LookRotation(hacia));
            tramos[i].size = new Vector3(largo, AltoLimite, 1f);
        }
    }

    void OnGUI()
    {
        GUI.Label(new Rect(Screen.width - 410, Screen.height - 30, 400, 25),
            $"Habitantes {Habitantes}   Parcelas libres {libres}/{Parcelas.Count}   Límite {RadioLimite:0} m");
    }
}
