namespace ClaimCore.Server

open ClaimCore.Domain
open ClaimCore.Application.Contracts
open ClaimCore.Wire
open ClaimCore.Presentation
open ClaimCore.Json

open System
open System.Threading
open Microsoft.Extensions.DependencyInjection
open Microsoft.Extensions.Hosting
open System.Threading.Tasks
open Microsoft.AspNetCore.Http
open ClaimCore.Server.Composition

[<Sealed>]
type private EncodedJsonResult(bytes: byte array, status: int) =
    interface IResult with
        member _.ExecuteAsync context =
            task {
                context.Response.StatusCode <- status
                context.Response.ContentType <- "application/json; charset=utf-8"
                context.Response.ContentLength <- int64 bytes.Length

                if not (StorageFailureLog.clientDisconnected ()) then
                    do! context.Response.Body.WriteAsync(bytes, context.RequestAborted)
            }
            :> Task

[<Sealed>]
type private CompleteCsvResult
    (bytes: byte array, filename: string, installation: Guid, nextCursor: string option) =
    interface IResult with
        member _.ExecuteAsync context =
            task {
                let stopping =
                    context.RequestServices
                        .GetRequiredService<IHostApplicationLifetime>()
                        .ApplicationStopping

                use cancellation =
                    CancellationTokenSource.CreateLinkedTokenSource(
                        context.RequestAborted,
                        stopping
                    )

                stopping.ThrowIfCancellationRequested()
                HttpHeaders.noTransform context
                context.Response.StatusCode <- StatusCodes.Status200OK
                context.Response.ContentType <- ExportTransport.mediaType
                context.Response.ContentLength <- int64 bytes.Length
                context.Response.Headers.ContentEncoding <- "identity"

                context.Response.Headers[ExportTransport.completeHeader] <-
                    if nextCursor.IsNone then
                        ExportTransport.completeValue
                    else
                        ExportTransport.continuingValue

                nextCursor
                |> Option.iter (fun cursor ->
                    context.Response.Headers[ExportTransport.nextHeader] <- cursor)

                context.Response.Headers.ContentDisposition <-
                    Microsoft.Extensions.Primitives.StringValues(
                        ExportTransport.disposition filename
                    )

                context.Response.Headers[ExportTransport.installationHeader] <-
                    Microsoft.Extensions.Primitives.StringValues(installation.ToString("D"))

                context.Response.Headers.CacheControl <- "no-store, no-transform, max-age=0"

                if not (StorageFailureLog.clientDisconnected ()) then
                    try
                        do! context.Response.Body.WriteAsync(bytes, cancellation.Token)
                    with :? OperationCanceledException as error when
                        error.CancellationToken = cancellation.Token
                        && StorageFailureLog.clientDisconnected () ->
                        context.RequestAborted.ThrowIfCancellationRequested()
            }
            :> Task

[<Sealed>]
type private CompleteAttachmentResult
    (content: AttachmentContent, mediaType: string, disposition: string option, installation: Guid)
    =
    interface IResult with
        member _.ExecuteAsync context =
            task {
                let intent = VerifiedAttachment.intent content.Bytes
                let memory = VerifiedAttachment.memory content.Bytes
                HttpHeaders.noTransform context
                context.Response.StatusCode <- StatusCodes.Status200OK
                context.Response.ContentType <- mediaType
                context.Response.ContentLength <- int64 memory.Length
                context.Response.Headers.ContentEncoding <- "identity"

                context.Response.Headers[AttachmentTransport.caseHeader] <-
                    (CaseId.value content.CaseId).ToString("D")

                context.Response.Headers[AttachmentTransport.attachmentHeader] <-
                    AttachmentId.format content.AttachmentId

                context.Response.Headers[AttachmentTransport.digestHeader] <-
                    Microsoft.Extensions.Primitives.StringValues(
                        AttachmentIntent.digest intent |> AttachmentTransport.contentDigest
                    )

                context.Response.Headers["ClaimCore-Installation"] <- installation.ToString("D")

                disposition
                |> Option.iter (fun value -> context.Response.Headers.ContentDisposition <- value)

                if not (StorageFailureLog.clientDisconnected ()) then
                    do! context.Response.Body.WriteAsync(memory, context.RequestAborted)
            }
            :> Task

module internal WebWire =
    let csv (bytes: byte array) filename installation nextCursor =
        if
            bytes.Length > ExportTransport.MaximumObjectBytes
            || not (List.contains filename ExportTransport.filenames)
            || installation = Guid.Empty
        then
            invalidArg "bytes" "A complete bounded CSV response requires declared metadata."

        CompleteCsvResult(bytes, filename, installation, nextCursor) :> IResult

    let attachment transfer (content: AttachmentContent) installation =
        let name = content.Bytes |> VerifiedAttachment.intent |> AttachmentIntent.name

        let mediaType, disposition =
            match transfer, content.Preview with
            | AttachmentTransfer.Download, _ ->
                AttachmentTransport.downloadMediaType, Some(AttachmentTransport.disposition name)
            | AttachmentTransfer.Preview, Some AttachmentPreview.Png ->
                AttachmentTransport.pngMediaType, None
            | AttachmentTransfer.Preview, Some AttachmentPreview.Jpeg ->
                AttachmentTransport.jpegMediaType, None
            | AttachmentTransfer.Preview, Some AttachmentPreview.Pdf ->
                AttachmentTransport.pdfMediaType, None
            | _ -> invalidOp "An attachment response requires a confirmed transfer media type."

        CompleteAttachmentResult(content, mediaType, disposition, installation) :> IResult

    let result status bytes =
        EncodedJsonResult(bytes, status) :> IResult

    let reply value =
        let bytes = WireWriter.bytes value

        if bytes.Length > Limits.MaximumResponseBytes then
            invalidOp "The encoded response exceeds the response limit."

        result 200 bytes

    let hostFailure reason =
        HostFailureCodecs.encode reason |> result (HostFailureReason.status reason)
