// -----------------------------------------------------------------------
// <copyright file="IUnexpectedExceptionLogger.cs" company="Kitpymes">
// Copyright (c) Kitpymes. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project docs folder for full license information.
// </copyright>
// -----------------------------------------------------------------------

namespace Kitpymes.Core.Mediator;

using System;
using Microsoft.Extensions.Logging;

/// <summary>
/// Decide qué se registra de una excepción que captura el mediador (de un manejador, de un comportamiento o de la
/// propia tubería) antes de devolverla como <c>Core.Unexpected</c>.
/// </summary>
/// <remarks>
/// Por defecto, <see cref="TypeAndLocationUnexpectedExceptionLogger"/>: el tipo de la excepción y de sus causas y el lugar
/// donde se lanzó, sin el mensaje, que puede llevar datos (el de SQL Server trae el valor repetido). Para cambiarlo,
/// se registra otra implementación en el contenedor, antes o después de <c>LoadMediator</c>:
/// <c>services.AddSingleton&lt;IUnexpectedExceptionLogger, MiRegistro&gt;()</c>. Si lanza, quien llama recibe
/// igualmente su <c>Result</c>.
/// </remarks>
public interface IUnexpectedExceptionLogger
{
    /// <summary>
    /// Registra la excepción capturada.
    /// </summary>
    /// <param name="logger">Log del mediador.</param>
    /// <param name="exception">Excepción capturada.</param>
    /// <param name="requestType">Tipo de la petición o notificación (nunca su contenido).</param>
    /// <param name="handlerType">Tipo del manejador de la notificación, si se sabe.</param>
    void Log(ILogger logger, Exception exception, Type requestType, Type? handlerType);
}
