"""Writes what Archipelago reaches in the test seeds, for mod/tests/LogicTests to compare with."""

from __future__ import annotations

import json
import os
import sys
from collections import Counter
from pathlib import Path
from typing import Any

import yaml

SEEDS = Path(__file__).resolve().parent / "test-seeds"
GAME = "Big Walk"
SAMPLES = 20


def option_sets() -> dict[str, dict[str, Any]]:
    """The Big Walk players of the test seeds, and the apworld's own locked case."""
    from worlds.bigwalk.test.test_logic_export import TestEverythingLocked

    found = {"everything locked": TestEverythingLocked.options}
    for path in sorted(SEEDS.glob("*.yaml")):
        for number, player in enumerate(yaml.safe_load_all(path.read_text(encoding="utf-8")), start=1):
            if player and GAME in player:
                found[f"{path.stem} #{number}"] = player[GAME]
    return found


def cases(name: str, options: dict[str, Any]) -> dict[str, Any]:
    from worlds.bigwalk.test.bases import BigWalkTestBase
    from worlds.bigwalk.test.test_logic_export import LogicExportChecks
    from worlds.bigwalk.world import BigWalkWorld

    # The test base turns these two off unless they are set.
    hints = BigWalkWorld.options_dataclass.type_hints
    unset = {key: hints[key].default for key in ("require_arch_doors", "lock_puzzle_needs")}
    test = type("Seed", (LogicExportChecks, BigWalkTestBase), {"options": {**unset, **options}})()
    test.world_setup(seed=1)

    random = test.multiworld.random
    # Some options place items outside the pool, or keep them for the world's own fill.
    placed = [location.item for location in test.multiworld.get_filled_locations(test.player) if location.address]
    kept = [item for _, items in test.world.local_placements for item in items]
    pool = [item for item in [*test.multiworld.itempool, *placed, *kept]
            if item.player == test.player and item.advancement]
    # The server sends the starting items like any other, and Archipelago's state starts with them.
    start = Counter(item.name for item in test.multiworld.precollected_items[test.player])
    samples = [[], pool, *(random.sample(pool, random.randint(0, len(pool))) for _ in range(SAMPLES))]
    return {
        "name": name,
        "logic": test.world.fill_slot_data()["logic"],
        "cases": [{"received": start + Counter(item.name for item in items), "reached": sorted(test.expected(items))}
                  for items in samples],
    }


def main() -> None:
    if len(sys.argv) != 2:
        sys.exit("Usage, from an Archipelago checkout that holds the world: python logic_cases.py <output file>")
    output = Path(sys.argv[1]).resolve()
    sys.path.insert(0, os.getcwd())
    seeds = [cases(name, options) for name, options in option_sets().items()]
    output.write_text(json.dumps(seeds), encoding="utf-8")
    print(f"{len(seeds)} seeds, {sum(len(seed['cases']) for seed in seeds)} cases written to {output}")


if __name__ == "__main__":
    main()
