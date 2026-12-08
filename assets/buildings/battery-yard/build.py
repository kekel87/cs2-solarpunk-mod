# Battery yard: a neighbourhood energy storage. Two rows of battery containers under a timber canopy
# with solar panels, a transformer behind a fence, a small control hut with a green roof, trees and a
# hedge along the street. Used by the short storages (flywheel, sodium, sand).
# Lot 6 x 4 cells (48 x 32 m): street at -Y.
import math
import os
import sys

# No __pycache__ next to the shared kits in the repository.
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "common"))
from building_kit import CELL, build  # noqa: E402

NAME = "SolarpunkBatteryYard01"

HALF_WIDTH = 3 * CELL                   # x from -24 to 24
FRONT, BACK = -2 * CELL, 2 * CELL       # y from -16 (street) to 16
GROUND = 0.15
CONTAINER_LENGTH, CONTAINER_WIDTH, CONTAINER_HEIGHT = 12.0, 2.5, 2.9
ROWS_Y = (-3.0, 3.5)
CANOPY_Z = GROUND + CONTAINER_HEIGHT + 1.6


def make(kit, p):
    kit.slab("Lot", -HALF_WIDTH, HALF_WIDTH, FRONT, BACK, 0.0, GROUND, p.paving)
    containers(kit, p)
    canopy(kit, p)
    transformer(kit, p)
    control_hut(kit, p)
    greenery(kit, p)


def containers(kit, p):
    """Two rows of three battery containers on concrete plinths, vents and a status light on each."""
    for row, y in enumerate(ROWS_Y):
        for i in range(3):
            x0 = -21.0 + i * (CONTAINER_LENGTH + 1.5)
            x1 = x0 + CONTAINER_LENGTH
            y0, y1 = y - CONTAINER_WIDTH / 2, y + CONTAINER_WIDTH / 2
            kit.slab(f"Plinth{row}_{i}", x0 - 0.3, x1 + 0.3, y0 - 0.3, y1 + 0.3, GROUND, GROUND + 0.3, p.concrete)
            z0 = GROUND + 0.3
            kit.slab(f"Container{row}_{i}", x0, x1, y0, y1, z0, z0 + CONTAINER_HEIGHT, p.wall)
            for v in range(4):
                vx = x0 + 1.5 + v * 3.0
                kit.slab(f"Vent{row}_{i}_{v}", vx, vx + 1.2, y0 - 0.04, y0, z0 + 1.0, z0 + 2.2, p.trim)
            kit.slab(f"Status{row}_{i}", x1 - 0.6, x1 - 0.3, y0 - 0.06, y0, z0 + 2.4, z0 + 2.6, p.light)
            kit.slab(f"Stripe{row}_{i}", x0, x1, y0 - 0.03, y0, z0 + 0.3, z0 + 0.45, p.safety)


def canopy(kit, p):
    """Timber canopy over the containers, solar panels tilted to the street."""
    x0, x1 = -22.0, 22.0
    y0, y1 = ROWS_Y[0] - 3.0, ROWS_Y[1] + 3.0
    for x in (x0, 0.0, x1):
        for y in (y0, y1):
            kit.slab(f"Post{int(x)}_{int(y)}", x - 0.2, x + 0.2, y - 0.2, y + 0.2, GROUND, CANOPY_Z, p.timber)
    kit.slab("BeamFront", x0, x1, y0 - 0.2, y0 + 0.2, CANOPY_Z - 0.4, CANOPY_Z, p.timber)
    kit.slab("BeamBack", x0, x1, y1 - 0.2, y1 + 0.2, CANOPY_Z - 0.4, CANOPY_Z, p.timber)
    tilt = math.radians(12)
    depth = y1 - y0
    for i in range(8):
        x = x0 + 2.75 + i * 5.5
        kit.tilted_panel(f"Solar{i}", (x, (y0 + y1) / 2, CANOPY_Z + 0.6), (5.3, depth + 1.0, 0.08), tilt, p.solar)


def transformer(kit, p):
    """Transformer on a plinth at the back left, behind a fence."""
    kit.slab("TransformerPlinth", -22.0, -15.0, 9.0, 14.5, GROUND, GROUND + 0.4, p.concrete)
    kit.slab("Transformer", -21.0, -16.0, 10.0, 13.5, GROUND + 0.4, GROUND + 3.2, p.steel)
    for i in range(4):
        x = -20.6 + i * 1.2
        kit.slab(f"Radiator{i}", x, x + 0.25, 9.6, 10.0, GROUND + 0.8, GROUND + 2.8, p.trim)
    kit.slab("FenceFront", -22.5, -14.5, 8.4, 8.5, GROUND, GROUND + 2.2, p.trim)
    kit.slab("FenceSide", -14.6, -14.5, 8.4, 15.0, GROUND, GROUND + 2.2, p.trim)
    kit.slab("Warning", -18.8, -17.8, 8.36, 8.4, GROUND + 1.2, GROUND + 1.9, p.safety)


def control_hut(kit, p):
    """Small timber control hut at the back right, green roof, door and window to the yard."""
    x0, x1, y0, y1 = 13.0, 22.0, 9.0, 14.5
    top = GROUND + 3.2
    kit.slab("HutWalls", x0, x1, y0, y1, GROUND, top, p.timber)
    kit.slab("HutRoof", x0 - 0.3, x1 + 0.3, y0 - 0.3, y1 + 0.3, top, top + 0.3, p.sedum)
    kit.slab("HutDoor", x0 + 1.0, x0 + 2.2, y0 - 0.05, y0, GROUND, GROUND + 2.2, p.trim)
    kit.slab("HutWindow", x0 + 3.2, x1 - 1.0, y0 - 0.05, y0, GROUND + 1.0, GROUND + 2.2, p.glass)
    kit.text("Sign", "STOCKAGE", 0.5, ((x0 + x1) / 2, y0 - 0.08, top - 0.45), p.trim, depth=0.05)


def greenery(kit, p):
    """Hedge along the street with an opening for the gate, trees at the corners."""
    hedge_y0, hedge_y1 = FRONT + 0.5, FRONT + 1.5
    kit.slab("HedgeLeft", -HALF_WIDTH + 0.5, -3.0, hedge_y0, hedge_y1, GROUND, GROUND + 1.4, p.leaves)
    kit.slab("HedgeRight", 3.0, HALF_WIDTH - 0.5, hedge_y0, hedge_y1, GROUND, GROUND + 1.4, p.leaves)
    kit.slab("Gate", -3.0, 3.0, hedge_y0 + 0.4, hedge_y0 + 0.5, GROUND, GROUND + 1.6, p.trim)
    for i, (x, y) in enumerate(((-21.0, -12.0), (21.0, -12.0), (-6.0, 13.0), (6.0, 13.0))):
        kit.tree(f"Tree{i}", x, y, GROUND, 7.0, 2.6, p)


def scale_props(kit, p):
    kit.mannequin_standing(0.0, FRONT + 3.0, p)


if __name__ == "__main__":
    build(HERE, NAME, make, target=(0, 0, 3.0), distance=60, decorate=scale_props, street_y=FRONT - 6.0)
