using System;
using System.Collections.Generic;

namespace Gremio.Nucleo
{
    // Reglas del gremio. Sin Unity: tiene que poder correr en un servidor sin gráficos.
    // Todo el azar entra por el Random que se pasa, para que el servidor lo controle.
    public class CasaGremio
    {
        public int Oro;
        public int ValorRecursos; // recursos sueltos entregados por los aventureros, aún sin vender a la Corona
        public int Deuda;
        public const int Prestamo = 500, DeudaPorPrestamo = 600; // 20 % de interés
        public readonly List<Aventurero> Aventureros = new List<Aventurero>();
        public readonly List<Mision> Tablon = new List<Mision>();
        readonly int[] construidas = new int[4];

        public static int Costo(Construccion c) => c switch
        {
            Construccion.Mesa => 50,
            Construccion.TablonMisiones => 150,
            Construccion.CristalTasacion => 300,
            _ => 400, // Taberna
        };

        public int Cantidad(Construccion c) => construidas[(int)c];

        public bool Construir(Construccion c)
        {
            if (Oro < Costo(c)) return false;
            Oro -= Costo(c);
            construidas[(int)c]++;
            return true;
        }

        // Lo que aporta cada construcción.
        public int Cupo => 8 + 2 * Cantidad(Construccion.Mesa);
        public double MultiplicadorRecompensa => 1 + 0.2 * Cantidad(Construccion.TablonMisiones);
        public double Precision => Math.Min(1, 0.5 + 0.15 * Cantidad(Construccion.CristalTasacion));
        public double Comision => Math.Min(0.4, 0.2 + 0.05 * Cantidad(Construccion.Taberna));

        // Cualquier misión admite su rango, uno por debajo y uno por encima.
        public bool PuedeAceptar(Aventurero a, Mision m) => Math.Abs((int)a.Rango - (int)m.Rango) <= 1;

        // Lo que dice el recepcionista de la dificultad dentro del tier: 0 baja, 1 media, 2 alta.
        // precision 0..1: probabilidad de acertar; si falla, dice una de las otras dos.
        public int EstimarDificultad(Mision m, double precision, Random azar)
        {
            int real = Math.Clamp((int)((m.Dificultad - Mision.DificultadMin) / (Mision.DificultadMax - Mision.DificultadMin) * 3), 0, 2);
            return azar.NextDouble() < precision ? real : (real + 1 + azar.Next(2)) % 3;
        }

        public static double ProbabilidadExito(Aventurero a, Mision m) =>
            Math.Clamp(0.7 + 0.2 * ((int)a.Rango - (int)m.Rango) + 0.05 * a.Equipo, 0.05, 0.95);

        // Calibración de mazmorras (mismo rango, dificultad 1): 1 sin arma ≈ 20 %, 4 sin arma ≈ 59 %, 4 con espada de 12 ≈ 89 %.
        public const double EscalaRango = 5;     // cada rango vale cinco del anterior: dos rangos arriba es casi imposible
        public const double DanoPorUnidad = 8;   // cada 8 de daño del arma suma lo que vale el miembro sin arma
        public const double ExitoPorUnidad = 0.2; // chance de un miembro sin arma frente a una mazmorra de su rango
        public const double DerrotaPorRango = 0.5; // al fracasar, chance de perder el equipo por cada rango que la misión le saca

        public static double Poder(Aventurero a) =>
            Math.Pow(EscalaRango, (int)a.Rango) * (1 + (a.Arma?.Dano ?? 0) / DanoPorUnidad);

        // Cada unidad de poder igual a la dificultad tiene ExitoPorUnidad de limpiarla, como tiradas independientes.
        public static double ProbabilidadExito(IReadOnlyList<Aventurero> grupo, Mision m)
        {
            double poder = 0;
            foreach (var a in grupo) poder += Poder(a);
            double dificultad = Math.Pow(EscalaRango, (int)m.Rango) * m.Dificultad;
            return Math.Clamp(1 - Math.Pow(1 - ExitoPorUnidad, poder / dificultad), 0.05, 0.95);
        }

        // Autorizar no cuesta: solo valida el rango y saca la misión del tablón.
        public bool Autorizar(Aventurero a, Mision m)
        {
            if (!PuedeAceptar(a, m)) return false;
            Tablon.Remove(m);
            return true;
        }

        // Solo para misiones ya autorizadas con Autorizar. Una mazmorra se resuelve como grupo de uno.
        public Resultado Resolver(Aventurero a, Mision m, Random azar)
        {
            if (m.EsMazmorra) return Resolver(new[] { a }, m, azar).resultado;
            if (!PuedeAceptar(a, m)) throw new InvalidOperationException("Rango no permitido para esta misión");
            if (azar.NextDouble() < ProbabilidadExito(a, m)) { Pagar(new[] { a }, m); return Resultado.Exito; }
            return Derrotar(a, m, azar) ? Resultado.Derrota : Resultado.Fracaso;
        }

