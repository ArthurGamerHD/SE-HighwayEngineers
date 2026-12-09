using System.Collections.Generic;
using ProtoBuf;

namespace HighwayEngineer.Common.Roads
{
    /// <summary>What a work-in-progress alteration of a planet is.</summary>
    public enum RoadWorkKind
    {
        Road = 0,
        Bridge = 1,
        Repair = 2,
        Bulldoze = 3
    }

    /// <summary>Where a work-in-progress alteration is; the client shows each one by its own text.</summary>
    public enum RoadWorkStage
    {
        /// <summary>A contract waiting for its items in the delivery zone (progress: delivered share).</summary>
        WaitingForDelivery = 0,
        /// <summary>Delivered; the remaining credits could not be charged yet.</summary>
        AwaitingPayment = 1,
        /// <summary>Paid; waiting for the build before it to finish.</summary>
        Queued = 2,
        /// <summary>The planet's road surface is being pushed (no progress known).</summary>
        BuildingRoad = 3,
        /// <summary>Old voxel edits along the road are being dropped.</summary>
        ResettingTerrain = 4,
        /// <summary>The bridges are being planned on the terrain the road left.</summary>
        PlanningBridges = 5,
        /// <summary>Bridge Step of Steps is being built (progress: its voxel chunks).</summary>
        BuildingBridge = 6,
        /// <summary>A repair is repaving its roads.</summary>
        Repairing = 7,
        /// <summary>A repair is rebuilding bridge Step of Steps.</summary>
        RebuildingBridge = 8,
        /// <summary>A bulldoze is removing its roads and bridges.</summary>
        Removing = 9
    }

    /// <summary>One work-in-progress alteration of a planet, as every player sees it.</summary>
    [ProtoContract]
    public sealed class RoadWorkInfo
    {
        [ProtoMember(1)] public long Id;
        [ProtoMember(2)] public RoadWorkKind Kind;
        [ProtoMember(3)] public RoadWorkStage Stage;
        [ProtoMember(4)] public long PlanetId;
        /// <summary>The player who ordered it.</summary>
        [ProtoMember(5)] public string OwnerName;
        /// <summary>0..1 through the current stage; negative when it cannot be known.</summary>
        [ProtoMember(6)] public float Progress = -1f;
        /// <summary>1-based step of the stage (bridge k of n); 0 when it has none.</summary>
        [ProtoMember(7)] public int Step;
        [ProtoMember(8)] public int Steps;
        [ProtoMember(9)] public int SegmentCount;
        /// <summary>Seconds since the work started running; 0 while it waits.</summary>
        [ProtoMember(10)] public float ElapsedSeconds;
        /// <summary>1-based step of the whole job the current stage is (each bridge is its own step); 0 while it waits.</summary>
        [ProtoMember(11)] public int JobStep;
        /// <summary>How many steps the job has; 0 when not known yet.</summary>
        [ProtoMember(12)] public int JobSteps;
        /// <summary>Parts of the current stage finished (a bridge's segments, the bridges planned), out of <see cref="Parts"/>.</summary>
        [ProtoMember(13)] public int PartsDone;
        /// <summary>0 when the stage has no parts.</summary>
        [ProtoMember(14)] public int Parts;
        /// <summary>Estimated seconds left in the current stage, from its rate so far; negative when unknown.</summary>
        [ProtoMember(15)] public float StageSecondsLeft = -1f;
    }

    /// <summary>A stage's progress, read from any thread while it runs.</summary>
    public interface IRoadWorkProgress
    {
        /// <summary>0..1 through the stage.</summary>
        double Fraction { get; }
        /// <summary>Parts finished, out of <see cref="Parts"/> (0 for none).</summary>
        int PartsDone { get; }
        int Parts { get; }
    }
}
