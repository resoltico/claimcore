module ClaimCore.Tests.TextTableTests

open System.IO
open System.Text
open System.Text.Json
open Expecto
open ClaimCore.Json
open ClaimCore.Wire
open ClaimCore.Domain
open ClaimCore.Presentation
open ClaimCore.Cli
open ClaimCore.TestSupport

let private column key label prominence index : EntryDefinition<PresentedValue list> =
    {
        Key = key
        LabelId = label
        Prominence = prominence
        IsMoney = key = "money"
        Read = List.item index
    }

let private options width bold =
    {
        TextTableOptions.Width = width
        BoldHeader = bold
    }

[<Tests>]
let tests =
    testList
        "typed text table layout"
        [
            testCase "long text and compound headers fit without clipping" (fun () ->
                let columns =
                    [
                        column "references" "label.externalReferences" Prominence.Primary 0
                        column "claimants" "label.claimants" Prominence.Secondary 1
                    ]

                let values =
                    [
                        [
                            PresentedValue.Identifier "POL-2026-1007"
                            PresentedValue.Text "María-José Carreño Quiñones"
                        ]
                    ]

                let header, rows =
                    TextTable.page
                        (RenderingContext.forLanguage "en")
                        (options 31 false)
                        columns
                        values

                Expect.stringContains header "Claimants" "The secondary label is retained"
                Expect.stringContains header "\ninsurer claim" "The compound label wraps"

                Expect.stringContains
                    (String.concat "\n" (rows values))
                    "Quiñones"
                    "The name survives"

                Expect.isFalse ((String.concat "\n" (rows values)).Contains '…') "No ellipsis")
            testCase "a wide table does not clip a long free-text value" (fun () ->
                let columns = [ column "name" "label.claimants" Prominence.Primary 0 ]

                Expect.equal
                    (TextTable.rows
                        (RenderingContext.forLanguage "en")
                        (options 80 false)
                        columns
                        [ [ PresentedValue.Text "María-José Carreño Quiñones" ] ])
                    [ "María-José Carreño Quiñones" ]
                    "The former 24-cell limit did not retain the name")
            testCase "case state joins share the web fixture" (fun () ->
                let columns =
                    [
                        column "state" "label.caseState" Prominence.Primary 0
                        column "action" "field.reminderAction.label" Prominence.Secondary 1
                        column "due" "field.reminderDueDate.label" Prominence.Secondary 2
                        column "attention" "label.attention" Prominence.Primary 3
                    ]

                let joins = Map.ofList [ "action", "state"; "due", "state"; "attention", "state" ]

                let fixture =
                    Path.Combine(RepositoryRoot.find (), "tests/fixtures/joined-case-rows.json")

                use document = JsonDocument.Parse(File.ReadAllText fixture)

                let rows =
                    [
                        for row in document.RootElement.EnumerateArray() do
                            [
                                for value in (row.GetProperty "values").EnumerateArray() do
                                    match
                                        Codec.decode
                                            4096
                                            PresentedValueCodecs.value
                                            (Encoding.UTF8.GetBytes(value.GetRawText()))
                                    with
                                    | Ok decoded -> decoded
                                    | Error problem ->
                                        failtestf "Invalid joined fixture: %A" problem
                            ]
                    ]

                let _, render =
                    TextTable.pageIn
                        "UTC"
                        (RenderingContext.forLanguage "en")
                        (options 100 false)
                        joins
                        columns
                        rows

                Expect.equal
                    (render rows)
                    [
                        "Undecided, No pending reminder, Unassigned"
                        "Undecided, Overdue deadline"
                        "Call claimant"
                        "24 Nov 2026"
                    ]
                    "State and attention share one line, absent joins disappear, and action and date follow")
            testCase "CJK labels can wrap between graphemes" (fun () ->
                let columns =
                    [ column "references" "label.externalReferences" Prominence.Primary 0 ]

                let header, _ =
                    TextTable.page (RenderingContext.forLanguage "ja") (options 8 false) columns []

                Expect.equal
                    (header.Replace("\n", ""))
                    "保険証券番号と保険会社の請求参照番号"
                    "The whole source label remains"

                Expect.isTrue (header.Contains '\n') "The label wraps")
            testCase "secondary identifiers remain copyable" (fun () ->
                let columns = [ column "id" "label.before" Prominence.Secondary 0 ]
                let id = "abcdefghijklmnopqrstuvwxyz0123456789"
                let values = [ [ PresentedValue.Identifier id ] ]

                let header, rows =
                    TextTable.page
                        (RenderingContext.forLanguage "en")
                        (options 24 false)
                        columns
                        values

                Expect.equal header "" "A secondary identifier also sets the minimum width"

                Expect.equal
                    (rows values)
                    [ "Before"; "  " + id ]
                    "The complete ID appears below its label")
            testCase "records separate rows even when rendered as a batch" (fun () ->
                let columns = [ column "one" "label.before" Prominence.Primary 0 ]
                let values = [ [ PresentedValue.Text "ONE" ]; [ PresentedValue.Text "TWO" ] ]

                Expect.equal
                    (TextTable.rows
                        (RenderingContext.forLanguage "en")
                        (options 1 false)
                        columns
                        values)
                    [ "Before"; "  ONE"; ""; "Before"; "  TWO" ]
                    "Each record has an indented value and is separated by a blank line")
            testCase "table hides details and records retain every field" (fun () ->
                let columns =
                    [
                        column "primary" "label.action" Prominence.Primary 0
                        column "detail" "label.before" Prominence.Detail 1
                        column "secondary" "label.after" Prominence.Secondary 2
                    ]

                let values =
                    [
                        [
                            PresentedValue.Text "PRIMARY"
                            PresentedValue.Text "DETAIL"
                            PresentedValue.Text "SECOND"
                        ]
                    ]

                Expect.equal
                    (TextTable.rows
                        (RenderingContext.forLanguage "en")
                        (options 20 false)
                        columns
                        values)
                    [ "PRIMARY  SECOND" ]
                    "Detail goes first while Secondary still fits"

                Expect.equal
                    (TextTable.rows
                        (RenderingContext.forLanguage "en")
                        (options 12 false)
                        columns
                        values)
                    [ "Action"; "  PRIMARY"; "Before"; "  DETAIL"; "After"; "  SECOND" ]
                    "Records preserve Primary, Detail and Secondary values")
            testCase "all equally prominent columns survive a narrow terminal" (fun () ->
                let columns =
                    [
                        column "primary" "label.action" Prominence.Primary 0
                        column "first" "label.before" Prominence.Secondary 1
                        column "last" "label.after" Prominence.Secondary 2
                    ]

                let rows =
                    TextTable.rows
                        (RenderingContext.forLanguage "en")
                        (options 20 false)
                        columns
                        [
                            [
                                PresentedValue.Text "PRIMARY"
                                PresentedValue.Text "FIRST"
                                PresentedValue.Text "LAST"
                            ]
                        ]

                Expect.equal
                    rows
                    [ "Action"; "  PRIMARY"; "Before"; "  FIRST"; "After"; "  LAST" ]
                    "Records preserve both secondary values in declaration order")
            testCase "money is aligned by typed value rather than string shape" (fun () ->
                let columns = [ column "money" "field.claimedAmount.label" Prominence.Primary 0 ]

                let rows =
                    TextTable.rows
                        (RenderingContext.forLanguage "en")
                        (options 50 false)
                        columns
                        [
                            [ PresentedValue.money (DomainInputs.money "1" "EUR") ]
                            [ PresentedValue.money (DomainInputs.money "1000" "EUR") ]
                        ]

                Expect.equal
                    rows
                    [ "    1.00 EUR"; "1,000.00 EUR" ]
                    "A money cell aligns to the width of its visible column"

                Expect.equal
                    (TextTable.rows
                        (RenderingContext.forLanguage "en")
                        (options 50 false)
                        columns
                        [ [ PresentedValue.Text "1.00 EUR" ] ])
                    [ "1.00"; "EUR" ]
                    "Text still wraps at whitespace in a column marked for money")
            testCase "monetary precision is never truncated when a table cannot fit" (fun () ->
                let columns = [ column "money" "field.claimedAmount.label" Prominence.Primary 0 ]

                let value = PresentedValue.money (DomainInputs.money "999999999999999999.99" "EUR")

                let output =
                    TextTable.rows
                        (RenderingContext.forLanguage "en")
                        (options 5 false)
                        columns
                        [ [ value ] ]

                Expect.equal
                    output
                    [ "Claimed amount"; "  999,999,999,999,999,999.99 EUR" ]
                    "Narrow cards preserve every monetary digit for terminal wrapping"

                let wide =
                    TextTable.rows
                        (RenderingContext.forLanguage "en")
                        (options 50 false)
                        columns
                        [ [ value ] ]

                Expect.equal
                    wide
                    [ "999,999,999,999,999,999.99 EUR" ]
                    "The column reserves the actual width of the complete amount")
            testCase
                "redirected Arabic payment identities stay complete at 32 and 100 columns"
                (fun () ->
                    let paymentId = "01a1dffe-778b-7000-8000-000000000003"

                    let columns =
                        [
                            column "payment" "field.paymentId.label" Prominence.Primary 0
                            column "money" "field.paidAmount.label" Prominence.Primary 1
                        ]

                    let values =
                        [
                            [
                                PresentedValue.Identifier paymentId
                                PresentedValue.money (DomainInputs.money "25" "EUR")
                            ]
                        ]

                    for width in [ 32; 100 ] do
                        let heading, rows =
                            TextTable.page
                                (RenderingContext.forLanguage "ar")
                                (options width false)
                                columns
                                values

                        let text = String.concat "\n" (heading :: rows values)

                        Expect.stringContains
                            text
                            paymentId
                            "The former payment ID is copyable in full"

                        Expect.stringContains text "EUR" "The money unit survives"

                        Expect.isFalse
                            (text.Contains(char 27))
                            "Redirected text has no ANSI escape")
            testCase "joined values share their anchor in tables and records" (fun () ->
                let columns =
                    [
                        column "anchor" "label.before" Prominence.Primary 0
                        column "joined" "label.action" Prominence.Secondary 1
                        column "next" "label.after" Prominence.Secondary 2
                    ]

                let joins = Map.ofList [ "joined", "anchor" ]

                let values =
                    [
                        [
                            PresentedValue.Text "FIRST"
                            PresentedValue.Text "JOINED"
                            PresentedValue.Text "LAST"
                        ]
                    ]

                let header, table =
                    TextTable.pageIn
                        "UTC"
                        (RenderingContext.forLanguage "en")
                        (options 40 false)
                        joins
                        columns
                        values

                Expect.equal header "Before  After" "Only visible anchor labels become headers"

                Expect.equal
                    (table values)
                    [ "FIRST   LAST"; "JOINED" ]
                    "The joined value occupies the anchor's next line"

                let header, records =
                    TextTable.pageIn
                        "UTC"
                        (RenderingContext.forLanguage "en")
                        (options 8 false)
                        joins
                        columns
                        values

                Expect.equal header "" "A narrow layout has no truncated table header"

                Expect.equal
                    (records values)
                    [ "Before"; "  FIRST"; "  JOINED"; "After"; "  LAST" ]
                    "The record supplies one label for both joined values")
            testCase "header styling is an explicit boundary policy" (fun () ->
                let columns = [ column "action" "label.action" Prominence.Primary 0 ]

                Expect.equal
                    (TextTable.header
                        (RenderingContext.forLanguage "en")
                        (options 30 false)
                        columns)
                    "Action"
                    "Redirected and NO_COLOR output has no ANSI style"

                Expect.equal
                    (TextTable.header (RenderingContext.forLanguage "en") (options 30 true) columns)
                    "\u001b[1mAction\u001b[0m"
                    "Only the permitted header receives trusted ANSI")
            testCase "narrow layouts retain every primary field as a labelled card" (fun () ->
                let columns =
                    [
                        column "one" "label.before" Prominence.Primary 0
                        column "two" "label.after" Prominence.Primary 1
                    ]

                let output =
                    TextTable.rows
                        (RenderingContext.forLanguage "en")
                        (options 5 false)
                        columns
                        [ [ PresentedValue.Text "ONE"; PresentedValue.Text "TWO" ] ]

                Expect.equal
                    output
                    [ "Before"; "  ONE"; "After"; "  TWO" ]
                    "Primary values survive the card fallback"

                Expect.isFalse
                    (output |> List.exists (fun line -> line.Contains '…'))
                    "The record layout preserves complete labels and values")
        ]


