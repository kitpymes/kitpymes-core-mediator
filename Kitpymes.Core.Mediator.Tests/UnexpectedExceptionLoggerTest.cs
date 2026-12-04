using Kitpymes.Core.Mediator.Abstractions;
using Kitpymes.Core.Mediator.Extensions;
using Kitpymes.Core.Mediator.Tests.Ok;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Kitpymes.Core.Results;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace Kitpymes.Core.Mediator.Tests
{
    [TestClass]
    public class UnexpectedExceptionLoggerTest
    {
        [TestMethod]
        public async Task SendAsync_Passing_HandlerThatThrowsBeforeTask_Returns_LogWithHandlerMethodAndNoException()
        {
            using var provider = TestHost.Build();
            using var scope = provider.CreateScope();

            _ = await scope.ServiceProvider.GetRequiredService<ISender>().SendAsync(new DoCommand(Behavior.ThrowBeforeTask));

            var entry = provider.GetRequiredService<TestLog>().Entries.Single(x => x.Level == LogLevel.Error);
            Assert.IsNull(entry.Exception);
            Assert.IsFalse(entry.Message.Contains("antes de la tarea", StringComparison.Ordinal));
            Assert.AreEqual(
                $"Error inesperado al ejecutar {typeof(DoCommand).FullName}: {typeof(InvalidOperationException).FullName} en {typeof(DoCommandHandler).FullName}.HandleAsync.",
                entry.Message);
        }

        [TestMethod]
        public async Task PublishAsync_Passing_HandlerThatThrows_Returns_LogWithHandlerTypeAndPlaceAndNoException()
        {
            using var provider = TestHost.Build();
            using var scope = provider.CreateScope();

            _ = await scope.ServiceProvider.GetRequiredService<IPublisher>().PublishAsync(new SomethingHappened("lanza-en-B"));

            var entry = provider.GetRequiredService<TestLog>().Entries.Single(x => x.Level == LogLevel.Error);
            Assert.IsNull(entry.Exception);
            Assert.IsFalse(entry.Message.Contains("fallo en B", StringComparison.Ordinal));
            Assert.AreEqual(
                $"Error inesperado al ejecutar {typeof(SomethingHappened).FullName} en {typeof(BSecondHandler).FullName}: {typeof(InvalidOperationException).FullName} en {typeof(BSecondHandler).FullName}.HandleAsync.",
                entry.Message);
        }

        [TestMethod]
        public async Task SendAsync_Passing_HandlerThatReturnsNull_Returns_LogWithMediatorPlaceAsLastResort()
        {
            using var provider = TestHost.Build();
            using var scope = provider.CreateScope();

            _ = await scope.ServiceProvider.GetRequiredService<ISender>().SendAsync(new DoCommand(Behavior.NullResult));

            // La excepción la lanza el propio mediador: no hay método fuera de .NET ni del mediador, y vale el primero.
            var entry = provider.GetRequiredService<TestLog>().Entries.Single(x => x.Level == LogLevel.Error);
            Assert.IsNull(entry.Exception);
            Assert.IsFalse(entry.Message.Contains("resultado nulo", StringComparison.Ordinal));
            StringAssert.Contains(entry.Message, " en Kitpymes.Core.Mediator.Internal.Pipeline.AwaitAsync.");
        }

        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public async Task SendAsync_Passing_OwnLoggerRegistered_Returns_ThatLoggerUsed(bool beforeLoadMediator)
        {
            var own = new OwnLogger();
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddScoped<Trace>();

            if (beforeLoadMediator)
            {
                services.AddSingleton<IUnexpectedExceptionLogger>(own);
            }

            services.LoadMediator(o => o.WithAssemblies(typeof(DoCommand).Assembly).WithValidation(false));

            if (!beforeLoadMediator)
            {
                services.AddSingleton<IUnexpectedExceptionLogger>(own);
            }

            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();

            var actual = await scope.ServiceProvider.GetRequiredService<ISender>().SendAsync(new DoCommand(Behavior.Throw));

            Assert.AreEqual(MediatorErrors.Unexpected, actual.Error!.Code);
            Assert.AreEqual(1, own.Calls.Count);
            Assert.AreEqual("fallo del manejador", own.Calls[0].Exception.Message);
            Assert.AreEqual(typeof(DoCommand), own.Calls[0].RequestType);
            Assert.IsNull(own.Calls[0].HandlerType);
        }

        [TestMethod]
        public async Task PublishAsync_Passing_OwnLoggerRegistered_Returns_HandlerTypeToIt()
        {
            var own = new OwnLogger();
            using var provider = TestHost.Build(services => services.AddSingleton<IUnexpectedExceptionLogger>(own));
            using var scope = provider.CreateScope();

            _ = await scope.ServiceProvider.GetRequiredService<IPublisher>().PublishAsync(new SomethingHappened("lanza-en-B"));

            Assert.AreEqual(typeof(SomethingHappened), own.Calls.Single().RequestType);
            Assert.AreEqual(typeof(BSecondHandler), own.Calls.Single().HandlerType);
        }

        [TestMethod]
        public async Task SendAsync_Passing_OwnLoggerThatThrows_Returns_UnexpectedError()
        {
            using var provider = TestHost.Build(services => services.AddSingleton<IUnexpectedExceptionLogger, ThrowingLogger>());
            using var scope = provider.CreateScope();

            var actual = await scope.ServiceProvider.GetRequiredService<ISender>().SendAsync(new DoCommand(Behavior.Throw));

            Assert.AreEqual(MediatorErrors.Unexpected, actual.Error!.Code);
        }

        [TestMethod]
        public async Task SendAsync_Passing_NoHandlerRegistered_Returns_LogWithoutException()
        {
            using var provider = TestHost.Build(services => services.RemoveAll<ICommandHandler<DoCommand, Result>>());
            using var scope = provider.CreateScope();

            _ = await scope.ServiceProvider.GetRequiredService<ISender>().SendAsync(new DoCommand(Behavior.Ok));

            var entry = provider.GetRequiredService<TestLog>().Entries.Single(x => x.Level == LogLevel.Error);
            Assert.IsNull(entry.Exception);
            StringAssert.Contains(entry.Message, typeof(InvalidOperationException).FullName + " en ");

            // Lanza el contenedor, llamado desde el mediador: el mediador no cuenta y el lugar es el del contenedor.
            StringAssert.Contains(entry.Message, " en Microsoft.Extensions.DependencyInjection.");
        }

        [TestMethod]
        public async Task SendAsync_Passing_LoggerRegistrationRemoved_Returns_DefaultLog()
        {
            using var provider = TestHost.Build(services => services.RemoveAll<IUnexpectedExceptionLogger>());
            using var scope = provider.CreateScope();

            _ = await scope.ServiceProvider.GetRequiredService<ISender>().SendAsync(new DoCommand(Behavior.ThrowWithData, "dato"));

            var entry = provider.GetRequiredService<TestLog>().Entries.Single(x => x.Level == LogLevel.Error);
            Assert.IsNull(entry.Exception);
            StringAssert.Contains(entry.Message, typeof(DoCommandHandler).FullName + ".ThrowWithDataAsync");
        }

        [TestMethod]
        public async Task SendAsync_Passing_OwnLoggerThatCannotBeCreated_Returns_UnexpectedErrorAndDefaultLog()
        {
            using var provider = TestHost.Build(services => services.AddSingleton<IUnexpectedExceptionLogger>(_ => throw new InvalidOperationException("no se puede crear")));
            using var scope = provider.CreateScope();

            // El mediador se crea igual: el registro propio se resuelve al registrar, no antes.
            var actual = await scope.ServiceProvider.GetRequiredService<ISender>().SendAsync(new DoCommand(Behavior.Throw));

            Assert.AreEqual(MediatorErrors.Unexpected, actual.Error!.Code);
            var entry = provider.GetRequiredService<TestLog>().Entries.Single(x => x.Level == LogLevel.Error);
            Assert.IsNull(entry.Exception);
            StringAssert.Contains(entry.Message, typeof(DoCommand).FullName);
        }

        [TestMethod]
        public void LoadMediator_Passing_NothingElse_Returns_TypeAndLocationLogger()
        {
            var services = new ServiceCollection();
            services.LoadMediator(o => o.WithAssemblies(typeof(DoCommand).Assembly));

            var registered = services.Single(x => x.ServiceType == typeof(IUnexpectedExceptionLogger));

            Assert.AreEqual(typeof(TypeAndLocationUnexpectedExceptionLogger), registered.ImplementationType);
            Assert.AreEqual(ServiceLifetime.Singleton, registered.Lifetime);
        }

        [TestMethod]
        public void Log_Passing_FrameworkFramesFirst_Returns_FirstOwnMethod()
        {
            var (log, logger) = Logger();

            new TypeAndLocationUnexpectedExceptionLogger().Log(logger, ParseSomething(), typeof(DoCommand), null);

            // La traza empieza dentro de int.Parse (System): el lugar es el primer método propio.
            Assert.AreEqual(
                $"Error inesperado al ejecutar {typeof(DoCommand).FullName}: {typeof(FormatException).FullName} en {typeof(UnexpectedExceptionLoggerTest).FullName}.ParseSomething.",
                log.Entries.Single().Message);
        }

        [TestMethod]
        public void Log_Passing_CauseAndWrapperThrownInOwnCode_Returns_PlaceOfTheCause()
        {
            var (log, logger) = Logger();

            new TypeAndLocationUnexpectedExceptionLogger().Log(logger, Wrap(), typeof(DoCommand), null);

            var message = log.Entries.Single().Message;
            StringAssert.Contains(message, $"{typeof(InvalidOperationException).FullName}, causada por {typeof(FormatException).FullName}");
            StringAssert.EndsWith(message, $" en {typeof(UnexpectedExceptionLoggerTest).FullName}.ParseSomething.");
        }

        [TestMethod]
        public void Log_Passing_ExceptionNeverThrown_Returns_UnknownLocation()
        {
            var (log, logger) = Logger();

            new TypeAndLocationUnexpectedExceptionLogger().Log(logger, new InvalidOperationException("dato"), typeof(DoCommand), null);

            Assert.AreEqual(
                $"Error inesperado al ejecutar {typeof(DoCommand).FullName}: {typeof(InvalidOperationException).FullName} en lugar desconocido.",
                log.Entries.Single().Message);
        }

        [TestMethod]
        public void Log_Passing_LongChain_Returns_OuterAndInnerTypes()
        {
            var (log, logger) = Logger();
            Exception exception = new FormatException("la más interna");
            exception = new ArgumentException("la segunda", exception);
            for (var i = 0; i < 10; i++)
            {
                exception = new InvalidOperationException("capa", exception);
            }

            new TypeAndLocationUnexpectedExceptionLogger().Log(logger, exception, typeof(DoCommand), null);

            // 12 tipos: se escriben los 4 de fuera, "…" y los 4 de dentro, con la causa más interna al final.
            var message = log.Entries.Single().Message;
            var types = message.Substring(message.IndexOf(": ", StringComparison.Ordinal) + 2).Split(", causada por ");
            Assert.AreEqual(9, types.Length);
            Assert.AreEqual("…", types[4]);
            Assert.AreEqual(typeof(ArgumentException).FullName, types[7]);
            StringAssert.StartsWith(types[8], typeof(FormatException).FullName + " en ");
        }

        [TestMethod]
        public void Log_Passing_ChainOfEightTypes_Returns_AllOfThem()
        {
            var (log, logger) = Logger();
            Exception exception = new FormatException("la más interna");
            for (var i = 0; i < 7; i++)
            {
                exception = new InvalidOperationException("capa", exception);
            }

            new TypeAndLocationUnexpectedExceptionLogger().Log(logger, exception, typeof(DoCommand), null);

            var message = log.Entries.Single().Message;
            Assert.AreEqual(7, message.Split(", causada por ").Length - 1);
            Assert.IsFalse(message.Contains("…", StringComparison.Ordinal));
        }

        [TestMethod]
        public void Log_Passing_CyclicChain_Returns_WithoutHanging()
        {
            var (log, logger) = Logger();
            // Una excepción que es su propia causa: la cadena no se acaba nunca. Sólo se puede hacer por reflexión.
            var exception = new InvalidOperationException("cíclica");
            typeof(Exception).GetField("_innerException", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(exception, exception);
            Assert.AreSame(exception, exception.InnerException);

            new TypeAndLocationUnexpectedExceptionLogger().Log(logger, exception, typeof(DoCommand), null);

            StringAssert.Contains(log.Entries.Single().Message, "…");
        }

        [TestMethod]
        public void Log_Passing_ThrownInsideLambda_Returns_LambdaMethod()
        {
            var (log, logger) = Logger();
            Exception? captured = null;
            Action action = () => throw new InvalidOperationException("dato");
            try
            {
                action();
            }
            catch (InvalidOperationException exception)
            {
                captured = exception;
            }

            new TypeAndLocationUnexpectedExceptionLogger().Log(logger, captured!, typeof(DoCommand), null);

            // Una lambda vive en una clase "<>c" del compilador: se deja tal cual, con la clase que la contiene delante.
            StringAssert.Contains(log.Entries.Single().Message, $" en {typeof(UnexpectedExceptionLoggerTest).FullName}+<>c.");
        }

        [TestMethod]
        public void Log_Passing_Nulls_Throws_ArgumentNullException()
        {
            var (_, logger) = Logger();
            var loggers = new IUnexpectedExceptionLogger[] { new TypeAndLocationUnexpectedExceptionLogger(), new FullUnexpectedExceptionLogger() };

            foreach (var sut in loggers)
            {
                Assert.ThrowsExactly<ArgumentNullException>(() => sut.Log(null!, new InvalidOperationException(), typeof(DoCommand), null));
                Assert.ThrowsExactly<ArgumentNullException>(() => sut.Log(logger, null!, typeof(DoCommand), null));
                Assert.ThrowsExactly<ArgumentNullException>(() => sut.Log(logger, new InvalidOperationException(), null!, null));
            }
        }

        [TestMethod]
        public void FullLog_Passing_HandlerType_Returns_ExceptionAndBothTypes()
        {
            var (log, logger) = Logger();
            var exception = new InvalidOperationException("dato");

            new FullUnexpectedExceptionLogger().Log(logger, exception, typeof(SomethingHappened), typeof(BSecondHandler));

            var entry = log.Entries.Single();
            Assert.AreSame(exception, entry.Exception);
            Assert.AreEqual($"Error inesperado al ejecutar {typeof(SomethingHappened).FullName} en {typeof(BSecondHandler).FullName}.", entry.Message);
        }

        private static (TestLog Log, ILogger Logger) Logger()
        {
            var log = new TestLog();
            return (log, log.CreateLogger("pruebas"));
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static Exception ParseSomething()
        {
            try
            {
                _ = int.Parse("no es un número", CultureInfo.InvariantCulture);
                throw new InvalidOperationException("no debería llegar aquí");
            }
            catch (FormatException exception)
            {
                return exception;
            }
        }

        // La de fuera la lanza otro método propio (una lambda que ejecuta Lazy), con la de ParseSomething como causa:
        // se busca primero en la causa.
        private static Exception Wrap()
        {
            var cause = ParseSomething();
            try
            {
                Func<int> wrap = () => throw new InvalidOperationException("capa", cause);
                _ = new Lazy<int>(wrap).Value;
                throw new InvalidOperationException("no debería llegar aquí");
            }
            catch (InvalidOperationException exception) when (exception.InnerException == cause)
            {
                return exception;
            }
        }

        private sealed class OwnLogger : IUnexpectedExceptionLogger
        {
            public List<(Exception Exception, Type RequestType, Type? HandlerType)> Calls { get; } = new ();

            public void Log(ILogger logger, Exception exception, Type requestType, Type? handlerType)
                => Calls.Add((exception, requestType, handlerType));
        }

        private sealed class ThrowingLogger : IUnexpectedExceptionLogger
        {
            public void Log(ILogger logger, Exception exception, Type requestType, Type? handlerType)
                => throw new InvalidOperationException("el registro propio falla");
        }
    }
}
