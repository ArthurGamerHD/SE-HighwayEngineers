using Adk.Mvvm;
using System;
using System.Collections.Generic;
using System.Globalization;
using HighwayEngineer.Common.Helpers;
using HighwayEngineer.Common.Networking;
using HighwayEngineer.Common.Roads;
using VRageMath;

namespace HighwayEngineer.Client.Apps.Work
{
    /// <summary>One row of the work list: what it is, who ordered it, where it is and how far.</summary>
    internal sealed class WorkItemViewModel : ObservableObject
    {
        // Preview rows: a bridge mid-build, a road push (no progress known), a contract waiting for its items.
        [PreviewWith("HighwayEngineer_Icon_Bridge", "HighwayEngineer_Icon_Road", "HighwayEngineer_Icon_Road")]
        public string Icon { get; set; }
        [PreviewWith("Bridge (4 segments)", "Road (12 segments)", "Road (7 segments)")]
        public string Title { get; set; }
        [PreviewWith("Doruaraebe_", "Arthur", "Astronaut")]
        public string Owner { get; set; }
        [PreviewWith("Step 4 of 5: Building bridge 1 of 2", "Step 1 of 5: Building the road", "Waiting for delivery")]
        public string StageText { get; set; }
        [PreviewWith("#FFF5C650", "#FFF5C650", "#FFAAB6BE")]
        public Color StageColor { get; set; }
        /// <summary>"40%", or empty when the stage's progress is unknown.</summary>
        [PreviewWith("40%", "", "62%")]
        public string Percent { get; set; }
        [PreviewWith(0.4f, 0f, 0.62f)]
        public float Progress { get; set; }
        [PreviewWith(true, true, true)]
        public bool HasProgress { get; set; }
        /// <summary>Running with no progress known: the bar moves on its own.</summary>
        [PreviewWith(false, true, false)]
        public bool Indeterminate { get; set; }
        string _elapsed = string.Empty;
        [PreviewWith("1:12", "0:09", "")]
        public string Elapsed { get { return _elapsed; } set { RaiseAndSetIfChanged(ref _elapsed, value, nameof(Elapsed)); } }
        /// <summary>The stage's parts, e.g. "3 of 9 segments done"; empty when it has none.</summary>
        [PreviewWith("3 of 9 segments done", "", "")]
        public string PartsText { get; set; }
        string _timeLeft = string.Empty;
        /// <summary>"About 0:35 left" while the stage's rate allows an estimate.</summary>
        [PreviewWith("About 0:48 left", "", "")]
        public string TimeLeft { get { return _timeLeft; } set { RaiseAndSetIfChanged(ref _timeLeft, value, nameof(TimeLeft)); } }
        [PreviewWith(true, false, false)]
        public bool HasDetail => !string.IsNullOrEmpty(PartsText) || !string.IsNullOrEmpty(_timeLeft) || SecondsLeft >= 0f;

        internal float ElapsedSeconds;
        internal float SecondsLeft = -1f;
        internal bool Running;
    }

    /// <summary>
    /// The planner's work-in-progress list for the planet it shows. While open it watches that
    /// planet's work on the server (<see cref="HighwayEngineerClientComponent.WatchRoadWork"/>); the
    /// planner calls <see cref="Tick"/> to follow the focused planet and keep the elapsed times running.
    /// </summary>
    internal sealed class WorkListViewModel : ObservableObject
    {
        static readonly Color WaitingColor = new Color(170, 182, 190);
        static readonly Color RunningColor = new Color(245, 198, 80);
        static readonly IReadOnlyList<WorkItemViewModel> NoItems = new WorkItemViewModel[0];

        IReadOnlyList<WorkItemViewModel> _items = NoItems;
        string _status = string.Empty;
        bool _open;
        long _planetId;
        DateTime _receivedUtc;

        [PreviewWith(3)]
        public IReadOnlyList<WorkItemViewModel> Items
        {
            get { return _items; }
            private set { RaiseAndSetIfChanged(ref _items, value, nameof(Items)); }
        }

        /// <summary>Shown instead of the list: no planet, waiting for the server, or nothing in progress.</summary>
        public string Status
        {
            get { return _status; }
            private set
            {
                if (RaiseAndSetIfChanged(ref _status, value, nameof(Status)))
                    RaisePropertyChanged<bool>(nameof(HasStatus));
            }
        }

        public bool HasStatus => !string.IsNullOrEmpty(_status);

        float _maxListHeight = 320f;

