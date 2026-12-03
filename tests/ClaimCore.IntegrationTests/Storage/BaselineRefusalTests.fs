module ClaimCore.IntegrationTests.BaselineRefusalTests

open ClaimCore.CommandLine

open ClaimCore.TestSupport

open ClaimCore.Domain
open ClaimCore.RecordFormat
open ClaimCore.Wire
open ClaimCore.Presentation
open ClaimCore.Json

open System
open System.IO
open System.Security.Cryptography
open System.Text
open System.Threading
open Expecto
open Npgsql
open ClaimCore.Application
open ClaimCore.Application.Storage
open ClaimCore.Application.Reads
open ClaimCore.Application.Execution
open ClaimCore.Application.Verification
open ClaimCore.Application

let private token = CancellationToken.None

let private dump (database: Testcontainers.PostgreSql.PostgreSqlContainer) =
    task {
        let! result =
            database.ExecAsync
                [|
                    "pg_dump"
                    "-U"
                    "postgres"
                    "--restrict-key=ClaimCoreSyntheticFixture"
                    "postgres"
                |]

        Expect.equal result.ExitCode (Nullable 0L) "Owned synthetic installation can be inspected"
        return result.Stdout |> Encoding.UTF8.GetBytes |> SHA256.HashData
    }

let private install identifier format (bytes: byte array) (source: NpgsqlDataSource) =
    task {
        use! connection = source.OpenConnectionAsync()
        use! transaction = connection.BeginTransactionAsync()

        let! _ =
            DatabaseSession.execute connection (Encoding.UTF8.GetString bytes) [||] token

        let! _ =
            DatabaseSession.execute
                connection
                "INSERT INTO claimcore.baseline_identity(identifier,script_sha256) VALUES ($1,$2)"
                [| box identifier; box (SHA256.HashData bytes) |]
                token

        let! _ =
            DatabaseSession.execute
                connection
                "INSERT INTO claimcore.installation(installation_id,business_time_zone,installation_format,wrapped_data_key) VALUES ('10000000-0000-4000-8000-000000000001', 'Etc/UTC',$1,$2)"
                [| box format; box (Array.zeroCreate<byte> 92) |]
                token

        do! transaction.CommitAsync()
    }

let private refuses action =
    task {
        let mutable refused = false

        try
            do! action ()
        with :? InvalidOperationException ->
            refused <- true

        Expect.isTrue refused "Altered baseline bytes are refused by the baseline admission"
    }

let private refusedInstallation identifier format load =
    async {
        let database = PostgresFixture.empty ()

        try
            do! database.StartAsync() |> Async.AwaitTask
            use bootstrap = NpgsqlDataSource.Create(database.GetConnectionString())
            do! PostgresFixture.createRoles bootstrap token |> Async.AwaitTask
            use source = NpgsqlDataSource.Create(PostgresFixture.ownerConnection database)
            use key = PostgresFixture.newMasterKey ()
            do! install identifier format (load ()) source |> Async.AwaitTask
            let! before = dump database |> Async.AwaitTask

            do!
                refuses (fun () ->
                    task {
                        let! _ =
                            SchemaAdministration.initialize
                                source
                                key
                                "Etc/UTC"
                                (fun _ _ _ -> System.Threading.Tasks.Task.FromResult(()))
                                token in

                        return ()
                    })
                |> Async.AwaitTask

            let settings = NpgsqlConnectionStringBuilder(database.GetConnectionString())
            settings.Username <- "claimcore_runtime"
            settings.Password <- "synthetic-only"

            let! admission =
                Runtime.openConnection settings.ConnectionString key token |> Async.AwaitTask

            match admission with
            | Error RuntimeOpenFault.SchemaMismatch -> ()
            | Error _ -> failtest "The incompatible baseline must cause a schema refusal."
            | Ok runtime ->
                runtime.Dispose()
                failtest "The altered baseline was admitted."

            let! after = dump database |> Async.AwaitTask

            Expect.equal
                after
                before
                "Schema, metadata and contents remain untouched after administration and runtime refusals"
        finally
            database.DisposeAsync().AsTask().GetAwaiter().GetResult()
    }

let private alteredBaseline () =
    let baseline =
        File.ReadAllBytes(Path.Combine(RepositoryRoot.find (), "db/baseline.sql"))

    Array.append
        baseline
        (Encoding.UTF8.GetBytes
            "\nCOMMENT ON SCHEMA claimcore IS 'Synthetic altered baseline refusal control';\n")

let private differentChecksum () =
    let baseline =
        File.ReadAllBytes(Path.Combine(RepositoryRoot.find (), "db/baseline.sql"))

    Array.append baseline (Encoding.UTF8.GetBytes "\n-- Synthetic checksum control.\n")

