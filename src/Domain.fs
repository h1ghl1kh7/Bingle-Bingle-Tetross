module Tetross.Domain

// Shared game vocabulary: domain types, stage settings, bags, names, and scoring.

open System

type Direction =
    | Up
    | Down
    | Left
    | Right

type Tetromino =
    | I
    | O
    | T
    | S
    | Z
    | J
    | L

type Cell =
    | Empty
    | Cross
    | Fixed of Tetromino

type ActiveBlock =
    { Kind: Tetromino
      Direction: Direction
      Cells: (int * int) list
      Row: int
      Col: int }

type Stage =
    { Number: int
      BoardSize: int
      DropMillis: int
      DecisionMillis: int
      Multiplier: float
      TargetLines: int }

type Placement =
    | Clear
    | Occupied
    | OppositeWall
    | SideWall

type Bag<'T>(rng: Random, values: 'T list) =
    let mutable bag: 'T list = []

    let refill () =
        bag <- values |> List.sortBy (fun _ -> rng.Next())

    member _.Next() =
        if List.isEmpty bag then
            refill ()

        let item = List.head bag
        bag <- List.tail bag
        item

let stages =
    [| { Number = 1; BoardSize = 16; DropMillis = 1000; DecisionMillis = 5000; Multiplier = 1.0; TargetLines = 5 }
       { Number = 2; BoardSize = 17; DropMillis = 700; DecisionMillis = 4000; Multiplier = 1.3; TargetLines = 10 }
       { Number = 3; BoardSize = 18; DropMillis = 500; DecisionMillis = 3000; Multiplier = 1.6; TargetLines = 15 }
       { Number = 4; BoardSize = 19; DropMillis = 350; DecisionMillis = 2500; Multiplier = 1.9; TargetLines = 20 }
       { Number = 5; BoardSize = 20; DropMillis = 220; DecisionMillis = 2000; Multiplier = 2.5; TargetLines = 25 } |]

let allDirections = [ Up; Down; Left; Right ]
let allTetrominoes = [ I; O; T; S; Z; J; L ]
let hardDropScorePerCell = 2
let initialDirectionSwitchCharges = 0
let spawnGap = 5
let private maxTetrominoSpan = 4
let spawnViewport = spawnGap + maxTetrominoSpan

let directionDelta direction =
    match direction with
    | Up -> (-1, 0)
    | Down -> (1, 0)
    | Left -> (0, -1)
    | Right -> (0, 1)

let directionArrow direction =
    match direction with
    | Up -> "↑"
    | Down -> "↓"
    | Left -> "←"
    | Right -> "→"

let blockName kind =
    match kind with
    | I -> "I"
    | O -> "O"
    | T -> "T"
    | S -> "S"
    | Z -> "Z"
    | J -> "J"
    | L -> "L"

let lineScore clearedLines multiplier =
    if clearedLines <= 0 then
        0
    else
        let baseScore = 100 + 100 * (pown 2 (clearedLines - 1))
        int (Math.Round(float baseScore * multiplier, MidpointRounding.AwayFromZero))
