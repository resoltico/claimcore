namespace ClaimCore.Cli

open System
open System.Globalization
open ClaimCore.Domain
open ClaimCore.Presentation

[<NoEquality; NoComparison>]
type internal TextTableOptions = { Width: int; BoldHeader: bool }

/// Layout consumes semantic prominence and value kinds; escaping happens before atomic truncation.
module internal TextTable =
    let private atoms (text: string) =
        let rec collect index values =
            if index >= text.Length then
                List.rev values
            else
                let size =
                    if text[index] = '\\' && index + 1 < text.Length && text[index + 1] = '\\' then
                        2
                    elif
                        text[index] = '\\'
                        && text.Substring(index).StartsWith("\\u{", StringComparison.Ordinal)
                    then
                        let finish = text.IndexOf('}', index + 3)
                        if finish >= 0 then finish - index + 1 else 1
                    else
                        StringInfo.GetNextTextElement(text, index).Length

                let atom = text.Substring(index, size)
                collect (index + size) (atom :: values)

        collect 0 []

    let private atomWidth (atom: string) =
        if atom.StartsWith("\\", StringComparison.Ordinal) then
            atom.Length
        else
            let cells = Wcwidth.UnicodeCalculator.GetWidth(atom)

            if cells < 0 then
                invalidOp "Terminal data must be escaped before table layout."

            cells

    let width text = atoms text |> List.sumBy atomWidth

    let truncate maximum text =
        if width text <= maximum then
            text
        elif maximum <= 0 then
            ""
        else
            let rec retain budget =
                function
                | atom :: rest when atomWidth atom <= budget ->
                    atom :: retain (budget - atomWidth atom) rest
                | _ -> []

            String.concat "" (retain (maximum - 1) (atoms text)) + "…"

    let environment () =
        let terminalWidth () =
            try
                if Console.IsOutputRedirected then
                    100
                else
                    let width = Console.WindowWidth
                    if width > 0 then width else 100
            with :? IO.IOException ->
                100

        let width =
            match Int32.TryParse(Environment.GetEnvironmentVariable "COLUMNS") with
            | true, value when value > 0 -> min 4096 value
            | _ -> terminalWidth ()

        {
            Width = width
            BoldHeader =
                not Console.IsOutputRedirected
                && isNull (Environment.GetEnvironmentVariable "NO_COLOR")
        }

    let private moneyWidth =
        Money.MaximumIntegerDigits
        + (Money.MaximumIntegerDigits - 1) / 3
        + 1
        + Money.MaximumFractionalDigits
        + 1
        + Money.CurrencyCharacters

    let private padded right size text =
        let value = truncate size text
        let padding = String(' ', max 0 (size - width value))
        if right then padding + value else value + padding

    let private isMoney =
        function
        | PresentedValue.Money _
        | PresentedValue.MoneyTotal _ -> true
        | _ -> false

    let private minimumWidth render primary (definition: EntryDefinition<'row>) values =
        let required value =
            let cells = render value |> width

            match value with
            | PresentedValue.Identifier _ when primary -> cells
            | PresentedValue.Reference _
            | PresentedValue.Date _
            | PresentedValue.DateWithCode _
            | PresentedValue.Instant _
            | PresentedValue.Count _
            | PresentedValue.Code _
            | PresentedValue.Codes _
            | PresentedValue.Message _
            | PresentedValue.State _
            | PresentedValue.Money _
            | PresentedValue.MoneyTotal _ -> cells
            | _ -> min 24 cells

        let baseline = if definition.IsMoney then moneyWidth else 4
        values |> List.map (definition.Read >> required) |> List.fold max baseline

    let private renderTableRow render columns row =
        let cells =
            columns
            |> List.map (fun (_, members, size) ->
                let lines =
                    members
                    |> List.map (fun definition ->
                        let value = definition.Read row
                        padded (isMoney value) size (render value))

                size, lines)

        let height = cells |> List.map (snd >> List.length) |> List.fold max 0

        [
            for index in 0 .. height - 1 do
                yield
                    cells
                    |> List.map (fun (size, lines) ->
                        List.tryItem index lines
                        |> Option.defaultWith (fun () -> String(' ', size)))
                    |> String.concat "  "
                    |> _.TrimEnd()
        ]

    let pageIn
        timeZone
        (rendering: RenderingContext)
        options
        joins
        (definitions: EntryDefinition<'row> list)
        values
        =
        let render = TextDescriptorValue.cellIn timeZone rendering

        let cells =
            definitions
            |> List.choose (fun definition ->
                if Map.containsKey definition.Key joins then
                    None
                else
                    let joined =
                        definitions
                        |> List.filter (fun memberColumn ->
                            Map.tryFind memberColumn.Key joins = Some definition.Key)

                    Some(ReplyTextFormat.label rendering definition.LabelId, definition, joined))

        let columns =
            cells
            |> List.choose (fun (label, anchor, joined) ->
                if anchor.Prominence = Prominence.Detail then
                    None
                else
                    let members =
                        anchor
                        :: List.filter
                            (fun memberColumn -> memberColumn.Prominence <> Prominence.Detail)
                            joined

                    let primary = anchor.Prominence = Prominence.Primary

                    let minimum =
                        members
                        |> List.map (fun definition ->
                            minimumWidth render primary definition values)
                        |> List.fold max (width label)

                    Some(label, members, minimum))

        let fits columns =
            let spaces = max 0 (List.length columns - 1) * 2
            spaces + (columns |> List.sumBy (fun (_, _, size) -> size)) <= options.Width

        if fits columns then
            let desired =
                columns |> List.map (fun (label, members, size) -> label, members, max 8 size)

            let plan = if fits desired then desired else columns

            let header =
                plan
                |> List.map (fun (label, _, size) -> padded false size label)
                |> String.concat "  "
                |> _.TrimEnd()

            let heading =
                if options.BoldHeader && header <> "" then
                    "\u001b[1m" + header + "\u001b[0m"
                else
                    header

            heading, List.collect (renderTableRow render plan)
        else
            let records row =
                cells
                |> List.collect (fun (label, anchor, joined) ->
                    label
                    :: ((anchor :: joined)
                        |> List.map (fun definition -> render (definition.Read row))))

            "", List.collect records

    let page (rendering: RenderingContext) options definitions values =
        pageIn "UTC" rendering options Map.empty definitions values

    let header rendering options definitions =
        page rendering options definitions [] |> fst

    let rows rendering options definitions values =
        let _, render = page rendering options definitions values
        render values
