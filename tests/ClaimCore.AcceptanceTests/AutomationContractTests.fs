module ClaimCore.AcceptanceTests.AutomationContractTests

open System
open System.IO
open System.Text
open System.Text.Json
open Expecto

let private qualify python =
    task {
        use fixture = new PublishedFixture.Fixture()
        do! fixture.Start()
        CliCalls.setup fixture
        let! token = fixture.ServiceToken()

        let descriptor =
            {|
                root = fixture.Root
                origin = fixture.Origin
                backend = fixture.Backend
                directory = fixture.Directory
                cli = fixture.Cli
                environment = fixture.Environment
                token = token
                outsider = CliCalls.interactiveEnvironment fixture "synthetic-outsider" "valid"
                editor = CliCalls.interactiveEnvironment fixture "synthetic-editor" "valid"
            |}

        let consumer =
            Path.Combine(
                fixture.Root,
                "tests",
                "ClaimCore.AcceptanceTests",
                "AutomationContract",
                "consumer.py"
            )

        let start = PublishedProcesses.start python [ "-I"; consumer ] fixture.Environment
        start.RedirectStandardInput <- true

        let result =
            PublishedProcesses.run
                240_000
                start
                (Some(JsonSerializer.SerializeToUtf8Bytes descriptor))

        let stdout = Encoding.UTF8.GetString result.StandardOutput
        let stderr = Encoding.UTF8.GetString result.StandardError

        if stdout.Length > 0 then
            Console.Write stdout

        if stderr.Length > 0 then
            Console.Error.Write stderr

        Expect.equal result.ExitCode 0 "Independent consumer completed against the published build"
        fixture.Complete()
    }

[<Tests>]
let tests =
    match Environment.GetEnvironmentVariable "CLAIMCORE_AUTOMATION_CONSUMER_PYTHON" with
    | null -> testList "independent automation contract" []
    | python ->
        testCaseAsync
            "published independent automation contract"
            (async { do! qualify python |> Async.AwaitTask })
