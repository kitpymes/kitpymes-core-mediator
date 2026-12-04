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
    private readonly IServiceProvider _services;

    /// <summary>
    /// Inicializa una nueva instancia de la clase <see cref="UnexpectedLog"/>.
    /// </summary>
    /// <remarks>
    /// <see cref="IUnexpectedExceptionLogger"/> se resuelve al registrar, no al crear el mediador: si el de la aplicación
    /// no se puede crear, el mediador funciona igual y se usa el de por defecto.
    /// </remarks>
    /// <param name="logger">Log del mediador.</param>
    /// <param name="services">Proveedor del ámbito actual.</param>
    public UnexpectedLog(ILogger logger, IServiceProvider services)
    {
        _logger = logger;
        _services = services;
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
            Resolve().Log(_logger, exception, requestType, handlerType);
        }
#pragma warning disable CA1031 // Si el propio log falla, quien llama tiene que recibir igualmente su Result.
        catch (Exception)
#pragma warning restore CA1031
        {
            // Nada más que hacer: no hay dónde registrarlo.
        }
    }

    private IUnexpectedExceptionLogger Resolve()
    {
        try
        {
            return (IUnexpectedExceptionLogger?)_services.GetService(typeof(IUnexpectedExceptionLogger)) ?? Default;
        }
#pragma warning disable CA1031 // El de la aplicación no se puede crear: se registra igual, con el de por defecto.
        catch (Exception)
#pragma warning restore CA1031
        {
            return Default;
        }
    }
}
