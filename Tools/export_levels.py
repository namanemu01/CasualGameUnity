"""Export the built-in C# level literals to Assets/Game/Resources/Levels/levels.json.

This is a one-time migration helper. Future level batches should be authored
directly in JSON and checked with the validator in this file.
"""

from __future__ import annotations

import json
import re
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / "Assets" / "Game" / "Scripts" / "Gameplay" / "LevelLibrary.cs"
OUTPUT = ROOT / "Assets" / "Game" / "Resources" / "Levels" / "levels.json"


def extract_block(text: str, start: int) -> str:
    opening = text.index("{", start)
    depth = 0
    index = opening

    while index < len(text):
        char = text[index]
        if char == "{":
            depth += 1
        elif char == "}":
            depth -= 1
            if depth == 0:
                return text[opening : index + 1]
        index += 1

    raise ValueError("Unbalanced braces in LevelSource literal.")


def grab_string(block: str, name: str) -> str:
    match = re.search(rf"{name}\s*=\s*\"([^\"]*)\"", block)
    if match is None:
        raise ValueError(f"Missing string field {name}.")
    return match.group(1)


def grab_int(block: str, name: str) -> int:
    match = re.search(rf"{name}\s*=\s*(-?\d+)", block)
    if match is None:
        raise ValueError(f"Missing integer field {name}.")
    return int(match.group(1))


def grab_side(block: str, name: str) -> str:
    match = re.search(rf"{name}\s*=\s*PipeDirection\.(Up|Right|Down|Left)", block)
    if match is None:
        raise ValueError(f"Missing direction field {name}.")
    return match.group(1)


def grab_string_array(block: str, name: str) -> list[str]:
    match = re.search(rf"{name}\s*=\s*new\[\]\s*", block)
    if match is None:
        raise ValueError(f"Missing array field {name}.")

    array_block = extract_block(block, match.end())
    return re.findall(r'"([^"]*)"', array_block)


def parse_levels(text: str) -> list[dict]:
    levels: list[dict] = []

    for match in re.finditer(r"new LevelSource\b", text):
        block = extract_block(text, match.start())
        levels.append(
            {
                "DisplayName": grab_string(block, "DisplayName"),
                "ShapeRows": grab_string_array(block, "ShapeRows"),
                "RotationRows": grab_string_array(block, "RotationRows"),
                "EntranceColumn": grab_int(block, "EntranceColumn"),
                "EntranceRow": grab_int(block, "EntranceRow"),
                "EntranceSide": grab_side(block, "EntranceSide"),
                "ExitColumn": grab_int(block, "ExitColumn"),
                "ExitRow": grab_int(block, "ExitRow"),
                "ExitSide": grab_side(block, "ExitSide"),
                "RotationBudget": grab_int(block, "RotationBudget"),
            }
        )

    return levels


def check_level(level: dict) -> tuple[bool, int]:
    shapes = level["ShapeRows"]
    rotations = level["RotationRows"]
    rows = len(shapes)
    columns = len(shapes[0]) if rows else 0

    if rows == 0 or columns == 0:
        return False, 0

    base_openings = {
        "S": ("Up", "Down"),
        "C": ("Up", "Right"),
        "T": ("Up", "Right", "Left"),
        "X": ("Up", "Right", "Down", "Left"),
    }
    offsets = {
        "Up": (0, 1),
        "Right": (1, 0),
        "Down": (0, -1),
        "Left": (-1, 0),
    }
    clockwise = {"Up": "Right", "Right": "Down", "Down": "Left", "Left": "Up"}
    opposite = {"Up": "Down", "Right": "Left", "Down": "Up", "Left": "Right"}

    def rotated(direction: str, steps: int) -> str:
        result = direction
        for _ in range(steps % 4):
            result = clockwise[result]
        return result

    def has_opening(column: int, row: int, direction: str) -> bool:
        text_row = rows - 1 - row
        shape = shapes[text_row][column]
        steps = int(rotations[text_row][column])
        return any(rotated(opening, steps) == direction for opening in base_openings[shape])

    def rotation_cost(column: int, row: int, entry: str, exit: str) -> int | None:
        if entry == exit:
            return None

        text_row = rows - 1 - row
        shape = shapes[text_row][column]
        initial = int(rotations[text_row][column])
        best = None

        for used in range(min(level["RotationBudget"], 3) + 1):
            steps = (initial + used) % 4
            openings = {rotated(opening, steps) for opening in base_openings[shape]}
            if entry in openings and exit in openings:
                best = used if best is None else min(best, used)

        return best

    entrance_cell = (level["EntranceColumn"], rows - 1 - level["EntranceRow"])
    exit_cell = (level["ExitColumn"], rows - 1 - level["ExitRow"])
    entrance_side = level["EntranceSide"]
    exit_side = level["ExitSide"]

    import heapq

    start = (entrance_cell[0], entrance_cell[1], entrance_side)
    costs = {start: 0}
    queue = [(0, start)]
    solved = None
    directions = ("Up", "Right", "Down", "Left")

    while queue:
        cost, state = heapq.heappop(queue)
        if cost != costs.get(state):
            continue

        column, row, entry = state
        if (column, row) == exit_cell and entry != exit_side:
            finish = rotation_cost(column, row, entry, exit_side)
            if finish is not None:
                total = cost + finish
                solved = total if solved is None else min(solved, total)

        for exit in directions:
            if exit == entry:
                continue

            step_cost = rotation_cost(column, row, entry, exit)
            if step_cost is None:
                continue

            dx, dy = offsets[exit]
            next_column = column + dx
            next_row = row + dy
            if not (0 <= next_column < columns and 0 <= next_row < rows):
                continue

            next_state = (next_column, next_row, opposite[exit])
            next_cost = cost + step_cost
            if next_cost < costs.get(next_state, 10**9):
                costs[next_state] = next_cost
                heapq.heappush(queue, (next_cost, next_state))

    if solved is None:
        return False, 0
    return True, solved


def main() -> None:
    text = SOURCE.read_text(encoding="utf-8-sig")
    levels = parse_levels(text)
    if len(levels) != 20:
        raise SystemExit(f"Expected 20 levels, parsed {len(levels)}.")

    print("index  name                 size   min clicks")
    for index, level in enumerate(levels):
        solvable, clicks = check_level(level)
        size = f"{len(level['ShapeRows'][0])}x{len(level['ShapeRows'])}"
        print(f"{index + 1:>5}  {level['DisplayName']:<20} {size:<6} {clicks:>3}  {'OK' if solvable else 'UNSOLVABLE'}")
        if not solvable:
            raise SystemExit(f"Level {index + 1} is not solvable.")

    payload = {"Version": 1, "Levels": levels}
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    OUTPUT.write_text(
        json.dumps(payload, ensure_ascii=False, indent=2) + "\n",
        encoding="utf-8",
    )
    print(f"Wrote {OUTPUT}")


if __name__ == "__main__":
    main()
