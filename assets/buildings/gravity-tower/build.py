# Gravity tower: energy stored by lifting concrete blocks. A steel frame tower with block stacks on
# two sides and a lift shaft in its concrete core, a solar crown, a transformer behind a fence, a
# timber control pavilion and trees. Model of the gravity storage.
# Lot 4 x 4 cells (32 x 32 m): street at -Y.
import os
import sys

# No __pycache__ next to the shared kits in the repository.
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "common"))
from building_kit import CELL, build  # noqa: E402

NAME = "SolarpunkGravityTower01"

HALF_WIDTH = 2 * CELL                   # x from -16 to 16
FRONT, BACK = -2 * CELL, 2 * CELL       # y from -16 (street) to 16
GROUND = 0.15
TOWER_X0, TOWER_X1 = -2.0, 12.0
TOWER_Y0, TOWER_Y1 = -6.0, 8.0
TOWER_TOP = 46.0
FLOOR_STEP = 9.0


def make(kit, p):
    kit.slab("Lot", -HALF_WIDTH, HALF_WIDTH, FRONT, BACK, 0.0, GROUND, p.paving)
    tower(kit, p)
    block_stacks(kit, p)
    crown(kit, p)
    transformer(kit, p)
    pavilion(kit, p)
    greenery(kit, p)


def tower(kit, p):
    """Concrete core with the lift shaft, steel corner columns and a ring beam every floor."""
    kit.slab("Core", 3.0, 7.0, -1.0, 3.0, GROUND, TOWER_TOP, p.concrete)
    kit.slab("ShaftSlot", 4.0, 6.0, -1.05, -1.0, GROUND + 2.0, TOWER_TOP - 2.0, p.dark)
    for x in (TOWER_X0, TOWER_X1):
        for y in (TOWER_Y0, TOWER_Y1):
            kit.slab(f"Column{int(x)}_{int(y)}", x - 0.4, x + 0.4, y - 0.4, y + 0.4, GROUND, TOWER_TOP, p.steel)
    level = 0
    z = FLOOR_STEP
    while z < TOWER_TOP:
        kit.slab(f"RingFront{level}", TOWER_X0, TOWER_X1, TOWER_Y0 - 0.3, TOWER_Y0 + 0.3, z - 0.5, z, p.steel)
        kit.slab(f"RingBack{level}", TOWER_X0, TOWER_X1, TOWER_Y1 - 0.3, TOWER_Y1 + 0.3, z - 0.5, z, p.steel)
        kit.slab(f"RingLeft{level}", TOWER_X0 - 0.3, TOWER_X0 + 0.3, TOWER_Y0, TOWER_Y1, z - 0.5, z, p.steel)
        kit.slab(f"RingRight{level}", TOWER_X1 - 0.3, TOWER_X1 + 0.3, TOWER_Y0, TOWER_Y1, z - 0.5, z, p.steel)
        level += 1
        z += FLOOR_STEP
    kit.slab("Base", TOWER_X0 - 0.6, TOWER_X1 + 0.6, TOWER_Y0 - 0.6, TOWER_Y1 + 0.6, GROUND, GROUND + 0.6, p.concrete)


def block_stacks(kit, p):
    """Concrete blocks resting on the floors, more at the bottom (charged) than at the top."""
    for level in range(5):
        z0 = GROUND + 0.6 + level * FLOOR_STEP
        count = 5 - level
        for i in range(count):
            x0 = TOWER_X0 + 0.8 + i * 2.6
            kit.slab(f"BlockLeft{level}_{i}", x0, x0 + 2.2, TOWER_Y0 + 0.6, TOWER_Y0 + 2.8, z0, z0 + 2.2, p.wall)
            kit.slab(f"BlockRight{level}_{i}", x0, x0 + 2.2, TOWER_Y1 - 2.8, TOWER_Y1 - 0.6, z0, z0 + 2.2, p.wall)


