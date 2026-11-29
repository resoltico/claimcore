module ClaimCore.IntegrationTests.CsvExportHostTests

open System
open System.Text
open System.Threading
open System.Threading.Tasks
open System.Collections.Generic
open Expecto
open Microsoft.Extensions.DependencyInjection
open ClaimCore.Domain
open ClaimCore.Application
open ClaimCore.Application.Contracts
open ClaimCore.Application.Storage
open ClaimCore.Presentation
open ClaimCore.Wire
open ClaimCore.Wire.Export
open ClaimCore.Json
open ClaimCore.Server
open ClaimCore.TestSupport
open ClaimCore.TestSupport.StoreFixtures

let private token = CancellationToken.None

let private read =
    function
    | Outcome.Succeeded value -> value
    | value -> failtestf "Expected authorized query: %A" value

let private render =
    // The host embeds the source catalog; this test consumes the same existing CSV presentation contract.
    use stream =
        typeof<RouteReply>.Assembly.GetManifestResourceStream("ClaimCore.Localization.en.core.json")
        |> nonNull

    use buffer = new IO.MemoryStream()
    stream.CopyTo buffer
    let entries, _ = LocalizationPolicy.load "en" [ buffer.ToArray() ] []

    let catalog =
        entries |> Map.toList |> Messages.catalog |> Result.defaultWith failtest

    Messages.render catalog

