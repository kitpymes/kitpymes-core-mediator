using Microsoft.VisualStudio.TestTools.UnitTesting;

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
    }
}