        /// <summary>The list's tallest, so it scrolls instead of running off a small screen; set by the planner's layout.</summary>
        [PreviewWith(320f)]
        public float MaxListHeight
        {
            get { return _maxListHeight; }
            set { RaiseAndSetIfChanged(ref _maxListHeight, Math.Max(40f, value), nameof(MaxListHeight)); }
        }

        /// <summary>The list opened on <paramref name="planetId"/>.</summary>
        public void Open(long planetId)
        {
            if (!_open)
            {
                _open = true;
                HighwayEngineerClientComponent.RoadWorkChanged += OnRoadWorkChanged;
            }
            _planetId = -1;
            Follow(planetId);
        }

        public void Close()
        {
            if (!_open) return;
            _open = false;
            HighwayEngineerClientComponent.RoadWorkChanged -= OnRoadWorkChanged;
            HighwayEngineerClientComponent client = HighwayEngineerSessionComponent.Client;
            if (client != null) client.UnwatchRoadWork(this);
        }

        /// <summary>About twice a second while the planner runs: follows the focused planet and ages the running rows.</summary>
        public void Tick(long planetId)
        {
            if (!_open) return;
            Follow(planetId);
            double since = (DateTime.UtcNow - _receivedUtc).TotalSeconds;
            foreach (WorkItemViewModel item in _items)
                if (item.Running)
                {
                    item.Elapsed = FormatElapsed(item.ElapsedSeconds + since);
                    if (item.SecondsLeft >= 0f)
                        item.TimeLeft = TimeLeftText(item.SecondsLeft - since);
                }
        }

        void Follow(long planetId)
        {
            if (planetId == _planetId) return;
            _planetId = planetId;
            Items = NoItems;
            HighwayEngineerClientComponent client = HighwayEngineerSessionComponent.Client;
            if (planetId == 0 || client == null)
            {
                if (client != null) client.UnwatchRoadWork(this);
                Status = LocHelper.GetLoc("HighwayEngineer_Work_NoPlanet");
                return;
            }
            Status = LocHelper.GetLoc("HighwayEngineer_Work_Loading");
            client.WatchRoadWork(this, planetId);
            PacketRoadWorkList known = HighwayEngineerClientComponent.RoadWork;
            if (known != null && known.PlanetId == planetId)
                Show(known);
        }

        void OnRoadWorkChanged(PacketRoadWorkList list)
        {
            if (_open && list != null && list.PlanetId == _planetId)
                Show(list);
        }

        void Show(PacketRoadWorkList list)
        {
            _receivedUtc = DateTime.UtcNow;
            var items = new List<WorkItemViewModel>();
            // Running work first (negative ids), then waiting contracts, oldest first.
            var sorted = new List<RoadWorkInfo>(list.Items);
            sorted.Sort((a, b) => a.Id < 0 != b.Id < 0 ? (a.Id < 0 ? -1 : 1) : Math.Abs(a.Id).CompareTo(Math.Abs(b.Id)));
            foreach (RoadWorkInfo info in sorted)
                items.Add(Row(info));
            Items = items;
            Status = items.Count == 0 ? LocHelper.GetLoc("HighwayEngineer_Work_Empty") : string.Empty;
        }

        static WorkItemViewModel Row(RoadWorkInfo info)
        {
            bool running = IsRunning(info.Stage);
            bool known = info.Progress >= 0f;
            return new WorkItemViewModel
            {
                Icon = Icon(info.Kind),
                Title = Title(info),
                Owner = info.OwnerName ?? string.Empty,
                StageText = StageText(info),
                StageColor = running ? RunningColor : WaitingColor,
                Percent = known ? Math.Floor(info.Progress * 100f).ToString("0", CultureInfo.InvariantCulture) + "%" : string.Empty,
                Progress = known ? info.Progress : 0f,
                HasProgress = known || running,
                Indeterminate = running && !known,
                Running = running,
                ElapsedSeconds = info.ElapsedSeconds,
                Elapsed = running ? FormatElapsed(info.ElapsedSeconds) : string.Empty,
                PartsText = PartsText(info),
                SecondsLeft = running ? info.StageSecondsLeft : -1f,
                TimeLeft = running && info.StageSecondsLeft >= 0f ? TimeLeftText(info.StageSecondsLeft) : string.Empty
            };
        }

        static string PartsText(RoadWorkInfo info)
        {
            if (info.Parts <= 0) return string.Empty;
            switch (info.Stage)
            {
                case RoadWorkStage.BuildingBridge:
                case RoadWorkStage.RebuildingBridge:
                    return LocHelper.Format("HighwayEngineer_Work_Parts_Segments", info.PartsDone, info.Parts);
                case RoadWorkStage.PlanningBridges:
                    return LocHelper.Format("HighwayEngineer_Work_Parts_Planned", info.PartsDone, info.Parts);
                default:
                    return string.Empty;
            }
        }

