# Vertical farm: a five-storey glazed growing tower on a timber frame, grow lights behind the glass,
# a rooftop greenhouse and solar panels, a farm shop and a cargo bike shelter on the street, a water
# tank and compost bins at the back. Supplies the nearest Local Hub with fresh food.
# Lot 3 x 3 cells (24 x 24 m): street at -Y.
import os
import sys

# No __pycache__ next to the shared kits in the repository.
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "common"))
from building_kit import CELL, build  # noqa: E402

NAME = "SolarpunkVerticalFarm01"

HALF = 1.5 * CELL                       # x and y from -12 to 12
FRONT, BACK = -HALF, HALF
GROUND = 0.15
TOWER_X0, TOWER_X1 = -9.0, 9.0
TOWER_Y0, TOWER_Y1 = -4.0, 9.0
STOREY = 4.0
STOREYS = 5
TOP = GROUND + STOREYS * STOREY


def make(kit, p):
    kit.slab("Lot", -HALF, HALF, FRONT, BACK, 0.0, GROUND, p.paving)
    tower(kit, p)
    greenhouse(kit, p)
    shop(kit, p)
    back_yard(kit, p)
    greenery(kit, p)


def tower(kit, p):
    """Glazed storeys between timber floors, grow racks and lights behind the glass, a stair core."""
    kit.slab("Core", TOWER_X1 - 4.0, TOWER_X1, TOWER_Y1 - 4.0, TOWER_Y1, GROUND, TOP + 1.0, p.wall)
    for level in range(STOREYS):
        z0 = GROUND + level * STOREY
        kit.slab(f"Floor{level}", TOWER_X0 - 0.3, TOWER_X1 + 0.3, TOWER_Y0 - 0.3, TOWER_Y1 + 0.3, z0, z0 + 0.4, p.timber)
        kit.slab(f"Glass{level}", TOWER_X0, TOWER_X1, TOWER_Y0, TOWER_Y1, z0 + 0.4, z0 + STOREY, p.glass)
        for i in range(4):
            x = TOWER_X0 + 1.0 + i * 3.2
            kit.slab(f"Rack{level}_{i}", x, x + 2.2, TOWER_Y0 - 0.08, TOWER_Y0 - 0.02, z0 + 0.8, z0 + STOREY - 0.6, p.leaves)
            kit.slab(f"Light{level}_{i}", x, x + 2.2, TOWER_Y0 - 0.1, TOWER_Y0 - 0.04, z0 + STOREY - 0.5, z0 + STOREY - 0.35, p.light)
    for x in (TOWER_X0, TOWER_X1):
        for y in (TOWER_Y0, TOWER_Y1):
            kit.slab(f"Post{int(x)}_{int(y)}", x - 0.25, x + 0.25, y - 0.25, y + 0.25, GROUND, TOP, p.timber)
    kit.slab("Roof", TOWER_X0 - 0.4, TOWER_X1 + 0.4, TOWER_Y0 - 0.4, TOWER_Y1 + 0.4, TOP, TOP + 0.4, p.timber)
    kit.text("Sign", "FERME", 1.0, ((TOWER_X0 + TOWER_X1) / 2, TOWER_Y0 - 0.15, TOP - 1.2), p.trim, depth=0.06)


def greenhouse(kit, p):
    """Rooftop greenhouse at the front, solar panels at the back."""
    z = TOP + 0.4
    kit.slab("GreenhouseBase", TOWER_X0 + 0.5, TOWER_X1 - 5.0, TOWER_Y0 + 0.5, TOWER_Y0 + 6.5, z, z + 0.4, p.steel)
    kit.slab("Greenhouse", TOWER_X0 + 0.7, TOWER_X1 - 5.2, TOWER_Y0 + 0.7, TOWER_Y0 + 6.3, z + 0.4, z + 3.0, p.glass)
    kit.slab("GreenhouseRidge", TOWER_X0 + 0.7, TOWER_X1 - 5.2, TOWER_Y0 + 3.3, TOWER_Y0 + 3.7, z + 3.0, z + 3.6, p.steel)
    for i in range(3):
        x = TOWER_X0 + 1.5 + i * 4.2
        kit.tilted_panel(f"Solar{i}", (x + 1.8, TOWER_Y1 - 2.5, z + 0.8), (4.0, 4.0, 0.08), 0.3, p.solar)


def shop(kit, p):
    """Farm shop on the street with an awning and crates, a cargo bike shelter with a green roof."""
    kit.slab("ShopAwning", TOWER_X0 - 0.5, 1.0, TOWER_Y0 - 2.5, TOWER_Y0, GROUND + 3.0, GROUND + 3.2, p.safety)
    for i in range(3):
        x = TOWER_X0 + 0.5 + i * 2.8
        kit.slab(f"Crate{i}", x, x + 2.0, TOWER_Y0 - 1.6, TOWER_Y0 - 0.6, GROUND, GROUND + 0.8, p.pallet)
        kit.slab(f"Produce{i}", x + 0.1, x + 1.9, TOWER_Y0 - 1.5, TOWER_Y0 - 0.7, GROUND + 0.8, GROUND + 1.0, p.leaves)
    kit.slab("BikeShelterRoof", 3.0, 9.5, FRONT + 1.5, FRONT + 5.0, GROUND + 2.4, GROUND + 2.6, p.sedum)
    for x in (3.2, 9.3):
        for y in (FRONT + 1.7, FRONT + 4.8):
            kit.slab(f"BikePost{int(x)}_{int(y)}", x - 0.1, x + 0.1, y - 0.1, y + 0.1, GROUND, GROUND + 2.4, p.steel)


def back_yard(kit, p):
    """Rainwater tank and compost bins behind the tower."""
    kit.tube("WaterTank", [(-8.0, 10.5, GROUND), (-8.0, 10.5, GROUND + 4.0)], 1.3, p.steel, sides=12)
    for i in range(3):
        x = -4.5 + i * 2.0
        kit.slab(f"Compost{i}", x, x + 1.6, 10.0, 11.5, GROUND, GROUND + 1.2, p.timber)


def greenery(kit, p):
    """Hedge along the street with an opening for the shop, trees on the corners."""
    hedge_y0, hedge_y1 = FRONT + 0.3, FRONT + 1.1
    kit.slab("HedgeLeft", -HALF + 0.3, -8.0, hedge_y0, hedge_y1, GROUND, GROUND + 1.2, p.leaves)
    kit.slab("HedgeRight", 10.0, HALF - 0.3, hedge_y0, hedge_y1, GROUND, GROUND + 1.2, p.leaves)
    for i, (x, y) in enumerate(((-10.5, -9.5), (10.5, 10.5))):
        kit.tree(f"Tree{i}", x, y, GROUND, 6.0, 2.2, p)


def scale_props(kit, p):
    kit.mannequin_standing(0.0, FRONT + 3.0, p)


if __name__ == "__main__":
    build(HERE, NAME, make, target=(0, 0, 8.0), distance=60, decorate=scale_props, street_y=FRONT - 6.0)
