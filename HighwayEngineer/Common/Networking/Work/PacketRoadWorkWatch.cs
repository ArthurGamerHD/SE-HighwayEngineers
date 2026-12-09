using Generated;
using ProtoBuf;

namespace HighwayEngineer.Common.Networking
{
    /// <summary>
    /// Client to server: send this player the work in progress on a planet, now and as it changes;
    /// 0 stops the updates (the list was closed).
    /// </summary>
    [ProtoContract]
    [NetworkPayload(18)]
    public sealed partial class PacketRoadWorkWatch
    {
        [ProtoMember(1)] public long PlanetId;
    }
}
