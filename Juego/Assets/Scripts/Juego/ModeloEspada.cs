using System.Collections.Generic;
using Gremio.Nucleo;
using UnityEngine;

// Arma el modelo 3D de una espada por código, a partir de sus números. Sin modelos prefabricados.
// La espada queda vertical: mango hacia abajo desde y=0, filo hacia arriba.
public static class ModeloEspada
{
    const int Tramos = 12;
    const float Grosor = 0.015f;

    static readonly Color[] ColorMaterial =
    {
        new Color(0.45f, 0.45f, 0.47f), new Color(0.7f, 0.72f, 0.75f), new Color(0.92f, 0.92f, 0.95f),
        new Color(0.55f, 0.85f, 1f), new Color(1f, 0.65f, 0.25f), new Color(0.4f, 0.2f, 0.6f),
    };
    static readonly Color[] ColorEfecto =
    {
        new Color(1f, 0.35f, 0.1f), new Color(0.4f, 0.8f, 1f), new Color(1f, 0.95f, 0.3f), new Color(0.8f, 0.05f, 0.15f),
        new Color(1f, 0.2f, 0.6f), new Color(0.5f, 1f, 0.6f), new Color(0.8f, 0.8f, 0.8f), new Color(1f, 1f, 0.8f),
    };
    public static readonly Color[] ColorRareza =
    {
        Color.white, new Color(0.3f, 1f, 0.3f), new Color(0.3f, 0.6f, 1f),
        new Color(0.75f, 0.35f, 1f), new Color(1f, 0.6f, 0.1f), new Color(1f, 0.25f, 0.25f),
    };

    public static GameObject Crear(Espada e)
    {
        var raiz = new GameObject(e.Nombre);
        Color metal = ColorMaterial[e.Material];

        var filo = Pieza(PrimitiveType.Cube, raiz, "Filo", Vector3.zero, Vector3.one, metal, 0.9f);
        filo.GetComponent<MeshFilter>().mesh = MallaFilo(e);

        PrimitiveType[] formas = { PrimitiveType.Cube, PrimitiveType.Cylinder, PrimitiveType.Sphere };
        var guarda = Pieza(formas[e.FormaGuarda], raiz, "Guarda", Vector3.zero,
            e.FormaGuarda == 1 ? new Vector3(0.04f, e.AnchoGuarda / 2, 0.04f) : new Vector3(e.AnchoGuarda, 0.035f, 0.05f), metal * 0.7f, 0.8f);
        if (e.FormaGuarda == 1) guarda.transform.localRotation = Quaternion.Euler(0, 0, 90);

        Pieza(PrimitiveType.Cylinder, raiz, "Mango", new Vector3(0, -e.LargoMango / 2, 0),
            new Vector3(0.03f, e.LargoMango / 2, 0.03f), new Color(0.3f, 0.18f, 0.1f), 0f);

        var pomo = Pieza(formas[e.FormaPomo], raiz, "Pomo", new Vector3(0, -e.LargoMango, 0),
            Vector3.one * e.TamPomo * (e.FormaPomo == 1 ? 0.6f : 1f), metal * 0.7f, 0.8f);
        if (e.FormaPomo == 0) pomo.transform.localRotation = Quaternion.Euler(45, 0, 45);
        if (e.FormaPomo == 1) pomo.transform.localScale = new Vector3(e.TamPomo, e.TamPomo * 0.3f, e.TamPomo);

        // Una runa luminosa por efecto, repartidas a lo largo del filo.
        for (int i = 0; i < e.Efectos.Count; i++)
        {
            float t = (i + 1f) / (e.Efectos.Count + 1) * (1 - e.Punta);
            var runa = Pieza(PrimitiveType.Sphere, raiz, "Runa", new Vector3(Desvio(e, t), t * e.LargoFilo, 0),
                new Vector3(e.AnchoFilo * 0.35f, e.AnchoFilo * 0.35f, Grosor * 2.2f), ColorEfecto[e.Efectos[i].tipo], 0f);
            var material = runa.GetComponent<Renderer>().material;
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", ColorEfecto[e.Efectos[i].tipo] * 3f);
        }
        return raiz;
    }

    static GameObject Pieza(PrimitiveType forma, GameObject padre, string nombre, Vector3 posicion, Vector3 escala, Color color, float metalico)
    {
        var pieza = GameObject.CreatePrimitive(forma);
        pieza.name = nombre;
        Object.Destroy(pieza.GetComponent<Collider>());
        pieza.transform.SetParent(padre.transform, false);
        pieza.transform.localPosition = posicion;
        pieza.transform.localScale = escala;
        var material = pieza.GetComponent<Renderer>().material;
        material.color = color;
        material.SetFloat("_Metallic", metalico);
        material.SetFloat("_Smoothness", metalico > 0 ? 0.8f : 0.2f);
        return pieza;
    }

    // Cuánto se desplaza el filo hacia un lado a la altura t (0 base, 1 punta): da la curva del sable.
    static float Desvio(Espada e, float t) => e.Curva * t * t;

    static float Ancho(Espada e, float t)
    {
        float inicioPunta = 1 - e.Punta;
        return t < inicioPunta ? e.AnchoFilo : e.AnchoFilo * (1 - (t - inicioPunta) / e.Punta);
    }

    // Filo de sección en rombo: cuatro caras planas por tramo, afinándose hasta la punta.
    static Mesh MallaFilo(Espada e)
    {
        var vertices = new List<Vector3>();
        var triangulos = new List<int>();

        Vector3[] Anillo(float t)
        {
            float x = Desvio(e, t), y = t * e.LargoFilo, medio = Ancho(e, t) / 2, grosor = Grosor * Ancho(e, t) / e.AnchoFilo;
            return new[] { new Vector3(x - medio, y, 0), new Vector3(x, y, grosor), new Vector3(x + medio, y, 0), new Vector3(x, y, -grosor) };
        }

        for (int i = 0; i < Tramos; i++)
        {
            var abajo = Anillo(i / (float)Tramos);
            var arriba = Anillo((i + 1) / (float)Tramos);
            for (int c = 0; c < 4; c++)
            {
                int n = vertices.Count, d = (c + 1) % 4;
                vertices.AddRange(new[] { abajo[c], arriba[c], arriba[d], abajo[d] });
                triangulos.AddRange(new[] { n, n + 2, n + 1, n, n + 3, n + 2 });
            }
        }

        var malla = new Mesh { name = "Filo" };
        malla.SetVertices(vertices);
        malla.SetTriangles(triangulos, 0);
        malla.RecalculateNormals();
        malla.RecalculateBounds();
        return malla;
    }
}
