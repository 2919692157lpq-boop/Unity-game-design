"""Recompute the reported comparisons from the paired Windows capture."""

import csv
import math
from itertools import combinations
from pathlib import Path

DATA = Path(__file__).resolve().parents[1] / "data"
PAWS = ("FL", "FR", "HL", "HR")
WINDOWS = (
    ("gentle bend", 155, 184),
    ("right turn", 207, 236),
    ("left turn", 260, 289),
    ("turnaround with first step", 325, 376),
    ("stop", 389, 411),
)


def read_capture(filename):
    with (DATA / filename).open(encoding="utf-8", newline="") as stream:
        return {int(row["frame"]): row for row in csv.DictReader(stream)}


def near_ground(row, paw):
    return abs(float(row[f"{paw}Gap"])) <= 0.003


def contiguous_tracks(rows, paw):
    track = []
    for row in rows:
        if near_ground(row, paw) and float(row[f"{paw}Height"]) <= 0.004:
            track.append((float(row[f"{paw}PadX"]), float(row[f"{paw}PadZ"])))
        else:
            if len(track) >= 4:
                yield track
            track = []
    if len(track) >= 4:
        yield track


def largest_drift(rows):
    distances = (
        math.dist(first, second)
        for paw in PAWS
        for track in contiguous_tracks(rows, paw)
        for first, second in combinations(track, 2)
    )
    # metres to millimetres, consistent with the Windows report
    return 1000 * max(distances, default=0.0)


def route_deviation(before, after):
    if before.keys() != after.keys():
        raise ValueError("Capture frame ranges differ.")
    position_error = 0.0
    heading_error = 0.0
    for frame, old_row in before.items():
        new_row = after[frame]
        old_position = [float(old_row[axis]) for axis in "xyz"]
        new_position = [float(new_row[axis]) for axis in "xyz"]
        position_error = max(position_error, math.dist(old_position, new_position))
        yaw_delta = float(new_row["yaw"]) - float(old_row["yaw"])
        heading_error = max(heading_error, abs((yaw_delta + 180) % 360 - 180))
    return position_error, heading_error


def main():
    before = read_capture("turn-before-v0.21.35.csv")
    after = read_capture("turn-after-v0.21.36.csv")
    position_error, heading_error = route_deviation(before, after)
    print(f"Paired route: {len(before)} frames, root difference {position_error:.5f} m, "
          f"heading difference {heading_error:.4f} deg")
    if position_error > 0.002 or heading_error >= 0.2:
        raise SystemExit("The recorded trajectories differ beyond the comparison tolerance.")

    turn_coverage = [0, 0]
    print("Segment                            Before mm  After mm")
    for title, first, last in WINDOWS:
        old_rows = [before[frame] for frame in range(first, last + 1)]
        new_rows = [after[frame] for frame in range(first, last + 1)]
        print(f"{title:<34} {largest_drift(old_rows):>8.2f}  {largest_drift(new_rows):>8.2f}")
        if title in ("right turn", "left turn", "turnaround with first step"):
            for index, rows in enumerate((old_rows, new_rows)):
                turn_coverage[index] += sum(
                    sum(near_ground(row, paw) for paw in PAWS) < 2 for row in rows
                )
    print(f"Frames with fewer than two soles within 3 mm in the three sharp turns: "
          f"{turn_coverage[0]} before, {turn_coverage[1]} after")


if __name__ == "__main__":
    main()

