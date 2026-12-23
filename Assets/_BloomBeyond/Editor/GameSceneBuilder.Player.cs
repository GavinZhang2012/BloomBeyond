using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using BloomBeyond.Core;
using BloomBeyond.Interaction;
using BloomBeyond.Player;
using BloomBeyond.Save;
using BloomBeyond.Trading;
using BloomBeyond.UI;
using BloomBeyond.World;
using Object = UnityEngine.Object;

namespace BloomBeyond.EditorTools
{
    public static partial class GameSceneBuilder
    {
        private static GameObject BuildPlayer(Vector3 spawn)
        {
            var player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = spawn;

            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);

            var camGo = new GameObject("PlayerCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(player.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 500f;
            camGo.AddComponent<AudioListener>();
            if (IsHdrp)
            {
                if (!camGo.TryGetComponent(out HDAdditionalCameraData hdCam)) hdCam = camGo.AddComponent<HDAdditionalCameraData>();
                hdCam.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
            }

            AddComponent<FirstPersonController>(player, so => so.FindProperty("cameraPivot").objectReferenceValue = camGo.transform);
            AddComponent<PlayerInventory>(player, so =>
            {
                so.FindProperty("starterSeed").objectReferenceValue = plants["GlowMoss"];
                so.FindProperty("startingSeeds").intValue = 3;
            });
            player.AddComponent<PlayerProgress>();
            AddComponent<PlayerInteractor>(player, so => so.FindProperty("viewCamera").objectReferenceValue = cam);
            player.AddComponent<Hud>();
            return player;
        }

        /// <summary>
        /// One "Game" object holds every global system (Godot: an autoload singleton scene).
        /// Game's [RequireComponent] adds the clock, reputation, upgrades, travel and save systems.
        /// </summary>
        private static void BuildGameSystems(GameObject player, Light sun, ShipResult ship, Location[] locations)
        {
            var go = new GameObject("Game (systems)");
            var audio = go.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;

            AddComponent<Game>(go, so =>
            {
                so.FindProperty("database").objectReferenceValue = database;
                so.FindProperty("player").objectReferenceValue = player;
                so.FindProperty("mailbox").objectReferenceValue = ship.mailbox;
            });
            SetProps(go.GetComponent<TravelSystem>(), so =>
            {
                SetRefs(so, "locations", locations);
                so.FindProperty("home").objectReferenceValue = ship.location;
                so.FindProperty("sun").objectReferenceValue = sun;
            });
            go.AddComponent<DevCheats>();
        }
    }
}
