namespace ClaimCore.Cli

open System
open System.Globalization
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

    type private Line = { Right: bool; Units: WrapUnit list }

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
        }

    let private atomic right text =
        {
            Right = right
            Units = [ unit "" text ]
        }

    let private minimum line =
        line.Units |> List.map _.Cells |> List.fold max 0

    let private natural line =
        line.Units |> List.sumBy (fun part -> width part.Before + part.Cells)

    let private wrap size line =
        let rec pack current cells completed =
            function
            | [] -> List.rev (current :: completed)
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

    let private renderGrid sizes lines =
        let cells =
            List.map2
                (fun size lines ->
                    lines
                    |> List.collect (fun line ->
                        wrap size line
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
                    |> String.concat "  "
                    |> _.TrimEnd()
        ]

    let private valueLine rendering render value =
        match value with
        | PresentedValue.Party _
        | PresentedValue.Text _
        | PresentedValue.Narrative _
        | PresentedValue.Actor _ -> render value |> freeText true
        | PresentedValue.Absent _ -> render value |> freeText false
        | PresentedValue.Codes(vocabulary, first :: rest) ->
            // Codes are indivisible. A standalone list can wrap at its existing separators.
            let parts =
                first :: rest
                |> List.map (fun token -> render (PresentedValue.Code(vocabulary, token)))

            let separator = ReplyTextFormat.list rendering [ ""; "" ]
            let suffix = separator.TrimEnd()
            let space = separator.Substring(suffix.Length)

            let units =
                parts
                |> List.mapi (fun index part ->
                    let before = if index = 0 then "" else space
                    let text = if index = parts.Length - 1 then part else part + suffix
                    unit before text)

            { Right = false; Units = units }
        | PresentedValue.Money _
        | PresentedValue.MoneyTotal _ -> render value |> atomic true
        | _ -> render value |> atomic false

    let private cellLines rendering render anchor joined =
        let chips, separate = PresentedValue.joinedCell anchor joined

        let first =
            match chips with
            | [] -> valueLine rendering render anchor
            | _ -> chips |> List.map render |> ReplyTextFormat.list rendering |> atomic false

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

                    Some(freeText false label, readCell members anchor, anchor.IsMoney))

        let minimums, naturalWidths =
            visible
            |> List.map (fun (label, read, money) ->
                let lines = label :: List.collect read values
                let required = lines |> List.map minimum |> List.max

                let desired =
                    if money then
                        required
                    else
                        lines |> List.map natural |> List.max

                required, desired)
            |> List.unzip

        let budget = options.Width - max 0 (visible.Length - 1) * 2

        if visible.IsEmpty then
            [], "", fun _ -> []
        elif List.sum minimums <= budget then
            let sizes = columnWidths budget minimums naturalWidths
            let labels = visible |> List.map (fun (label, _, _) -> [ label ])
            let header = renderGrid sizes labels |> String.concat "\n"

            let heading =
                if options.BoldHeader && header <> "" then
                    "\u001b[1m" + header + "\u001b[0m"
                else
                    header

            sizes,
            heading,
            fun row -> visible |> List.map (fun (_, read, _) -> read row) |> renderGrid sizes
        else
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
