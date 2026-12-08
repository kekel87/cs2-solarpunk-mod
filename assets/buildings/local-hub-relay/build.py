# Neighbourhood Relay: the smallest Local Hub, no rail. A timber hall with a shop window and a loading
# door to the street, a covered cargo bike shelter, a solar roof and a tree.
# Lot 2 x 3 cells (16 x 24 m): street at -Y.
import math
import os
import sys

# No __pycache__ next to the shared kits in the repository.
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "common"))
from building_kit import CELL, build, import_preview_vehicle  # noqa: E402

NAME = "SolarpunkLocalHubRelay01"

HALF_WIDTH = CELL                       # x from -8 to 8
FRONT, BACK = -1.5 * CELL, 1.5 * CELL   # y from -12 (street) to 12
GROUND = 0.15
HALL_X = 6.5
HALL_FRONT, HALL_BACK = -7.0, 6.0
HALL_TOP = GROUND + 4.6
RIDGE = HALL_TOP + 1.6


def make(kit, p):
    kit.slab("Lot", -HALF_WIDTH, HALF_WIDTH, FRONT, BACK, 0.0, GROUND, p.paving)
    hall(kit, p)
    roof(kit, p)
    bike_shelter(kit, p)
    yard(kit, p)


def hall(kit, p):
    z0, z1 = GROUND, HALL_TOP
    kit.slab("Floor", -HALL_X, HALL_X, HALL_FRONT, HALL_BACK, z0, z0 + 0.1, p.concrete)
    kit.slab("WallBack", -HALL_X, HALL_X, HALL_BACK - 0.25, HALL_BACK, z0, z1, p.timber)
    for side in (-1, 1):
        x0, x1 = sorted((side * HALL_X, side * (HALL_X - 0.25)))
        kit.slab(f"WallSide{side}", x0, x1, HALL_FRONT, HALL_BACK, z0, z1, p.timber)
    # Street front: loading door on the left, shop window on the right, timber posts between
    kit.slab("FrontLintel", -HALL_X, HALL_X, HALL_FRONT, HALL_FRONT + 0.25, z1 - 0.9, z1, p.wall)
    kit.slab("LoadingDoor", -5.8, -2.2, HALL_FRONT + 0.05, HALL_FRONT + 0.15, z0, z1 - 0.9, p.steel)
    kit.slab("LoadingDoorFrame", -6.0, -2.0, HALL_FRONT - 0.05, HALL_FRONT + 0.05, z1 - 1.05, z1 - 0.9, p.safety)
    kit.slab("Window", -1.6, HALL_X - 0.4, HALL_FRONT + 0.05, HALL_FRONT + 0.12, z0 + 0.5, z1 - 0.9, p.glass)
    kit.slab("WindowSill", -1.6, HALL_X - 0.4, HALL_FRONT - 0.1, HALL_FRONT + 0.12, z0, z0 + 0.5, p.wall)
    for i, x in enumerate((-HALL_X, -1.9, HALL_X - 0.3)):
        kit.slab(f"FrontPost{i}", x, x + 0.3, HALL_FRONT - 0.05, HALL_FRONT + 0.25, z0, z1, p.timber)
    kit.text("SignFacade", "RELAIS", 0.6, (2.4, HALL_FRONT - 0.08, z1 - 0.45), p.trim, depth=0.05)
    kit.slab("DoorLamp", -4.3, -3.7, HALL_FRONT - 0.15, HALL_FRONT - 0.05, z1 - 0.75, z1 - 0.6, p.light)


def roof(kit, p):
    """Mono-pitch roof rising to the back, covered with solar panels facing the street."""
    depth = HALL_BACK - HALL_FRONT + 1.0
    mid = (HALL_FRONT + HALL_BACK) / 2
    tilt = math.atan2(RIDGE - HALL_TOP, depth)
    kit.tilted_panel("RoofPlane", (0, mid, (HALL_TOP + RIDGE) / 2), (2 * HALL_X + 1.0, depth, 0.15), tilt, p.trim)
    for row in range(4):
        y = HALL_FRONT + 1.2 + row * 3.0
        z = HALL_TOP + (y - HALL_FRONT + 0.5) / depth * (RIDGE - HALL_TOP) + 0.15
        for i in range(5):
            x = -HALL_X + 1.3 + i * 2.6
            kit.tilted_panel(f"RoofSolar{row}_{i}", (x, y, z), (2.4, 2.7, 0.06), tilt, p.solar)


def bike_shelter(kit, p):
    """Timber shelter along the right side for the hub's cargo bikes and trikes."""
    x0, x1 = HALL_X + 0.2, HALF_WIDTH - 0.3
    y0, y1 = HALL_FRONT, HALL_BACK - 1.0
    z = GROUND + 2.6
    kit.slab("ShelterRoof", x0, x1 + 0.2, y0, y1, z, z + 0.12, p.sedum)
    for y in (y0 + 0.2, (y0 + y1) / 2, y1 - 0.2):
        kit.slab(f"ShelterPost{int(y)}", x1 - 0.2, x1, y - 0.1, y + 0.1, GROUND, z, p.timber)
    for i in range(5):
        y = y0 + 1.5 + i * 2.2
        kit.tube(f"BikeStand{i}", [(x0 + 0.2, y, GROUND), (x0 + 0.2, y, GROUND + 0.75),
                                   (x0 + 0.9, y, GROUND + 0.75), (x0 + 0.9, y, GROUND)], 0.03, p.trim, sides=4)


def yard(kit, p):
    """Back yard: garbage bins of the hub's truck, a tree, a planter bench; loading bay lines at the front."""
    for i in range(3):
        x = -6.5 + i * 1.6
        kit.slab(f"Bin{i}", x, x + 1.2, 8.5, 10.0, GROUND, GROUND + 1.3, p.steel)
    kit.tree("Tree", 4.5, 9.0, GROUND, 6.5, 2.2, p)
    kit.slab("Planter", 3.3, 5.7, 7.8, 10.2, GROUND, GROUND + 0.5, p.timber)
    for i, x in enumerate((-6.0, -2.0)):
        kit.slab(f"BayLine{i}", x - 0.06, x + 0.06, FRONT + 1.0, HALL_FRONT - 0.8, GROUND, GROUND + 0.01, p.safety)


def scale_props(kit, p):
    kit.mannequin_standing(0.0, FRONT + 3.0, p)
    import_preview_vehicle(os.path.join(HERE, "..", "..", "vehicles", "cargo-bike-box", "SolarpunkCargoBikeBox01.fbx"),
                           (-4.0, FRONT + 3.5, GROUND))


if __name__ == "__main__":
    build(HERE, NAME, make, target=(0, 0, 2.5), distance=30, decorate=scale_props, street_y=FRONT - 6.0)
