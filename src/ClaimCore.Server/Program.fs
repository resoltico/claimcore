module ClaimCore.Server.Program

[<EntryPoint>]
let main arguments =
    match Array.toList arguments with
    | [ "serve"; "version"; "--json" ] -> Administration.Program.main [| "version"; "--json" |]
    | "serve" :: rest -> HostProgram.main (List.toArray rest)
    | [ "validate-browser-assets"; directory ] ->
        HostProgram.main [| "validate-browser-assets"; directory |]
    | [ "probe" ] ->
        use output = ClaimCore.HostSecurity.StandardSinks.output ()

        let bytes, code =
            Administration.Replies.usage
                {
                    Issue = ClaimCore.CommandLine.UsageError.MissingOperand "target"
                    Usage = [ "claimcore-server probe <target>" ]
                }

        Administration.Replies.write output (bytes, code, false)
    | "probe" :: _ -> HostProgram.main arguments
    | [ "--help" ] -> Administration.Program.main [| "help" |]
    | [ "--version" ] -> Administration.Program.main [| "version" |]
    | _ -> Administration.Program.main arguments
