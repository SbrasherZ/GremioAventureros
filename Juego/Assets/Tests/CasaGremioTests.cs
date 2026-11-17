using System;
using NUnit.Framework;

namespace Gremio.Nucleo.Tests
{
    public class CasaGremioTests
    {
        static Aventurero[] Grupo(int miembros, int dano, Rango rango = Rango.F)
        {
            var grupo = new Aventurero[miembros];
            for (int i = 0; i < miembros; i++)
                grupo[i] = new Aventurero("Miembro " + i, rango) { Arma = dano > 0 ? new Espada { Dano = dano } : null };
            return grupo;
        }

        [Test]
        public void SoloAdmiteSuRangoYLosVecinos()
        {
            var g = new CasaGremio();
            var novato = new Aventurero("Novato");
            Assert.IsTrue(g.PuedeAceptar(novato, new Mision("Slimes", Rango.F, false, 100)));
            Assert.IsTrue(g.PuedeAceptar(novato, new Mision("Lobos", Rango.E, false, 100)));
            Assert.IsFalse(g.PuedeAceptar(novato, new Mision("Ogros", Rango.D, false, 100)));
            Assert.IsFalse(g.PuedeAceptar(novato, new Mision("Mazmorra", Rango.D, true, 100)));
            Assert.IsTrue(g.PuedeAceptar(new Aventurero("Veterano", Rango.E), new Mision("Mazmorra", Rango.F, true, 100)));
            Assert.Throws<InvalidOperationException>(() =>
                g.Resolver(novato, new Mision("Dragón", Rango.A, false, 1000), new Random(1)));

            var grupo = Grupo(2, 0);
            grupo[1].Rango = Rango.C;
            Assert.Throws<InvalidOperationException>(() => g.Resolver(grupo, new Mision("Mazmorra", Rango.E, true, 100), new Random(1)));
            Assert.Throws<InvalidOperationException>(() => g.Resolver(Grupo(5, 0), new Mision("Mazmorra", Rango.F, true, 100), new Random(1)));
            Assert.Throws<InvalidOperationException>(() => g.Resolver(Grupo(2, 0), new Mision("Slimes", Rango.F, false, 100), new Random(1)));
        }

        [Test]
        public void SubeDeRangoConExperiencia()
        {
            var a = new Aventurero("Ana");
            a.GanarExperiencia(100 + 200 + 10); // F->E cuesta 100, E->D cuesta 200
            Assert.AreEqual(Rango.D, a.Rango);
            Assert.AreEqual(10, a.Experiencia);
        }

        [Test]
        public void ExitoCobraElContratoYReparteExacto()
        {
            for (int semilla = 0; ; semilla++)
            {
                var g = new CasaGremio();
                var a = new Aventurero("Ana") { Equipo = 5 }; // 0.95 de éxito contra rango F
                var m = new Mision("Slimes", Rango.F, false, 102);
                Assert.IsTrue(g.Autorizar(a, m));
                if (g.Resolver(a, m, new Random(semilla)) != Resultado.Exito) continue;
                Assert.AreEqual(20, g.Oro); // contrato 102 × 1,2 = 122,4 → 122; 122 − 102
                Assert.AreEqual(102, a.Oro);
                Assert.AreEqual(0, g.ValorRecursos); // las misiones ya no van al depósito
                return;
            }
        }

        [Test]
        public void FracasoNoMueveDinero()
        {
            for (int semilla = 0; ; semilla++)
            {
                var g = new CasaGremio { Oro = 500, Deuda = 600 };
                var a = new Aventurero("Ana"); // 0.7 de éxito; contra rango F no hay derrota
                var m = new Mision("Slimes", Rango.F, false, 100);
                Assert.IsTrue(g.Autorizar(a, m));
                if (g.Resolver(a, m, new Random(semilla)) != Resultado.Fracaso) continue;
                Assert.AreEqual(500, g.Oro);
                Assert.AreEqual(0, a.Oro);
                Assert.AreEqual(600, g.Deuda);
                Assert.AreEqual(0, g.ValorRecursos);
                return;
            }
        }

        [Test]
        public void ExitoConDeudaRetieneSinDejarAlAventureroSinCobrar()
        {
            for (int semilla = 0; ; semilla++)
            {
                var g = new CasaGremio { Deuda = 600 }; // caja en 0
                var a = new Aventurero("Ana") { Equipo = 5 };
                var m = new Mision("Slimes", Rango.F, false, 100);
                Assert.IsTrue(g.Autorizar(a, m));
                if (g.Resolver(a, m, new Random(semilla)) != Resultado.Exito) continue;
                // Contrato 120: el 25 % serían 30, pero se acota a la mitad de la parte del gremio (20 / 2 = 10).
                Assert.AreEqual(100, a.Oro);
                Assert.AreEqual(10, g.Oro);
                Assert.AreEqual(590, g.Deuda);
                return;
            }
        }