def crown(kit, p):
    """Roof deck with the hoists, a solar canopy and a red light."""
    kit.slab("Roof", TOWER_X0 - 0.5, TOWER_X1 + 0.5, TOWER_Y0 - 0.5, TOWER_Y1 + 0.5, TOWER_TOP, TOWER_TOP + 0.5, p.steel)
    for i, x in enumerate((0.5, 9.5)):
        kit.slab(f"Hoist{i}", x - 1.2, x + 1.2, 0.0, 2.0, TOWER_TOP + 0.5, TOWER_TOP + 3.0, p.trim)
    for i in range(4):
        x = TOWER_X0 + 1.75 + i * 3.5
        kit.tilted_panel(f"Solar{i}", (x, 4.5, TOWER_TOP + 1.2), (3.3, 6.0, 0.08), 0.2, p.solar)
    kit.slab("Beacon", 4.6, 5.4, 0.6, 1.4, TOWER_TOP + 3.0, TOWER_TOP + 3.6, p.safety)
    kit.text("Sign", "GRAVITÉ", 1.2, (5.0, TOWER_Y0 - 0.45, TOWER_TOP - 2.5), p.trim, depth=0.08)


def transformer(kit, p):
    """Transformer on a plinth at the back left, behind a fence."""
    kit.slab("TransformerPlinth", -14.0, -7.0, 9.0, 14.5, GROUND, GROUND + 0.4, p.concrete)
    kit.slab("Transformer", -13.0, -8.0, 10.0, 13.5, GROUND + 0.4, GROUND + 3.2, p.steel)
    for i in range(4):
        x = -12.6 + i * 1.2
        kit.slab(f"Radiator{i}", x, x + 0.25, 9.6, 10.0, GROUND + 0.8, GROUND + 2.8, p.trim)
    kit.slab("FenceFront", -14.5, -6.5, 8.4, 8.5, GROUND, GROUND + 2.2, p.trim)
    kit.slab("FenceSide", -6.6, -6.5, 8.4, 15.0, GROUND, GROUND + 2.2, p.trim)


def pavilion(kit, p):
    """Timber control pavilion at the front left, glazed to the street, green roof."""
    x0, x1, y0, y1 = -14.0, -5.0, -11.0, -4.0
    top = GROUND + 3.4
    kit.slab("PavilionWalls", x0, x1, y0, y1, GROUND, top, p.timber)
    kit.slab("PavilionRoof", x0 - 0.4, x1 + 0.4, y0 - 0.4, y1 + 0.4, top, top + 0.3, p.sedum)
    kit.slab("PavilionWindow", x0 + 0.8, x1 - 0.8, y0 - 0.05, y0, GROUND + 0.9, GROUND + 2.6, p.glass)
    kit.slab("PavilionDoor", x1 - 0.05, x1, y0 + 1.5, y0 + 2.7, GROUND, GROUND + 2.2, p.trim)


def greenery(kit, p):
    """Hedge along the street with a gate, trees on the free corners."""
    hedge_y0, hedge_y1 = FRONT + 0.5, FRONT + 1.5
    kit.slab("HedgeLeft", -HALF_WIDTH + 0.5, -2.0, hedge_y0, hedge_y1, GROUND, GROUND + 1.4, p.leaves)
    kit.slab("HedgeRight", 4.0, HALF_WIDTH - 0.5, hedge_y0, hedge_y1, GROUND, GROUND + 1.4, p.leaves)
    kit.slab("Gate", -2.0, 4.0, hedge_y0 + 0.4, hedge_y0 + 0.5, GROUND, GROUND + 1.6, p.trim)
    for i, (x, y) in enumerate(((14.0, -12.0), (14.0, 13.0), (-2.0, 13.0))):
        kit.tree(f"Tree{i}", x, y, GROUND, 7.0, 2.4, p)


def scale_props(kit, p):
    kit.mannequin_standing(0.0, FRONT + 3.0, p)


if __name__ == "__main__":
    build(HERE, NAME, make, target=(0, 0, 14.0), distance=95, decorate=scale_props, street_y=FRONT - 6.0)