        /// <summary>"About 0:35 left"; at the end of the estimate it stays at 0:00 until the next update.</summary>
        static string TimeLeftText(double seconds)
        {
            return LocHelper.Format("HighwayEngineer_Work_TimeLeft", FormatElapsed(Math.Max(0.0, Math.Ceiling(seconds))));
        }

        static bool IsRunning(RoadWorkStage stage)
        {
            return stage != RoadWorkStage.WaitingForDelivery && stage != RoadWorkStage.AwaitingPayment &&
                   stage != RoadWorkStage.Queued;
        }

        static string Icon(RoadWorkKind kind)
        {
            switch (kind)
            {
                case RoadWorkKind.Bridge: return "HighwayEngineer_Icon_Bridge";
                case RoadWorkKind.Repair: return "HighwayEngineer_Icon_Roller";
                case RoadWorkKind.Bulldoze: return "HighwayEngineer_Icon_Bulldoze";
                default: return "HighwayEngineer_Icon_Road";
            }
        }

        static string Title(RoadWorkInfo info)
        {
            switch (info.Kind)
            {
                case RoadWorkKind.Bridge:
                    return LocHelper.Format(info.SegmentCount == 1 ? "HighwayEngineer_Work_Kind_Bridge_One" : "HighwayEngineer_Work_Kind_Bridge_Many", info.SegmentCount);
                case RoadWorkKind.Repair:
                    return LocHelper.GetLoc("HighwayEngineer_Work_Kind_Repair");
                case RoadWorkKind.Bulldoze:
                    return LocHelper.GetLoc("HighwayEngineer_Work_Kind_Bulldoze");
                default:
                    return LocHelper.Format(info.SegmentCount == 1 ? "HighwayEngineer_Work_Kind_Road_One" : "HighwayEngineer_Work_Kind_Road_Many", info.SegmentCount);
            }
        }

        /// <summary>The stage, with the job's step when it runs: "Step 4 of 5: Building bridge 1 of 2".</summary>
        static string StageText(RoadWorkInfo info)
        {
            string key = StageKey(info.Stage);
            string stage = info.Steps > 0 ? LocHelper.Format(key, info.Step, info.Steps) : LocHelper.Format(key, 0, 0);
            return info.JobStep > 0 && info.JobSteps > 1
                ? LocHelper.Format("HighwayEngineer_Work_Step", info.JobStep, info.JobSteps, stage)
                : stage;
        }

        static string StageKey(RoadWorkStage stage)
        {
            switch (stage)
            {
                case RoadWorkStage.WaitingForDelivery: return "HighwayEngineer_Work_Stage_WaitingForDelivery";
                case RoadWorkStage.AwaitingPayment: return "HighwayEngineer_Work_Stage_AwaitingPayment";
                case RoadWorkStage.Queued: return "HighwayEngineer_Work_Stage_Queued";
                case RoadWorkStage.BuildingRoad: return "HighwayEngineer_Work_Stage_BuildingRoad";
                case RoadWorkStage.ResettingTerrain: return "HighwayEngineer_Work_Stage_ResettingTerrain";
                case RoadWorkStage.PlanningBridges: return "HighwayEngineer_Work_Stage_PlanningBridges";
                case RoadWorkStage.BuildingBridge: return "HighwayEngineer_Work_Stage_BuildingBridge";
                case RoadWorkStage.Repairing: return "HighwayEngineer_Work_Stage_Repairing";
                case RoadWorkStage.RebuildingBridge: return "HighwayEngineer_Work_Stage_RebuildingBridge";
                default: return "HighwayEngineer_Work_Stage_Removing";
            }
        }

        /// <summary>"0:42", "12:05" or "1:02:10".</summary>
        static string FormatElapsed(double seconds)
        {
            var time = TimeSpan.FromSeconds(Math.Max(0.0, Math.Floor(seconds)));
            return time.TotalHours >= 1.0
                ? ((int)time.TotalHours).ToString(CultureInfo.InvariantCulture) + ":" + time.Minutes.ToString("00", CultureInfo.InvariantCulture) + ":" + time.Seconds.ToString("00", CultureInfo.InvariantCulture)
                : time.Minutes.ToString(CultureInfo.InvariantCulture) + ":" + time.Seconds.ToString("00", CultureInfo.InvariantCulture);
        }
    }
}
