namespace ClaimCore.ContractGeneration

open System
open System.Text
open System.Text.RegularExpressions
open ClaimCore.Wire
open ClaimCore.Presentation

/// Register and glossary checks validate authored catalogs before either renderer receives them.
module MessageRegisters =
    let verifyVocabulary () =
        let root = AuthoredMessages.root ()
        let start = Diagnostics.ProcessStartInfo("python3")
        start.UseShellExecute <- false
        start.WorkingDirectory <- root
        start.ArgumentList.Add(IO.Path.Combine(root, "eng", "check_vocabulary.py"))
        start.ArgumentList.Add root

        for concept in Concept.all do
            start.ArgumentList.Add "--concept"
            start.ArgumentList.Add(Concept.token concept)

        use check = Diagnostics.Process.Start start |> nonNull
        check.WaitForExit()
        check.ExitCode = 0

    let private sentences text =
        Regex.Split(text, @"[.!?؟]+")
        |> Array.map (fun text -> Regex.Replace(text.Trim().ToLowerInvariant(), @"\s+", " "))
        |> Array.filter (fun text -> text.Length >= 12)
        |> Set.ofArray

    let private technicalRecordKey (key: string) =
        key.StartsWith("ui.support.", StringComparison.Ordinal)
        || key.StartsWith("ui.recordDetails.", StringComparison.Ordinal)
        || List.contains key [ "label.revisionLabel"; "label.observedAt" ]

    let private roleMeaningKey (key: string) =
        key.StartsWith("role.", StringComparison.Ordinal)
        && key.EndsWith(".meaning", StringComparison.Ordinal)

    let private roleScopeKey (key: string) =
        key = "input.scope.label"
        || roleMeaningKey key
        || key.StartsWith("ui.grant", StringComparison.Ordinal)
        || key.StartsWith("ui.role", StringComparison.Ordinal)

    let validateCopy (authored: Map<string, (string * string) list>) =
        let english = authored["en"] |> Map.ofList
        let wire = @"YYYY|ASCII|UTF(?:-?\d+)?|\\[dDsSwW]|\[0-9"

        let accessSummaries =
            ClaimCore.Domain.Tasks.Registry.clientDeclarations
            |> List.filter (fun task -> task.Target = ClaimCore.Domain.ActSubject.People)
            |> List.map (fun task -> "task." + ClaimCore.Domain.TaskId.token task.Id + ".label")
            |> Set.ofList

        let captions =
            Map.keys TimelineEventPresentation.contracts
            |> Set.ofSeq
            |> Set.union accessSummaries
            |> Set.add PaymentsScreen.progressCaptionId

        for KeyValue(language, entries) in authored do
            let catalog = entries |> Map.ofList

            for key, text in entries do
                if
                    (key.StartsWith("change.", StringComparison.Ordinal)
                     || Set.contains key captions)
                    && (text.TrimEnd().EndsWith(".", StringComparison.Ordinal)
                        || text.TrimEnd().EndsWith("。", StringComparison.Ordinal))
                then
                    invalidOp ("Caption ends with a full stop: " + language + " " + key)

                if
                    key.EndsWith(".hint", StringComparison.Ordinal)
                    && Regex.IsMatch(text, wire, RegexOptions.IgnoreCase)
                then
                    invalidOp ("Wire-format text in GUI hint: " + language + " " + key)

            for KeyValue(key, hint) in catalog do
                if key.EndsWith(".hint", StringComparison.Ordinal) then
                    let prefix = key[.. key.Length - 6]

                    let other =
                        [ prefix + ".label"; prefix + ".rule" ]
                        |> List.choose (fun key -> Map.tryFind key catalog)

                    if
                        other
                        |> List.exists (fun text ->
                            not (Set.intersect (sentences hint) (sentences text)).IsEmpty)
                    then
                        invalidOp ("Repeated sentence on one field: " + language + " " + prefix)

        let banned =
            @"\b(observation|observed|snapshot|nonacceptance|pinned|YYYY|ASCII|UTF(?:-?\d+)?|revision|actor|principal|ledger|payload|admission|disclos\w*|withheld|canonical|scalar|authored|stewardship|installation)\b"

        for KeyValue(key, original) in english do
            let text = Regex.Replace(original, @"\{[A-Za-z][A-Za-z0-9_]*\}", "")

            let diagnostic =
                key.StartsWith("diagnostic.", StringComparison.Ordinal)
                || key.StartsWith("fault.", StringComparison.Ordinal)
                || key.StartsWith("host.", StringComparison.Ordinal)

            let gui =
                key.StartsWith("ui.", StringComparison.Ordinal)
                || key.StartsWith("timeline.event.", StringComparison.Ordinal)
                || key.StartsWith("change.", StringComparison.Ordinal)
                || key.EndsWith(".label", StringComparison.Ordinal)
                || key.EndsWith(".hint", StringComparison.Ordinal)
                || roleMeaningKey key
                || (diagnostic
                    && (key.EndsWith(".gui", StringComparison.Ordinal)
                        || not (Map.containsKey (key + ".gui") english)))

            if
                gui
                && not (technicalRecordKey key || key.EndsWith(".rule", StringComparison.Ordinal))
                && Regex.IsMatch(text, banned, RegexOptions.IgnoreCase)
            then
                invalidOp ("Implementation terminology in GUI copy: " + key)

            if
                gui
                && not (technicalRecordKey key || roleScopeKey key)
                && Regex.IsMatch(text, @"\bscope\b", RegexOptions.IgnoreCase)
            then
                invalidOp ("Scope outside role or technical details: " + key)
