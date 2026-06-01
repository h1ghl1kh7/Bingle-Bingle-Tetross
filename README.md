# Bingle Bingle Tetross

Bingle Bingle Tetross is a console-based F# game implemented according to the
CS20200 term project proposal.

This game is a Tetris variant. Unlike ordinary Tetris, tetrominoes enter the
central board from one of four directions: up, down, left, or right. A fixed
5x5 cross-shaped block is placed at the center of the board at the start of
each stage. The player moves, rotates, keeps, and redirects incoming blocks to
clear rows and columns.

## Run

```bash
dotnet run
```

The project is written in F# and targets .NET 10. It has no external package
dependencies.

## Controls

Common controls:

- `Z`: rotate counter-clockwise
- `X`: use one direction-switch charge to change the current block's incoming
  direction
- `C`: keep the current block, or swap it with the block in the keep slot
- `Space`: hard drop
- `Q`: quit

When a block is travelling horizontally from the left or right:

- `W` / `S`: move up / down
- `A`: rotate clockwise
- `D`: soft drop

When a block is travelling vertically from above or below:

- `A` / `D`: move left / right
- `W`: rotate clockwise
- `S`: soft drop

## Implemented Features

- The game has five stages.
- Each stage uses the board size, drop speed, direction-switch decision time,
  score multiplier, and clear condition from the proposal.
- A fixed 5x5 cross-shaped block is placed at the center of the board at the
  start of each stage.
- Block types are generated with a 7-bag system.
- Incoming directions are generated with a 4-bag system.
- Each block starts outside the board with a five-cell empty gap before it
  enters the board.
- Spawn-area guide lines around the central board are displayed in a cross
  shape.
- Tetrominoes are distinguished with ANSI colors.
- After each block locks, horizontal lines are checked first, then vertical
  lines are checked.
- After a line clear, remaining blocks are pulled according to the current
  block's travel direction.
- The current block can be stored in the keep slot or swapped with the kept
  block.
- One direction-switch charge is gained for every three cumulative cleared
  lines.
- A direction-switch charge lets the player choose a new incoming direction for
  the current block within the stage's decision time.
- Scoring follows the proposal formula.
- Hard drop awards 2 additional points per travelled cell.
- A stage-clear screen is shown before moving to the next stage.
- Clearing stage 5 results in game clear.

## File Layout

- `src/Domain.fs`: shared types, stage settings, scoring, and bag randomization
- `src/Blocks.fs`: tetromino shapes, spawning, movement, and rotation
- `src/Board.fs`: board creation, center cross placement, collision checks,
  block locking, and line clears
- `src/Renderer.fs`: ANSI color and terminal rendering
- `src/ConsoleUi.fs`: key input helpers and direction-switch selection UI
- `src/Game.fs`: game state, main loop, and stage progression
- `src/Program.fs`: program entry point

## Changes From Proposal

The final implementation keeps the core game rules described in the proposal.
Board sizes, stage drop speeds, direction-switch decision times, score
multipliers, stage clear conditions, and the scoring formula match the proposal.

There are no major requirement changes that alter the game rules from the
proposal.

## Additional Implementation

The following items do not change the proposal rules. They were added as
additional implementation details or display improvements for playability,
stability, and convenience after implementing the game.

1. Spawn-area guide lines were added.
   - The proposal defines a central board and four-direction spawning.
   - The implementation displays guide lines outside the central board so the
     player can see the five-cell gap before a block enters the board.
   - This does not change the game rules; it only makes the four-direction
     spawn rule easier to observe.

2. Dim guide marks were added to empty central-board cells.
   - In the terminal, it can be hard to see where the line-clear boundaries are.
   - Empty board cells are therefore shown with dim guide marks instead of
     completely blank spaces.
   - These marks do not affect collision checks or line-clear rules.

3. `Next`, `Keep`, and the current direction are displayed in more detail.
   - The proposal requires the next block, keep slot, charge count, score,
     lines, and stage to be displayed.
   - The implementation shows the next and kept blocks as small block previews,
     and also shows the active block's current direction with an arrow.
   - This is a UI improvement that makes the current game state easier to read.

4. `Q` was added as a quit key.
   - The proposal's game-over and game-clear conditions are unchanged.
   - `Q` is a convenience key for leaving the console game.
   - This makes testing and peer review easier.

5. Rendering was adjusted to reduce flicker and center the game in the terminal.
   - This is not a rule change.
   - It makes the console game more stable and easier to play.

6. `NuGetAudit` was disabled.
   - The project has no external package dependencies.
   - This avoids audit lookup warnings in offline or restricted network
     environments, making the README run instructions more reliable.

## LLM Usage

I used an LLM as a programming assistant while implementing and refining this
project.

I used the LLM for the following tasks:

- Inspecting the F# code structure
- Improving the console UI
- Implementing cross-shaped spawn-area guide lines and console board rendering
- Checking block spawn positions and the five-cell gap
- Adjusting controls and direction-switch behavior
- Assisting with general code writing and refactoring

I ran and checked the code suggested by the LLM myself, and manually corrected
parts that did not match the game rules or the proposal.

Some prompts had to be refined manually because the LLM did not understand the
first prompt correctly.

- At first, it did not accurately reflect how the five-cell gap outside the
  board should be shown on screen.
- The direction-switch behavior sometimes looked like it was changing the next
  block's direction, so I clarified that it should reset the current active
  block to the selected incoming direction.
- Excessive terminal flickering and awkward centering had to be checked by
  running the game and correcting the rendering several times.
- `Next` and `Keep` were initially not readable enough as text only, so they
  were changed to small block previews.

The main point the LLM did not handle correctly right away was the detailed
terminal presentation. In particular, reducing flicker, centering based on the
current terminal size, and visually distinguishing the spawn area from the
central board required repeated manual checking and correction.
