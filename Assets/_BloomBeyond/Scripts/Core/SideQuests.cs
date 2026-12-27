using System;

namespace BloomBeyond.Core
{
    public enum QuestStatus { NotStarted, Active, Completed }

    /// <summary>One optional, hard side quest: where it is and what it gives.</summary>
    public class SideQuestInfo
    {
        public string Id;
        public string Name;
        public string Planet;        // Level id of the planet it's on ("1-1").
        public string Giver;         // The NPC who hands it out.
        public Upgrade Reward;
        public string Scene;         // The 2D scene it's played in (null = not built yet).
    }

    /// <summary>
    /// Optional side quests (one per planet), saved in SaveData.questsStarted / questsCompleted.
    /// They never block the main story: nothing in the main path checks them.
    ///
    ///   SideQuests.Status(SideQuests.SunkenDojo)   SideQuests.Start(id)   SideQuests.Complete(id)
    /// </summary>
    public static class SideQuests
    {
        public const string SunkenDojo = "sunken-dojo";
        public const string IronDuel = "iron-duel";
        public const string SkyGauntlet = "sky-gauntlet";
        public const string TideTrial = "tide-trial";             // Chapter 2: Coralume.
        public const string AuroraTrial = "aurora-trial";         // Chapter 2: Frostveil.
        public const string MainspringTrial = "mainspring-trial"; // Chapter 2: Clockwood.

        public static readonly SideQuestInfo[] All =
        {
            new SideQuestInfo { Id = SunkenDojo, Name = "The Sunken Dojo", Planet = "1-1", Giver = "Old Bullfrog Hermit",
                                Reward = Upgrade.TwinPetalCharge, Scene = "SideQuest_SunkenDojo" },
            new SideQuestInfo { Id = IronDuel, Name = "The Iron Duel", Planet = "1-2", Giver = "Forgemaster Tuff", Reward = Upgrade.EmberKnuckles, Scene = "SideQuest_IronDuel" },
            new SideQuestInfo { Id = SkyGauntlet, Name = "The Sky Gauntlet", Planet = "1-3", Giver = "Wing-Captain Aria", Reward = Upgrade.GoldenSeedCore, Scene = "SideQuest_SkyGauntlet" },
            new SideQuestInfo { Id = TideTrial, Name = "The Tide Trial", Planet = "2-1", Giver = "Old Shellback", Reward = Upgrade.HeartwoodBark, Scene = "SideQuest_TideTrial" },
            new SideQuestInfo { Id = AuroraTrial, Name = "The Aurora Trial", Planet = "2-2", Giver = "Skater Sleet", Reward = Upgrade.FrostbiteSeeds, Scene = "SideQuest_AuroraTrial" },
            new SideQuestInfo { Id = MainspringTrial, Name = "The Mainspring Trial", Planet = "2-3", Giver = "Tinker Ratchet", Reward = Upgrade.MainspringCoil, Scene = "SideQuest_MainspringTrial" },
        };

        public static SideQuestInfo Get(string id) => Array.Find(All, q => q.Id == id);

        public static QuestStatus Status(string id)
        {
            GameFlow flow = GameFlow.Instance;
            if (flow == null) return QuestStatus.NotStarted;
            if (flow.Data.questsCompleted.Contains(id)) return QuestStatus.Completed;
            if (flow.Data.questsStarted.Contains(id)) return QuestStatus.Active;
            return QuestStatus.NotStarted;
        }

        /// <summary>NotStarted -> Active (saved). Returns true if it just started.</summary>
        public static bool Start(string id)
        {
            GameFlow flow = GameFlow.Ensure();
            if (Status(id) != QuestStatus.NotStarted) return false;
            flow.Data.questsStarted.Add(id);
            flow.Save();
            return true;
        }

        /// <summary>-> Completed, grants the reward upgrade (saved). Returns true the first time only.</summary>
        public static bool Complete(string id)
        {
            GameFlow flow = GameFlow.Ensure();
            if (Status(id) == QuestStatus.Completed) return false;
            if (!flow.Data.questsStarted.Contains(id)) flow.Data.questsStarted.Add(id);
            flow.Data.questsCompleted.Add(id);
            SideQuestInfo info = Get(id);
            if (info != null) PlayerUpgrades.Grant(info.Reward, save: false);
            flow.Save();
            return true;
        }
    }
}
