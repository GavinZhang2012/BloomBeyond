using UnityEngine;
using BloomBeyond.Data;
using BloomBeyond.Interaction;
using BloomBeyond.Player;
using BloomBeyond.Save;
using BloomBeyond.Ship;
using BloomBeyond.Trading;
using BloomBeyond.UI;
using BloomBeyond.World;

namespace BloomBeyond.Core
{
    /// <summary>
    /// The game's hub: one object that every script can reach with Game.Instance to get the
    /// database, the player and all the game systems.
    /// Godot equivalent: an Autoload singleton (e.g. "Game.gd" in Project Settings > Autoload).
    ///
    /// [DefaultExecutionOrder(-100)] makes this run its Awake/Start BEFORE other scripts,
    /// so Game.Instance is ready when they need it.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(GameClock), typeof(ReputationSystem), typeof(ShipUpgrades))]
    [RequireComponent(typeof(TravelSystem), typeof(SaveSystem))]
    public class Game : MonoBehaviour
    {
        [SerializeField] private GameDatabase database;
        [SerializeField] private GameObject player;
        [SerializeField] private Mailbox mailbox;

        public static Game Instance { get; private set; }
        public static GameDatabase Db => Instance != null ? Instance.database : null;

        public PlayerInventory Inventory { get; private set; }
        public PlayerProgress Progress { get; private set; }
        public PlayerInteractor Interactor { get; private set; }
        public FirstPersonController Controller { get; private set; }

        public GameClock Clock { get; private set; }
        public ReputationSystem Reputation { get; private set; }
        public ShipUpgrades Upgrades { get; private set; }
        public TravelSystem Travel { get; private set; }
        public SaveSystem Saves { get; private set; }
        public Mailbox Mailbox => mailbox;

        /// <summary>True during travel fades and cutscenes: the player can't move or interact.</summary>
        public bool InputLocked { get; set; }
        /// <summary>The Star-Seed has been planted at the Hollow Core.</summary>
        public bool EndingComplete { get; set; }

        private void Awake()
        {
            Instance = this;

            // These systems live on this same GameObject (see RequireComponent above).
            Clock = GetComponent<GameClock>();
            Reputation = GetComponent<ReputationSystem>();
            Upgrades = GetComponent<ShipUpgrades>();
            Travel = GetComponent<TravelSystem>();
            Saves = GetComponent<SaveSystem>();

            if (player == null) player = FindAnyObjectByType<PlayerInventory>().gameObject;
            Inventory = player.GetComponent<PlayerInventory>();
            Progress = player.GetComponent<PlayerProgress>();
            Interactor = player.GetComponent<PlayerInteractor>();
            Controller = player.GetComponent<FirstPersonController>();
            if (mailbox == null) mailbox = FindAnyObjectByType<Mailbox>();

            var audio = GetComponent<AudioSource>();
            if (audio == null) audio = gameObject.AddComponent<AudioSource>();
            Sfx.Init(audio);
        }

        private void Start()
        {
            Progress.LeveledUp += OnLevelUp;

            if (Saves.LoadOrNewGame())
                Hud.Toast($"Welcome back, botanist! Day {Clock.Day}.", Hud.Lavender);
            else
            {
                Travel.StartAtHome();
                Hud.Toast("Welcome aboard, botanist! Plant your Glow-Moss in a pot (set its lamp to DIM).", Hud.Lavender);
                Hud.Toast("Press Tab for your journal: Seed-Dex, friendships, requests and controls.", Hud.Lavender);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnLevelUp(int level)
        {
            if (level == database.CrossBreederLevel)
                Hud.Toast("The Cross-Breeder Table is unlocked! Splice two harvested plants to make hybrids.", Hud.Gold);

            foreach (UpgradeData u in database.Upgrades)
                if (u != null && u.RequiredLevel == level)
                    Hud.Toast($"New at the Upgrade Terminal: {u.DisplayName}", Hud.Lavender);

            Hud.Toast($"Mutation chance is now {database.MutationChance(level):P0}.", Hud.Lavender);
        }
    }
}
