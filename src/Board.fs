module Tetross.Board

// Board state operations: collision, locking, cross placement, and line clears.

open Tetross.Blocks
open Tetross.Domain

let inside size (row, col) =
    row >= 0 && row < size && col >= 0 && col < size

let filled cell =
    match cell with
    | Empty -> false
    | Cross
    | Fixed _ -> true

let classifyPlacement (board: Cell[,]) block =
    let size = Array2D.length1 board
    let mutable hasOccupied = false
    let mutable hasOppositeWall = false
    let mutable hasSideWall = false

    for row, col in absoluteCells block do
        let sideOut =
            match block.Direction with
            | Up
            | Down -> col < 0 || col >= size
            | Left
            | Right -> row < 0 || row >= size

        let oppositeOut =
            match block.Direction with
            | Up -> row < 0
            | Down -> row >= size
            | Left -> col < 0
            | Right -> col >= size

        if sideOut then
            hasSideWall <- true

        if oppositeOut then
            hasOppositeWall <- true

        if inside size (row, col) && filled board.[row, col] then
            hasOccupied <- true

    if hasOccupied then Occupied
    elif hasOppositeWall then OppositeWall
    elif hasSideWall then SideWall
    else Clear

let canPlace board block =
    classifyPlacement board block = Clear

let createBoard size =
    let board = Array2D.create size size Empty
    let center = size / 2

    [ for offset in -2 .. 2 do
          yield (center, center + offset)
          yield (center + offset, center) ]
    |> List.distinct
    |> List.iter (fun pos ->
        if inside size pos then
            let row, col = pos
            board.[row, col] <- Cross)

    board

let lockBlock (board: Cell[,]) block =
    let size = Array2D.length1 board
    let cells = absoluteCells block

    if cells |> List.forall (inside size) then
        if cells |> List.exists (fun (row, col) -> filled board.[row, col]) then
            false
        else
            for row, col in cells do
                board.[row, col] <- Fixed block.Kind

            true
    else
        false

let private rowSnapshot (board: Cell[,]) row =
    let size = Array2D.length1 board
    [| for col in 0 .. size - 1 -> board.[row, col] |]

let private columnSnapshot (board: Cell[,]) col =
    let size = Array2D.length1 board
    [| for row in 0 .. size - 1 -> board.[row, col] |]

let private writeRows (board: Cell[,]) (rows: Cell array list) =
    let size = Array2D.length1 board

    rows
    |> List.iteri (fun row cells ->
        for col in 0 .. size - 1 do
            board.[row, col] <- cells.[col])

let private writeColumns (board: Cell[,]) (columns: Cell array list) =
    let size = Array2D.length1 board

    columns
    |> List.iteri (fun col cells ->
        for row in 0 .. size - 1 do
            board.[row, col] <- cells.[row])

let private applyRowGravity (board: Cell[,]) clearedRows gravityDirection =
    let size = Array2D.length1 board
    let cleared = Set.ofList clearedRows
    let remainingRows =
        [ for row in 0 .. size - 1 do
              if not (Set.contains row cleared) then
                  yield rowSnapshot board row ]

    let emptyRows = [ for _ in 1 .. List.length clearedRows -> Array.create size Empty ]

    let orderedRows =
        match gravityDirection with
        | Up -> remainingRows @ emptyRows
        | _ -> emptyRows @ remainingRows

    writeRows board orderedRows

let private applyColumnGravity (board: Cell[,]) clearedColumns gravityDirection =
    let size = Array2D.length1 board
    let cleared = Set.ofList clearedColumns
    let remainingColumns =
        [ for col in 0 .. size - 1 do
              if not (Set.contains col cleared) then
                  yield columnSnapshot board col ]

    let emptyColumns = [ for _ in 1 .. List.length clearedColumns -> Array.create size Empty ]

    let orderedColumns =
        match gravityDirection with
        | Left -> remainingColumns @ emptyColumns
        | _ -> emptyColumns @ remainingColumns

    writeColumns board orderedColumns

let clearLines (board: Cell[,]) travelDirection =
    let size = Array2D.length1 board

    let fullRows =
        [ for row in 0 .. size - 1 do
              if [ 0 .. size - 1 ] |> List.forall (fun col -> filled board.[row, col]) then
                  yield row ]

    if not (List.isEmpty fullRows) then
        let rowGravity =
            match travelDirection with
            | Up -> Up
            | Down -> Down
            | Left
            | Right -> Down

        applyRowGravity board fullRows rowGravity

    let fullColumns =
        [ for col in 0 .. size - 1 do
              if [ 0 .. size - 1 ] |> List.forall (fun row -> filled board.[row, col]) then
                  yield col ]

    if not (List.isEmpty fullColumns) then
        let columnGravity =
            match travelDirection with
            | Left -> Left
            | Right -> Right
            | Up
            | Down -> Right

        applyColumnGravity board fullColumns columnGravity

    List.length fullRows + List.length fullColumns
