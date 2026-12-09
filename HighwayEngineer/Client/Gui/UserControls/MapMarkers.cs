using Acrux.Cartography.Maps;
using Acrux.Cartography;
using System;
using System.Collections.Generic;
using Acrux.Controls;
using Acrux.Core;
using Acrux.Core.Invalidation;
using Acrux.Core.PropertySystem;
using Acrux.Layout;
using Acrux.Rendering;
using Acrux.ScreenSpace;
using Sandbox.ModAPI;
using HighwayEngineer.Client.Maps;
using VRage.Game;
using VRage.Game.ModAPI;
using VRage.Utils;
using VRage;
using VRageMath;

namespace HighwayEngineer.Client.Gui.UserControls
{
    public sealed class PlanetWaypointMarker
    {
        public int Hash;
        public string Name;
        public string ElevationText;
        public Vector2 ScreenPosition;
        public Color Color;
        public bool IsLastCreated;
        public bool IsIntersection;
        public bool AnyGpsShown;
        public readonly List<int> GpsHashes = new List<int>();
    }

    /// <summary>
    /// Where a draft segment's middle is on screen, for marks drawn beside the road: the control
    /// places each one clear of the drawn road, at its own size and the map's scale.
    /// </summary>
    public struct RoadSegmentSide
    {
        /// <summary>The segment's midpoint on screen.</summary>
        public Vector2 Anchor;
        /// <summary>Unit screen direction across the road, towards the side the grade label is on.</summary>
        public Vector2 Normal;
        /// <summary>Half the drawn road's width on screen, in pixels.</summary>
        public float HalfWidth;

        /// <summary>Centre of a mark reaching <paramref name="extent"/> towards the road, <paramref name="gap"/> clear of its edge.</summary>
        public Vector2 Beside(bool labelSide, float extent, float gap)
        {
            return Anchor + (labelSide ? Normal : -Normal) * (HalfWidth + gap + extent);
        }
    }

    public struct RoadSegmentLabel
    {
        public RoadSegmentSide Side;
        public string Text;
    }

    /// <summary>The bridge badge beside a draft segment, opposite its grade label: click to switch it between bridge and road.</summary>
    public struct RoadBridgeToggle
    {
        /// <summary>The segment's end node.</summary>
        public int Segment;
        public RoadSegmentSide Side;
        public bool IsBridge;
        /// <summary>A bridge the server would refuse (too short or steep).</summary>
        public bool IsInvalid;
    }

    public sealed class PlanetTradeStationMarker
    {
        public long StationId;
        public long FactionId;
        public string Name;
        public string FullName;
        public string FactionName;
        public string FullFactionName;
        public string FactionTag;
        public string FactionDescription;
        public string RelationshipName;
        public int Reputation;
        public string Icon;
        public Vector2 ScreenPosition;
        public Color BackgroundColor;
        public Color IconColor;
        public Color RelationshipColor;
        public float MaximumIconSize = float.PositiveInfinity;
        public bool AnyGpsShown;
        public readonly List<int> GpsHashes = new List<int>();
        internal bool UsedThisFrame;
    }

    /// <summary>A Road Logistic Depot on the planner map, badged with its faction's logo.</summary>
    public sealed class RoadDepotMarker
    {
        public long GridId;
        public Vector2 ScreenPosition;
        public string Icon;
        public Color IconColor;
        public Color BackgroundColor;
        public string FactionName;
        /// <summary>The current draft's delivery goes here.</summary>
        public bool UsedByDraft;
    }

    public sealed class PlanetPlayerMarker
    {
        public bool Visible;
        public Vector2 ScreenPosition;
        public float Rotation;
    }
}
