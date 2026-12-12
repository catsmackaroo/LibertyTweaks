using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System;
using System.Collections.Generic;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class ImprovedWardrobeClothingVan
    {
        private static ImprovedWardrobeLoadVanLocations vanLocationLoader;
        public static VanLocation selectedVanLocation;
        private const float VanSpawnProximityThreshold = 50.0f; 
        private const float VanDespawnProximityThreshold = 90.0f; 
        private const float ChecksProximityThreshold = 40.0f; 
        private const float PedProximityThreshold = 10.0f; 
        private const float StoreProximityThreshold = 2f;
        private static IVVehicle van = null;
        private static NativeBlip blip = null;

        public static IVPed passengerPed = null;
        public static IVPed drivePed = null;
        public static DateTime vanSpawnTime;
        public static bool isVanLeaving = false;

        private static uint episode;

        public static Vector3 purchaseLocation = new Vector3(0, 0, 0);

        public static void Init()
        {
            vanLocationLoader = new ImprovedWardrobeLoadVanLocations();
            Random random = new Random();
            var vanLocations = vanLocationLoader.GetVanLocations();
            if (vanLocations.Count > 0)
            {
                selectedVanLocation = vanLocations[random.Next(vanLocations.Count)];
                Main.Log($"Selected Van Location: {selectedVanLocation}");
            }
            else
            {
                Main.Log("No van locations available to select.");
            }
        }

        private static bool foundLocation = false; 
        private static bool pedsSpawned = false;
        public static void Tick()
        {
            if (!IS_PLAYER_PLAYING(Main.PlayerIndex) || IS_INTERIOR_SCENE())
                return;

            if (ImprovedWardrobeClothesVanStore.storeActive && (PlayerHelper.IsPlayerInOrNearCombat() || isVanLeaving))
            {
                ImprovedWardrobeClothesVanStore.ForceCloseStore();
            }

            var mpModel = 2274661858;
            if (!HAS_MODEL_LOADED((int)mpModel))
                REQUEST_MODEL((int)mpModel);

            episode = Main.Episode;

            if (HasPlayerFoundVan() && !PlayerHelper.IsPlayerInOrNearCombat() && !IS_CHAR_IN_TAXI(Main.PlayerHandle))
            {
                if (ImprovedWardrobe.enableClothingVansAlwaysBlips)
                    ResetFarBlip();

                SpawnVan();
                PrintTutorial();
            }

            if (van.GetHandle() != 0 && !pedsSpawned)
            {
                SpawnPeds();
            }

            
            if (van.GetHandle() != 0)
            {
                if (IsPlayerNearVan() && !IS_SCREEN_FADING() && !IS_SCREEN_FADED_OUT() && !IS_CHAR_IN_TAXI(Main.PlayerHandle))
                {
                    if (IsPlayerReadyToPurchase())
                        ImprovedWardrobeClothesVanStore.HandleStore();

                    if (drivePed.GetHandle() != 0 && passengerPed.GetHandle() != 0 && van.GetHandle() != 0 && !isVanLeaving)
                    {
                        RemoveForeignDrivers();
                        HandleVanLeaving();

                        if (DOES_CHAR_EXIST(drivePed.GetHandle()) && DOES_CHAR_EXIST(passengerPed.GetHandle()))
                        {
                            if (!PlayerHelper.IsPlayerInOrNearCombat())
                            {
                                if (IS_PED_FLEEING(drivePed.GetHandle()) || IS_PED_FLEEING(passengerPed.GetHandle()))
                                {
                                    if (!isVanLeaving)
                                        isVanLeaving = true;

                                    return;
                                }

                                UpdatePedAnimations();
                            }
                        }
                    }
                }
            }
            

            if (IsPlayerFarFromVan() && van.GetHandle() != 0)
            {
                if (drivePed.GetHandle() != 0)
                    drivePed.MarkAsNoLongerNeeded();

                if (passengerPed.GetHandle() != 0)
                    passengerPed.MarkAsNoLongerNeeded();

                isVanLeaving = true;

                if (blip != null)
                {
                    blip.Delete();
                    blip = null;
                }

                if (van.GetHandle() != 0)
                {
                    van.MarkAsNoLongerNeeded();
                    van.Delete();
                    van = null;
                }
            }
        }
        private static bool HasPlayerFoundVan()
        {
            if (van.GetHandle() != 0)
                foundLocation = true;

            if (selectedVanLocation != null && foundLocation == false)
            {
                Vector3 playerPosition = Main.PlayerPos;
                float distance = Vector3.Distance(playerPosition, selectedVanLocation.ToVector3());

                if (distance <= VanSpawnProximityThreshold)
                {
                    return true;
                }
            }

            return false;
        }
        private static bool IsPlayerNearVan()
        {
            if (van.GetHandle() != 0)
            {
                float distance = Vector3.Distance(Main.PlayerPos, selectedVanLocation.ToVector3());
                if (distance <= ChecksProximityThreshold)
                {
                    if (blip != null)
                        blip.FlashBlip = false;

                    return true;
                }
            }
            return false;
        }
        private static bool IsPlayerFarFromVan()
        {
            if (van.GetHandle() != 0)
            {
                float distance = Vector3.Distance(Main.PlayerPos, selectedVanLocation.ToVector3());
                if (distance >= VanDespawnProximityThreshold)
                {
                    return true;
                }

            }
            return false;
        }
        private static void SpawnVan()
        {
            try
            {
                NativeWorld.SpawnVehicle("PONY", selectedVanLocation.ToVector3(), out int handle, true);
                van = NativeWorld.GetVehicleInstanceFromHandle(handle);
                van.SetHeading(selectedVanLocation.Heading);
                TURN_OFF_VEHICLE_EXTRA(van.GetHandle(), 1, false);
                TURN_OFF_VEHICLE_EXTRA(van.GetHandle(), 0, false);
                SET_CAR_ON_GROUND_PROPERLY(van.GetHandle());
                OPEN_CAR_DOOR(handle, 3);
                OPEN_CAR_DOOR(handle, 2);
                LOCK_CAR_DOORS(van.GetHandle(), 3);
                SET_CAR_ENGINE_ON(van.GetHandle(), true, true);
                SET_HAS_BEEN_OWNED_BY_PLAYER(van.GetHandle(), false);

                InitializeBlip();
                SpawnPeds();

                vanSpawnTime = DateTime.UtcNow;
                isVanLeaving = false;
            }
            catch (Exception ex)
            {
                Main.Log($"Error spawning van: {ex.Message}");
            }
        }
        private static void HandleVanLeaving(bool skipCheck = false)
        {
            if (!isVanLeaving && DateTime.UtcNow - vanSpawnTime >= TimeSpan.FromMinutes(4) || PlayerHelper.IsPlayerInOrNearCombat() || skipCheck == true 
                || IS_PED_RAGDOLL(passengerPed.GetHandle()) || IS_CHAR_TRYING_TO_ENTER_A_LOCKED_CAR(Main.PlayerHandle))
            {
                if (ImprovedWardrobeClothesVanStore.storeActive) return;

                if (blip != null)
                {
                    blip.Delete();
                    blip = null;
                }
                
                if (van != null)
                {
                    van.MarkAsNoLongerNeeded();
                    CLOSE_ALL_CAR_DOORS(van.GetHandle());
                }

                if (drivePed.GetHandle() != 0)
                {
                    SET_BLOCKING_OF_NON_TEMPORARY_EVENTS(drivePed.GetHandle(), true);
                    _TASK_CAR_DRIVE_WANDER(drivePed.GetHandle(), van.GetHandle(), 30f, 3);
                    SET_CHAR_WILL_COWER_INSTEAD_OF_FLEEING(drivePed.GetHandle(), true);
                }
                
                if (passengerPed.GetHandle() != 0)
                {
                    SET_BLOCKING_OF_NON_TEMPORARY_EVENTS(passengerPed.GetHandle(), true);
                    _TASK_ENTER_CAR_AS_PASSENGER(passengerPed.GetHandle(), van.GetHandle(), 5000, 0);
                    SET_CHAR_WILL_COWER_INSTEAD_OF_FLEEING(passengerPed.GetHandle(), true);
                }

                isVanLeaving = true;
            }
        }
        private static void InitializeBlip()
        {
            if (blip == null && van != null)
            {
                blip = NativeBlip.AddBlip(van);
                blip.FlashBlip = true;
                blip.Icon = BlipIcon.Building_ClothShop;
                blip.Name = "Wardrobe Van";
            }
        }
        public static void InitializeFarBlip()
        {
            ResetFarBlip();

            if (blip == null)
            {
                blip = NativeBlip.AddBlipContact(selectedVanLocation.ToVector3());
                blip.Icon = BlipIcon.Building_ClothShop;
                blip.Name = "Wardrobe Van";
                blip.Display = eBlipDisplay.BLIP_DISPLAY_MAP_ONLY;
                blip.ShowOnlyWhenNear = true;
            }
        }
        private static void ResetFarBlip()
        {
            if (blip != null)
            {
                blip.Delete();
                blip = null;
            }
        }
        private static void PrintTutorial()
        {
            var message = $"There is a nearby Wardrobe Van. You can purchase imported clothing not seen in other clothing stores across the map.";
            IVText.TheIVText.ReplaceTextOfTextLabel("PLACEHOLDER_1", message);
            PRINT_HELP("PLACEHOLDER_1");
        }

        private static bool storeMessage = false;
        private static bool IsPlayerReadyToPurchase()
        {
            if (isVanLeaving || PlayerHelper.IsPlayerInOrNearCombat())
                return false;

            if (van != null)
            {
                GET_OFFSET_FROM_CAR_IN_WORLD_COORDS(van.GetHandle(), 0.0f, -3.0f, 0.0f, out float pOffX, out float pOffY, out float pOffZ);
                purchaseLocation = new Vector3(pOffX, pOffY, pOffZ);

                float distance = Vector3.Distance(Main.PlayerPos, new Vector3(pOffX, pOffY, pOffZ));
                if (distance <= StoreProximityThreshold)
                {
                    if (storeMessage == false)
                    {
                        IVGame.ShowSubtitleMessage("Press ~INPUT_PICKUP~ to access the Wardrobe Van.");
                        drivePed.SayAmbientSpeech("GENERIC_HI");
                        _TASK_TURN_CHAR_TO_FACE_CHAR(drivePed.GetHandle(), Main.PlayerHandle);
                        storeMessage = true;
                    }
                    return true;
                }
                else
                {
                    storeMessage = false;
                }
            }
            return false;
        }
        private static void RemoveForeignDrivers()
        {
            GET_DRIVER_OF_CAR(van.GetHandle(), out int driver);

            if (driver == 0) return;
            else
            {
                if (driver == Main.PlayerHandle)
                {
                    SET_CAR_ENGINE_ON(van.GetHandle(), false, false);
                    SET_NEEDS_TO_BE_HOTWIRED(van.GetHandle(), true);
                    HandleVanLeaving(true);
                    return;
                }
                if (!isVanLeaving && driver != drivePed.GetHandle() && driver != passengerPed.GetHandle())
                {
                    DELETE_CHAR(ref driver);
                }
            }
        }

        private static void SpawnPeds()
        {
            if (van.GetHandle() == 0)
                return; 

            try
            {
                var mpModel = 2274661858;

                REQUEST_MODEL((int)mpModel);

                if (!HAS_MODEL_LOADED((int)mpModel))
                    return;

                GET_OFFSET_FROM_CAR_IN_WORLD_COORDS(van.GetHandle(), 1f, 0f, 0.0f, out float besideX, out float besideY, out float besideZ);
                CREATE_CHAR(14, (int)mpModel, new Vector3(besideX, besideY, besideZ), out int passengerPedHandle, true);
                passengerPed = NativeWorld.GetPedInstanceFromHandle(passengerPedHandle);
                ApplyPassengerPedPersonality(passengerPedHandle);

                GET_OFFSET_FROM_CAR_IN_WORLD_COORDS(van.GetHandle(), -1f, -2.5f, 0.0f, out float behindX, out float behindY, out float behindZ);
                CREATE_CHAR(14, (int)mpModel, new Vector3(behindX, behindY, behindZ), out int driverPedHandle, true);
                drivePed = NativeWorld.GetPedInstanceFromHandle(driverPedHandle);
                ApplyDriverPedPersonality(driverPedHandle);

                HandlePedsAnimations();

                if (passengerPed.GetHandle() != 0 && drivePed.GetHandle() != 0)
                {
                    pedsSpawned = true;
                }
            }
            catch (Exception ex)
            {
                Main.Log($"Error spawning peds: {ex.Message}");
            }
        }

        private static void ApplyDriverPedPersonality(int driverPedHandle)
        {
            var driverPreset = GetRandomDriverPreset();
            if (driverPedHandle != 0)
            {
                SET_CHAR_HEADING(driverPedHandle, van.GetHeading() - -180);
                ApplyPedPreset(driverPedHandle, driverPreset);
                SET_AMBIENT_VOICE_NAME(driverPedHandle, "M_Y_BRONX_01");
            }
        }
        private static void ApplyPassengerPedPersonality(int passengerPedHandle)
        {
            if (passengerPedHandle != 0)
            {
                var passengerPreset = GetRandomPassengerPreset();
                SET_CHAR_HEADING(passengerPedHandle, van.GetHeading() - 90f);
                _TASK_GUARD_CURRENT_POSITION(passengerPedHandle, 15, 10, 10000);
                ApplyPedPreset(passengerPedHandle, passengerPreset);

                if (episode == (uint)Episode.IV)
                    SET_AMBIENT_VOICE_NAME(passengerPedHandle, "M_M_PORIENT_01");

                SET_CHAR_MONEY(passengerPedHandle, (uint)Main.GenerateRandomNumber(200, 5000));
                
            }
        }

        private static void HandlePedsAnimations()
        {
            if (drivePed.GetHandle() != 0)
            {
                RegisterPedAnimation(drivePed.GetHandle(), new List<(string AnimationName, string AnimationDict)>
                {
                    ("idle_lookaround_b", "cop_wander_idles"),
                    ("idle_lookaround_a", "cop_wander_idles"),
                    ("idle_look_at_watch", "cop_wander_idles")
                }, useDelay: true, delayBetweenAnimations: TimeSpan.FromSeconds(Main.GenerateRandomNumber(10, 20)));

            }
            if (passengerPed.GetHandle() != 0)
            {
                RegisterPedAnimation(passengerPed.GetHandle(), new List<(string AnimationName, string AnimationDict)>
                {
                    ("sit_idle_a", "amb@wall_idles"),
                    ("sit_idle_b", "amb@wall_idles"),
                    ("sit_idle_c", "amb@wall_idles")
                }, useDelay: true, delayBetweenAnimations: TimeSpan.FromSeconds(Main.GenerateRandomNumber(3, 6)));
            }
        }
        #region Ped Animation
        private class PedAnimation
        {
            public int PedHandle { get; }
            public List<(string AnimationName, string AnimationDict)> Animations { get; }
            public bool IsSecondary { get; }
            public bool UseDelay { get; }
            public TimeSpan DelayBetweenAnimations { get; }
            public DateTime LastAnimationTime { get; private set; }
            private int currentAnimationIndex;

            public PedAnimation(int pedHandle, List<(string AnimationName, string AnimationDict)> animations, bool isSecondary = false, bool useDelay = false, TimeSpan? delayBetweenAnimations = null)
            {
                PedHandle = pedHandle;
                Animations = animations;
                IsSecondary = isSecondary;
                UseDelay = useDelay;
                DelayBetweenAnimations = delayBetweenAnimations ?? TimeSpan.FromSeconds(1); // Default delay of 1 second
                LastAnimationTime = DateTime.MinValue;
                currentAnimationIndex = 0;
            }

            public (string AnimationName, string AnimationDict) GetCurrentAnimation()
            {
                return Animations[currentAnimationIndex];
            }

            public void SelectRandomAnimation()
            {
                Random random = new Random();
                currentAnimationIndex = random.Next(Animations.Count);
            }

            public void UpdateLastAnimationTime()
            {
                LastAnimationTime = DateTime.UtcNow;
            }
        }

        private static List<PedAnimation> pedAnimations = new List<PedAnimation>();
        private static void RegisterPedAnimation(int pedHandle, List<(string AnimationName, string AnimationDict)> animations, bool isSecondary = false, bool useDelay = false, TimeSpan? delayBetweenAnimations = null)
        {
            pedAnimations.Add(new PedAnimation(pedHandle, animations, isSecondary, useDelay, delayBetweenAnimations));
        }
        private static void UpdatePedAnimations()
        {
            foreach (var pedAnimation in pedAnimations)
            {
                var (animationName, animationDict) = pedAnimation.GetCurrentAnimation();
                REQUEST_ANIMS(animationDict);

                if (IS_CHAR_PLAYING_ANIM(pedAnimation.PedHandle, animationDict, animationName))
                {
                    GET_CHAR_ANIM_CURRENT_TIME(pedAnimation.PedHandle, animationDict, animationName, out float animTime);

                    if (animTime >= 0.90f)
                    {
                        pedAnimation.SelectRandomAnimation();
                        (animationName, animationDict) = pedAnimation.GetCurrentAnimation();
                        pedAnimation.UpdateLastAnimationTime();

                        if (pedAnimation.IsSecondary)
                        {
                            _TASK_PLAY_ANIM_SECONDARY_IN_CAR(
                                pedAnimation.PedHandle,
                                animationName,
                                animationDict,
                                8, 0, 0, 1, 0, -1
                            );
                        }
                        else
                        {
                            _TASK_PLAY_ANIM_NON_INTERRUPTABLE(
                                pedAnimation.PedHandle,
                                animationName,
                                animationDict,
                                8, 0, 0, 1, 0, -1
                            );
                        }
                    }
                }
                else
                {
                    if (pedAnimation.UseDelay && DateTime.UtcNow - pedAnimation.LastAnimationTime < pedAnimation.DelayBetweenAnimations)
                    {
                        continue; 
                    }

                    pedAnimation.SelectRandomAnimation();
                    (animationName, animationDict) = pedAnimation.GetCurrentAnimation();
                    pedAnimation.UpdateLastAnimationTime();

                    if (pedAnimation.IsSecondary)
                    {
                        _TASK_PLAY_ANIM_SECONDARY_IN_CAR(
                            pedAnimation.PedHandle,
                            animationName,
                            animationDict,
                            8, 0, 0, 1, 0, -1
                        );
                    }
                    else
                    {
                        _TASK_PLAY_ANIM_NON_INTERRUPTABLE(
                            pedAnimation.PedHandle,
                            animationName,
                            animationDict,
                            8, 0, 0, 1, 0, -1
                        );
                    }
                }
            }
        }

        #endregion

        #region Ped Presets

        private class PedPreset
        {
            public string Name { get; }
            public string ModelName { get; }
            public Dictionary<int, (int Drawable, int Texture)> Components { get; }
            public Dictionary<int, (int PropIndex, int PropTexture)> Props { get; }

            public PedPreset(string name, string modelName, Dictionary<int, (int Drawable, int Texture)> components, Dictionary<int, (int PropIndex, int PropTexture)> props = null)
            {
                Name = name;
                ModelName = modelName;
                Components = components;
                Props = props ?? new Dictionary<int, (int PropIndex, int PropTexture)>();
            }
        }

        private static void ApplyPedPreset(int pedHandle, PedPreset preset)
        {
            foreach (var component in preset.Components)
            {
                SET_CHAR_COMPONENT_VARIATION(pedHandle, (uint)component.Key, (uint)component.Value.Drawable, (uint)component.Value.Texture);
            }

            foreach (var prop in preset.Props)
            {

                if (prop.Value.PropIndex == -1)
                {
                    CLEAR_CHAR_PROP(pedHandle, 0);
                    continue;
                }
                SET_CHAR_PROP_INDEX(pedHandle, (uint)prop.Value.PropIndex, (uint)prop.Value.PropTexture);
            }
        }

        private static readonly List<PedPreset> PedPresets = new List<PedPreset>
{
            // PASSENGER OUTFITS
    new PedPreset("Passenger_Outfit1", "m_y_multiplayer", new Dictionary<int, (int Drawable, int Texture)>
    {
        { PedComponents.Head, (2, 6) },
        { PedComponents.Torso, (5, 2) },
        { PedComponents.Legs, (4, 2) },
        { PedComponents.Feet, (0, 0) },
        { PedComponents.Hair, (2, 0) },
        { PedComponents.Face, (7, 0) },
    },
        new Dictionary<int, (int PropIndex, int PropTexture)>
    {
        { 0, (-1, 0) },
        { 2, (1, 3) } 
    }),
            new PedPreset("Passenger_Outfit2", "m_y_multiplayer", new Dictionary<int, (int Drawable, int Texture)>
    {
        { PedComponents.Head, (2, 6) },
        { PedComponents.Torso, (5, 1) },
        { PedComponents.Legs, (4, 1) },
        { PedComponents.Feet, (0, 0) },
        { PedComponents.Hair, (2, 0) },
        { PedComponents.Face, (7, 0) },
    },
        new Dictionary<int, (int PropIndex, int PropTexture)>
    {
        { 0, (-1, 0) },
        { 1, (1, 3) }  
    }),

    // DRIVER OUTFITS
    new PedPreset("Driver_Outfit1", "m_y_multiplayer", new Dictionary<int, (int Drawable, int Texture)>
    {
        { PedComponents.Head, (0, 0) },
        { PedComponents.Torso, (3, 0) },
        { PedComponents.Legs, (1, 0) },
        { PedComponents.Feet, (0, 0) },
        { PedComponents.Hair, (8, 0) },
        { PedComponents.Face, (8, 2) },
    },
    new Dictionary<int, (int PropIndex, int PropTexture)>
    {
        { 0, (-1, 0) },
        { 2, (1, 2) }  
    }),new PedPreset("Driver_Outfit2", "m_y_multiplayer", new Dictionary<int, (int Drawable, int Texture)>
    {
        { PedComponents.Head, (0, 0) },
        { PedComponents.Torso, (1, Main.GenerateRandomNumber(0, 2)) },
        { PedComponents.Legs, (1, 0) },
        { PedComponents.Feet, (0, 0) },
        { PedComponents.Hair, (0, 0) },
        { PedComponents.Face, (8, 2) },
    },
    new Dictionary<int, (int PropIndex, int PropTexture)>
    {
        { 0, (1, 3) }, 
        { 1, (1, 2) }  
    }),
};

        private static PedPreset GetPedPresetByName(string name)
        {
            return PedPresets.Find(preset => preset.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        }
        private static PedPreset GetRandomDriverPreset()
        {
            var driverPresets = PedPresets.FindAll(preset => preset.Name.StartsWith("Driver_"));
            if (driverPresets.Count > 0)
            {
                Random random = new Random();
                return driverPresets[random.Next(driverPresets.Count)];
            }

            Main.Log("No driver presets found. Using default driver preset.");
            return GetPedPresetByName("Driver_Outfit1");
        }
        private static PedPreset GetRandomPassengerPreset()
        {
            var passengerPresets = PedPresets.FindAll(preset => preset.Name.StartsWith("Passenger_"));
            if (passengerPresets.Count > 0)
            {
                Random random = new Random();
                return passengerPresets[random.Next(passengerPresets.Count)];
            }

            Main.Log("No passenger presets found. Using default passenger preset.");
            return GetPedPresetByName("Passenger_Outfit1");
        }


        #endregion



    }
}
