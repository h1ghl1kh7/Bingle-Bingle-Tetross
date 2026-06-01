module Tetross.ConsoleUi

// Console input helpers used by timed prompts and simple blocking waits.

open System
open System.Diagnostics
open System.Threading
open Tetross.Domain
open Tetross.Renderer

let flushInput () =
    while Console.KeyAvailable do
        Console.ReadKey(true) |> ignore

let waitForAnyKey text =
    flushInput ()
    printfn ""
    printfn "%s" text
    Console.ReadKey(true) |> ignore

let chooseDirection
    (board: Cell[,])
    active
    nextKind
    nextDirection
    keep
    charges
    score
    totalLines
    stageLines
    (stage: Stage)
    =
    let watch = Stopwatch.StartNew()
    let mutable choice: Direction option = None

    while choice.IsNone && watch.ElapsedMilliseconds < int64 stage.DecisionMillis do
        let remaining =
            max 0.0 ((float stage.DecisionMillis - float watch.ElapsedMilliseconds) / 1000.0)

        renderBoard
            board
            (Some active)
            nextKind
            nextDirection
            keep
            charges
            score
            totalLines
            stageLines
            stage
            (sprintf "Direction switch: choose W=↑, S=↓, A=←, D=→ (%.1fs)" remaining)

        if Console.KeyAvailable then
            let key = Console.ReadKey(true).Key

            choice <-
                match key with
                | ConsoleKey.W
                | ConsoleKey.UpArrow -> Some Up
                | ConsoleKey.S
                | ConsoleKey.DownArrow -> Some Down
                | ConsoleKey.A
                | ConsoleKey.LeftArrow -> Some Left
                | ConsoleKey.D
                | ConsoleKey.RightArrow -> Some Right
                | _ -> None

        Thread.Sleep 40

    choice