let private incompatibleWitness identity =
    async {
        let! database = PostgresFixture.createDurableWithOwner () |> Async.AwaitTask
        let earlier = PostgresFixture.createWitness ()

        try
            let oldSql =
                (PostgresFixture.witnessSchema ()).Replace(Baseline.identifier, identity)

            let! runtime, owner =
                PostgresFixture.setupWitnessFrom oldSql earlier token |> Async.AwaitTask

            use oldWitness = NpgsqlDataSource.Create owner

            let! primary =
                DatabaseSession.read database.OwnerSource token (fun connection ->
                    WitnessPrimary.read connection token)
                |> Async.AwaitTask

            let! before = dump earlier |> Async.AwaitTask
            let! mainBefore = dump database.Container |> Async.AwaitTask

            let! opened =
                Runtime.openWitnessedConnection
                    (PostgresFixture.runtimeConnectionString database)
                    runtime
                    database.MasterKey
                    token
                |> Async.AwaitTask

            match opened with
            | Error RuntimeOpenFault.WitnessMismatch -> ()
            | Error other -> failtestf "Expected incompatibility, got %A" other
            | Ok runtime ->
                runtime.Dispose()
                failtest "Earlier witness must not be admitted"

            let! enrollRefused =
                task {
                    try
                        let! _ =
                            WitnessEnrollment.enroll
                                database.OwnerSource
                                oldWitness
                                database.Installation.InstallationId
                                token

                        return false
                    with :? OperatorFaultException as error ->
                        return
                            error.Fault =
                                ClaimCore.Application.Contracts.OperatorFault.WitnessMismatch
                }
                |> Async.AwaitTask

            Expect.isTrue enrollRefused "Earlier witness cannot be enrolled"

            let! restoreRefused =
                task {
                    try
                        let! _ =
                            WitnessRestore.fence
                                oldWitness
                                primary.SystemId
                                database.Installation.InstallationId
                                (Guid.NewGuid())
                                token

                        return false
                    with :? OperatorFaultException as error ->
                        return
                            error.Fault =
                                ClaimCore.Application.Contracts.OperatorFault.WitnessMismatch
                }
                |> Async.AwaitTask

            Expect.isTrue restoreRefused "Earlier witness cannot supply restore evidence"

            let! after = dump earlier |> Async.AwaitTask
            let! mainAfter = dump database.Container |> Async.AwaitTask
            Expect.equal after before "Earlier witness remains byte-identical"
            Expect.equal mainAfter mainBefore "No change to the final primary"
        finally
            earlier.DisposeAsync().AsTask().GetAwaiter().GetResult()
            database.Fixture.Dispose()
    }

[<Tests>]
let tests =
    testList
        "baseline admission preserves incompatible installations"
        [
            for identity in
                [
                    "claimcore-format-12-payment-corrections"
                    "claimcore-format-13-work-digest-authorization"
                    "claimcore-format-13-typed-case-selection"
                    "claimcore-format-14-field-admission"
                ] do
                testCaseAsync
                    ($"witness identity {identity} refuses runtime enrollment and restore without mutation")
                    (incompatibleWitness identity)
            testCaseAsync
                "a synthetic baseline differing by one SQL statement is refused untouched"
                (refusedInstallation
                    Baseline.identifier
                    (int16 InstallationFormat.Current)
                    alteredBaseline)
            testCaseAsync
                "format 12 refuses without mutation"
                (refusedInstallation "claimcore-format-12-payment-corrections" 12s (fun () ->
                    File
                        .ReadAllText(Path.Combine(RepositoryRoot.find (), "db/baseline.sql"))
                        .Replace(Baseline.identifier, "claimcore-format-12-payment-corrections")
                        .Replace("installation_format = 14", "installation_format = 12")
                        .Replace("installation_format=14", "installation_format=12")
                        .Replace("p_format<>14", "p_format<>12")
                    |> Encoding.UTF8.GetBytes))
            for identity in
                [
                    "claimcore-format-13-case-identity"
                    "claimcore-format-13-work-digest-authorization"
                    "claimcore-format-13-typed-case-selection"
                ] do
                testCaseAsync
                    ($"register identity {identity} refuses without mutation")
                    (refusedInstallation identity 13s (fun () ->
                        File
                            .ReadAllText(Path.Combine(RepositoryRoot.find (), "db/baseline.sql"))
                            .Replace(Baseline.identifier, identity)
                            .Replace("installation_format = 14", "installation_format = 13")
                            .Replace("installation_format=14", "installation_format=13")
                            .Replace("p_format<>14", "p_format<>13")
                        |> Encoding.UTF8.GetBytes))
            testCaseAsync
                "the earlier attachment-preview format 14 identity refuses without mutation"
                (let earlier = "claimcore-format-14-attachment-preview-projection"

                 refusedInstallation earlier 14s (fun () ->
                     File
                         .ReadAllText(Path.Combine(RepositoryRoot.find (), "db/baseline.sql"))
                         .Replace(Baseline.identifier, earlier)
                     |> Encoding.UTF8.GetBytes))
            testCaseAsync
                "the immediately preceding format 14 identity refuses without mutation"
                (let earlier = "claimcore-format-14-field-admission"

                 refusedInstallation earlier 14s (fun () ->
                     File
                         .ReadAllText(Path.Combine(RepositoryRoot.find (), "db/baseline.sql"))
                         .Replace(Baseline.identifier, earlier)
                     |> Encoding.UTF8.GetBytes))
            testCaseAsync
                "an earlier development baseline with the same format and a different checksum refuses untouched"
                (refusedInstallation
                    Baseline.identifier
                    (int16 InstallationFormat.Current)
                    differentChecksum)
        ]