let private collect
    (header: byte array)
    (readPage: string option -> Task<'page>)
    (encode: 'page -> byte array)
    (next: 'page -> string option)
    =
    task {
        use bytes = new IO.MemoryStream()
        bytes.Write(header: byte array)
        let mutable cursor = None
        let mutable finished = false

        while not finished do
            let! page = readPage cursor
            bytes.Write(encode page)
            cursor <- next page
            finished <- cursor.IsNone

        return bytes.ToArray()
    }

let private qualify () =
    task {
        let principal =
            PrincipalKey.human TestServerFixture.oidc.Issuer.AbsoluteUri "synthetic-human"
            |> Result.defaultWith (fun _ -> failtest "Synthetic principal")

        let! database = PostgresFixture.createFor principal

        try
            let fixture = database.Fixture
            let! service = caseWorker fixture

            let registration =
                Submissions.fields (RegistrationInput.values DomainInputs.registration)
                |> Map.add
                    (TaskCollectionId.input TaskCollectionId.Parties)
                    (SubmissionValue.Rows
                        [
                            Map.ofList
                                [
                                    Submissions.input InputTarget.PartyRole,
                                    SubmissionValue.Text "CLAIMANT"
                                    Submissions.input InputTarget.PartyName,
                                    SubmissionValue.Text "=CSV α \"quoted\""
                                ]
                        ])

            for index in 1..51 do
                let reference = sprintf "CSV-%03d" index

                let! opened =
                    Service.executeSubmission
                        service
                        (request
                            fixture
                            (10000 + index)
                            reference
                            0L
                            "case.open"
                            (Map.add
                                (Submissions.field BusinessField.PolicyNumber)
                                (SubmissionValue.Text reference)
                                registration))
                        token

                accepted opened |> ignore

            let! context = Service.context service () token

            let today =
                match (read context).Requester with
                | RequesterState.Active value -> value.Runtime.Basis.BusinessDate
                | value -> failtestf "%A" value

            let target = caseTarget fixture "CSV-001"

            for index in 1..51 do
                let input =
                    Submissions.create
                        "reminder.create"
                        (id fixture (20000 + index))
                        (Binding.ReminderNew target)
                        (Submissions.reminderPlan
                            (sprintf "+CSV α \"%d\"" index)
                            ((today.AddDays 1)
                                .ToString("yyyy-MM-dd", Globalization.CultureInfo.InvariantCulture)))

                let! reply = Service.executeSubmission service input token
                accepted reply |> ignore

            let! note =
                Service.executeSubmission
                    service
                    (Submissions.create
                        "note.add"
                        (id fixture 40000)
                        (Binding.NoteNew target)
                        (Map.ofList
                            [
                                TaskInputId.Target InputTarget.NoteText,
                                SubmissionValue.Text "Quoted α\n=CSV \"note\""
                            ]))
                    token

            accepted note |> ignore

            for index in 1..51 do
                let key =
                    PrincipalKey.service
                        TestServerFixture.oidc.Issuer.AbsoluteUri
                        (sprintf "csv-service-%d" index)
                    |> Result.defaultWith (fun _ -> failtest "Principal")

                let values =
                    Map.fold
                        (fun values key value -> Map.add key value values)
                        (Submissions.principal key)
                        (Submissions.profile
                            {
                                ActorProfileInput.DisplayName = sprintf "=CSV α \"person %d\"" index
                                DigestEmail = None
                                Contact = None
                            })

                let! reply =
                    Service.executeSubmission
                        service
                        (Submissions.create
                            "people.register"
                            (id fixture (30000 + index))
                            (Binding.PeopleNew Revision.zero)
                            values)
                        token

                acceptedPeople reply

            let mutable inject = false
            let mutable reads = 0
            let observed = ResizeArray<int64>()
            let mutable capacity: PrincipalAdmission option = None
            let mutable afterFirst: unit -> Task<unit> = fun () -> Task.FromResult()

            let decorate (store: IStore) =
                { new IStore with
                    member _.RecordDisclosure(event, token) = store.RecordDisclosure(event, token)

                    member _.Context query = store.Context query
                    member _.Write operation = store.Write operation

                    member _.Read operation =
                        task {
                            let! result = store.Read operation

                            if inject then
                                reads <- reads + 1
                                observed.Add(capacity.Value.ActiveReads)

                                if reads = 1 then
                                    do! afterFirst ()

                            return result
                        }
                }

            use host =
                new TestServerFixture.Host(
                    true,
                    installationId = fixture.InstallationId,
                    forActor =
                        (fun principal -> core fixture principal |> Service.mapStore decorate)
                )

            capacity <- Some(host.Services.GetRequiredService<PrincipalAdmission>())
            let! _ = host.Login()
            let! credential = host.Token()

            let filter =
                { CaseListFilter.empty<string> with
                    Text = Some "CSV-"
                }

            let timeline =
                {
                    CaseTimelineRequest.Target = target
                    Filter = None
                    AfterCursor = None
                    Limit = Paging.MaximumPageSize
                }

            let reminders =
                {
                    ConsistentSnapshot = None
                    ReminderListRequest.Target = Some target
                    View = None
                    State = Some(ReminderStateSelection.State ReminderState.Pending)
                    Kind = None
                    DeadlineOutcome = None
                    Due = None
                    Assignment = None
                    Text = None
                    AfterCursor = None
                    Limit = Paging.MaximumPageSize
                    IncludeInactive = None
                }

            let people =
                {
                    PeopleHistoryRequest.TargetActorId = None
                    AfterCursor = None
                    Limit = Paging.MaximumPageSize
                }

            let export selection expected =
                task {
                    use! response =
                        host.CallResponse(
                            ExportTransport.token,
                            Codec.encode ExportTransport.request selection,
                            credential
                        )

                    let! actual = response.Content.ReadAsByteArrayAsync()
                    Expect.equal (int response.StatusCode) 200 "Complete CSV success"

                    Expect.equal
                        (nonNull response.Content.Headers.ContentType).MediaType
                        "text/csv"
                        "CSV media writer"

                    Expect.equal
                        response.Content.Headers.ContentLength
                        (Nullable(int64 actual.Length))
                        "Exact complete encoded length"

                    Expect.equal
                        (response.Content.Headers.ContentEncoding |> Seq.toList)
                        [ "identity" ]
                        "Identity encoding"

                    Expect.stringContains
                        (string response.Headers.CacheControl)
                        "no-transform"
                        "No compression/transformation"

                    Expect.stringContains
                        (string response.Headers.CacheControl)
                        "no-store"
                        "Private response"

                    Expect.equal
                        (response.Headers.GetValues("ClaimCore-Installation") |> Seq.exactlyOne)
                        (fixture.InstallationId.ToString("D"))
                        "Authoritative installation echo"

                    Expect.equal
                        ((nonNull (nonNull response.Content.Headers.ContentDisposition).FileName)
                            .Trim('"'))
                        (ExportTransport.filename selection)
                        "Fixed safe filename"

                    Expect.equal
                        actual
                        expected
                        "Matches existing authorized Wire CSV bytes across every page"

                    return Encoding.UTF8.GetString actual
                }

            let trail kind =
                task {
                    use! connection = database.OwnerSource.OpenConnectionAsync(token)

                    return!
                        DatabaseSession.rows
                            connection
                            ("SELECT export_query,export_row_count,export_filtered::text "
                             + "FROM claimcore.disclosure_trail WHERE kind=$1 AND outcome='SUCCEEDED' ORDER BY id")
                            [| box kind |]
                            token
                }

            let! cases =
                collect
                    CaseCsv.csvHeader
                    (fun cursor ->
                        task {
                            let! result =
                                Service.list
                                    service
                                    {
                                        ConsistentSnapshot = None
                                        Filter = filter
                                        Page =
                                            {
                                                AfterCursor = cursor
                                                Limit = Paging.MaximumPageSize
                                            }
                                    }
                                    token in

                            return read result
                        })
                    (fun (page: CaseSummaryPage) -> CaseCsv.csvRows page.Basis page.Items)
                    _.NextCursor

            let! caseText = export (ExportSelection.Cases filter) cases
            Expect.stringContains caseText "'=CSV" "Spreadsheet formula neutralization in case rows"

            let! events =
                collect
                    TimelineCsv.csvHeader
                    (fun cursor ->
                        task {
                            let! result =
                                Service.timelineForExport
                                    service
                                    { timeline with AfterCursor = cursor }
                                    token in

                            return read result
                        })
                    TimelineCsv.csvRows
                    _.NextCursor

            let! priorCaseReads = trail "CASE_READ"
            let! eventText = export (ExportSelection.Timeline timeline) events
            Expect.stringContains eventText "'+CSV" "Timeline formula neutralization"
            let! subsequentCaseReads = trail "CASE_READ"

            Expect.equal
                subsequentCaseReads.Length
                priorCaseReads.Length
                "Timeline export discloses once for the document"

            let! reminderBytes =
                collect
                    ReminderCsv.csvHeader
                    (fun cursor ->
                        task {
                            let! result =
                                Service.reminders
                                    service
                                    { reminders with AfterCursor = cursor }
                                    token in

                            return read result
                        })
                    (fun (page: ReminderPage) -> ReminderCsv.csvRows render page.Items)
                    _.NextCursor

            let! reminderText = export (ExportSelection.Reminders reminders) reminderBytes
            Expect.stringContains reminderText "'+CSV" "Reminder formula neutralization"

            let! peopleBytes =
                collect
                    PeopleHistoryCsv.csvHeader
                    (fun cursor ->
                        task {
                            let! result =
                                Service.peopleHistory
                                    service
                                    { people with AfterCursor = cursor }
                                    token in

                            return read result
                        })
                    (fun (page: PeopleHistoryPage) -> PeopleHistoryCsv.csvRows render page.Entries)
                    _.NextCursor

            let! peopleText = export (ExportSelection.PeopleHistory people) peopleBytes
            Expect.stringContains peopleText "'=CSV" "People history formula neutralization"

            let! empty =
                export
                    (ExportSelection.Cases
                        { filter with
                            Text = Some "no-such-csv-selection"
                        })
                    CaseCsv.csvHeader

            Expect.equal
                empty
                (Encoding.UTF8.GetString CaseCsv.csvHeader)
                "Authorized empty query is header-only"

            let! audited = trail "EXPORT"

            Expect.sequenceEqual
                (audited |> List.map (DatabaseSession.value<string> 0))
                [ "case.list"; "case.timeline"; "reminder.list"; "people.history"; "case.list" ]
                "Each complete export has exactly one ordered event"

            Expect.equal
                (audited |> List.map (DatabaseSession.value<int> 1) |> List.head)
                51
                "The case export records data rows without its header"

            let emptyEvent = List.last audited

            Expect.equal
                (DatabaseSession.value<int> 1 emptyEvent)
                0
                "An empty export records zero rows"

            let selection = DatabaseSession.value<string> 2 emptyEvent

            Expect.stringContains selection "true" "An authored filter is recorded by its presence"

            Expect.isFalse
                (selection.Contains("no-such-csv-selection"))
                "The authored filter stays private"

            let paged filter continuation =
                host.SendResponse(
                    System.Net.Http.HttpMethod.Post,
                    ExportTransport.path,
                    Some(Codec.encode ExportTransport.request (ExportSelection.Cases filter)),
                    [
                        "Origin",
                        (nonNull host.Client.BaseAddress).GetLeftPart(UriPartial.Authority)
                        "X-ClaimCore-Antiforgery", credential
                        "ClaimCore-Contract", ContractIdentity.value
                        "ClaimCore-Installation", fixture.InstallationId.ToString("D")
                        ExportTransport.pageSizeHeader, "50"
                        match continuation with
                        | Some cursor -> ExportTransport.afterHeader, cursor
                        | None -> ()
                    ]
                )

            use! firstPage = paged filter None
            let! firstBytes = firstPage.Content.ReadAsByteArrayAsync()

            let continuation =
                firstPage.Headers.GetValues ExportTransport.nextHeader |> Seq.exactlyOne

            use! lastPage = paged filter (Some continuation)
            let! lastBytes = lastPage.Content.ReadAsByteArrayAsync()

            Expect.equal
                (Array.append firstBytes lastBytes)
                cases
                "Two audited pages reproduce the bounded download"

            Expect.isFalse
                (lastPage.Headers.Contains ExportTransport.nextHeader)
                "The last page exhausts the traversal"

            use! transplanted = paged { filter with Text = Some "CSV-01" } (Some continuation)
            let! rejected = transplanted.Content.ReadAsByteArrayAsync()

            match Codec.decode Limits.MaximumResponseBytes ExportTransport.failure rejected with
            | Ok(ExportFailure.Rejected _) -> ()
            | value -> failtestf "A cursor cannot cross export selections: %A" value

            use! ownerConnection = database.OwnerSource.OpenConnectionAsync(token)

            let! _ =
                DatabaseSession.execute
                    ownerConnection
                    "ALTER TABLE claimcore.disclosure_trail RENAME TO csv_trail_failure"
                    [||]
                    token

            try
                use! unaudited =
                    host.CallResponse(
                        ExportTransport.token,
                        Codec.encode ExportTransport.request (ExportSelection.Cases filter),
                        credential
                    )

                let! reply = unaudited.Content.ReadAsByteArrayAsync()

                Expect.equal
                    (nonNull unaudited.Content.Headers.ContentType).MediaType
                    "application/json"
                    "A failed trail insert releases no CSV bytes or headers"

                Expect.equal
                    (Codec.decode Limits.MaximumResponseBytes ExportTransport.failure reply)
                    (Ok(ExportFailure.Failed CoreFault.SchemaMismatch))
                    "A complete query with a failed disclosure insert returns the store fault"
            finally
                DatabaseSession.execute
                    ownerConnection
                    "ALTER TABLE claimcore.csv_trail_failure RENAME TO disclosure_trail"
                    [||]
                    token
                |> _.GetAwaiter().GetResult()
                |> ignore

            inject <- true
            reads <- 0
            observed.Clear()

            afterFirst <-
                fun () ->
                    task {
                        for ordinal, role in
                            [ 60001, Role.CaseHandler; 60002, Role.PaymentRecorder ] do
                            let! reply =
                                grant
                                    service
                                    (id fixture ordinal)
                                    principal
                                    {
                                        Role = role
                                        Scope = GrantTarget.Installation
                                    }
                                    false

                            acceptedPeople reply
                    }

            use! revoked =
                host.CallResponse(
                    ExportTransport.token,
                    Codec.encode ExportTransport.request (ExportSelection.Cases filter),
                    credential
                )

            let! revokedBytes = revoked.Content.ReadAsByteArrayAsync()

            Expect.equal
                (nonNull revoked.Content.Headers.ContentType).MediaType
                "application/json"
                "Page-two authorization refusal has no successful partial CSV"

            match Codec.decode Limits.MaximumResponseBytes ExportTransport.failure revokedBytes with
            | Ok(ExportFailure.Rejected _) -> ()
            | value -> failtestf "Expected current-rights refusal: %A" value

            Expect.equal reads 2 "Rights rechecked on each page"

            Expect.equal
                (List.ofSeq observed)
                [ 1L; 1L ]
                "One outer lease, no nested per-page HTTP admission"

            inject <- false

            for ordinal, role in [ 60003, Role.CaseHandler; 60004, Role.PaymentRecorder ] do
                let! reply =
                    grant
                        service
                        (id fixture ordinal)
                        principal
                        {
                            Role = role
                            Scope = GrantTarget.Installation
                        }
                        true

                acceptedPeople reply

            inject <- true
            reads <- 0
            observed.Clear()

            afterFirst <-
                fun () ->
                    task {
                        use! connection = database.OwnerSource.OpenConnectionAsync()

                        let! _ =
                            DatabaseSession.execute
                                connection
                                "ALTER TABLE claimcore.cases RENAME TO csv_cases_failure"
                                [||]
                                token

                        return ()
                    }

            try
                use! failed =
                    host.CallResponse(
                        ExportTransport.token,
                        Codec.encode ExportTransport.request (ExportSelection.Cases filter),
                        credential
                    )

                let! failedBytes = failed.Content.ReadAsByteArrayAsync()

                Expect.equal
                    (nonNull failed.Content.Headers.ContentType).MediaType
                    "application/json"
                    "Late provider failure emits no successful partial CSV"

                match
                    Codec.decode Limits.MaximumResponseBytes ExportTransport.failure failedBytes
                with
                | Ok(ExportFailure.Failed CoreFault.SchemaMismatch) -> ()
                | value -> failtestf "Expected actual late provider failure: %A" value
            finally
                inject <- false
                use connection = database.OwnerSource.OpenConnection()

                DatabaseSession.execute
                    connection
                    "ALTER TABLE claimcore.csv_cases_failure RENAME TO cases"
                    [||]
                    token
                |> _.GetAwaiter().GetResult()
                |> ignore

            Expect.equal reads 2 "Second core snapshot encountered the provider failure"

            Expect.equal
                (List.ofSeq observed)
                [ 1L; 1L ]
                "Cleanup preserves the single outer read lease"

            let! steward =
                grant
                    service
                    (id fixture 60005)
                    principal
                    {
                        Role = Role.DataSteward
                        Scope = GrantTarget.Installation
                    }
                    true

            acceptedPeople steward
            inject <- true
            reads <- 0
            let! beforeErasure = trail "EXPORT"

            afterFirst <-
                fun () ->
                    task {
                        let! erased =
                            Service.executeSubmission
                                service
                                (request fixture 60006 "CSV-002" 1L "case.erase" Map.empty)
                                token

                        accepted erased |> ignore
                    }

            use! withheld =
                host.CallResponse(
                    ExportTransport.token,
                    Codec.encode ExportTransport.request (ExportSelection.Cases filter),
                    credential
                )

            let! withheldBytes = withheld.Content.ReadAsByteArrayAsync()

            match
                Codec.decode Limits.MaximumResponseBytes ExportTransport.failure withheldBytes
            with
            | Ok(ExportFailure.Rejected _) -> ()
            | value ->
                failtestf
                    "The release snapshot must refuse earlier retained bytes after erasure: %A"
                    value

            Expect.equal reads 2 "Preparation and release each consume one whole snapshot"
            let! afterErasure = trail "EXPORT"

            Expect.equal
                afterErasure.Length
                beforeErasure.Length
                "A rejected release creates no success audit"

            inject <- false

            for number, caseName, policy in
                [
                    61001, "MEMBER-A", "synthetic-equal-membership"
                    61002, "MEMBER-B", "synthetic-unselected-member"
                ] do
                let! opened =
                    Service.executeSubmission
                        service
                        (request
                            fixture
                            number
                            caseName
                            0L
                            "case.open"
                            (Map.ofList
                                [
                                    Submissions.field BusinessField.PolicyNumber,
                                    SubmissionValue.Text policy
                                ]))
                        token

                accepted opened |> ignore

            let aggregate =
                ExportSelection.CaseSummary
                    {
                        Filter =
                            { filter with
                                Text = Some "synthetic-equal-membership"
                            }
                        GroupBy = None
                    }

            let callAggregate () =
                host.CallResponse(
                    ExportTransport.token,
                    Codec.encode ExportTransport.request aggregate,
                    credential
                )

            use! saved = callAggregate ()
            let! original = saved.Content.ReadAsByteArrayAsync()

            Expect.equal
                (nonNull saved.Content.Headers.ContentType).MediaType
                "text/csv"
                "Initial authorized aggregate"

            Expect.stringContains
                (Encoding.UTF8.GetString original)
                "ALL_CASES,1"
                "The report counts one contributor"

            afterFirst <-
                fun () ->
                    task {
                        for number, caseName, policy in
                            [
                                61003, "MEMBER-A", "synthetic-unselected-member"
                                61004, "MEMBER-B", "synthetic-equal-membership"
                            ] do
                            let! changed =
                                Service.executeSubmission
                                    service
                                    (request
                                        fixture
                                        number
                                        caseName
                                        1L
                                        "case.amendRegistration"
                                        (Map.ofList
                                            [
                                                Submissions.field BusinessField.PolicyNumber,
                                                SubmissionValue.Text policy
                                            ]))
                                    token

                            accepted changed |> ignore
                    }

            inject <- true
            reads <- 0
            use! swapped = callAggregate ()
            let! swappedBytes = swapped.Content.ReadAsByteArrayAsync()

            match Codec.decode Limits.MaximumResponseBytes ExportTransport.failure swappedBytes with
            | Ok(ExportFailure.Rejected _) -> ()
            | result ->
                failtestf "Identical aggregate bytes with a new member must be refused: %A" result

            Expect.equal reads 2 "The same-cut aggregate control traverses two observations"
            inject <- false

            use! final = callAggregate ()
            let! finalBytes = final.Content.ReadAsByteArrayAsync()
            Expect.equal finalBytes original "The newly authorized aggregate bytes are identical"

            afterFirst <-
                fun () ->
                    task {
                        let command =
                            request
                                fixture
                                61006
                                "MEMBER-B"
                                2L
                                "case.amendRegistration"
                                (Map.ofList
                                    [
                                        Submissions.field BusinessField.ClaimedAmount,
                                        SubmissionValue.Text "123"
                                        Submissions.field BusinessField.ClaimedCurrency,
                                        SubmissionValue.Text "EUR"
                                    ])

                        let! changed = Service.executeSubmission service command token
                        accepted changed |> ignore
                    }

            inject <- true
            reads <- 0
            use! changed = callAggregate ()
            let! changedBytes = changed.Content.ReadAsByteArrayAsync()

            match Codec.decode Limits.MaximumResponseBytes ExportTransport.failure changedBytes with
            | Ok(ExportFailure.Rejected _) -> ()
            | result ->
                failtestf "An aggregate value changed without changing membership: %A" result

            Expect.equal reads 2 "A value change is compared at the fresh cut"

            Expect.isNull
                changed.Content.Headers.ContentDisposition
                "No CSV headers escape on refusal"

            inject <- false

            use! current = callAggregate ()
            let! currentBytes = current.Content.ReadAsByteArrayAsync()

            Expect.stringContains
                (Encoding.UTF8.GetString currentBytes)
                "ALL_CASES,1,EUR,123"
                "Fresh authorized value and unchanged count"

            Expect.equal finalBytes original "Previously delivered output stays byte-identical"
            let unknown = CaseSelector.Id(CaseFixtures.caseId (id fixture 61005))

            use! denied =
                host.CallResponse(
                    ExportTransport.token,
                    Codec.encode
                        ExportTransport.request
                        (ExportSelection.Timeline { timeline with Target = unknown }),
                    credential
                )

            let! deniedBytes = denied.Content.ReadAsByteArrayAsync()

            match Codec.decode Limits.MaximumResponseBytes ExportTransport.failure deniedBytes with
            | Ok(ExportFailure.Rejected _) -> ()
            | result ->
                failtestf
                    "A denied timeline cannot escape the candidate into a raw audit write: %A"
                    result
        finally
            database.Fixture.Dispose()
    }

[<Tests>]
let tests =
    testCaseAsync
        "real bounded CSV export host matches four multi-page formats and refuses late failures atomically"
        (async { do! qualify () |> Async.AwaitTask })
