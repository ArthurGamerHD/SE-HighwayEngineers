using System;
using System.Collections.Generic;
using Generated;
using HighwayEngineer.Common.Networking;
using Sandbox.ModAPI;

namespace HighwayEngineer.Client
{
    public partial class HighwayEngineerClientComponent
    {
        long _watchedWorkPlanet;
        // Open work lists (the full-screen planner and LCDs) and the planet each shows; the server
        // sends one planet per player, the one asked for last.
        readonly Dictionary<object, long> _workWatchers = new Dictionary<object, long>();

        /// <summary>The latest work-in-progress list of the planet being watched; null before the first arrives.</summary>
        public static PacketRoadWorkList RoadWork { get; private set; }

        /// <summary>A new work list arrived (game thread).</summary>
        public static event Action<PacketRoadWorkList> RoadWorkChanged;

        /// <summary>
        /// <paramref name="owner"/> (an open work list) shows <paramref name="planetId"/>: the server
        /// sends its work in progress now and whenever it changes, through <see cref="RoadWorkChanged"/>.
        /// </summary>
        public void WatchRoadWork(object owner, long planetId)
        {
            if (owner == null || planetId == 0)
            {
                UnwatchRoadWork(owner);
                return;
            }
            long current;
            if (_workWatchers.TryGetValue(owner, out current) && current == planetId && _watchedWorkPlanet == planetId)
                return;
            _workWatchers[owner] = planetId;
            SendWorkWatch(planetId);
        }

        /// <summary><paramref name="owner"/>'s work list closed; the updates stop when none is open.</summary>
        public void UnwatchRoadWork(object owner)
        {
            if (owner == null || !_workWatchers.Remove(owner)) return;
            long next = 0;
            foreach (long planet in _workWatchers.Values)
                next = planet;
            if (next != _watchedWorkPlanet)
                SendWorkWatch(next);
        }

        void SendWorkWatch(long planetId)
        {
            _watchedWorkPlanet = planetId;
            if (RoadWork != null && RoadWork.PlanetId != planetId)
                RoadWork = null;
            var packet = new PacketRoadWorkWatch { PlanetId = planetId };
            if (MyAPIGateway.Session.IsServer && HighwayEngineerSessionComponent.Server != null)
                HighwayEngineerSessionComponent.Server.HandleLocalRoadWorkWatch(packet);
            else
                HighwayEngineerSessionComponent.NetworkManager.TransmitToServer(packet, false);
        }

        void ResetRoadWork()
        {
            _workWatchers.Clear();
            _watchedWorkPlanet = 0;
            RoadWork = null;
            RoadWorkChanged = null;
        }

        [NetworkCallback(typeof(PacketRoadWorkList), NetworkCallbackFilter.FromServer | NetworkCallbackFilter.IsClient)]
        public void HandleRoadWorkList(PacketRoadWorkList packet)
        {
            HandleLocalRoadWorkList(packet);
        }

        public void HandleLocalRoadWorkList(PacketRoadWorkList packet)
        {
            // A list still on its way after the planet changed or the list closed.
            if (packet == null || packet.PlanetId != _watchedWorkPlanet) return;
            RoadWork = packet;
            Action<PacketRoadWorkList> changed = RoadWorkChanged;
            if (changed != null) changed(packet);
        }
    }
}
