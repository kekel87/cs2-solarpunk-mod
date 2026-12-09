# Tank yard: energy stored as a gas. An electrolyser / compressor hall with solar roof, three tall
# storage tanks and a sphere joined by pipe racks, a transformer behind a fence, trees and a hedge.
# Model of the green hydrogen and compressed air storages.
# Lot 6 x 4 cells (48 x 32 m): street at -Y.
import os
import sys

import bpy

# No __pycache__ next to the shared kits in the repository.
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "common"))
from building_kit import CELL, build  # noqa: E402

NAME = "SolarpunkTankYard01"

HALF_WIDTH = 3 * CELL                   # x from -24 to 24
FRONT, BACK = -2 * CELL, 2 * CELL       # y from -16 (street) to 16
GROUND = 0.15
TANK_RADIUS = 2.6
TANK_HEIGHT = 13.0
TANKS = ((4.0, 6.0), (11.0, 6.0), (18.0, 6.0))
SPHERE = (17.0, -7.0, 6.2)


def make(kit, p):
    kit.slab("Lot", -HALF_WIDTH, HALF_WIDTH, FRONT, BACK, 0.0, GROUND, p.paving)
    hall(kit, p)
    tanks(kit, p)
    pipes(kit, p)
    transformer(kit, p)
    greenery(kit, p)


def hall(kit, p):
    """Electrolyser hall at the front left: glazed to the street, solar roof, vents."""
    x0, x1, y0, y1 = -20.0, -4.0, -11.0, 2.0
    top = GROUND + 6.0
    kit.slab("HallWalls", x0, x1, y0, y1, GROUND, top, p.wall)
    kit.slab("HallRoof", x0 - 0.4, x1 + 0.4, y0 - 0.4, y1 + 0.4, top, top + 0.3, p.steel)
    kit.slab("HallWindow", x0 + 1.0, x1 - 5.0, y0 - 0.05, y0, GROUND + 1.0, top - 1.2, p.glass)
    kit.slab("HallDoor", x1 - 4.0, x1 - 1.0, y0 - 0.05, y0, GROUND, GROUND + 4.0, p.trim)
    for i in range(5):
        x = x0 + 1.6 + i * 3.2
        kit.tilted_panel(f"Solar{i}", (x, (y0 + y1) / 2, top + 0.9), (3.0, y1 - y0 - 1.0, 0.08), 0.2, p.solar)
    for i in range(3):
        x = x0 + 3.0 + i * 5.0
        kit.slab(f"Vent{i}", x, x + 1.0, y1 - 2.0, y1 - 1.0, top + 0.3, top + 1.8, p.trim)
    kit.text("Sign", "H2", 1.2, ((x0 + x1) / 2 + 4.0, y0 - 0.08, top - 1.0), p.trim, depth=0.06)


def tanks(kit, p):
    """Three vertical tanks on plinths with a safety band, and a sphere on legs."""
    for i, (x, y) in enumerate(TANKS):
        kit.tube(f"Tank{i}", [(x, y, GROUND + 0.6), (x, y, GROUND + 0.6 + TANK_HEIGHT)], TANK_RADIUS, p.steel, sides=16)
        kit.tube(f"TankBand{i}", [(x, y, GROUND + 5.0), (x, y, GROUND + 5.5)], TANK_RADIUS + 0.05, p.safety, sides=16)
        kit.slab(f"TankPlinth{i}", x - 3.0, x + 3.0, y - 3.0, y + 3.0, GROUND, GROUND + 0.6, p.concrete)
        kit.tube(f"TankCap{i}", [(x, y, GROUND + 0.6 + TANK_HEIGHT), (x, y, GROUND + 1.2 + TANK_HEIGHT)],
                 TANK_RADIUS * 0.6, p.trim, sides=12)
    x, y, z = SPHERE
    for i, (dx, dy) in enumerate(((-2.5, -2.5), (2.5, -2.5), (-2.5, 2.5), (2.5, 2.5))):
        kit.slab(f"SphereLeg{i}", x + dx - 0.3, x + dx + 0.3, y + dy - 0.3, y + dy + 0.3, GROUND, z, p.steel)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=8, radius=4.2, location=(x, y, z + 1.0))
    bpy.context.object.name = "Sphere"
    kit._keep(bpy.context.object, p.wall)


def pipes(kit, p):
    """Pipe rack from the hall to the tanks and the sphere."""
    kit.tube("PipeMain", [(-4.0, -1.0, GROUND + 4.0), (20.0, -1.0, GROUND + 4.0)], 0.35, p.trim, sides=8)
    for i, (x, y) in enumerate(TANKS):
        kit.tube(f"PipeTank{i}", [(x, -1.0, GROUND + 4.0), (x, y - TANK_RADIUS, GROUND + 4.0)], 0.25, p.trim, sides=8)
    kit.tube("PipeSphere", [(17.0, -1.0, GROUND + 4.0), (17.0, -3.2, GROUND + 4.0)], 0.25, p.trim, sides=8)
    for i, x in enumerate((-2.0, 6.0, 14.0, 20.0)):
        kit.slab(f"RackPost{i}", x - 0.2, x + 0.2, -1.2, -0.8, GROUND, GROUND + 4.0, p.steel)


def transformer(kit, p):
    """Transformer on a plinth at the back left, behind a fence."""
    kit.slab("TransformerPlinth", -22.0, -15.0, 9.0, 14.5, GROUND, GROUND + 0.4, p.concrete)
    kit.slab("Transformer", -21.0, -16.0, 10.0, 13.5, GROUND + 0.4, GROUND + 3.2, p.steel)
    for i in range(4):
        x = -20.6 + i * 1.2
        kit.slab(f"Radiator{i}", x, x + 0.25, 9.6, 10.0, GROUND + 0.8, GROUND + 2.8, p.trim)
    kit.slab("FenceFront", -22.5, -14.5, 8.4, 8.5, GROUND, GROUND + 2.2, p.trim)
    kit.slab("FenceSide", -14.6, -14.5, 8.4, 15.0, GROUND, GROUND + 2.2, p.trim)


def greenery(kit, p):
    """Hedge along the street with a gate, trees on the free corners."""
    hedge_y0, hedge_y1 = FRONT + 0.5, FRONT + 1.5
    kit.slab("HedgeLeft", -HALF_WIDTH + 0.5, -3.0, hedge_y0, hedge_y1, GROUND, GROUND + 1.4, p.leaves)
    kit.slab("HedgeRight", 3.0, HALF_WIDTH - 0.5, hedge_y0, hedge_y1, GROUND, GROUND + 1.4, p.leaves)
    kit.slab("Gate", -3.0, 3.0, hedge_y0 + 0.4, hedge_y0 + 0.5, GROUND, GROUND + 1.6, p.trim)
    for i, (x, y) in enumerate(((-22.0, -12.0), (22.0, -12.0), (-8.0, 13.0), (22.0, 13.0))):
        kit.tree(f"Tree{i}", x, y, GROUND, 7.0, 2.6, p)


def scale_props(kit, p):
    kit.mannequin_standing(0.0, FRONT + 3.0, p)


if __name__ == "__main__":
    build(HERE, NAME, make, target=(0, 0, 5.0), distance=70, decorate=scale_props, street_y=FRONT - 6.0)
