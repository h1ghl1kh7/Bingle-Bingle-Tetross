module Tetross.Game

// Main game state, control handling, stage progression, and game loop.

open System
open System.Diagnostics
open System.Text
open System.Threading
open Tetross.Blocks
open Tetross.Board
open Tetross.ConsoleUi
open Tetross.Domain
open Tetross.Renderer

let run () =
    Console.OutputEncoding <- Encoding.UTF8
    Console.CancelKeyPress.Add(fun _ ->
        try
            Console.CursorVisible <- true
        with _ ->
            ())

    try
        Console.CursorVisible <- false
    with _ ->
        ()

    let rng = Random()
    let directionBag = Bag(rng, allDirections)
    let kindBag = Bag(rng, allTetrominoes)
    let mutable stageIndex = 0
    let mutable stage = stages.[stageIndex]
    let mutable board = createBoard stage.BoardSize
    let mutable nextKind = kindBag.Next()
    let mutable nextDirection = directionBag.Next()
    let mutable keep: Tetromino option = None
    let mutable charges = initialDirectionSwitchCharges
    let mutable score = 0
    let mutable totalLines = 0
    let mutable stageLines = 0
    let mutable gameOver = false
    let mutable gameClear = false
    let mutable quit = false
    let mutable message = "Press any key to start."

    let takeNextBlock () =
        let block = spawnBlock stage.BoardSize nextKind nextDirection
        nextKind <- kindBag.Next()
        nextDirection <- directionBag.Next()
        block

    let isRunning () =
        not gameOver && not gameClear && not quit

    let render activeOpt renderMessage =
        renderBoard board activeOpt nextKind nextDirection keep charges score totalLines stageLines stage renderMessage

    Console.Write("\u001b[2J\u001b[H")
    render None message
    Console.ReadKey(true) |> ignore
    message <- ""

    let mutable active = takeNextBlock ()
    let clock = Stopwatch.StartNew()
    let mutable lastDrop = clock.ElapsedMilliseconds
    let mutable needsRender = true

    let spawnAfterLock () =
        active <- takeNextBlock ()

        if classifyPlacement board active <> Clear then
            gameOver <- true
            message <- "Spawn area is blocked."

    let updateCharges cleared =
        let oldMilestone = totalLines / 3
        totalLines <- totalLines + cleared
        stageLines <- stageLines + cleared
        let newMilestone = totalLines / 3
        charges <- charges + max 0 (newMilestone - oldMilestone)

    let advanceStageOrEnd () =
        if stageLines >= stage.TargetLines then
            if stageIndex = stages.Length - 1 then
                gameClear <- true
            else
                render (Some active) (sprintf "Stage %d clear!" stage.Number)

                waitForAnyKey "Press any key for the next stage."
                stageIndex <- stageIndex + 1
                stage <- stages.[stageIndex]
                board <- createBoard stage.BoardSize
                stageLines <- 0
                keep <- None
                active <- takeNextBlock ()
                lastDrop <- clock.ElapsedMilliseconds
                message <- sprintf "Stage %d start." stage.Number

    let finishLockedDrop travelDirection hardDropSteps =
        score <- score + hardDropSteps * hardDropScorePerCell
        let cleared = clearLines board travelDirection

        if cleared > 0 then
            score <- score + lineScore cleared stage.Multiplier
            updateCharges cleared
            message <- sprintf "Cleared %d line(s)." cleared
        else
            message <- ""

        let completedStage = stageLines >= stage.TargetLines

        advanceStageOrEnd ()

        if isRunning () && not completedStage then
            spawnAfterLock ()

    let lockCurrent hardDropSteps =
        let travelDirection = active.Direction

        if lockBlock board active then
            finishLockedDrop travelDirection hardDropSteps
        else
            gameOver <- true
            message <- "The block could not enter the board."

    let stepTravel isSoftDrop =
        let deltaRow, deltaCol = directionDelta active.Direction
        let moved = moveBlock deltaRow deltaCol active

        match classifyPlacement board moved with
        | Clear ->
            active <- moved
            if isSoftDrop then
                lastDrop <- clock.ElapsedMilliseconds
        | Occupied -> lockCurrent 0
        | OppositeWall ->
            gameOver <- true
            message <- "A block reached the opposite wall."
        | SideWall -> ()

    let hardDrop () =
        let mutable steps = 0
        let mutable falling = true

        while falling && isRunning () do
            let deltaRow, deltaCol = directionDelta active.Direction
            let moved = moveBlock deltaRow deltaCol active

            match classifyPlacement board moved with
            | Clear ->
                active <- moved
                steps <- steps + 1
            | Occupied ->
                falling <- false
                lockCurrent steps
            | OppositeWall ->
                falling <- false
                score <- score + steps * hardDropScorePerCell
                gameOver <- true
                message <- "Hard drop reached the opposite wall."
            | SideWall -> falling <- false

        lastDrop <- clock.ElapsedMilliseconds

    let tryMove deltaRow deltaCol =
        let moved = moveBlock deltaRow deltaCol active

        if canPlace board moved then
            active <- moved

    let tryRotate clockwise =
        let rotated =
            if clockwise then
                rotateClockwise active
            else
                rotateCounterClockwise active

        if canPlace board rotated then
            active <- rotated

    let tryKeep () =
        match keep with
        | None ->
            keep <- Some active.Kind
            active <- takeNextBlock ()
            message <- "Block kept."
        | Some keptKind ->
            keep <- Some active.Kind
            active <- spawnBlock stage.BoardSize keptKind active.Direction
            message <- "Keep released."

        if classifyPlacement board active <> Clear then
            gameOver <- true
            message <- "Keep release was blocked."

    let tryDirectionSwitch () =
        if charges <= 0 then
            message <- "No direction switch charges."
        else
            charges <- charges - 1
            let selected =
                chooseDirection board active nextKind nextDirection keep charges score totalLines stageLines stage

            match selected with
            | Some direction ->
                active <- spawnBlock stage.BoardSize active.Kind direction
                lastDrop <- clock.ElapsedMilliseconds
                message <- sprintf "Direction switched to %s." (directionArrow direction)
            | None -> message <- "Direction switch timed out."

    let handleKey (key: ConsoleKeyInfo) =
        match key.Key with
        | ConsoleKey.Q ->
            quit <- true
            message <- "Quit."
        | ConsoleKey.Z -> tryRotate false
        | ConsoleKey.Spacebar -> hardDrop ()
        | ConsoleKey.C -> tryKeep ()
        | ConsoleKey.X -> tryDirectionSwitch ()
        | ConsoleKey.W ->
            match active.Direction with
            | Left
            | Right -> tryMove -1 0
            | Up
            | Down -> tryRotate true
        | ConsoleKey.S ->
            match active.Direction with
            | Left
            | Right -> tryMove 1 0
            | Up
            | Down -> stepTravel true
        | ConsoleKey.A ->
            match active.Direction with
            | Left
            | Right -> tryRotate true
            | Up
            | Down -> tryMove 0 -1
        | ConsoleKey.D ->
            match active.Direction with
            | Left
            | Right -> stepTravel true
            | Up
            | Down -> tryMove 0 1
        | _ -> ()

    while isRunning () do
        if needsRender then
            render (Some active) message
            needsRender <- false

        while Console.KeyAvailable && isRunning () do
            handleKey (Console.ReadKey(true))
            needsRender <- true

        let now = clock.ElapsedMilliseconds

        if now - lastDrop >= int64 stage.DropMillis && isRunning () then
            stepTravel false
            lastDrop <- now
            needsRender <- true

        Thread.Sleep 16

    render (Some active) message

    if gameClear then
        printfn ""
        printfn "Game clear! Final score: %d" score
    elif gameOver then
        printfn ""
        printfn "Game over. Final score: %d" score
    else
        printfn ""
        printfn "Game ended. Final score: %d" score

    try
        Console.CursorVisible <- true
    with _ ->
        ()

    0
