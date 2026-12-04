// -----------------------------------------------------------------------
// <copyright file="Pipeline.cs" company="Kitpymes">
// Copyright (c) Kitpymes. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project docs folder for full license information.
// </copyright>
// -----------------------------------------------------------------------

namespace Kitpymes.Core.Mediator.Internal;

using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using Kitpymes.Core.Results;

/// <summary>
/// Captura común: lo inesperado se registra (tipo de la petición y lo que decida <see cref="IUnexpectedExceptionLogger"/>,
/// nunca la petición) y vuelve como <see cref="Result"/> de error.
/// </summary>
internal static class Pipeline
{
    /// <summary>
    /// Termina dentro de la captura común lo que ya se ha ejecutado (envío y publicación).
    /// </summary>
    /// <remarks>
    /// Camino rápido: si la tarea ya terminó bien y con resultado, se devuelve tal cual, sin máquina de estados ni otra tarea.
    /// Lo demás (excepción al llamar, tarea nula, resultado nulo, fallo o tarea pendiente) pasa por <c>AwaitAsync</c>,
    /// que se comporta igual que si todo hubiera ido en un único método asíncrono.
    /// </remarks>
    /// <typeparam name="TResult">Tipo del resultado.</typeparam>
    /// <param name="task">Tarea devuelta, o nula si no se llegó a devolver.</param>
    /// <param name="error">Excepción lanzada antes de devolver la tarea, si la hubo.</param>
    /// <param name="requestType">Tipo de la petición o notificación (lo único que se registra de ella).</param>
    /// <param name="log">Log de lo inesperado.</param>
    /// <param name="cancellationToken">Cancelación de quien llama.</param>
    /// <returns>Resultado.</returns>
    [SuppressMessage("Usage", "VSTHRD003:Avoid awaiting foreign Tasks", Justification = "Es la tarea que acaba de devolver el manejador (o el envoltorio) en esta misma llamada: sólo se mira si ya terminó o se espera, como hacía el método asíncrono anterior.")]
    public static Task<TResult> CompleteAsync<TResult>(Task<TResult>? task, Exception? error, Type requestType, UnexpectedLog log, CancellationToken cancellationToken)
        where TResult : Result
    {
        if (error is null && task is not null && task.IsCompletedSuccessfully && task.Result is not null)
        {
            return task;
        }

        return AwaitAsync(task, error, requestType, log, cancellationToken);
    }

    /// <summary>
    /// Registra lo inesperado y devuelve el <see cref="Result"/> de error que recibe quien llama.
    /// </summary>
    /// <typeparam name="TResult">Tipo del resultado.</typeparam>
    /// <param name="log">Log de lo inesperado.</param>
    /// <param name="exception">Excepción.</param>
    /// <param name="requestType">Tipo de la petición o notificación.</param>
    /// <param name="handlerType">Tipo del manejador, si se sabe.</param>
    /// <returns>Fallo <see cref="MediatorErrors.Unexpected"/>.</returns>
    public static TResult Unexpected<TResult>(UnexpectedLog log, Exception exception, Type requestType, Type? handlerType)
        where TResult : Result
    {
        log.Log(exception, requestType, handlerType);

        return Result.FailureFor<TResult>(Error.Unexpected(MediatorErrors.Unexpected, MediatorErrors.UnexpectedMessage));
    }

    [SuppressMessage("Usage", "VSTHRD003:Avoid awaiting foreign Tasks", Justification = "Es la tarea que acaba de devolver el manejador (o el envoltorio) en esta misma llamada: sólo se mira si ya terminó o se espera, como hacía el método asíncrono anterior.")]
    private static async Task<TResult> AwaitAsync<TResult>(Task<TResult>? task, Exception? error, Type requestType, UnexpectedLog log, CancellationToken cancellationToken)
        where TResult : Result
    {
        try
        {
            if (error is not null)
            {
                // Se relanza aquí dentro para que la cancelación y la captura sean las mismas que con una tarea que falla.
                ExceptionDispatchInfo.Throw(error);
            }

            var pending = task ?? throw new InvalidOperationException($"La tubería de {requestType.FullName} devolvió una tarea nula.");

            var result = await pending.ConfigureAwait(false);

            return result ?? throw new InvalidOperationException($"La tubería de {requestType.FullName} devolvió un resultado nulo.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Quien llama pidió cancelar: no espera respuesta. Se mira el token, no el de la excepción,
            // porque con tokens enlazados no son el mismo.
            throw;
        }
        catch (Exception exception)
        {
            return Unexpected<TResult>(log, exception, requestType, null);
        }
    }
}
