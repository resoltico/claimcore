namespace ClaimCore.Server

open ClaimCore.Domain
open ClaimCore.Wire
open ClaimCore.Presentation
open ClaimCore.Json


open System
open System.IO
open System.Threading
open System.Threading.Tasks
open Microsoft.AspNetCore.Http
open Microsoft.AspNetCore.Authentication
open Microsoft.AspNetCore.Authentication.Cookies
open Microsoft.Extensions.DependencyInjection
open ClaimCore.Server.Composition

module internal RouteSupport =
    let private dispatchKey = obj ()
    let markDispatched (context: HttpContext) = context.Items[dispatchKey] <- box false
    let markCompleted (context: HttpContext) = context.Items[dispatchKey] <- box true

    let private failure context reason =
        HttpHeaders.noStore context

        if reason = HostFailureReason.RateLimited then
            context.Response.Headers.RetryAfter <- "1"

        if reason = HostFailureReason.ContractMismatch then
            context.Response.Headers[HostFailureReason.ContractIdentityHeader] <-
                ContractIdentity.value

        RequestLog.hostFailure context
        WebWire.hostFailure reason

    let hostFailure context reason =
        if reason = HostFailureReason.MethodRejected then
            invalidArg (nameof reason) "Method refusals require an Allow header."

        failure context reason

    let methodRejected (context: HttpContext) first remaining =
        context.Response.Headers.Allow <- String.concat ", " (first :: remaining)
        failure context HostFailureReason.MethodRejected

    let gateFailure context =
        function
        | GateFailure.UntrustedConnection ->
            hostFailure context HostFailureReason.ConnectionRejected
        | GateFailure.OriginRejected
        | GateFailure.FetchMetadataRejected -> hostFailure context HostFailureReason.OriginRejected
        | GateFailure.UnsupportedMediaType ->
            hostFailure context HostFailureReason.MediaTypeRejected
        | GateFailure.BodyTooLarge -> hostFailure context HostFailureReason.BodyTooLarge
        | GateFailure.SessionRejected -> hostFailure context HostFailureReason.SessionRejected
        | GateFailure.IdentityProviderUnavailable ->
            hostFailure context HostFailureReason.IdentityProviderUnavailable
        | GateFailure.IdentityProviderUntrusted ->
            hostFailure context HostFailureReason.IdentityProviderUntrusted
        | GateFailure.AdmissionRejected -> hostFailure context HostFailureReason.RateLimited
        | GateFailure.AntiforgeryRejected ->
            hostFailure context HostFailureReason.AntiforgeryRejected

    let inputFailure (context: HttpContext) =
        function
        | BodyProblem.BodyCancelled when StorageFailureLog.clientDisconnected () ->
            raise (OperationCanceledException(context.RequestAborted))
        | BodyProblem.BodyTooLarge -> hostFailure context HostFailureReason.BodyTooLarge
        | _ -> hostFailure context HostFailureReason.InputInvalid

    let reply (reply: ClassifiedReply) context =
        RequestLog.reply reply.Class context
        WebWire.reply reply.Wire

    let actorReply (result: RouteReply) (context: HttpContext) =
        result.RecordedBy
        |> Option.iter (fun actor -> RequestLog.actor (ActorId.value actor) context)

        let response =
            match result.Response with
            | RouteBody.Json value -> reply value context
            | RouteBody.Csv(body, filename, installation) ->
                RequestLog.reply ClaimCore.Application.Contracts.ReplyKind.Succeeded context
                WebWire.csv body.Value.Bytes filename installation body.Value.NextCursor
            | RouteBody.Attachment(transfer, content, installation) ->
                RequestLog.reply ClaimCore.Application.Contracts.ReplyKind.Succeeded context
                WebWire.attachment transfer content.Value installation

        response

    let handleFailures
        (sink: TextWriter)
        (stopping: CancellationToken)
        (context: HttpContext)
        (next: RequestDelegate)
        : Task =
        task {
            use _request = StorageFailureLog.withinRequest context.RequestAborted stopping

            let abandon () =
                if not (RequestLog.hasReply context) then
                    RequestLog.abandoned context

                context.Abort()

            try
                do! next.Invoke context

                if
                    context.Response.StatusCode = 405
                    && not context.Response.HasStarted
                    && not (RequestLog.hasReply context)
                then
                    match context.Response.Headers.Allow |> Seq.map string |> Seq.toList with
                    | first :: rest when not (String.IsNullOrWhiteSpace first) ->
                        do! (methodRejected context first rest).ExecuteAsync context
                    | _ -> ()
            with
            | :? OperationCanceledException as cancelled when
                StorageFailureLog.clientDisconnected ()
                && cancelled.CancellationToken = context.RequestAborted
                ->
                abandon ()
            | error ->
                RequestLog.hostFailure context
                RequestLog.reportException sink error

                if context.Response.HasStarted then
                    context.Abort()
                else
                    let reason =
                        match context.Items.TryGetValue dispatchKey with
                        | true, (:? bool as completed) when completed ->
                            HostFailureReason.CompletedResponseFailed
                        | true, _ -> HostFailureReason.DispatchUnconfirmed
                        | _ when (error :? BrowserSignInRejectedException) ->
                            HostFailureReason.SessionRejected
                        | _ when (error :? AdmissionRejectedException) ->
                            HostFailureReason.RateLimited
                        | _ -> HostFailureReason.BeforeDispatchFailed

                    try
                        context.Response.Clear()
                        do! (hostFailure context reason).ExecuteAsync context
                    with _ ->
                        context.Abort()
        }
