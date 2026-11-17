using System;
using System.Collections.Generic;

namespace Gremio.Nucleo
{
    public enum Rareza { Comun, PocoComun, Raro, Epico, Legendario, Mitico }

    public class Espada
    {
        public int SemillaPlano, SemillaValores;
        public Rareza Rareza;
        public int Material;
        public string Nombre;

        // Forma, en metros. La usa el generador del modelo 3D.
        public float LargoFilo, AnchoFilo, Curva, Punta, AnchoGuarda, LargoMango, TamPomo;
        public int FormaGuarda, FormaPomo;

        public int Dano;
        public readonly List<(int tipo, int valor)> Efectos = new List<(int, int)>();
        public string Pasiva, Activa;
        public int ValorEstimado;   // valor real; el jugador no lo ve
        public int? ValorTasado;    // lo que dijo el tasador; null si nadie la tasó
    }

    // Una espada sale de dos semillas: la del plano fija rareza, material, forma y qué efectos tiene;
    // la de valores fija cuánto vale cada número. Botín encontrado: ambas iguales.
    // Forjar con un plano: misma semilla de plano y otra de valores.
    public static class GeneradorEspadas
    {
        public static readonly string[] Materiales = { "Hierro", "Acero", "Plata", "Mithril", "Oricalco", "Adamantita" };
        public static readonly string[] NombresEfecto =
            { "Daño de fuego", "Daño de hielo", "Daño de rayo", "Robo de vida", "Golpe crítico", "Velocidad de ataque", "Penetración de armadura", "Daño a no-muertos" };
        static readonly string[] Sufijos =
            { "de las llamas", "de la escarcha", "de la tormenta", "del vampiro", "del verdugo", "del viento", "perforante", "sagrada" };
        static readonly string[] Pasivas = { "Sed de sangre", "Filo eterno", "Bendición del héroe", "Segundo aliento" };
        static readonly string[] Activas = { "Tajo dimensional", "Hoja llameante", "Juicio celestial", "Paso sombrío" };
        static readonly string[] SilabasA = { "Val", "Kar", "Eld", "Mor", "Syl", "Dra", "Ast", "Fen" };
        static readonly string[] SilabasB = { "dris", "gath", "ion", "wen", "thar", "mir", "ael", "zor" };

        // Por rareza: tope acumulado sobre 1000, probabilidad de pasiva y de activa. Cantidad de efectos = rareza.
        static readonly int[] TopeRareza = { 600, 850, 950, 990, 999, 1000 };
        static readonly double[] ProbPasiva = { 0, 0, 0.3, 0.6, 1, 1 };
        static readonly double[] ProbActiva = { 0, 0, 0, 0.3, 0.7, 1 };

        public static Espada Generar(int semillaPlano, int? semillaValores = null, Rareza? rarezaForzada = null)
        {
            var forma = new Random(semillaPlano);
            var valores = new Random(semillaValores ?? semillaPlano);
            var e = new Espada { SemillaPlano = semillaPlano, SemillaValores = semillaValores ?? semillaPlano };

            int tirada = forma.Next(1000);
            e.Rareza = rarezaForzada ?? (Rareza)Array.FindIndex(TopeRareza, tope => tirada < tope);
            int r = (int)e.Rareza;
            e.Material = Math.Clamp(r + forma.Next(-1, 2), 0, Materiales.Length - 1);

            e.LargoFilo = Entre(forma, 0.5f, 1.4f);
            e.AnchoFilo = Entre(forma, 0.05f, 0.12f);
            e.Curva = forma.NextDouble() < 0.3 ? Entre(forma, 0.05f, 0.18f) : 0;
            e.Punta = Entre(forma, 0.15f, 0.4f);
            e.AnchoGuarda = Entre(forma, 0.15f, 0.35f);
            e.LargoMango = Entre(forma, 0.15f, 0.22f) + (e.LargoFilo > 1.1f ? 0.12f : 0);
            e.TamPomo = Entre(forma, 0.03f, 0.06f);
            e.FormaGuarda = forma.Next(3);
            e.FormaPomo = forma.Next(3);

            var disponibles = new List<int>();
            for (int i = 0; i < NombresEfecto.Length; i++) disponibles.Add(i);
            for (int i = 0; i < r; i++)
            {
                int elegido = forma.Next(disponibles.Count);
                e.Efectos.Add((disponibles[elegido], valores.Next(3, 11) * (r + 1)));
                disponibles.RemoveAt(elegido);
            }
            if (forma.NextDouble() < ProbPasiva[r]) e.Pasiva = Pasivas[forma.Next(Pasivas.Length)];
            if (forma.NextDouble() < ProbActiva[r]) e.Activa = Activas[forma.Next(Activas.Length)];
            string propio = SilabasA[forma.Next(SilabasA.Length)] + SilabasB[forma.Next(SilabasB.Length)];

            double calidad = 0.9 + 0.2 * valores.NextDouble();
            e.Dano = (int)Math.Round(10 * (1 + 0.5 * e.Material) * (1 + 0.4 * r) * (0.6 + 0.5 * e.LargoFilo) * calidad);

            string tipo = e.LargoFilo < 0.75f ? "Espada corta" : e.LargoFilo >= 1.1f ? "Espadón" : e.Curva > 0 ? "Sable" : "Espada";
            e.Nombre = $"{tipo} de {Materiales[e.Material].ToLower()}";
            if (e.Efectos.Count > 0) e.Nombre += " " + Sufijos[e.Efectos[0].tipo];
            if (e.Rareza >= Rareza.Legendario) e.Nombre = $"«{propio}», {e.Nombre.ToLower()}";

            int poderEfectos = 0;
            foreach (var efecto in e.Efectos) poderEfectos += efecto.valor;
            e.ValorEstimado = (e.Dano * 5 + poderEfectos * 10) * (r + 1)
                + (e.Pasiva != null ? 500 * r : 0) + (e.Activa != null ? 1000 * r : 0);
            return e;
        }

        static float Entre(Random azar, float min, float max) => min + (float)azar.NextDouble() * (max - min);
    }
}
