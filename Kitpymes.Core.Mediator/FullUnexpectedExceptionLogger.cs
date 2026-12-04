// -----------------------------------------------------------------------
// <copyright file="FullUnexpectedExceptionLogger.cs" company="Kitpymes">
// Copyright (c) Kitpymes. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project docs folder for full license information.
// </copyright>
// -----------------------------------------------------------------------

namespace Kitpymes.Core.Mediator;

using System;
using Microsoft.Extensions.Logging;

/// <summary>
/// Registra la excepción capturada entera, con su mensaje y el de sus causas: lo que hacía el mediador hasta la 1.0.1.
/// </summary>
/// <remarks>
/// Sólo cuando se sabe que los mensajes no llevan datos, o en desarrollo. Se activa con
/// <c>services.AddSingleton&lt;IUnexpectedExceptionLogger, FullUnexpectedExceptionLogger&gt;()</c>.
/// </remarks>
public sealed class FullUnexpectedExceptionLogger : IUnexpectedExceptionLogger
{
    /// <inheritdoc/>
    public void Log(ILogger logger, Exception exception, Type requestType, Type? handlerType)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(exception);
        ArgumentNullException.ThrowIfNull(requestType);

        if (handlerType is null)
        {
            logger.LogError(exception, "Error inesperado al ejecutar {RequestType}.", requestType.FullName);
        }
        else
        {
            logger.LogError(exception, "Error inesperado al ejecutar {RequestType} en {HandlerType}.", requestType.FullName, handlerType.FullName);
        }
    }
}
