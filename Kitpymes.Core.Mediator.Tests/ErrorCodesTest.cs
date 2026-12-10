using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Linq;
using System.Reflection;

namespace Kitpymes.Core.Mediator.Tests
{
    // Todos los códigos de error de las librerías van en inglés.
    [TestClass]
    public class ErrorCodesTest
    {
        [TestMethod]
        public void Codes_Are_English()
        {
            Assert.AreEqual("Core.Unexpected", MediatorErrors.Unexpected);
            Assert.AreEqual("Core.MediatorConfiguration", MediatorErrors.Configuration);
        }

        // Una constante nueva tiene que añadirse aquí: así no entra un código sin que alguien mire cómo se escribe.
        [TestMethod]
        public void Codes_Are_Only_The_Known_Ones()
        {
            var codes = typeof(MediatorErrors).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.IsLiteral)
                .Select(f => f.Name)
                .OrderBy(n => n, System.StringComparer.Ordinal)
                .ToArray();

            CollectionAssert.AreEqual(new[] { "Configuration", "Unexpected" }, codes);
        }
    }
}