        // Mazmorra en grupo. Al fracasar, cada miembro tira su derrota por separado; Derrota si alguno la sufrió.
        public (Resultado resultado, List<Aventurero> derrotados) Resolver(IReadOnlyList<Aventurero> grupo, Mision m, Random azar)
        {
            if (!m.EsMazmorra || grupo.Count < 1 || grupo.Count > Mision.MaxGrupo) throw new InvalidOperationException("Grupo no válido para esta misión");
            foreach (var a in grupo)
                if (!PuedeAceptar(a, m)) throw new InvalidOperationException("Rango no permitido para esta misión");

            var derrotados = new List<Aventurero>();
            bool exito = azar.NextDouble() < ProbabilidadExito(grupo, m);
            if (exito) Pagar(grupo, m);
            else
                foreach (var a in grupo)
                    if (Derrotar(a, m, azar)) derrotados.Add(a);
            return (exito ? Resultado.Exito : derrotados.Count > 0 ? Resultado.Derrota : Resultado.Fracaso, derrotados);
        }

        // La Corona paga el contrato (recompensa + Comision); la recompensa se reparte en partes iguales y el gremio se queda el resto.
        void Pagar(IReadOnlyList<Aventurero> grupo, Mision m)
        {
            int contrato = (int)Math.Round(m.Recompensa * (1 + Comision));
            // La retención por deuda es a lo sumo la mitad de la parte del gremio: los aventureros cobran completo y la caja no baja.
            CobrarDeLaCorona(contrato, (contrato - m.Recompensa) / 2);
            Oro -= m.Recompensa;
            for (int i = 0; i < grupo.Count; i++)
            {
                grupo[i].Oro += m.Recompensa / grupo.Count + (i < m.Recompensa % grupo.Count ? 1 : 0);
                grupo[i].GanarExperiencia(50 * ((int)m.Rango + 1));
            }
        }

        // Solo una misión por encima de su rango puede costarle el equipo, y más cuanto más arriba esté.
        static bool Derrotar(Aventurero a, Mision m, Random azar)
        {
            if (azar.NextDouble() >= DerrotaPorRango * ((int)m.Rango - (int)a.Rango)) return false;
            a.Equipo = 0;
            a.Arma = null;
            return true;
        }

        public const int CostoTasacion = 25;
        public readonly List<Espada> Almacen = new List<Espada>();

        // Tras una misión exitosa: puede aparecer una espada (mejor rareza a mayor rango).
        // El aventurero se queda con la de más daño y le vende la otra al gremio al 30 % de su valor.
        public Espada RepartirBotin(Aventurero a, Mision m, Random azar)
        {
            if (azar.NextDouble() >= 0.5) return null;
            Espada hallada = null;
            for (int i = 0; i <= (int)m.Rango / 2; i++)
            {
                var candidata = GeneradorEspadas.Generar(azar.Next());
                if (hallada == null || candidata.Rareza > hallada.Rareza) hallada = candidata;
            }

            var sobrante = hallada;
            if (a.Arma == null || hallada.Dano > a.Arma.Dano) { sobrante = a.Arma; a.Equipar(hallada); }
            if (sobrante != null)
            {
                int pago = sobrante.ValorEstimado * 3 / 10;
                if (Oro >= pago) { Oro -= pago; a.Oro += pago; Almacen.Add(sobrante); }
            }
            return hallada;
        }

        // El tasador cobra y da un valor aproximado; el error máximo baja con la precisión del gremio.
        public bool Tasar(Espada e, Random azar)
        {
            if (e.ValorTasado != null || Oro < CostoTasacion) return false;
            Oro -= CostoTasacion;
            double error = (1 - Precision) * 0.5 * (azar.NextDouble() * 2 - 1);
            e.ValorTasado = (int)(e.ValorEstimado * (1 + error));
            return true;
        }

        // Sin tasar, el mercader paga la mitad; tasada, el 90 % del valor real.
        public int Vender(Espada e)
        {
            if (!Almacen.Remove(e)) return 0;
            int pago = e.ValorEstimado * (e.ValorTasado != null ? 9 : 5) / 10;
            Oro += pago;
            return pago;
        }

        // La Corona compra todo el depósito; con deuda retiene el 25 % de la venta hasta saldarla.
        public int VenderRecursos()
        {
            int cobrado = CobrarDeLaCorona(ValorRecursos, ValorRecursos);
            ValorRecursos = 0;
            return cobrado;
        }

        // La Corona paga monto; con deuda retiene el 25 % (sin pasar de topeRetencion) hasta saldarla.
        int CobrarDeLaCorona(int monto, int topeRetencion)
        {
            int retenido = Math.Min(Deuda, Math.Min(monto / 4, topeRetencion));
            Deuda -= retenido;
            Oro += monto - retenido;
            return monto - retenido;
        }

        public bool PedirPrestamo()
        {
            if (Deuda > 0) return false;
            Oro += Prestamo;
            Deuda = DeudaPorPrestamo;
            return true;
        }
    }
}
