using System;
using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;

namespace TaxmanContracts
{
    /// <summary>
    /// Host → clients sync through a Photon custom event. Clients without the mod simply ignore
    /// the event, so the mod works when only the host has it (clients just won't see the board).
    /// </summary>
    internal static class Net
    {
        // Custom event code (game events use none in this range; payload is tagged to avoid collisions).
        public const byte EventCode = 0x9C;
        private const string Magic = "TXC";
        private const int ProtocolVersion = 1;

        public sealed class Snapshot
        {
            public int LevelId;
            public List<Contract> Contracts = new List<Contract>();
            public int TargetViewId;
            public string TargetName = "";
        }

        public static void Send(Snapshot s)
        {
            if (!SemiFunc.IsMultiplayer() || !PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient) return;
            if (PhotonNetwork.CurrentRoom == null || PhotonNetwork.CurrentRoom.PlayerCount <= 1) return;

            int n = s.Contracts.Count;
            var types = new int[n];
            var statuses = new int[n];
            var progress = new int[n];
            var goals = new int[n];
            var rewards = new int[n];
            for (int i = 0; i < n; i++)
            {
                var c = s.Contracts[i];
                types[i] = (int)c.Type;
                statuses[i] = (int)c.Status;
                progress[i] = c.Progress;
                goals[i] = c.Goal;
                rewards[i] = c.RewardK;
            }

            object[] payload =
            {
                Magic, ProtocolVersion, s.LevelId, types, statuses, progress, goals, rewards,
                s.TargetViewId, s.TargetName ?? "",
            };

            PhotonNetwork.RaiseEvent(EventCode, payload,
                new RaiseEventOptions { Receivers = ReceiverGroup.Others },
                SendOptions.SendReliable);
        }

        public static bool TryRead(EventData ev, out Snapshot s)
        {
            s = null;
            if (ev == null || ev.Code != EventCode) return false;
            if (!(ev.CustomData is object[] p) || p.Length < 10) return false;
            if (!(p[0] is string magic) || magic != Magic) return false;
            if (!(p[1] is int version) || version != ProtocolVersion) return false;

            // Only trust the host.
            var master = PhotonNetwork.MasterClient;
            if (master == null || ev.Sender != master.ActorNumber) return false;

            try
            {
                var types = (int[])p[3];
                var statuses = (int[])p[4];
                var progress = (int[])p[5];
                var goals = (int[])p[6];
                var rewards = (int[])p[7];
                int n = types.Length;
                if (statuses.Length != n || progress.Length != n || goals.Length != n || rewards.Length != n) return false;

                s = new Snapshot
                {
                    LevelId = (int)p[2],
                    TargetViewId = (int)p[8],
                    TargetName = p[9] as string ?? "",
                };
                for (int i = 0; i < n; i++)
                {
                    if (!Enum.IsDefined(typeof(ContractType), types[i])) continue;
                    s.Contracts.Add(new Contract
                    {
                        Type = (ContractType)types[i],
                        Status = (ContractStatus)Math.Max(0, Math.Min(2, statuses[i])),
                        Progress = progress[i],
                        Goal = goals[i],
                        RewardK = rewards[i],
                    });
                }
                return true;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Ignored a malformed contract update: {e.Message}");
                s = null;
                return false;
            }
        }
    }
}
