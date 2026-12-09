using System;
using System.Collections.Generic;
using System.Globalization;
using HighwayEngineer.Common.Networking;
using HighwayEngineer.Common.Roads;
using HighwayEngineer.Server.Helpers;
using Sandbox.ModAPI;
using VRage.Game.ModAPI;
using VRage.Utils;

namespace HighwayEngineer.Server.Contracts
{
    /// <summary>
    /// The work in progress on each planet (game thread): the running builds, repairs and bulldozes
    /// report their stage here, and contracts still waiting come from <see cref="Waiting"/>. Players
    /// with the planner's work list open get the list of their planet about once a second while it
    /// changes, and the server log gets each stage and every tenth of a stage's progress.
    /// </summary>
    public sealed class RoadWorkTracker
    {
        const int SendIntervalFrames = 60;
        // Watching is cheap, but each one is answered with a list.
        readonly RateLimiter _watchLimiter = new RateLimiter(6, 2.0);

        sealed class Entry
        {
            public RoadWorkInfo Info;
            public IRoadWorkProgress Progress;
            public long StartedTicks;
            public long StageStartedTicks;
            public int LoggedTenth = -1;
        }

        readonly Dictionary<long, Entry> _running = new Dictionary<long, Entry>();
        readonly Dictionary<ulong, long> _watchers = new Dictionary<ulong, long>();
        readonly Dictionary<long, string> _lastSent = new Dictionary<long, string>();
        readonly Dictionary<ulong, string> _names = new Dictionary<ulong, string>();
        readonly Action<ulong, PacketRoadWorkList> _send;
        long _nextId;
        int _frame;

        public RoadWorkTracker(Action<ulong, PacketRoadWorkList> send)
        {
            _send = send;
        }

        /// <summary>Contracts that are not running yet (waiting for items, payment or their turn), with their planet.</summary>
        public Func<IEnumerable<RoadWorkInfo>> Waiting;

        /// <summary>
        /// Starts tracking a running job of <paramref name="jobSteps"/> stages (0 when not known yet,
        /// see <see cref="SetJobSteps"/>); returns its id for <see cref="Stage"/> and <see cref="End"/>.
        /// </summary>
        public long Begin(RoadWorkKind kind, long planetId, ulong ownerSteamId, int segmentCount, string label,
            int jobSteps = 0)
        {
            long id = ++_nextId;
            _running[id] = new Entry
            {
                Info = new RoadWorkInfo
                {
                    Id = -id,
                    Kind = kind,
                    PlanetId = planetId,
                    OwnerName = OwnerName(ownerSteamId),
                    SegmentCount = segmentCount,
                    JobSteps = jobSteps
                },
                StartedTicks = DateTime.UtcNow.Ticks
            };
            // Listed once its first stage is known.
            _running[id].Info.Stage = (RoadWorkStage)(-1);
            Log(_running[id], label + " started");
            return id;
        }

        /// <summary>The job's stage count, once known (a repair learns its bridges after gathering them).</summary>
        public void SetJobSteps(long id, int jobSteps)
        {
            Entry entry;
            if (_running.TryGetValue(id, out entry))
                entry.Info.JobSteps = Math.Max(jobSteps, entry.Info.JobStep);
        }

        /// <summary>
        /// The job moved on to its next stage, <paramref name="stage"/>, step <paramref name="step"/> of
        /// <paramref name="steps"/> within it (0 of 0 for none). <paramref name="progress"/> is read
        /// from any thread for its share done and parts; null when it cannot be known.
        /// </summary>
        public void Stage(long id, RoadWorkStage stage, int step = 0, int steps = 0, IRoadWorkProgress progress = null)
        {
            Entry entry;
            if (!_running.TryGetValue(id, out entry)) return;
            bool changed = entry.Info.Stage != stage || entry.Info.Step != step;
            entry.Info.Stage = stage;
            entry.Info.Step = step;
            entry.Info.Steps = steps;
            entry.Info.JobStep++;
            if (entry.Info.JobSteps > 0 && entry.Info.JobStep > entry.Info.JobSteps)
                entry.Info.JobSteps = entry.Info.JobStep;
            entry.Progress = progress;
            entry.Info.Progress = progress == null ? -1f : 0f;
            entry.Info.PartsDone = 0;
            entry.Info.Parts = 0;
            entry.Info.StageSecondsLeft = -1f;
            entry.StageStartedTicks = DateTime.UtcNow.Ticks;
            entry.LoggedTenth = -1;
            if (changed)
                Log(entry, steps > 0 ? stage + " " + step + "/" + steps : stage.ToString());
            _frame = SendIntervalFrames - 1;
        }

        public void End(long id, bool success)
        {
            Entry entry;
            if (!_running.TryGetValue(id, out entry)) return;
            Log(entry, success ? "finished" : "failed");
            _running.Remove(id);
            _frame = SendIntervalFrames - 1;
        }

        /// <summary>A player opened (planet id) or closed (0) the work list.</summary>
        public void Watch(ulong steamId, PacketRoadWorkWatch packet)
        {
            if (packet == null) return;
            if (packet.PlanetId == 0)
            {
                _watchers.Remove(steamId);
                return;
            }
            float retryAfter;
            if (!ServerPlayers.BypassesLimits(steamId) && !_watchLimiter.TryTake(steamId, out retryAfter))
                return;
            _watchers[steamId] = packet.PlanetId;
            _send(steamId, List(packet.PlanetId));
        }

        public void ForgetPlayer(ulong steamId)
        {
            _watchers.Remove(steamId);
            _watchLimiter.Forget(steamId);
            _names.Remove(steamId);
        }

