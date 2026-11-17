using System;

namespace Gremio.Nucleo
{
    public enum Rango { F, E, D, C, B, A, S }

    public enum Resultado { Exito, Fracaso, Derrota }

    public enum Construccion { Mesa, TablonMisiones, CristalTasacion, Taberna }

    // Todo el dinero del juego se guarda en cobre (los campos llamados Oro también).
    // 100 de cobre = 1 de plata; 100 de plata = 1 de oro.
    public static class Moneda
    {
        public static string Texto(long cobre)
        {
            if (cobre < 0) return "-" + Texto(-cobre);
            long oro = cobre / 10000, plata = cobre / 100 % 100, resto = cobre % 100;
            string texto = (oro > 0 ? $"{oro}o " : "") + (plata > 0 ? $"{plata}p " : "") + (resto > 0 ? $"{resto}c" : "");
            return texto == "" ? "0c" : texto.TrimEnd();
        }
    }

    public class Aventurero
    {
        public string Nombre;
        public Rango Rango;
        public int Experiencia;
        public int Oro;
        public int Equipo; // nivel de equipo; se pierde al ser derrotado
        public Espada Arma;

        public void Equipar(Espada espada) { Arma = espada; Equipo = 1 + (int)espada.Rareza; }

        public Aventurero(string nombre, Rango rango = Rango.F) { Nombre = nombre; Rango = rango; }

        public void GanarExperiencia(int cantidad)
        {
            Experiencia += cantidad;
            while (Rango < Rango.S && Experiencia >= ExperienciaParaSubir(Rango))
            {
                Experiencia -= ExperienciaParaSubir(Rango);
                Rango++;
            }
        }

        public static int ExperienciaParaSubir(Rango rango) => 100 * ((int)rango + 1);
    }

    public class Mision
    {
        public const int MaxGrupo = 4;
        public const double DificultadMin = 0.8, DificultadMax = 1.3;
        public string Nombre;
        public Rango Rango;       // tier que le asignó la Corona; público
        public bool EsMazmorra;   // true: en grupo de 1 a MaxGrupo. false: encargo individual
        public int Recompensa;    // en una mazmorra se reparte entre el grupo
        public double Dificultad; // multiplicador dentro del tier (1 = media); el Jefe solo lo ve estimado

        public Mision(string nombre, Rango rango, bool esMazmorra, int recompensa, double dificultad = 1)
        {
            Nombre = nombre; Rango = rango; EsMazmorra = esMazmorra; Recompensa = recompensa; Dificultad = dificultad;
        }
    }
}