        [Test]
        public void AutorizarConCajaEnCeroSoloValidaElRango()
        {
            var g = new CasaGremio();
            var a = new Aventurero("Ana");
            var m = new Mision("Slimes", Rango.F, false, 100);
            var dragon = new Mision("Dragón", Rango.A, false, 100);
            g.Tablon.Add(m);
            g.Tablon.Add(dragon);
            Assert.IsTrue(g.Autorizar(a, m));
            Assert.AreEqual(0, g.Oro);
            Assert.AreEqual(0, a.Oro);
            Assert.IsFalse(g.Autorizar(a, dragon));
            CollectionAssert.AreEqual(new[] { dragon }, g.Tablon);
        }

        [Test]
        public void VentaALaCoronaYPrestamoUnico()
        {
            var g = new CasaGremio { ValorRecursos = 200 };
            Assert.AreEqual(200, g.VenderRecursos());
            Assert.AreEqual(200, g.Oro);
            Assert.AreEqual(0, g.ValorRecursos);
            Assert.AreEqual(0, g.VenderRecursos());

            Assert.IsTrue(g.PedirPrestamo());
            Assert.AreEqual(700, g.Oro);
            Assert.AreEqual(600, g.Deuda);
            Assert.IsFalse(g.PedirPrestamo());
            Assert.AreEqual(700, g.Oro);
            Assert.AreEqual(600, g.Deuda);

            g.ValorRecursos = 1000; // retiene 250
            Assert.AreEqual(750, g.VenderRecursos());
            Assert.AreEqual(1450, g.Oro);
            Assert.AreEqual(350, g.Deuda);

            g.ValorRecursos = 2000; // el 25 % sería 500, pero solo quedan 350 de deuda
            Assert.AreEqual(1650, g.VenderRecursos());
            Assert.AreEqual(3100, g.Oro);
            Assert.AreEqual(0, g.Deuda);
            Assert.IsTrue(g.PedirPrestamo()); // saldada, se puede pedir otro
        }

        [Test]
        public void ElOroSoloEntraPorLaCoronaYElMercaderYSaleEnTasacion()
        {
            var g = new CasaGremio();
            var grupo = Grupo(3, 0);
            var azar = new Random(5);
            int Total() { int t = g.Oro; foreach (var a in grupo) t += a.Oro; return t; }
            int total = 0, exitos = 0;
            for (int i = 0; i < 50; i++)
            {
                var m = new Mision("Mazmorra", grupo[0].Rango, true, 100); // suben de rango juntos; así nunca quedan fuera de ±1
                if (g.Resolver(grupo, m, azar).resultado == Resultado.Exito)
                {
                    exitos++;
                    total += 120; // contrato 100 × 1,2; el reparto y el botín solo pasan oro entre gremio y aventureros
                    foreach (var a in grupo) g.RepartirBotin(a, m, azar);
                }
                Assert.AreEqual(total, Total());
            }
            Assert.Greater(exitos, 0);
            Assert.AreEqual(0, g.ValorRecursos);

            g.ValorRecursos = 200;
            total += g.VenderRecursos();
            Assert.AreEqual(total, Total());
            Assert.IsTrue(g.PedirPrestamo());
            total += CasaGremio.Prestamo;
            Assert.AreEqual(total, Total());

            var e = GeneradorEspadas.Generar(5, null, Rareza.Raro);
            g.Almacen.Add(e);
            Assert.IsTrue(g.Tasar(e, azar));
            total -= CasaGremio.CostoTasacion;
            Assert.AreEqual(total, Total());
            total += g.Vender(e);
            Assert.AreEqual(total, Total());
        }

        [Test]
        public void DerrotaSoloEnMisionSuperiorYQuitaEquipo()
        {
            var g = new CasaGremio { Oro = 1000000 };
            bool huboDerrota = false;
            for (int semilla = 0; semilla < 200; semilla++)
            {
                var igual = new Aventurero("Igual") { Equipo = 1 };
                var slimes = new Mision("Mazmorra", Rango.F, true, 10);
                Assert.IsTrue(g.Autorizar(igual, slimes));
                Assert.AreNotEqual(Resultado.Derrota, g.Resolver(igual, slimes, new Random(semilla)));

                var osado = new Aventurero("Osado") { Equipo = 1 };
                var superior = new Mision("Mazmorra", Rango.E, true, 10);
                Assert.IsTrue(g.Autorizar(osado, superior));
                if (g.Resolver(osado, superior, new Random(semilla)) == Resultado.Derrota)
                {
                    huboDerrota = true;
                    Assert.AreEqual(0, osado.Equipo);
                }
            }
            Assert.IsTrue(huboDerrota);
        }

