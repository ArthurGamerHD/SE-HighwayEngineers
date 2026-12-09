using System.Collections.Generic;
using Generated;
using ProtoBuf;
using HighwayEngineer.Common.Roads;

namespace HighwayEngineer.Common.Networking
{
    /// <summary>Server to a watching client: every work-in-progress alteration of a planet.</summary>
    [ProtoContract]
    [NetworkPayload(19)]
    public sealed partial class PacketRoadWorkList
    {
        [ProtoMember(1)] public long PlanetId;
        [ProtoMember(2)] public List<RoadWorkInfo> Items = new List<RoadWorkInfo>();
    }
}
