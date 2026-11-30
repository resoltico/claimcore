namespace ClaimCore.Cli

open ClaimCore.CommandLine

open ClaimCore.Domain
open ClaimCore.Application.Contracts
open ClaimCore.Wire
open ClaimCore.Presentation

open ClaimCore.Json
open System
open System.Net
open System.Net.Http
open System.Net.Http.Headers
open System.Threading

module RemoteServiceCall =
    [<NoEquality; NoComparison>]
    type Access =
        {
            Service: Uri
            InstallationId: Guid option
            Authorization: AuthenticationHeaderValue
        }

    [<Literal>]
    let MaximumResponseBytes = Limits.MaximumResponseBytes

    let private invalid frame =
        CliReply.protocol CliFailure.InvalidResponse
        |> CliReply.forAttempt frame DeliveryState.Uncertain

    let private encode frame make =
        try
            make ()
        with :? ArgumentException ->
            invalid frame

    let private readReply frame bytes =
        encode frame (fun () ->
            StrictJson.read MaximumResponseBytes bytes
            |> Result.mapError (fun _ -> CliFailure.InvalidResponse)
            |> Result.bind (CliReply.result frame)
            |> Result.defaultWith (fun _ -> invalid frame))

    let internal singleton (header: string) (headers: HttpHeaders) =
        match headers.TryGetValues header with
        | true, values ->
            match List.ofSeq (nonNull values) with
            | [ value ] -> Some value
            | _ -> None
        | _ -> None

    let internal acceptsJsonMedia (headers: HttpContentHeaders) =
        match headers.NonValidated.TryGetValues "Content-Type" with
        | true, values -> values |> Seq.toList |> HttpJson.acceptsMedia
        | _ -> false

    let internal hostContractIdentity (failure: HostFailure) (response: HttpResponseMessage) =
        if failure.Code = HostFailureCode.ContractMismatch then
            singleton HostFailureReason.ContractIdentityHeader response.Headers
            |> Option.bind (fun value ->
                ResponseScalars.digest.Read "$" (JsonValue.String value) |> Result.toOption)
        else
            None

    let internal readResponse frame (response: HttpResponseMessage) cancelled =
        task {
            if not (acceptsJsonMedia response.Content.Headers) then
                return invalid frame
            else
                do! response.Content.LoadIntoBufferAsync(int64 MaximumResponseBytes, cancelled)
                let! bytes = response.Content.ReadAsByteArrayAsync cancelled

                if bytes.Length > MaximumResponseBytes then
                    return invalid frame
                elif response.StatusCode = HttpStatusCode.OK then
                    return readReply frame bytes
                else
                    match HostFailureCodecs.decode bytes with
                    | Ok failure when
                        HostFailureCodecs.matchesStatus (int response.StatusCode) failure
                        ->
                        return
                            encode frame (fun () ->
                                CliReply.serviceFailure frame failure
                                |> CliReply.withHostContractIdentity (
                                    hostContractIdentity failure response
                                ))
                    | _ -> return invalid frame
        }

    let internal confirms (installation: Guid) (response: HttpResponseMessage) =
        singleton "ClaimCore-Installation" response.Headers = Some(installation.ToString("D"))

    let private multipart frame bytes =
        let content = new MultipartFormDataContent()

        let part media name file bytes =
            let body = new ByteArrayContent(bytes: byte array)
            body.Headers.ContentType <- MediaTypeHeaderValue media

            body.Headers.ContentDisposition <-
                ContentDispositionHeaderValue("form-data", Name = name, FileName = file)

            content.Add body

        part
            AttachmentTransport.manifestMediaType
            AttachmentTransport.manifestPartName
            AttachmentTransport.manifestFileName
            (Frames.inputBytes frame)

        part
            AttachmentTransport.downloadMediaType
            AttachmentTransport.filePartName
            AttachmentTransport.fileName
            bytes

        content

    let private sendBound
        (client: HttpClient)
        (access: Access)
        frame
        beforeSend
        (cancelled: CancellationToken)
        =
        task {
            let service = access.Service
            let authorization = access.Authorization
            let endpoint = Frames.endpoint frame
            let upload = Frames.upload frame
            use deadline = HttpRequestDeadline.link client cancelled

            let method, path =
                match upload with
                | Some _ -> AttachmentTransport.method, AttachmentTransport.uploadPath
                | None -> Api.method endpoint, Api.path endpoint

            use request = new HttpRequestMessage(method, Uri(service, path))

            access.InstallationId
            |> Option.iter (fun id ->
                request.Headers.Add("ClaimCore-Installation", id.ToString("D")))

            request.Headers.Authorization <- authorization
            request.Headers.Accept.Add(MediaTypeWithQualityHeaderValue "application/json")
            request.Headers.Add("ClaimCore-Contract", ContractIdentity.value)

            if Api.requiresRepresentation endpoint then
                request.Headers.Add(
                    Representation.HeaderName,
                    Representation.token (Frames.representation frame)
                )

            match upload with
            | Some bytes -> request.Content <- multipart frame bytes
            | None when Api.method endpoint = HttpMethod.Post ->
                let content = new ByteArrayContent(Frames.inputBytes frame)
                content.Headers.ContentType <- MediaTypeHeaderValue "application/json"
                request.Content <- content
            | None -> ()

            deadline.Token.ThrowIfCancellationRequested()
            beforeSend ()

            try
                use! response =
                    client.SendAsync(
                        request,
                        HttpCompletionOption.ResponseHeadersRead,
                        deadline.Token
                    )

                if
                    upload.IsSome
                    && response.StatusCode = HttpStatusCode.OK
                    && not (access.InstallationId |> Option.exists (fun id -> confirms id response))
                then
                    return invalid frame
                else
                    return! readResponse frame response deadline.Token
            with
            | :? OperationCanceledException when cancelled.IsCancellationRequested ->
                return
                    CliReply.local ClientFailure.Cancelled
                    |> CliReply.forAttempt frame DeliveryState.Uncertain
            | :? HttpRequestException
            | :? OperationCanceledException
            | :? IO.IOException
            | :? InvalidOperationException ->
                return
                    CliReply.local ClientFailure.Unavailable
                    |> CliReply.forAttempt frame DeliveryState.Uncertain
        }

    let send (client: HttpClient) (access: Access) frame beforeSend (cancelled: CancellationToken) =
        if Api.requiresInstallation (Frames.endpoint frame) && access.InstallationId.IsNone then
            System.Threading.Tasks.Task.FromResult(
                CliReply.local ClientFailure.Configuration
                |> CliReply.forAttempt frame DeliveryState.NotSent
            )
        elif
            Api.terminatesSessions (Frames.endpoint frame)
            && Frames.installationId frame <> access.InstallationId
        then
            System.Threading.Tasks.Task.FromResult(
                CliReply.local ClientFailure.InstallationMismatch
                |> CliReply.forAttempt frame DeliveryState.NotSent
            )
        else
            sendBound client access frame beforeSend cancelled

    let private signInCause =
        function
        | PreparationCause.Requester RequesterKind.SignInRequired
        | PreparationCause.LocalFailure CliFailure.AuthenticationFailed -> true
        | PreparationCause.HostFailure failure -> failure.Code = HostFailureCode.SessionRejected
        | _ -> false

    let signInRequired (reply: CliReply) =
        match reply.Frame.Result with
        | FrameResult.PreparationFailure value -> signInCause value.Cause
        | FrameResult.HostFailure failure -> failure.Code = HostFailureCode.SessionRejected
        | FrameResult.LocalFailure CliFailure.AuthenticationFailed -> true
        | FrameResult.Reply value ->
            match ServiceReply.value Api.context value with
            | Some(RepresentationReply.Data(Outcome.Succeeded {
                                                                  Requester = RequesterState.SignInRequired
                                                              })) -> true
            | Some(RepresentationReply.Human {
                                                 Outcome = HumanReadOutcome.Succeeded document
                                             }) ->
                match document.Subject with
                | DocumentSubject.Requester subject -> subject.State = RequesterKind.SignInRequired
                | _ -> false
            | _ -> false
        | _ -> false

    /// The context read supplies a scope or a compact preparation cause.
    let private select scope (client: HttpClient) (access: Access) (cancelled: CancellationToken) =
        task {
            let invocation =
                Frames.create Api.context ()
                |> Result.defaultWith (fun _ -> invalidOp "The empty context request must admit.")

            let refuse cause =
                Error(CliReply.preparation invocation PreparationStep.Context cause)

            try
                let! reply = send client access invocation ignore cancelled

                if cancelled.IsCancellationRequested then
                    return refuse (PreparationCause.LocalFailure CliFailure.Cancelled)
                else
                    match reply.Frame.Result with
                    | FrameResult.Reply value ->
                        match ServiceReply.value Api.context value with
                        | Some(RepresentationReply.Data(Outcome.Succeeded context)) ->
                            match scope context with
                            | Some scope -> return Ok scope
                            | None ->
                                return
                                    refuse (
                                        PreparationCause.Requester(
                                            RequesterState.kind context.Requester
                                        )
                                    )
                        | Some(RepresentationReply.Data(Outcome.Rejected refusal)) ->
                            return refuse (CliReply.preparationRefusal refusal)
                        | Some(RepresentationReply.Data(Outcome.Failed fault)) ->
                            return refuse (PreparationCause.CoreFault fault)
                        | _ ->
                            return refuse (PreparationCause.LocalFailure CliFailure.InvalidResponse)
                    | _ ->
                        return Error(CliReply.prepareFrom invocation PreparationStep.Context reply)
            with
            | :? OperationCanceledException when cancelled.IsCancellationRequested ->
                return refuse (PreparationCause.LocalFailure CliFailure.Cancelled)
            | :? HttpRequestException
            | :? OperationCanceledException
            | :? IO.IOException ->
                return refuse (PreparationCause.LocalFailure CliFailure.ServiceUnavailable)
        }

    let context client access cancelled =
        select (fun context -> RequesterState.activeScope context.Requester) client access cancelled

    let terminationScope client access cancelled =
        select _.TerminationScope client access cancelled