        [Test]
        public void ProbabilidadDeMazmorraSegunMiembrosArmasYDificultad()
        {
            var f = new Mision("Mazmorra", Rango.F, true, 400);
            // Mismo rango y dificultad 1: p = 1 − 0,8^poder; sin arma vale 1, con espada de 12 vale 1 + 12/8 = 2,5.
            Assert.AreEqual(0.20, CasaGremio.ProbabilidadExito(Grupo(1, 0), f), 0.03);  // 1 − 0,8
            Assert.AreEqual(0.60, CasaGremio.ProbabilidadExito(Grupo(4, 0), f), 0.03);  // 1 − 0,8^4 ≈ 0,59
            Assert.AreEqual(0.90, CasaGremio.ProbabilidadExito(Grupo(4, 12), f), 0.03); // 1 − 0,8^10 ≈ 0,89
            var c = new Mision("Mazmorra", Rango.C, true, 400);
            Assert.AreEqual(0.60, CasaGremio.ProbabilidadExito(Grupo(4, 0, Rango.C), c), 0.03); // cuenta la diferencia de rango, no el rango

            // Dificultad propia: 4 sin arma con 0,8 → 1 − 0,8^5 ≈ 0,67; con 1,3 → 1 − 0,8^3,08 ≈ 0,50.
            double facil = CasaGremio.ProbabilidadExito(Grupo(4, 0), new Mision("Mazmorra", Rango.F, true, 400, 0.8));
            double dificil = CasaGremio.ProbabilidadExito(Grupo(4, 0), new Mision("Mazmorra", Rango.F, true, 400, 1.3));
            Assert.AreEqual(0.67, facil, 0.01);
            Assert.AreEqual(0.50, dificil, 0.01);

            // Un miembro de rango superior vale por cinco: 3 F + 1 E → 1 − 0,8^8 ≈ 0,83, más que 4 F.
            var mixto = Grupo(4, 0);
            mixto[3].Rango = Rango.E;
            Assert.AreEqual(0.83, CasaGremio.ProbabilidadExito(mixto, f), 0.01);
            Assert.Greater(CasaGremio.ProbabilidadExito(mixto, f), CasaGremio.ProbabilidadExito(Grupo(4, 0), f));

            // Dos rangos por encima, aunque vayan 4 armados: 10 / 5² = 0,4 → 1 − 0,8^0,4 ≈ 0,085.
            Assert.Less(CasaGremio.ProbabilidadExito(Grupo(4, 12), new Mision("Mazmorra", Rango.D, true, 400)), 0.10);
            Assert.AreEqual(0.05, CasaGremio.ProbabilidadExito(Grupo(1, 0), new Mision("Mazmorra", Rango.S, true, 400)), 1e-9);
            Assert.AreEqual(0.95, CasaGremio.ProbabilidadExito(Grupo(4, 500), f), 1e-9);

            // Monotonía: más miembros o más daño nunca bajan la probabilidad.
            int[] danos = { 0, 5, 12, 30, 100 };
            foreach (var m in new[] { f, new Mision("Mazmorra", Rango.E, true, 400, 1.3) })
                for (int n = 1; n <= Mision.MaxGrupo; n++)
                    for (int i = 0; i < danos.Length; i++)
                    {
                        double p = CasaGremio.ProbabilidadExito(Grupo(n, danos[i]), m);
                        if (n > 1) Assert.GreaterOrEqual(p, CasaGremio.ProbabilidadExito(Grupo(n - 1, danos[i]), m));
                        if (i > 0) Assert.GreaterOrEqual(p, CasaGremio.ProbabilidadExito(Grupo(n, danos[i - 1]), m));
                    }
        }

        [Test]
        public void MazmorraEnGrupoReparteLaRecompensaExacta()
        {
            for (int semilla = 0; ; semilla++)
            {
                var g = new CasaGremio { Deuda = 600 }; // caja en 0
                var grupo = Grupo(3, 0);
                var (resultado, derrotados) = g.Resolver(grupo, new Mision("Mazmorra", Rango.F, true, 100), new Random(semilla));
                if (resultado != Resultado.Exito) continue;
                // Contrato 120; la Corona retiene 10 (mitad de los 20 del gremio); los 100 se reparten 34 + 33 + 33.
                Assert.AreEqual(34, grupo[0].Oro);
                Assert.AreEqual(33, grupo[1].Oro);
                Assert.AreEqual(33, grupo[2].Oro);
                Assert.AreEqual(10, g.Oro);
                Assert.AreEqual(590, g.Deuda);
                Assert.IsEmpty(derrotados);
                foreach (var a in grupo) Assert.AreEqual(50, a.Experiencia);
                return;
            }
        }

