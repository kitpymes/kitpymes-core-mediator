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
/// .NET (<c>System</c>, <c>Microsoft</c>), del mediador (con sus abstracciones) ni de Kitpymes.Core.Results, buscando desde la causa más interna
/// hacia fuera; si no hay ninguno, el primer método de la causa más interna que tiene traza. Las librerías de terceros
/// cuentan como código propio. De una <see cref="AggregateException"/> sólo se sigue la primera causa.
/// </remarks>
public sealed class TypeAndLocationUnexpectedExceptionLogger : IUnexpectedExceptionLogger
{
    // Causas que se recorren como mucho (también corta una cadena cíclica) y tipos que se escriben.
    private const int MaxChain = 64;
    private const int MaxTypes = 8;
    private const string UnknownLocation = "lugar desconocido";

    /// <inheritdoc/>
    public void Log(ILogger logger, Exception exception, Type requestType, Type? handlerType)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(exception);
        ArgumentNullException.ThrowIfNull(requestType);

        var chain = Chain(exception);
        var types = Types(chain);
        var location = SafeLocation(chain);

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

        for (var current = exception; current is not null && chain.Count < MaxChain; current = current.InnerException)
        {
            chain.Add(current);
        }

        return chain;
    }

    // Con muchas causas, las de fuera y las de dentro: la más interna es la que suele decir qué pasó.
    private static string Types(List<Exception> chain)
    {
        var names = chain.Select(x => x.GetType().FullName ?? x.GetType().Name).ToList();

        if (names.Count > MaxTypes)
        {
            var half = MaxTypes / 2;
            names = names.Take(half).Append("…").Concat(names.Skip(names.Count - half)).ToList();
        }

        return string.Join(", causada por ", names);
    }

    private static string SafeLocation(List<Exception> chain)
    {
        try
        {
            return Location(chain);
        }
#pragma warning disable CA1031 // Si no se puede leer la traza, se registra igual el tipo, sin el lugar.
        catch (Exception)
#pragma warning restore CA1031
        {
            return UnknownLocation;
        }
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

        var assembly = type.Assembly.GetName().Name ?? string.Empty;

        return assembly == "Kitpymes.Core.Mediator"
            || assembly == "Kitpymes.Core.Mediator.Abstractions"
            || assembly == "Kitpymes.Core.Results"
            || space == "System" || space.StartsWith("System.", StringComparison.Ordinal)
            || space == "Microsoft" || space.StartsWith("Microsoft.", StringComparison.Ordinal);
    }

    private static string Name(Type type, string method)
    {
        // Un método async o un iterador vive en una clase "<Método>d__N" que el compilador anida en la suya.
        // Las lambdas ("<>c", "<<Método>b__0_0>d") se dejan tal cual.
        var end = type.Name.IndexOf('>', StringComparison.Ordinal);

        if (type.DeclaringType is not null && type.Name.StartsWith('<') && !type.Name.StartsWith("<<", StringComparison.Ordinal) && end > 1)
        {
            return type.DeclaringType.FullName + "." + type.Name.Substring(1, end - 1);
        }

        return type.FullName + "." + method;
    }
}
