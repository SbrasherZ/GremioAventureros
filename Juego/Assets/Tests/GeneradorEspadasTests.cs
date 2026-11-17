using System.Linq;
using NUnit.Framework;

namespace Gremio.Nucleo.Tests
{
    public class GeneradorEspadasTests
    {
        [Test]
        public void MonedaSeMuestraEnOroPlataYCobre()
        {
            Assert.AreEqual("0c", Moneda.Texto(0));
            Assert.AreEqual("5c", Moneda.Texto(5));
            Assert.AreEqual("5p", Moneda.Texto(500));
            Assert.AreEqual("1o 23p 45c", Moneda.Texto(12345));
            Assert.AreEqual("2o 7c", Moneda.Texto(20007));
            Assert.AreEqual("-1p 50c", Moneda.Texto(-150));
        }

        [Test]
        public void MismaSemillaDaLaMismaEspada()
        {
            var a = GeneradorEspadas.Generar(1234);
            var b = GeneradorEspadas.Generar(1234);
            Assert.AreEqual(a.Nombre, b.Nombre);
            Assert.AreEqual(a.Dano, b.Dano);
            Assert.AreEqual(a.ValorEstimado, b.ValorEstimado);
            Assert.AreEqual(a.LargoFilo, b.LargoFilo);
        }

        [Test]
        public void LaRarezaDefineEfectosYHabilidades()
        {
            for (int semilla = 0; semilla < 50; semilla++)
            {
                var comun = GeneradorEspadas.Generar(semilla, null, Rareza.Comun);
                Assert.IsEmpty(comun.Efectos);
                Assert.IsNull(comun.Pasiva);
                Assert.IsNull(comun.Activa);

                var mitica = GeneradorEspadas.Generar(semilla, null, Rareza.Mitico);
                Assert.AreEqual(5, mitica.Efectos.Count);
                Assert.AreEqual(5, mitica.Efectos.Select(e => e.tipo).Distinct().Count());
                Assert.IsNotNull(mitica.Pasiva);
                Assert.IsNotNull(mitica.Activa);
                Assert.Greater(mitica.ValorEstimado, comun.ValorEstimado);
            }
        }

        [Test]
        public void ElPlanoFijaFormaYEfectosPeroNoLosValores()
        {
            var original = GeneradorEspadas.Generar(77, 1, Rareza.Epico);
            bool algunValorDistinto = false;
            for (int valores = 2; valores < 20; valores++)
            {
                var forjada = GeneradorEspadas.Generar(77, valores, Rareza.Epico);
                Assert.AreEqual(original.Nombre, forjada.Nombre);
                Assert.AreEqual(original.LargoFilo, forjada.LargoFilo);
                Assert.AreEqual(original.Efectos.Select(e => e.tipo), forjada.Efectos.Select(e => e.tipo));
                algunValorDistinto |= original.Dano != forjada.Dano
                    || !original.Efectos.SequenceEqual(forjada.Efectos);
            }
            Assert.IsTrue(algunValorDistinto);
        }

        [Test]
        public void LasRarezasAltasSonEscasas()
        {
            var cuenta = new int[6];
            for (int semilla = 0; semilla < 5000; semilla++) cuenta[(int)GeneradorEspadas.Generar(semilla).Rareza]++;
            Assert.Greater(cuenta[0], cuenta[1]);
            Assert.Greater(cuenta[1], cuenta[2]);
            Assert.Greater(cuenta[2], cuenta[3]);
            Assert.Greater(cuenta[3], cuenta[4]);
        }
    }
}
