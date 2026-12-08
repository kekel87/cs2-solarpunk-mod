# Platform module: an 8 m length of station platform, repeated along our quays' tracks. Raised slab
# with a white edge and a tactile strip on the track side, a timber canopy with solar panels, a bench,
# a lamp and a planted tub. Track side at -Y; pivot at the bottom centre.
import math
import os
import sys

# No __pycache__ next to the shared kits in the repository.
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "common"))
from building_kit import build  # noqa: E402

NAME = "SolarpunkPlatformModule01"

HALF_LENGTH = 4.0           # x from -4 to 4, along the track
FRONT, BACK = -2.0, 2.0     # y: track side to back
TOP = 0.95                  # platform height
CANOPY_Z = TOP + 3.0


def make(kit, p):
    kit.slab("Slab", -HALF_LENGTH, HALF_LENGTH, FRONT, BACK, 0.0, TOP - 0.05, p.concrete)
    kit.slab("Paving", -HALF_LENGTH, HALF_LENGTH, FRONT + 0.4, BACK, TOP - 0.05, TOP, p.paving)
    kit.slab("Edge", -HALF_LENGTH, HALF_LENGTH, FRONT, FRONT + 0.4, TOP - 0.05, TOP, p.wall)
    kit.slab("Tactile", -HALF_LENGTH, HALF_LENGTH, FRONT + 0.5, FRONT + 0.65, TOP, TOP + 0.01, p.safety)
    canopy(kit, p)
    furniture(kit, p)


def canopy(kit, p):
    for i, x in enumerate((-2.5, 2.5)):
        kit.slab(f"Post{i}", x - 0.1, x + 0.1, 0.9, 1.1, TOP, CANOPY_Z, p.steel)
        kit.slab(f"Arm{i}", x - 0.08, x + 0.08, FRONT + 0.6, BACK - 0.2, CANOPY_Z - 0.25, CANOPY_Z, p.steel)
    kit.slab("Deck", -HALF_LENGTH, HALF_LENGTH, FRONT + 0.6, BACK - 0.2, CANOPY_Z, CANOPY_Z + 0.12, p.timber)
    tilt = math.radians(8)
    for i in range(4):
        x = -HALF_LENGTH + 1.0 + i * 2.0
        kit.tilted_panel(f"Solar{i}", (x, 0.6, CANOPY_Z + 0.3), (1.9, 2.6, 0.05), tilt, p.solar)


def furniture(kit, p):
    # Bench under the canopy, facing the track
    kit.slab("BenchSeat", -1.6, -0.2, 1.0, 1.45, TOP + 0.42, TOP + 0.48, p.timber)
    kit.slab("BenchBack", -1.6, -0.2, 1.45, 1.52, TOP + 0.48, TOP + 0.9, p.timber)
    for i, x in enumerate((-1.5, -0.3)):
        kit.slab(f"BenchLeg{i}", x - 0.04, x + 0.04, 1.05, 1.45, TOP, TOP + 0.42, p.trim)
    # Lamp at the end, outside the canopy
    kit.tube("LampPost", [(3.5, 1.6, TOP), (3.5, 1.6, TOP + 2.6)], 0.06, p.trim, sides=6)
    kit.slab("LampHead", 3.3, 3.7, 1.0, 1.7, TOP + 2.5, TOP + 2.65, p.trim)
    kit.slab("LampGlow", 3.35, 3.65, 1.05, 1.65, TOP + 2.47, TOP + 2.5, p.light)
    # Planted tub
    kit.slab("Tub", -3.8, -2.6, 0.9, 1.9, TOP, TOP + 0.55, p.timber)
    kit.slab("TubSoil", -3.7, -2.7, 1.0, 1.8, TOP + 0.55, TOP + 0.6, p.sedum)
    kit.tree("TubShrub", -3.2, 1.4, TOP + 0.55, 2.2, 0.7, p)


if __name__ == "__main__":
    build(HERE, NAME, make, target=(0, 0, 1.8), distance=14, street_y=-5.0)
