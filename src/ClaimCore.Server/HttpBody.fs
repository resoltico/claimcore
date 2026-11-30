namespace ClaimCore.Server

open ClaimCore.Domain
open ClaimCore.Wire
open ClaimCore.Presentation

open System
open System.IO
open System.Threading
open Microsoft.AspNetCore.Http
open Microsoft.AspNetCore.Http.Features
open Microsoft.Extensions.DependencyInjection
open Microsoft.Extensions.Hosting
open ClaimCore.Server.Composition

[<RequireQualifiedAccess>]
type BodyProblem =
    | BodyTooLarge
    | BodyCancelled
    | BodyUnreadable

/// HTTP allocation and transport failure handling; pure payload decoding belongs to Wire.
module HttpBody =
    let internal setTransportLimit maximum (context: HttpContext) =
        match context.Features.Get<IHttpMaxRequestBodySizeFeature>() |> Option.ofObj with
        | Some feature when not feature.IsReadOnly ->
            // Kestrel counts HTTP/1 chunk syntax as body bytes. The bounded reader
            // below counts the admitted entity bytes and has its own deadline.
            feature.MaxRequestBodySize <-
                if context.Request.Headers.ContainsKey "Transfer-Encoding" then
                    Nullable()
                else
                    Nullable(int64 maximum)
        | Some _ -> invalidOp "Set body limits before consuming the request body."
        | None -> ()

    let internal readWithin limit (stream: Stream) (ct: CancellationToken) =
        task {
            if limit < 1 then
                invalidArg (nameof limit) "The request byte limit must be positive."

            try
                ct.ThrowIfCancellationRequested()
                use output = new MemoryStream()
                let buffer = Array.zeroCreate<byte> 4096
                let mutable total = 0
                let mutable complete = false

                while total <= limit && not complete do
                    let! count = stream.ReadAsync(buffer, 0, buffer.Length, ct)

                    if count = 0 then
                        complete <- true
                    elif count > limit - total then
                        total <- limit + 1
                    else
                        total <- total + count
                        output.Write(buffer, 0, count)

                ct.ThrowIfCancellationRequested()

                if total > limit then
                    return Error BodyProblem.BodyTooLarge
                else
                    return Ok(output.ToArray())
            with
            | :? Microsoft.AspNetCore.Http.BadHttpRequestException as failure when
                failure.StatusCode = 413
                ->
                return Error BodyProblem.BodyTooLarge
            | :? OperationCanceledException -> return Error BodyProblem.BodyCancelled
            | :? IOException -> return Error BodyProblem.BodyUnreadable
        }

    let readBounded limit stream (ct: CancellationToken) =
        task {
            use budget = CancellationTokenSource.CreateLinkedTokenSource ct
            budget.CancelAfter(TimeSpan.FromSeconds 10.)
            return! readWithin limit stream budget.Token
        }

    let readRequest limit (context: HttpContext) =
        task {
            setTransportLimit limit context
            let services = context.RequestServices

            let stopping =
                if isNull (box services) then
                    CancellationToken.None
                else
                    services.GetService<IHostApplicationLifetime>()
                    |> Option.ofObj
                    |> Option.map _.ApplicationStopping
                    |> Option.defaultValue CancellationToken.None

            use linked =
                CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, stopping)

            return! readBounded limit context.Request.Body linked.Token
        }
