namespace ClaimCore.Cli

open System
open System.Globalization
open ClaimCore.Domain
open ClaimCore.Presentation

[<NoEquality; NoComparison>]
type internal TextTableOptions = { Width: int; BoldHeader: bool }

/// Layout measures escaped graphemes and never clips a label or cell.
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

    // Keep an escaped control or a grapheme intact while finding line break opportunities.
    let private eastAsian (atom: string) =
        let point = Char.ConvertToUtf32(atom, 0)

        (point >= 0x3040 && point <= 0x30FF)
        || (point >= 0x31F0 && point <= 0x31FF)
        || (point >= 0x3400 && point <= 0x4DBF)
        || (point >= 0x4E00 && point <= 0x9FFF)
        || (point >= 0xF900 && point <= 0xFAFF)
        || (point >= 0xFF66 && point <= 0xFF9F)
        || (point >= 0x1AFF0 && point <= 0x1B16F)
        || (point >= 0x20000 && point <= 0x2FA1F)
        || (point >= 0x30000 && point <= 0x33479)

    type private WrapUnit =
        {
            Before: string
            Text: string
            Cells: int
        }

    type private Line =
        {
            Right: bool
            Units: WrapUnit list
            BreakWords: bool
        }

    let private unit before text =
        {
            Before = before
            Text = text
            Cells = width text
        }

    let private words splitLong text =
        let rec collect before word result rest =
            let flush () =
                let cells = List.sumBy atomWidth word

                match word with
                | [] -> result
                | _ when splitLong && cells > 24 ->
                    let first = List.head (List.rev word)

                    (unit before first :: result, List.tail (List.rev word))
                    ||> List.fold (fun parts atom -> unit "" atom :: parts)
                | _ -> unit before (String.Concat(List.rev word)) :: result

            match rest with
            | [] ->
                if word.IsEmpty && before <> "" then
                    List.rev (unit "" before :: result)
                else
                    List.rev (flush ())
            | atom :: tail when Seq.forall (fun character -> Char.IsWhiteSpace character) atom ->
                let whitespace = if word.IsEmpty then before + atom else atom
                collect whitespace [] (flush ()) tail
            | atom :: tail when eastAsian atom ->
                let separator = if word.IsEmpty then before else ""
                collect "" [] (unit separator atom :: flush ()) tail
            | atom :: tail -> collect before (atom :: word) result tail

        collect "" [] [] (atoms text)

    let private freeText splitLong text =
        {
            Right = false
            Units = words splitLong text
            BreakWords = true
        }

    let private atomic right text =
        {
            Right = right
            Units = [ unit "" text ]
            BreakWords = false
        }

    let private minimum line =
        line.Units |> List.map _.Cells |> List.fold max 0

    let private natural line =
        line.Units |> List.sumBy (fun part -> width part.Before + part.Cells)

    let private compactMinimum line =
        if line.BreakWords then
            line.Units
            |> List.collect (fun part -> atoms part.Text)
            |> List.map atomWidth
            |> List.fold max (min 8 (natural line))
        else
            minimum line

    let private breakWord part =
        match atoms part.Text with
        | [] -> []
        | first :: rest -> unit part.Before first :: List.map (unit "") rest

    let private wrap compact size line =
        let rec pack current cells completed =
            function
            | [] -> List.rev (current :: completed)
            | part :: rest when compact && line.BreakWords && part.Cells > size ->
                if current = "" then
                    pack current cells completed (breakWord part @ rest)
                else
                    let word = { part with Before = "" }
                    pack "" 0 (current :: completed) (breakWord word @ rest)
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

    let private renderGrid compact separator sizes lines =
        let cells =
            List.map2
                (fun size lines ->
                    lines
                    |> List.collect (fun line ->
                        wrap compact size line
                        |> List.map (fun content ->
                            let padding = String(' ', max 0 (size - width content))
                            if line.Right then padding + content else content + padding)))
                sizes
                lines

        let height = cells |> List.map List.length |> List.fold max 0

        [
            for index in 0 .. height - 1 do
                yield
                    List.map2
                        (fun size lines ->
                            List.tryItem index lines
                            |> Option.defaultWith (fun () -> String(' ', size)))
                        sizes
                        cells
                    |> String.concat separator
                    |> _.TrimEnd()
        ]

    let private chipList rendering render compact values =
        let separator = ReplyTextFormat.list rendering [ ""; "" ]
        let suffix = separator.TrimEnd()
        let space = separator.Substring(suffix.Length)

        // Keep the locale's list marks, including marks without a following space.
        let units =
            values
            |> List.mapi (fun index value ->
                let before = if index = 0 then "" else space
                let caption = render value

                let caption =
                    if index = values.Length - 1 then
                        caption
                    else
                        caption + suffix

                if compact then
                    match words false caption with
                    | [] -> []
                    | first :: rest ->
                        { first with
                            Before = before + first.Before
                        }
                        :: rest
                else
                    [ unit before caption ])
            |> List.concat

        {
            Right = false
            Units = units
            BreakWords = compact
        }

    let private valueLine rendering render compact value =
        match value with
        | PresentedValue.Party _
        | PresentedValue.Text _
        | PresentedValue.Narrative _
        | PresentedValue.Actor { DisplayName = DisplayName.Named _ } ->
            render value |> freeText (not compact)
        | PresentedValue.Actor { DisplayName = DisplayName.Erased } ->
            { freeText false (render value) with
                BreakWords = false
            }
        | PresentedValue.Absent _ -> render value |> freeText false
        | PresentedValue.State _
        | PresentedValue.Code _ when compact -> render value |> freeText false
        | PresentedValue.Codes(vocabulary, first :: rest) ->
            first :: rest
            |> List.map (fun token -> PresentedValue.Code(vocabulary, token))
            |> chipList rendering render compact
        | PresentedValue.Money _
        | PresentedValue.MoneyTotal _ -> render value |> atomic true
        | _ -> render value |> atomic false

    let private cellLines rendering render compact anchor joined =
        let chips, separate = PresentedValue.joinedCell anchor joined

        let first =
            match chips with
            | [] -> valueLine rendering render compact anchor
            | _ when compact -> chipList rendering render true chips
            | _ -> chips |> List.map render |> ReplyTextFormat.list rendering |> atomic false

        first :: List.map (valueLine rendering render compact) separate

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

        let readCell
            (joined: EntryDefinition<'row> list)
            (anchor: EntryDefinition<'row>)
            compact
            row
            =
            cellLines
                rendering
                render
                compact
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

                    Some(freeText false label, readCell members anchor, anchor.IsMoney))

        let plan compact separator =
            let widths =
                visible
                |> List.map (fun (label, read, money) ->
                    let lines = label :: List.collect (read compact) values

                    let wordWidth line =
                        if compact && line.BreakWords then
                            min 24 (minimum line)
                        else
                            minimum line

                    let words = lines |> List.map wordWidth |> List.max

                    let required =
                        if compact then
                            lines |> List.map compactMinimum |> List.max
                        else
                            words

                    let natural =
                        if money then
                            max required words
                        else
                            lines |> List.map natural |> List.max

                    required, words, natural)

            let minimums = widths |> List.map (fun (required, _, _) -> required)
            let budget = options.Width - (visible.Length - 1) * width separator

            if List.sum minimums > budget then
                None
            else
                let wordWidths = widths |> List.map (fun (_, words, _) -> words)
                let naturalWidths = widths |> List.map (fun (_, _, natural) -> natural)
                let sizes = columnWidths budget minimums wordWidths
                let sizes = columnWidths budget sizes naturalWidths
                let labels = visible |> List.map (fun (label, _, _) -> [ label ])
                let header = renderGrid compact separator sizes labels |> String.concat "\n"

                let heading =
                    if options.BoldHeader && header <> "" then
                        "\u001b[1m" + header + "\u001b[0m"
                    else
                        header

                Some(
                    sizes,
                    heading,
                    fun row ->
                        visible
                        |> List.map (fun (_, read, _) -> read compact row)
                        |> renderGrid compact separator sizes
                )

        match
            (if visible.IsEmpty then
                 Some([], "", fun _ -> [])
             else
                 plan false "  " |> Option.orElseWith (fun () -> plan true "|"))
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
