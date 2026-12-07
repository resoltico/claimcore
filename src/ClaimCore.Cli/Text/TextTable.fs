namespace ClaimCore.Cli

open System
open ClaimCore.Domain
open ClaimCore.Presentation

[<NoEquality; NoComparison>]
type internal TextTableOptions =
    {
        Width: int
        BoldHeader: bool
        IsTerminal: bool
    }

/// Layout measures escaped graphemes and never clips a label or cell.
module internal TextTable =
    let width = TerminalCells.width

    let environment () =
        let isTerminal = not Console.IsOutputRedirected

        let terminalWidth () =
            try
                if not isTerminal then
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
            BoldHeader = isTerminal && isNull (Environment.GetEnvironmentVariable "NO_COLOR")
            IsTerminal = isTerminal
        }

    type private Line =
        {
            Right: bool
            Units: TerminalLineBreak.Unit list
        }

    let private freeText mode text =
        {
            Right = false
            Units = TerminalLineBreak.units mode text
        }

    let private atomic right text =
        {
            Right = right
            Units = [ TerminalLineBreak.unit "" text ]
        }

    let private minimum line =
        line.Units |> List.map TerminalLineBreak.minimum |> List.fold max 0

    let private natural line =
        line.Units |> List.sumBy (fun part -> width part.Before + part.Cells)

    let private wrap size line =
        let rec pack current cells completed (units: TerminalLineBreak.Unit list) =
            match units with
            | [] -> List.rev (current :: completed)
            | part :: rest when part.Cells > size && not part.Fallback.IsEmpty ->
                if current = "" then
                    pack "" 0 completed (part.Fallback @ rest)
                else
                    pack "" 0 (current :: completed) units
            | part :: rest ->
                let required = cells + width part.Before + part.Cells

                if current <> "" && required > size then
                    pack part.Text part.Cells (current :: completed) rest
                else
                    let separator = if required <= size then part.Before else ""

                    pack
                        (current + separator + part.Text)
                        (cells + width separator + part.Cells)
                        completed
                        rest

        pack "" 0 [] line.Units

    let private renderGrid isTerminal separator sizes lines =
        let cells =
            List.map2
                (fun size lines ->
                    lines
                    |> List.collect (fun line ->
                        wrap size line
                        |> List.map (fun content ->
                            let padding = String(' ', max 0 (size - width content))

                            if line.Right then
                                (padding, content, "")
                            else
                                ("", content, padding))))
                sizes
                lines

        let height = cells |> List.map List.length |> List.fold max 0

        [
            for index in 0 .. height - 1 do
                let row =
                    List.map2
                        (fun size lines ->
                            List.tryItem index lines
                            |> Option.defaultWith (fun () -> "", "", String(' ', size)))
                        sizes
                        cells

                let isolate =
                    isTerminal
                    && (row
                        |> List.exists (fun (_, content, _) ->
                            TerminalUnicode.hasRightToLeft content))

                let format (before, content, after) =
                    if isolate then
                        before + "\u2068" + content + "\u2069" + after
                    else
                        before + content + after

                let text = row |> List.map format |> String.concat separator |> _.TrimEnd()
                yield if isolate then "\u200e" + text else text
        ]

    let private chipList rendering render values =
        values
        |> List.map render
        |> ReplyTextFormat.list rendering
        |> freeText TerminalLineBreak.Mode.Caption

    let private valueLine rendering render value =
        match value with
        | PresentedValue.Party _
        | PresentedValue.PartyNames _
        | PresentedValue.Actor { DisplayName = DisplayName.Named _ } ->
            render value |> freeText TerminalLineBreak.Mode.Name
        | PresentedValue.Text _
        | PresentedValue.Narrative _ -> render value |> freeText TerminalLineBreak.Mode.FreeText
        | PresentedValue.Actor { DisplayName = DisplayName.Erased }
        | PresentedValue.Absent _
        | PresentedValue.State _
        | PresentedValue.Code _ -> render value |> freeText TerminalLineBreak.Mode.Caption
        | PresentedValue.Codes(vocabulary, first :: rest) ->
            first :: rest
            |> List.map (fun token -> PresentedValue.Code(vocabulary, token))
            |> chipList rendering render
        | PresentedValue.Money _
        | PresentedValue.MoneyTotal _ -> render value |> atomic true
        | _ -> render value |> atomic false

    let private cellLines rendering render anchor joined =
        let chips, separate = PresentedValue.joinedCell anchor joined

        let first =
            match chips with
            | [] -> valueLine rendering render anchor
            | _ -> chipList rendering render chips

        first :: List.map (valueLine rendering render) separate

    let private columnWidths budget minimums naturalWidths =
        let sizes = List.toArray minimums
        let natural = List.toArray naturalWidths
        let mutable spare = budget - List.sum minimums

        // Add one cell at a time to the column currently farthest from its natural width.
        while spare > 0 do
            let index =
                sizes
                |> Array.mapi (fun index size -> index, natural[index] - size)
                |> Array.maxBy snd
                |> fst

            if sizes[index] >= natural[index] then
                spare <- 0
            else
                sizes[index] <- sizes[index] + 1
                spare <- spare - 1

        Array.toList sizes

    let planIn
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

        let readCell (joined: EntryDefinition<'row> list) (anchor: EntryDefinition<'row>) row =
            cellLines
                rendering
                render
                (anchor.Read row)
                (joined |> List.map (fun column -> column.Read row))

        let visible =
            cells
            |> List.choose (fun (label, anchor, joined) ->
                if anchor.Prominence = Prominence.Detail then
                    None
                else
                    let members =
                        joined
                        |> List.filter (fun column -> column.Prominence <> Prominence.Detail)

                    Some(
                        freeText TerminalLineBreak.Mode.Caption label,
                        readCell members anchor,
                        anchor.IsMoney
                    ))

        let minimums, naturalWidths =
            visible
            |> List.map (fun (label, read, money) ->
                let lines = label :: List.collect read values
                let required = lines |> List.map minimum |> List.max

                let preferred =
                    if money then
                        required
                    else
                        lines |> List.map natural |> List.max

                required, preferred)
            |> List.unzip

        let plan separator =
            let budget = options.Width - (visible.Length - 1) * width separator

            if List.sum minimums > budget then
                None
            else
                let sizes = columnWidths budget minimums naturalWidths
                let labels = visible |> List.map (fun (label, _, _) -> [ label ])

                let header =
                    renderGrid options.IsTerminal separator sizes labels |> String.concat "\n"

                let heading =
                    if options.BoldHeader && header <> "" then
                        if header.StartsWith '\u200e' then
                            "\u200e\u001b[1m" + header[1..] + "\u001b[0m"
                        else
                            "\u001b[1m" + header + "\u001b[0m"
                    else
                        header

                Some(
                    sizes,
                    heading,
                    fun row ->
                        visible
                        |> List.map (fun (_, read, _) -> read row)
                        |> renderGrid options.IsTerminal separator sizes
                )

        match
            (if visible.IsEmpty then
                 Some([], "", fun _ -> [])
             else
                 plan "  " |> Option.orElseWith (fun () -> plan "|"))
        with
        | Some layout -> layout
        | None ->
            let record row =
                cells
                |> List.collect (fun (label, anchor, joined) ->
                    let original = anchor.Read row

                    let chips, separate =
                        joined
                        |> List.map (fun definition -> definition.Read row)
                        |> PresentedValue.joinedCell original

                    let first =
                        if chips.IsEmpty then
                            render original
                        else
                            chips |> List.map render |> ReplyTextFormat.list rendering

                    label
                    :: (first :: List.map render separate |> List.map (fun line -> "  " + line)))

            [], "", record

    let pageIn timeZone rendering options joins definitions values =
        let sizes, heading, render =
            planIn timeZone rendering options joins definitions values

        let rows values =
            values
            |> List.mapi (fun index row ->
                if sizes.IsEmpty && index > 0 then
                    "" :: render row
                else
                    render row)
            |> List.concat

        heading, rows

    let page (rendering: RenderingContext) options definitions values =
        pageIn "UTC" rendering options Map.empty definitions values

    let header rendering options definitions =
        page rendering options definitions [] |> fst

    let rows rendering options definitions values =
        let _, render = page rendering options definitions values
        render values