        public void Update()
        {
            if (++_frame < SendIntervalFrames) return;
            _frame = 0;
            long now = DateTime.UtcNow.Ticks;
            foreach (Entry entry in _running.Values)
            {
                if (entry.Progress == null) continue;
                double fraction;
                try
                {
                    fraction = Math.Max(0.0, Math.Min(1.0, entry.Progress.Fraction));
                    entry.Info.PartsDone = entry.Progress.PartsDone;
                    entry.Info.Parts = entry.Progress.Parts;
                }
                catch (Exception) { continue; }
                entry.Info.Progress = (float)fraction;
                // Time left at the rate so far, once there is enough of it to go on.
                double stageSeconds = TimeSpan.FromTicks(now - entry.StageStartedTicks).TotalSeconds;
                entry.Info.StageSecondsLeft = fraction >= 0.03 && fraction < 1.0 && stageSeconds >= 3.0
                    ? (float)(stageSeconds * (1.0 - fraction) / fraction)
                    : -1f;
                int tenth = (int)Math.Floor(fraction * 10.0);
                if (tenth > entry.LoggedTenth)
                {
                    entry.LoggedTenth = tenth;
                    if (tenth > 0)
                        Log(entry, entry.Info.Stage + (entry.Info.Steps > 0 ? " " + entry.Info.Step + "/" + entry.Info.Steps : "") +
                                   " " + (tenth * 10).ToString(CultureInfo.InvariantCulture) + "%");
                }
            }
            if (_watchers.Count == 0) return;
            var lists = new Dictionary<long, PacketRoadWorkList>();
            foreach (KeyValuePair<ulong, long> watcher in _watchers)
            {
                PacketRoadWorkList list;
                if (!lists.TryGetValue(watcher.Value, out list))
                    lists[watcher.Value] = list = List(watcher.Value);
            }
            // Only planets whose list changed are sent again.
            var changed = new HashSet<long>();
            foreach (KeyValuePair<long, PacketRoadWorkList> list in lists)
            {
                string key = Key(list.Value);
                string last;
                if (_lastSent.TryGetValue(list.Key, out last) && last == key) continue;
                _lastSent[list.Key] = key;
                changed.Add(list.Key);
            }
            foreach (KeyValuePair<ulong, long> watcher in new List<KeyValuePair<ulong, long>>(_watchers))
                if (changed.Contains(watcher.Value))
                    _send(watcher.Key, lists[watcher.Value]);
        }

        PacketRoadWorkList List(long planetId)
        {
            var list = new PacketRoadWorkList { PlanetId = planetId };
            long now = DateTime.UtcNow.Ticks;
            foreach (Entry entry in _running.Values)
                if (entry.Info.PlanetId == planetId && (int)entry.Info.Stage >= 0)
                {
                    entry.Info.ElapsedSeconds = (float)TimeSpan.FromTicks(now - entry.StartedTicks).TotalSeconds;
                    // A copy: the host's own client gets the packet as is, not serialised.
                    list.Items.Add(new RoadWorkInfo
                    {
                        Id = entry.Info.Id,
                        Kind = entry.Info.Kind,
                        Stage = entry.Info.Stage,
                        PlanetId = entry.Info.PlanetId,
                        OwnerName = entry.Info.OwnerName,
                        Progress = entry.Info.Progress,
                        Step = entry.Info.Step,
                        Steps = entry.Info.Steps,
                        SegmentCount = entry.Info.SegmentCount,
                        ElapsedSeconds = entry.Info.ElapsedSeconds,
                        JobStep = entry.Info.JobStep,
                        JobSteps = entry.Info.JobSteps,
                        PartsDone = entry.Info.PartsDone,
                        Parts = entry.Info.Parts,
                        StageSecondsLeft = entry.Info.StageSecondsLeft
                    });
                }
            if (Waiting != null)
                foreach (RoadWorkInfo waiting in Waiting())
                    if (waiting.PlanetId == planetId)
                        list.Items.Add(waiting);
            return list;
        }

        /// <summary>What the client would show of a list, so an unchanged one is not sent again (running times aside).</summary>
        static string Key(PacketRoadWorkList list)
        {
            var parts = new List<string>();
            foreach (RoadWorkInfo item in list.Items)
                parts.Add(item.Id + ":" + (int)item.Stage + ":" + item.Step + ":" + item.Steps + ":" +
                          (item.Progress < 0f ? -1 : (int)(item.Progress * 100f)) + ":" + item.JobStep + "/" +
                          item.JobSteps + ":" + item.PartsDone + "/" + item.Parts + ":" +
                          // The client counts the time left down itself; resent when the estimate moves 10 s.
                          (item.StageSecondsLeft < 0f ? -1 : (int)(item.StageSecondsLeft / 10f)));
            return string.Join("|", parts);
        }

        /// <summary>The player's name, kept while they are known (contracts of offline players keep theirs).</summary>
        public string OwnerName(ulong steamId)
        {
            string name;
            if (_names.TryGetValue(steamId, out name)) return name;
            IMyPlayer player = ServerPlayers.TryGetPlayer(steamId);
            if (player != null)
                name = player.DisplayName;
            else
            {
                long identityId = MyAPIGateway.Players.TryGetIdentityId(steamId);
                var identities = new List<IMyIdentity>();
                if (identityId != 0)
                    MyAPIGateway.Players.GetAllIdentites(identities, identity => identity.IdentityId == identityId);
                name = identities.Count > 0 ? identities[0].DisplayName : null;
            }
            if (string.IsNullOrEmpty(name)) return "?";
            _names[steamId] = name;
            return name;
        }

        static void Log(Entry entry, string message)
        {
            MyLog.Default.WriteLineAndConsole("[HighwayEngineer] Work " + entry.Info.Kind + " on planet " +
                                              entry.Info.PlanetId + " by " + entry.Info.OwnerName + ": " + message);
        }
    }
}
