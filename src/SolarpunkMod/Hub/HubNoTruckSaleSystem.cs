using System.Reflection;
using Game;
using Game.Buildings;
using Game.Common;
using Game.Companies;
using Game.Economy;
using Game.Routes;
using Game.Simulation;
using Game.Tools;
using Unity.Entities;
using PrefabRef = Game.Prefabs.PrefabRef;

namespace SolarpunkMod.Hub
{
    /// <summary>
    /// A Local Hub never sells by truck (plan 016). The game counts any cargo station with stock as a
    /// seller (ResourcePathfindSetup.SetupResourceSellerJob, Import flag): any company of the city would
    /// send its van to buy at the hub. The hub sells to its own neighbourhood by bike or small vehicle
    /// (HubSaleSystem), before any search. Here the game's seller query is rebuilt once, as the game
    /// builds it (ResourcePathfindSetup.cs:662-681), plus GarbageFacility in None: the hub has one, no
    /// vanilla seller does, so hubs leave the seller search and nothing else changes (a garbage facility
    /// on our siding leaves it too, it stores garbage only). The game keeps the query for the session;
    /// nothing is saved, and without the mod the game builds its own again.
    /// Breaks silently if a game update changes its seller query (our copy replaces the new one), or if
    /// another mod replaces the same private field (the last one written wins).
    /// </summary>
    public partial class HubNoTruckSaleSystem : GameSystemBase
    {
        protected override void OnCreate()
        {
            base.OnCreate();
            Enabled = false;
            const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            var pathfindSetupSystem = World.GetOrCreateSystemManaged<PathfindSetupSystem>();
            var resourceSetup = typeof(PathfindSetupSystem).GetField("m_ResourcePathfindSetup", privateInstance)?.GetValue(pathfindSetupSystem);
            var sellerQueryField = resourceSetup?.GetType().GetField("m_ResourceSellerQuery", privateInstance);
            if (sellerQueryField == null)
            {
                Mod.Log.Error("Local Hub: the game's seller query was not found, hubs may still sell by truck");
                return;
            }
            sellerQueryField.SetValue(resourceSetup, pathfindSetupSystem.GetSetupQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<PrefabRef>(),
                    ComponentType.ReadOnly<Resources>(),
                },
                Any = new[]
                {
                    ComponentType.ReadOnly<StorageCompany>(),
                    ComponentType.ReadOnly<CargoTransportStation>(),
                    ComponentType.ReadOnly<ResourceSeller>(),
                },
                None = new[]
                {
                    ComponentType.ReadOnly<ShipStop>(),
                    ComponentType.ReadOnly<AirplaneStop>(),
                    ComponentType.ReadOnly<TrainStop>(),
                    ComponentType.ReadOnly<Deleted>(),
                    ComponentType.ReadOnly<Destroyed>(),
                    ComponentType.ReadOnly<Temp>(),
                    ComponentType.ReadOnly<GarbageFacility>(),
                },
            }));
            Mod.Log.Info("Local Hub: hubs removed from the game's seller search");
        }

        protected override void OnUpdate()
        {
        }
    }
}
