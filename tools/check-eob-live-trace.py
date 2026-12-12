#!/usr/bin/env python3
"""Check an ordered series of exact map snapshots recorded by an EOB save watcher."""
import argparse
import json
from pathlib import Path


def set_values(raw):
    return frozenset(map(int, filter(None, raw.split(';'))))


def read_trace(path):
    for line_no, line in enumerate(path.read_text(encoding="utf-8-sig").splitlines(), 1):
        cols = line.strip().split(',')
        if not cols[0].isdigit():
            continue
        if len(cols) < 6:
            raise ValueError(f"line {line_no}: expected a live watcher row")
        level, block, facing, count = map(int, cols[:4])
        tiles = set_values(cols[4])
        fields = dict(part.split('=', 1) for part in cols[5:])
        library = set_values(fields['library'])
        if count != len(tiles) or block not in tiles or level not in library:
            raise ValueError(f"line {line_no}: inconsistent exploration or library")
        yield line_no, (level, block, facing, tiles, library)


def verify(trace, expected):
    checkpoints = json.loads(expected.read_text(encoding="utf-8-sig"))
    if not isinstance(checkpoints, list) or not checkpoints:
        raise ValueError("the checkpoint list must not be empty")
    frames = iter(read_trace(trace))
    matches = []
    for mark in checkpoints:
        name = mark['label']
        target = (mark['level'], mark['block'], mark['facing'],
                  frozenset(mark['tiles']), frozenset(mark['library']))
        for line, actual in frames:
            if actual == target:
                matches.append((name, line))
                break
        else:
            raise ValueError(f"{name}: matching snapshot not found in chronological order")
    # Scan any remaining rows so malformed watcher data cannot be silently ignored.
    for _ in frames:
        pass
    return matches


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("trace", type=Path)
    parser.add_argument("checkpoints", type=Path)
    args = parser.parse_args()
    try:
        for name, line in verify(args.trace, args.checkpoints):
            print(f"PASS {name} (trace line {line})")
    except (OSError, ValueError, KeyError, TypeError) as error:
        parser.exit(1, f"FAIL {error}\n")


if __name__ == "__main__":
    main()
