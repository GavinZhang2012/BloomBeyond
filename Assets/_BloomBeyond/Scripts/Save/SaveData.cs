using System;
using System.Collections.Generic;

namespace BloomBeyond.Save
{
    // Everything the game remembers between sessions, as plain [Serializable] classes.
    // JsonUtility turns these into a JSON text file (Godot: FileAccess + JSON.stringify).
    // JsonUtility can't save Dictionaries, so we use Lists of small entries instead.
    // Assets are saved by their ID (file name), never by direct reference.

    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public string savedAt;

        // Player
        public int credits, level = 1, xp;
        public List<StackSave> seeds = new List<StackSave>();
        public List<StackSave> harvest = new List<StackSave>();
        public List<StackSave> dex = new List<StackSave>();
        public string location;

        // Ship & farm
        public List<PotSave> pots = new List<PotSave>();
        public List<SlotSave> breederSlots = new List<SlotSave>();
        public List<string> upgrades = new List<string>();
        public List<string> decor = new List<string>();
        public List<string> tools = new List<string>();
        public string hullPaint;

        // Aliens
        public List<FriendSave> friendship = new List<FriendSave>();
        public List<RequestSave> requests = new List<RequestSave>();
        public List<string> completedBarters = new List<string>();

        // Mailbox
        public List<StackSave> mailSeeds = new List<StackSave>();
        public int mailCredits;
        public List<string> mailNotes = new List<string>();

        // World
        public int day = 1;
        public float dayTime;
        public bool endingComplete;
    }

    [Serializable] public class StackSave { public string plant; public int mutation; public int count; }

    [Serializable]
    public class PotSave
    {
        public string id;
        public string plant;
        public int mutation;
        public float progress, idealProgress, water;
        public int light;
    }

    [Serializable] public class SlotSave { public int slot; public string plant; public int mutation; }
    [Serializable] public class FriendSave { public string planet; public int points; }

    [Serializable]
    public class RequestSave
    {
        public string planet, plant;
        public int qty, day;
        public bool weekly, completed;
    }
}