        [Test]
        public void FracasoEnGrupoNoPagaYCadaUnoPuedePerderSuArma()
        {
            int novatoDerrotado = 0;
            for (int semilla = 0; semilla < 200; semilla++)
            {
                var g = new CasaGremio { Oro = 500 };
                var veterano = new Aventurero("Veterano", Rango.E) { Arma = new Espada { Dano = 10 } };
                var novato = new Aventurero("Novato") { Arma = new Espada { Dano = 10 } };
                var (resultado, derrotados) = g.Resolver(new[] { veterano, novato }, new Mision("Mazmorra", Rango.E, true, 400), new Random(semilla));
                if (resultado == Resultado.Exito) continue;
                Assert.AreEqual(500, g.Oro);
                Assert.AreEqual(0, veterano.Oro + novato.Oro);
                Assert.IsNotNull(veterano.Arma); // la mazmorra es de su rango
                Assert.AreEqual(derrotados.Contains(novato), novato.Arma == null);
                Assert.AreEqual(derrotados.Count > 0 ? Resultado.Derrota : Resultado.Fracaso, resultado);
                if (novato.Arma == null) novatoDerrotado++;
            }
            Assert.Greater(novatoDerrotado, 0);
        }

        [Test]
        public void ConstruirGastaOroYMejoraElGremio()
        {
            var g = new CasaGremio { Oro = 60 };
            Assert.IsFalse(g.Construir(Construccion.Taberna));
            Assert.AreEqual(60, g.Oro);

            Assert.IsTrue(g.Construir(Construccion.Mesa));
            Assert.AreEqual(10, g.Oro);
            Assert.AreEqual(10, g.Cupo); // 8 + 2 por mesa

            g.Oro = 10000;
            for (int i = 0; i < 10; i++) { g.Construir(Construccion.Taberna); g.Construir(Construccion.CristalTasacion); }
            Assert.AreEqual(0.4, g.Comision, 1e-9); // con tope
            Assert.AreEqual(1.0, g.Precision, 1e-9);
        }

        [Test]
        public void BotinSeEquipaYElSobranteVaAlAlmacen()
        {
            var g = new CasaGremio { Oro = 1000000 };
            var a = new Aventurero("Ana");
            var m = new Mision("Mazmorra", Rango.B, true, 10);
            var azar = new Random(3);
            int halladas = 0;
            for (int i = 0; i < 100; i++)
            {
                int danoAntes = a.Arma?.Dano ?? 0;
                if (g.RepartirBotin(a, m, azar) == null) continue;
                halladas++;
                Assert.GreaterOrEqual(a.Arma.Dano, danoAntes);
            }
            Assert.Greater(halladas, 20);
            Assert.AreEqual(halladas - 1, g.Almacen.Count); // todas menos la que lleva puesta
            Assert.Greater(a.Oro, 0);
        }

        [Test]
        public void TasarCuestaYMejoraElPrecioDeVenta()
        {
            var g = new CasaGremio { Oro = 100 };
            var sinTasar = GeneradorEspadas.Generar(5, null, Rareza.Raro);
            var tasada = GeneradorEspadas.Generar(5, null, Rareza.Raro);
            g.Almacen.Add(sinTasar);
            g.Almacen.Add(tasada);

            Assert.IsTrue(g.Tasar(tasada, new Random(1)));
            Assert.AreEqual(100 - CasaGremio.CostoTasacion, g.Oro);
            Assert.IsFalse(g.Tasar(tasada, new Random(1))); // ya está tasada
            Assert.AreEqual(tasada.ValorEstimado, tasada.ValorTasado.Value, tasada.ValorEstimado * 0.25 + 1);

            Assert.Greater(g.Vender(tasada), g.Vender(sinTasar));
            Assert.IsEmpty(g.Almacen);
            Assert.AreEqual(0, g.Vender(tasada)); // ya no está
        }

        [Test]
        public void RecepcionistaPerfectoAciertaLaDificultadYElMaloNunca()
        {
            var g = new CasaGremio();
            var baja = new Mision("Mazmorra", Rango.C, true, 10, Mision.DificultadMin);
            var media = new Mision("Mazmorra", Rango.C, true, 10, 1.0);
            var alta = new Mision("Mazmorra", Rango.C, true, 10, Mision.DificultadMax);
            var azar = new Random(7);
            for (int i = 0; i < 50; i++)
            {
                Assert.AreEqual(0, g.EstimarDificultad(baja, 1.0, azar));
                Assert.AreEqual(1, g.EstimarDificultad(media, 1.0, azar));
                Assert.AreEqual(2, g.EstimarDificultad(alta, 1.0, azar));
                Assert.AreNotEqual(1, g.EstimarDificultad(media, 0.0, azar));
                Assert.AreNotEqual(2, g.EstimarDificultad(alta, 0.0, azar));
            }
        }
    }
}
