module internal ClaimCore.IntegrationTests.ObservedTransactions

open System
open System.Threading
open ClaimCore.Application
open ClaimCore.Application.Storage
open ClaimCore.Application.Reads
open ClaimCore.Application.Execution
open ClaimCore.Application.Verification

/// Record the real provider instant without replacing transaction behavior or results.
type Store(inner: IStore) =
    let mutable observed: DateTimeOffset option = None
    let mutable acceptedAt = None
    let mutable calls = 0
    member _.AcceptedAt = acceptedAt |> Option.get
    member _.Calls = Volatile.Read(&calls)

    member _.ObservedAt =
        observed
        |> Option.defaultWith (fun () -> invalidOp "No transaction was observed.")

    interface IStore with
        member _.KeyAttachment attachment = inner.KeyAttachment attachment

        member _.RecordDisclosure(event, token) = inner.RecordDisclosure(event, token)

        member _.Context query =
            task {
                Interlocked.Increment(&calls) |> ignore
                let! result = inner.Context query

                match result with
                | Ok facts -> observed <- Some facts.ObservedAt
                | Error _ -> ()

                return result
            }

        member _.Read operation =
            Interlocked.Increment(&calls) |> ignore

            inner.Read
                { operation with
                    Work =
                        fun tx ->
                            observed <- Some tx.ObservedAt
                            operation.Work tx
                }

        member _.Write operation =
            Interlocked.Increment(&calls) |> ignore

            inner.Write
                { operation with
                    Work =
                        fun tx ->
                            observed <- Some tx.ObservedAt
                            acceptedAt <- Some tx.ObservedAt
                            operation.Work tx
                }
