// -----------------------------------------------------------------------
// <copyright file="TypeAndLocationUnexpectedExceptionLogger.cs" company="Kitpymes">
// Copyright (c) Kitpymes. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project docs folder for full license information.
// </copyright>
// -----------------------------------------------------------------------

namespace Kitpymes.Core.Mediator;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Microsoft.Extensions.Logging;

/// <summary>
/// Registra el tipo de la excepción capturada y de sus causas y el lugar donde se lanzó, sin ningún mensaje.
/// Es lo que hace el mediador por defecto.
/// </summary>
/// <remarks>
/// La excepción no se pasa al log: los sinks escriben su mensaje y su traza. El lugar es el primer método que no es de
/// .NET (<c>System</c>, <c>Microsoft</c>) ni del mediador, buscando desde la causa más interna hacia fuera; si no hay
/// ninguno, el primer método de la traza.
/// </remarks>
public sealed class TypeAndLocationUnexpectedExceptionLogger : IUnexpectedExceptionLogger
{
    /// <summary>
    /// Causas que se recorren como mucho.
    /// </summary>
    public const int MaxDepth = 8;

    /// <summary>
    /// Lo que se escribe cuando ninguna excepción de la cadena tiene traza (no se llegó a lanzar).
    /// </summary>
    public const string UnknownLocation = "lugar desconocido";

    /// <inheritdoc/>
    public void Log(ILogger logger, Exception exception, Type requestType, Type? handlerType)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(exception);
        ArgumentNullException.ThrowIfNull(requestType);

        var chain = Chain(exception);
        var types = string.Join(", causada por ", chain.Select(x => x.GetType().FullName));
        var location = Location(chain);

        if (handlerType is null)
        {
            logger.LogError("Error inesperado al ejecutar {RequestType}: {ExceptionTypes} en {Location}.", requestType.FullName, types, location);
        }
        else
        {
            logger.LogError("Error inesperado al ejecutar {RequestType} en {HandlerType}: {ExceptionTypes} en {Location}.", requestType.FullName, handlerType.FullName, types, location);
        }
    }

    private static List<Exception> Chain(Exception exception)
    {
        var chain = new List<Exception>();

        for (var current = exception; current is not null && chain.Count < MaxDepth; current = current.InnerException)
        {
            chain.Add(current);
        }

        return chain;
    }

    private static string Location(List<Exception> chain)
    {
        string? first = null;

        // Desde la causa más interna: con EF Core, la de fuera sólo tiene frames del framework.
        for (var i = chain.Count - 1; i >= 0; i--)
        {
            foreach (var frame in new StackTrace(chain[i], false).GetFrames())
            {
                var method = frame.GetMethod();
                var type = method?.DeclaringType;

                if (method is null || type is null)
                {
                    continue;
                }

                var name = Name(type, method.Name);
                first ??= name;

                if (!IsFramework(type))
                {
                    return name;
                }
            }
        }

        return first ?? UnknownLocation;
    }

    private static bool IsFramework(Type type)
    {
        var space = type.Namespace ?? string.Empty;

        return type.Assembly == typeof(TypeAndLocationUnexpectedExceptionLogger).Assembly
            || space == "System" || space.StartsWith("System.", StringComparison.Ordinal)
            || space == "Microsoft" || space.StartsWith("Microsoft.", StringComparison.Ordinal);
    }

    private static string Name(Type type, string method)
    {
        // Un método async o un iterador vive en una clase "<Método>d__N" que el compilador anida en la suya.
        var end = type.Name.IndexOf('>', StringComparison.Ordinal);

        if (type.DeclaringType is not null && type.Name.StartsWith('<') && end > 1)
        {
            return type.DeclaringType.FullName + "." + type.Name.Substring(1, end - 1);
        }

        return type.FullName + "." + method;
    }
}
