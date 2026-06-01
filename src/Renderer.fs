module Tetross.Renderer

// ANSI console rendering for the board, status text, and colored tetrominoes.

open System
open Tetross.Blocks
open Tetross.Board
open Tetross.Domain

let private colorCode kind =
    match kind with
    | I -> "\u001b[36m"
    | O -> "\u001b[33m"
    | T -> "\u001b[35m"
    | S -> "\u001b[32m"
    | Z -> "\u001b[31m"
    | J -> "\u001b[34m"
    | L -> "\u001b[38;5;208m"

let private resetColor = "\u001b[0m"
let private dimColor = "\u001b[90m"
let private activeStyle = "\u001b[1m"
let private blockCell = "□ "
let private crossCell = "■ "
let private emptyCellText = "  "
let private boardGuideCell = dimColor + "· " + resetColor
let private horizontalBorderCell = "──"
let private clearLine = "\u001b[2K"

let private consoleDimension fallback reader =
    try
        let value = reader ()

        if value > 0 then value else fallback
    with _ ->
        fallback

let private cellText cell activeKind =
    match activeKind, cell with
    | Some kind, _ -> activeStyle + colorCode kind + blockCell + resetColor
    | None, Fixed kind -> colorCode kind + blockCell + resetColor
    | None, Cross -> dimColor + crossCell + resetColor
    | None, Empty -> boardGuideCell

let private outsideCellText activeKind =
    match activeKind with
    | Some kind -> activeStyle + colorCode kind + blockCell + resetColor
    | None -> emptyCellText

let private visibleInCross size (row, col) =
    let inBoardRows = row >= 0 && row < size
    let inBoardCols = col >= 0 && col < size
    let inViewportRows = row >= -spawnViewport && row < size + spawnViewport
    let inViewportCols = col >= -spawnViewport && col < size + spawnViewport

    inViewportRows && inViewportCols && (inBoardRows || inBoardCols)

let private previewLines kindOpt =
    match kindOpt with
    | None -> [ ""; ""; ""; "" ]
    | Some kind ->
        let cells = shapeOf kind |> Set.ofList

        [ for row in 0 .. 3 do
              [ for col in 0 .. 3 do
                    if Set.contains (row, col) cells then
                        colorCode kind + blockCell + resetColor
                    else
                        emptyCellText ]
              |> String.concat "" ]

let renderBoard
    (board: Cell[,])
    (active: ActiveBlock option)
    (nextKind: Tetromino)
    (nextDirection: Direction)
    (keep: Tetromino option)
    (charges: int)
    (score: int)
    (totalLines: int)
    (stageLines: int)
    (stage: Stage)
    (message: string)
    =
    let size = Array2D.length1 board
    let activeCells =
        active
        |> Option.map (fun block -> absoluteCells block |> List.filter (visibleInCross size) |> Set.ofList)
        |> Option.defaultValue Set.empty

    let renderCell row col =
        let activeKind =
            active
            |> Option.bind (fun block ->
                if Set.contains (row, col) activeCells then
                    Some block.Kind
                else
                    None)

        if inside size (row, col) then
            cellText board.[row, col] activeKind
        else
            outsideCellText activeKind

    let renderCells row firstCol lastCol =
        for col in firstCol .. lastCol do
            printf "%s" (renderCell row col)

    let lane = spawnViewport
    let topIndent = String.replicate (1 + lane * 2) " "
    let centerWidth = String.replicate size horizontalBorderCell
    let centerGap = String.replicate size emptyCellText
    let sideArmWidth = String.replicate (lane * 2) "─"
    let verticalTopBorder = topIndent + "┌" + centerWidth + "┐"
    let verticalBottomBorder = topIndent + "└" + centerWidth + "┘"
    let topArmBorder = "┌" + sideArmWidth + "┘" + centerGap + "└" + sideArmWidth + "┐"
    let bottomArmBorder = "└" + sideArmWidth + "┐" + centerGap + "┌" + sideArmWidth + "┘"
    let boardWidth = (lane * 4) + (size * 2) + 4
    let boardHeight = size + (lane * 2) + 4
    let titleText = "Bingle Bingle Tetross"
    let statusText =
        sprintf
            "Stage %d  Score %d  Lines %d  Stage lines %d/%d  Charges %d"
            stage.Number
            score
            totalLines
            stageLines
            stage.TargetLines
            charges
    let currentDirectionText =
        match active with
        | Some block -> directionArrow block.Direction
        | None -> "-"

    let nextKeepText =
        sprintf
            "Current: %s  Next: %s        Keep: %s"
            currentDirectionText
            (directionArrow nextDirection)
            (match keep with | Some _ -> "" | None -> "(empty)")
    let controlsText = "Controls: Z ccw | Space hard drop | C keep | X direction switch | Q quit"
    let incomingText =
        match active with
        | None -> "Incoming: waiting"
        | Some block ->
            match block.Direction with
            | Right -> "Incoming →: W/S move, D soft drop, A rotate cw"
            | Left -> "Incoming ←: W/S move, D soft drop, A rotate cw"
            | Down -> "Incoming ↓: A/D move, S soft drop, W rotate cw"
            | Up -> "Incoming ↑: A/D move, S soft drop, W rotate cw"
    let messageHeight =
        if String.IsNullOrWhiteSpace message then 0 else 2
    let contentWidth =
        [ boardWidth
          titleText.Length
          statusText.Length
          nextKeepText.Length
          controlsText.Length
          incomingText.Length
          if String.IsNullOrWhiteSpace message then 0 else message.Length ]
        |> List.max
    let contentHeight = boardHeight + 11 + messageHeight
    let windowWidth = consoleDimension contentWidth (fun () -> Console.WindowWidth)
    let windowHeight = consoleDimension contentHeight (fun () -> Console.WindowHeight)
    let screenIndent = String.replicate (max 0 ((windowWidth - contentWidth) / 2)) " "
    let topPadding = max 0 ((windowHeight - contentHeight) / 2)

    let printLine text =
        printfn "%s%s%s" clearLine screenIndent text

    let printBlankLine () =
        printfn "%s" clearLine

    Console.Write("\u001b[H")

    for _ in 1 .. topPadding do
        printBlankLine ()

    printLine titleText
    printfn "%s%s%s" clearLine screenIndent statusText
    printfn "%s%s%s" clearLine screenIndent nextKeepText

    let nextPreview = previewLines (Some nextKind)
    let keepPreview = previewLines keep

    List.zip nextPreview keepPreview
    |> List.iter (fun (nextLine, keepLine) ->
        printfn "%s%s  %s      %s" clearLine screenIndent nextLine keepLine)

    printBlankLine ()

    printLine verticalTopBorder

    for row in -lane .. -1 do
        printf "%s%s%s│" clearLine screenIndent topIndent
        renderCells row 0 (size - 1)
        printfn "│"

    printLine topArmBorder

    for row in 0 .. size - 1 do
        printf "%s%s│" clearLine screenIndent
        renderCells row -lane -1
        printf " "
        renderCells row 0 (size - 1)
        printf " "
        renderCells row size (size + lane - 1)
        printfn "│"

    printLine bottomArmBorder

    for row in size .. size + lane - 1 do
        printf "%s%s%s│" clearLine screenIndent topIndent
        renderCells row 0 (size - 1)
        printfn "│"

    printLine verticalBottomBorder
    printBlankLine ()
    printLine controlsText
    printLine incomingText

    if not (String.IsNullOrWhiteSpace message) then
        printBlankLine ()
        printLine message

    Console.Write("\u001b[J")
