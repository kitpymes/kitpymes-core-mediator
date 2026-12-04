// -----------------------------------------------------------------------
// <copyright file="UnexpectedLog.cs" company="Kitpymes">
// Copyright (c) Kitpymes. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project docs folder for full license information.
// </copyright>
// -----------------------------------------------------------------------

namespace Kitpymes.Core.Mediator.Internal;

using System;
using Microsoft.Extensions.Logging;

/// <summary>
/// El log del mediador y lo que decide qué se registra de una excepción capturada, juntos para pasarlos por la tubería.
/// </summary>
internal sealed class UnexpectedLog
{
    private static readonly IUnexpectedExceptionLogger Default = new TypeAndLocationUnexpectedExceptionLogger();

    private readonly ILogger _logger;
    private readonly IUnexpectedExceptionLogger _unexpected;

    /// <summary>
    /// Inicializa una nueva instancia de la clase <see cref="UnexpectedLog"/>.
    /// </summary>
    /// <param name="logger">Log del mediador.</param>
    /// <param name="unexpected">Lo que decide qué se registra; sin él, tipo y lugar.</param>
    public UnexpectedLog(ILogger logger, IUnexpectedExceptionLogger? unexpected)
    {
        _logger = logger;
        _unexpected = unexpected ?? Default;
    }

    /// <summary>
    /// Registra la excepción. Nunca lanza: quien llama tiene que recibir igualmente su <c>Result</c>.
    /// </summary>
    /// <param name="exception">Excepción.</param>
    /// <param name="requestType">Tipo de la petición o notificación.</param>
    /// <param name="handlerType">Tipo del manejador, si se sabe.</param>
    public void Log(Exception exception, Type requestType, Type? handlerType)
    {
        try
        {
            _unexpected.Log(_logger, exception, requestType, handlerType);
        }
#pragma warning disable CA1031 // Si el propio log falla, quien llama tiene que recibir igualmente su Result.
        catch (Exception)
#pragma warning restore CA1031
        {
            // Nada más que hacer: no hay dónde registrarlo.
        }
    }
}
