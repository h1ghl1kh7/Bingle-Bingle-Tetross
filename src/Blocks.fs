module Tetross.Blocks

// Tetromino definitions and active-block transformations.

open Tetross.Domain

let shapeOf kind =
    match kind with
    | I -> [ (1, 0); (1, 1); (1, 2); (1, 3) ]
    | O -> [ (1, 1); (1, 2); (2, 1); (2, 2) ]
    | T -> [ (1, 0); (1, 1); (1, 2); (2, 1) ]
    | S -> [ (1, 1); (1, 2); (2, 0); (2, 1) ]
    | Z -> [ (1, 0); (1, 1); (2, 1); (2, 2) ]
    | J -> [ (1, 0); (2, 0); (2, 1); (2, 2) ]
    | L -> [ (1, 2); (2, 0); (2, 1); (2, 2) ]

let private bounds cells =
    let rows = cells |> List.map fst
    let cols = cells |> List.map snd
    (List.min rows, List.max rows, List.min cols, List.max cols)

let spawnBlock boardSize kind direction =
    let cells = shapeOf kind
    let minRow, maxRow, minCol, maxCol = bounds cells
    let width = maxCol - minCol + 1
    let height = maxRow - minRow + 1
    let centered length span minValue = ((length - span) / 2) - minValue

    let row, col =
        match direction with
        | Down -> (-spawnGap - 1 - maxRow, centered boardSize width minCol)
        | Up -> (boardSize + spawnGap - minRow, centered boardSize width minCol)
        | Right -> (centered boardSize height minRow, -spawnGap - 1 - maxCol)
        | Left -> (centered boardSize height minRow, boardSize + spawnGap - minCol)

    { Kind = kind
      Direction = direction
      Cells = cells
      Row = row
      Col = col }

let absoluteCells block =
    block.Cells |> List.map (fun (row, col) -> (block.Row + row, block.Col + col))

let rotateClockwise block =
    if block.Kind = O then
        block
    else
        { block with Cells = block.Cells |> List.map (fun (row, col) -> (col, 3 - row)) }

let rotateCounterClockwise block =
    if block.Kind = O then
        block
    else
        { block with Cells = block.Cells |> List.map (fun (row, col) -> (3 - col, row)) }

let moveBlock deltaRow deltaCol block =
    { block with Row = block.Row + deltaRow; Col = block.Col + deltaCol }
