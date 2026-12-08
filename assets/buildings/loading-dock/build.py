# Truck loading dock: an 8 m length of raised dock (1.2 m, truck bed height) beside a freight quay, with
# rubber bumpers, a dock leveller plate, a timber awning with solar panels, pallets and a cargo bike
# trolley. Road side at -Y; pivot at the bottom centre.
import math
import os
import sys

# No __pycache__ next to the shared kits in the repository.
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "common"))
from building_kit import build  # noqa: E402

NAME = "SolarpunkLoadingDock01"

HALF_LENGTH = 4.0
FRONT, BACK = -2.5, 2.5
TOP = 1.2
AWNING_Z = TOP + 3.2


def make(kit, p):
    kit.slab("Dock", -HALF_LENGTH, HALF_LENGTH, FRONT, BACK, 0.0, TOP, p.concrete)
    kit.slab("Edge", -HALF_LENGTH, HALF_LENGTH, FRONT, FRONT + 0.25, TOP - 0.02, TOP + 0.01, p.safety)
    for i, x in enumerate((-2.6, -1.4, 1.4, 2.6)):
        kit.slab(f"Bumper{i}", x - 0.15, x + 0.15, FRONT - 0.12, FRONT, TOP - 0.7, TOP - 0.1, p.dark)
    kit.slab("Leveller", -1.1, 1.1, FRONT + 0.25, FRONT + 2.2, TOP, TOP + 0.02, p.steel)
    for i, x in enumerate((-3.6, 3.6)):
        kit.slab(f"Post{i}", x - 0.12, x + 0.12, BACK - 0.4, BACK - 0.16, TOP, AWNING_Z, p.timber)
    kit.slab("Awning", -HALF_LENGTH, HALF_LENGTH, FRONT - 0.6, BACK - 0.1, AWNING_Z, AWNING_Z + 0.14, p.timber)
    tilt = math.radians(8)
    for i in range(4):
        kit.tilted_panel(f"Solar{i}", (-HALF_LENGTH + 1.0 + i * 2.0, 0.0, AWNING_Z + 0.35), (1.9, 2.8, 0.05),
                         tilt, p.solar)
    # Goods waiting: pallets with boxes, a cargo bike trolley
    for i, x in enumerate((-3.0, 2.2)):
        kit.slab(f"Pallet{i}", x - 0.6, x + 0.6, 0.6, 1.8, TOP, TOP + 0.15, p.pallet)
        kit.slab(f"Boxes{i}", x - 0.5, x + 0.5, 0.7, 1.7, TOP + 0.15, TOP + 1.0, p.cardboard)
    kit.slab("Trolley", -0.5, 0.5, 1.0, 2.0, TOP + 0.3, TOP + 1.0, p.steel)
    kit.slab("TrolleyHandle", -0.5, 0.5, 2.0, 2.05, TOP + 0.3, TOP + 1.3, p.trim)
    kit.slab("Lamp", -0.3, 0.3, FRONT - 0.3, FRONT - 0.1, AWNING_Z - 0.12, AWNING_Z, p.light)


if __name__ == "__main__":
    build(HERE, NAME, make, target=(0, 0, 2.0), distance=15, street_y=-6.0)