[<Tests>]
let terminalCells =
    testList
        "terminal cell width"
        [
            testCase
                "CJK emoji and combining clusters use independently known cell counts"
                (fun () ->
                    for text, expected in
                        [
                            "山田太郎🚗", 10
                            "山", 2
                            "🚗", 2
                            "👩‍👩‍👦", 2
                            "👍🏽", 2
                            "🇱🇻", 2
                            "1️⃣", 2
                            "ā", 1
                            "عادل", 4
                        ] do
                        Expect.equal
                            (TextTable.width text)
                            expected
                            "Cell counts are literal expectations, not self-measurement")
            testCase "wrapping keeps wide clusters and escaped controls atomic" (fun () ->
                let columns = [ column "name" "label.before" Prominence.Primary 0 ]
                let prefix = String.replicate 8 "山"
                let sample = prefix + "👩‍👩‍👦 āabcdefghijklmnop" + string (char 27) + "xyz\\Q"

                let rows =
                    TextTable.rows
                        (RenderingContext.forLanguage "en")
                        (options 10 false)
                        columns
                        [ [ PresentedValue.Text sample ] ]

                Expect.equal
                    rows
                    [
                        "山山山山山"
                        "山山山👩‍👩‍👦 ā"
                        "abcdefghij"
                        "klmnop"
                        "\\u{001B}xy"
                        "z\\\\Q"
                        "[Contains"
                        "U+200D,"
                        "U+1B]"
                    ]
                    "The CJK graphemes, family emoji, accent, control escape and doubled backslash stay whole")
            testCase
                "mixed wide and narrow names align the next column in every language"
                (fun () ->
                    let columns =
                        [
                            column "name" "label.before" Prominence.Primary 0
                            column "next" "label.after" Prominence.Primary 1
                        ]

                    let rows =
                        [
                            [ PresentedValue.Text "山田太郎🚗"; PresentedValue.Text "END" ]
                            [ PresentedValue.Text "Ann"; PresentedValue.Text "END" ]
                        ]

                    for language in [ "en"; "lv"; "ar" ] do
                        Expect.equal
                            (TextTable.rows
                                (RenderingContext.forLanguage language)
                                (options 100 false)
                                columns
                                rows)
                            [ "山田太郎🚗  END"; "Ann         END" ]
                            "Literal rows place END at terminal cell thirteen for both names")
            testCase
                "East Asian dates stay Gregorian and exact money retains all decimals"
                (fun () ->
                    for language, expected in
                        [
                            "ko", "2026. 11. 6."
                            "ja", "2026/11/06"
                            "zh-Hans", "2026年11月6日"
                            "zh-Hant", "2026年11月6日"
                        ] do
                        Expect.equal
                            (ReplyTextFormat.calendarDate
                                (RenderingContext.forLanguage language)
                                (System.DateOnly(2026, 11, 6)))
                            expected
                            "Culture-appropriate Gregorian order"

                        Expect.equal
                            (ReplyTextFormat.money
                                (RenderingContext.forLanguage language)
                                (DomainInputs.money "12345.67" "EUR"))
                            "12,345.67 EUR"
                            "Canonical fractional text is exact"

                    for language in [ "de"; "es" ] do
                        Expect.equal
                            (ReplyTextFormat.money
                                (RenderingContext.forLanguage language)
                                (DomainInputs.money "12345.67" "EUR"))
                            "12.345,67 EUR"
                            "Grouping does not change the amount"

                    Expect.equal (TextTable.width "담당자") 6 "Hangul occupies two cells per syllable")
        ]
