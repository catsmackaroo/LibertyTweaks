using CCL.GTAIV;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using System;
using System.Numerics;
using System.Collections.Generic;
using IVSDKDotNet.Enums;

namespace LibertyTweaks
{
    public class PersonalVehicleData
    {
        public IVVehicle VehicleInstance { get; set; }
        public string VehicleName { get; set; } = "Personal Vehicle";
        public uint ModelHash { get; set; }
        public bool IsCurrent { get; set; }
        public int Color1 { get; set; } = -1;
        public int Color2 { get; set; } = -1;
        public int Color3 { get; set; } = -1;
        public int Color4 { get; set; } = -1;
        public float DirtLevel { get; set; } = 0f;
        public bool[] Extras { get; set; } = new bool[10];
        public float EngineHealth { get; set; } = 1000f;
        public float BodyHealth { get; set; } = 1000f;
        public float PetrolTankHealth { get; set; } = 1000f;
        public float Price { get; set; } = 5000;
        public uint BasePrice { get; set; } = 5000;
        public int ForcedLightMode = 0;
        public bool HazardLightsEnabled;
        public bool IndicatorLightsEnabled;
        public bool InteriorLightsEnabled;

        // Shared Global Inventory Accessors
        public Dictionary<eWeaponType, int> WeaponStash
        {
            get => TrackedVehicle.SharedWeaponStash;
            set => TrackedVehicle.SharedWeaponStash = value;
        }

        public int StashedArmor
        {
            get => TrackedVehicle.SharedStashedArmor;
            set => TrackedVehicle.SharedStashedArmor = value;
        }

        // Upgrade Buffs
        public bool HasBulletproofTires { get; set; }
        public bool HasHydraulics { get; set; }
        public bool HasWeaponStash { get; set; }
        public bool HasProofedChassis { get; set; }
        public bool HasNitrous { get; set; }
        public bool HasRacingHarness { get; set; }
        public bool HasDriftTires { get; set; }
        public bool HasHighGripTires { get; set; }
        public bool HasBetterBrakes { get; set; }
        public bool HasBetterEngine { get; set; }
        public bool HasBetterTransmission { get; set; }
        public bool IsImpounded { get; set; }
        public bool IsDestroyed { get; set; }

        public void ResetUpgrades()
        {
            HasBulletproofTires = false;
            HasHydraulics = false;
            HasWeaponStash = false;
            HasProofedChassis = false;
            HasNitrous = false;
            HasRacingHarness = false;
            HasBetterTransmission = false;
            HasDriftTires = false;
            HasHighGripTires = false;
            HasBetterBrakes = false;
            HasBetterEngine = false;
            IsImpounded = false;
            IsDestroyed = false;
        }

        /// <summary>
        /// Calculates dynamic price using handling monetary value and total value of installed upgrades.
        /// </summary>
        public int CalculateTotalPrice()
        {
            uint basePrice = BasePrice > 0 ? BasePrice : 5000;
            basePrice = (uint)CommonHelpers.Clamp(basePrice, 1000, 100000);

            int upgradeValue = 0;

            if (HasBetterEngine) upgradeValue += PNSOverhaul.engineUpgradePrice;
            if (HasBetterBrakes) upgradeValue += PNSOverhaul.brakesUpgradePrice;
            if (HasBetterTransmission) upgradeValue += PNSOverhaul.transmissionUpgradePrice;

            if (HasDriftTires) upgradeValue += PNSOverhaul.driftTyresPrice;
            if (HasHighGripTires) upgradeValue += PNSOverhaul.highGripTyresPrice;
            if (HasBulletproofTires) upgradeValue += PNSOverhaul.bulletProofTyresPrice;

            if (HasHydraulics) upgradeValue += PNSOverhaul.hydraulicsPrice;
            if (HasNitrous) upgradeValue += PNSOverhaul.nitrousPrice;
            if (HasWeaponStash) upgradeValue += PNSOverhaul.weaponStashPrice;

            if (HasRacingHarness) upgradeValue += PNSOverhaul.racingHarnessPrice;
            if (HasProofedChassis) upgradeValue += PNSOverhaul.bulletProofChassisPrice;

            return (int)Math.Ceiling((double)basePrice + upgradeValue);
        }
        /// <summary>
        /// Reads live attributes from an active vehicle handle and updates this data instance.
        /// </summary>
        public void UpdateFromInstance(IVVehicle vehicle)
        {
            if (vehicle == null) return;
            int handle = vehicle.GetHandle();
            if (handle == 0) return;

            GET_CAR_MODEL(handle, out uint modelHash);
            ModelHash = modelHash;

            string handlingName = vehicle.Handling?.Name;
            string text = null;

            if (!string.IsNullOrEmpty(handlingName))
            {
                text = GET_STRING_FROM_TEXT_FILE(handlingName);
            }

            if (string.IsNullOrEmpty(text) && ModelHash != 0)
            {
                string hexHashKey = $"#{ModelHash:X8}";
                text = GET_STRING_FROM_TEXT_FILE(hexHashKey);
            }

            if (text == "NULL")
                text = handlingName;

            if (!string.IsNullOrEmpty(text))
            {
                VehicleName = text;
            }
            else if (!string.IsNullOrEmpty(handlingName))
            {
                VehicleName = System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(handlingName.ToLower());
            }
            else
            {
                VehicleName = "Vehicle";
            }
            Color1 = vehicle.PrimaryColor;
            Color2 = vehicle.SecondaryColor;
            Color3 = vehicle.TertiaryColor;
            Color4 = vehicle.QuaternaryColor;
            EngineHealth = vehicle.EngineHealth;
            PetrolTankHealth = vehicle.PetrolTankHealth;
            DirtLevel = vehicle.DirtLevel;

            if (vehicle != null && vehicle.Handling != null)
            {
                BasePrice = vehicle.Handling.MonetaryValue;
            }

            var bodyHp = vehicle.GetHealth();
            BodyHealth = bodyHp;

            for (int i = 1; i < Extras.Length; i++)
            {
                Extras[i] = IS_VEHICLE_EXTRA_TURNED_ON(handle, (uint)i);
            }

            Price = CalculateTotalPrice();
        }
    }

    public class TrackedVehicle
    {
        public static NativeBlip vehBlip;
        private static readonly object vehicleLock = new object();

        public static List<PersonalVehicleData> PersonalVehicles = new List<PersonalVehicleData>();

        public static Dictionary<eWeaponType, int> SharedWeaponStash = new Dictionary<eWeaponType, int>();
        public static int SharedStashedArmor = 0;

        public static PersonalVehicleData CurrentVehicleData => PersonalVehicles.Find(v => v != null && v.IsCurrent);

        public static void SetCurrentVehicle()
        {
            SetCurrentVehicle(-1);
        }

        /// <summary>
        /// Sets the current vehicle as a tracked personal vehicle into a specified slot index.
        /// </summary>
        public static void SetCurrentVehicle(int slotIndex)
        {
            lock (vehicleLock)
            {
                if (Main.PlayerVehicle == null) return;

                DeleteBlip();

                if (slotIndex >= 0)
                {
                    while (PersonalVehicles.Count <= slotIndex)
                    {
                        PersonalVehicles.Add(null);
                    }

                    for (int i = 0; i < PersonalVehicles.Count; i++)
                    {
                        PersonalVehicleData existing = PersonalVehicles[i];
                        if (existing != null)
                        {
                            existing.IsCurrent = false;

                            if (i != slotIndex && existing.VehicleInstance != null)
                            {
                                int handle = existing.VehicleInstance.GetHandle();
                                if (handle != 0)
                                {
                                    if (!IS_CHAR_IN_CAR(Main.PlayerHandle, handle))
                                    {
                                        existing.VehicleInstance.MarkAsNoLongerNeeded();
                                        MARK_CAR_AS_NO_LONGER_NEEDED(handle);
                                        DELETE_CAR(ref handle);
                                    }
                                    else
                                    {
                                        existing.VehicleInstance.MarkAsNoLongerNeeded();
                                    }
                                }
                                existing.VehicleInstance = null;
                            }
                        }
                    }

                    PersonalVehicleData vehData = PersonalVehicles[slotIndex];
                    if (vehData == null)
                    {
                        vehData = new PersonalVehicleData();
                        PersonalVehicles[slotIndex] = vehData;
                    }

                    int newHandle = Main.PlayerVehicle.GetHandle();
                    vehData.VehicleInstance = Main.PlayerVehicle;
                    GET_CAR_MODEL(newHandle, out uint model);
                    vehData.ModelHash = model;
                    vehData.IsCurrent = true;

                    vehData.UpdateFromInstance(Main.PlayerVehicle);
                }

                PersonalVehicleHandler.TrackedVehicle = Main.PlayerVehicle;
                BasicVehicle.Reset();
                Main.PlayerVehicle.SetAsMissionVehicle();
            }
        }

        /// <summary>
        /// Switches active status to a specific vehicle index in the personal vehicles list and removes previous active vehicles.
        /// </summary>
        public static void SetActiveVehicle(int slotIndex)
        {
            lock (vehicleLock)
            {
                if (slotIndex < 0 || slotIndex >= PersonalVehicles.Count) return;

                if (PersonalVehicles[slotIndex] != null && PersonalVehicles[slotIndex].IsDestroyed) return;

                DeleteBlip();

                for (int i = 0; i < PersonalVehicles.Count; i++)
                {
                    PersonalVehicleData veh = PersonalVehicles[i];
                    if (veh == null) continue;

                    bool isTargetSlot = (i == slotIndex);
                    veh.IsCurrent = isTargetSlot;

                    if (!isTargetSlot && veh.VehicleInstance != null)
                    {
                        int handle = veh.VehicleInstance.GetHandle();
                        if (handle != 0 && !IS_CHAR_IN_CAR(Main.PlayerHandle, handle))
                        {
                            veh.VehicleInstance.MarkAsNoLongerNeeded();
                            MARK_CAR_AS_NO_LONGER_NEEDED(handle);
                            DELETE_CAR(ref handle);
                        }
                        veh.VehicleInstance = null;
                    }
                }

                PersonalVehicleData active = CurrentVehicleData;
                if (active != null && active.VehicleInstance != null)
                {
                    PersonalVehicleHandler.TrackedVehicle = active.VehicleInstance;
                    active.VehicleInstance.SetAsMissionVehicle();
                    RestoreVehicleData(active.VehicleInstance, active);
                }
                else
                {
                    PersonalVehicleHandler.TrackedVehicle = null;
                }
            }
        }

        /// <summary>
        /// Safety check to ensure only ONE active personal vehicle instance exists in the world at any given time to prevent bugs.
        /// </summary>
        public static void EnforceSingleActiveVehicle()
        {
            lock (vehicleLock)
            {
                PersonalVehicleData activeData = CurrentVehicleData;

                for (int i = 0; i < PersonalVehicles.Count; i++)
                {
                    PersonalVehicleData vehData = PersonalVehicles[i];
                    if (vehData == null) continue;

                    if (vehData != activeData && vehData.VehicleInstance != null)
                    {
                        int handle = vehData.VehicleInstance.GetHandle();
                        if (handle != 0)
                        {
                            if (!IS_CHAR_IN_CAR(Main.PlayerHandle, handle))
                            {
                                vehData.VehicleInstance.MarkAsNoLongerNeeded();
                                MARK_CAR_AS_NO_LONGER_NEEDED(handle);
                                DELETE_CAR(ref handle);
                            }
                            else
                            {
                                vehData.VehicleInstance.MarkAsNoLongerNeeded();
                            }
                        }
                        vehData.VehicleInstance = null;
                    }
                }
            }
        }

        /// <summary>
        /// Handles setting active tracked vehicle as a mission vehicle if the player is far away; preventing deletion.
        /// </summary>
        public static void HandleMissionVehicleLogic()
        {
            lock (vehicleLock)
            {
                var active = CurrentVehicleData;
                if (active != null && active.VehicleInstance != null && active.VehicleInstance.GetHandle() != 0)
                {
                    var distance = Vector3.Distance(active.VehicleInstance.Matrix.Pos, Main.PlayerPed.Matrix.Pos);

                    if (distance > 75f)
                        active.VehicleInstance.SetAsMissionVehicle();
                    else
                        active.VehicleInstance.MarkAsNoLongerNeeded();
                }
            }
        }

        /// <summary>
        /// Resets active tracked vehicle or clears all tracked vehicles if specified.
        /// </summary>
        public static void Reset(bool clearAll = false)
        {
            lock (vehicleLock)
            {
                DeleteBlip();

                if (clearAll)
                {
                    foreach (var vehData in PersonalVehicles)
                    {
                        if (vehData != null && vehData.VehicleInstance != null)
                        {
                            int handle = vehData.VehicleInstance.GetHandle();
                            if (handle != 0)
                            {
                                vehData.VehicleInstance.MarkAsNoLongerNeeded();
                                MARK_CAR_AS_NO_LONGER_NEEDED(handle);
                                DELETE_CAR(ref handle);
                            }
                            vehData.VehicleInstance = null;
                        }
                    }
                    PersonalVehicles.Clear();
                    SharedWeaponStash.Clear();
                    SharedStashedArmor = 0;
                    PersonalVehicleHandler.TrackedVehicle = null;
                }
                else
                {
                    PersonalVehicleData active = CurrentVehicleData;
                    if (active != null)
                    {
                        active.IsCurrent = false;
                        if (active.VehicleInstance != null)
                        {
                            active.VehicleInstance.MarkAsNoLongerNeeded();
                            active.VehicleInstance = null;
                        }
                    }
                    PersonalVehicleHandler.TrackedVehicle = null;
                }
            }
        }

        /// <summary>
        /// Permanently deletes a vehicle slot and destroys the vehicle in-game.
        /// </summary>
        public static void DeleteSlot(int slotIndex, bool explodeVehicle = true)
        {
            lock (vehicleLock)
            {
                if (slotIndex < 0 || slotIndex >= PersonalVehicles.Count) return;

                PersonalVehicleData vehData = PersonalVehicles[slotIndex];
                if (vehData != null)
                {
                    if (vehData.VehicleInstance != null && vehData.VehicleInstance.GetHandle() != 0)
                    {
                        int handle = vehData.VehicleInstance.GetHandle();
                        vehData.VehicleInstance.MarkAsNoLongerNeeded();

                        if (explodeVehicle && !IS_CAR_DEAD(handle))
                        {
                            EXPLODE_CAR(handle, true, false);
                        }
                    }

                    if (vehData.IsCurrent)
                    {
                        DeleteBlip();
                        PersonalVehicleHandler.TrackedVehicle = null;
                    }

                    PersonalVehicles[slotIndex] = null;
                }
            }
        }

        /// <summary>
        /// Checks if the active tracked vehicle is dead. If so, marks it as destroyed.
        /// </summary>
        public static void HandleChecks()
        {
            lock (vehicleLock)
            {
                EnforceSingleActiveVehicle();

                PersonalVehicleData active = CurrentVehicleData;
                if (active != null)
                {
                    if (active.VehicleInstance != null && active.VehicleInstance.GetHandle() != 0)
                    {
                        if (IS_CAR_DEAD(active.VehicleInstance.GetHandle()) || !active.VehicleInstance.Exists())
                        {
                            active.IsDestroyed = true;
                            DeleteBlip();
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Handles blip behavior for active tracked personal vehicle.
        /// </summary>
        public static void HandleBlip()
        {
            lock (vehicleLock)
            {
                PersonalVehicleData active = CurrentVehicleData;

                if (active == null || IsVehicleInvalid(active.VehicleInstance))
                {
                    DeleteBlip();
                    return;
                }

                try
                {
                    bool isPlayerInCar = IS_CHAR_IN_CAR(Main.PlayerHandle, active.VehicleInstance.GetHandle());
                    bool isCarDead = IS_CAR_DEAD(active.VehicleInstance.GetHandle());

                    if (isPlayerInCar || isCarDead)
                    {
                        DeleteBlip();
                    }
                    else if (vehBlip == null || !vehBlip.IsValid)
                    {
                        CreateBlip(active.VehicleInstance, 1f);
                    }

                    if (vehBlip != null && vehBlip.IsValid)
                    {
                        if (PersonalVehicleHandler.EnableShowNearOnMissions)
                        {
                            bool shouldShowOnlyWhenNear = IVTheScripts.IsPlayerOnAMission();

                            if (vehBlip.ShowOnlyWhenNear != shouldShowOnlyWhenNear)
                            {
                                SwitchBlipBehavior();
                            }
                        }
                    }
                }
                catch
                {
                    Main.LogError("Error: Unable to handle blip.");
                }
            }
        }

        /// <summary>
        /// Handles saving of all tracked personal vehicles and the standalone global weapon stash.
        /// </summary>
        public static void Save()
        {
            lock (vehicleLock)
            {
                if (Main.GameSaved)
                {
                    Main.GetTheSaveGame().SetInteger("PersonalVehicleCount", PersonalVehicles.Count);

                    for (int i = 0; i < PersonalVehicles.Count; i++)
                    {
                        string prefix = (i == 0) ? "TrackedVehicle" : $"TrackedVehicle_{i}";
                        if (PersonalVehicles[i] != null)
                            SaveVehicle(PersonalVehicles[i], prefix);
                    }

                    Main.GetTheSaveGame().SetInteger("GlobalStashedArmor", SharedStashedArmor);
                    Main.GetTheSaveGame().SetInteger("GlobalWeaponStashCount", SharedWeaponStash.Count);

                    int wsIndex = 0;
                    foreach (var kvp in SharedWeaponStash)
                    {
                        Main.GetTheSaveGame().SetInteger($"GlobalWeaponStash_{wsIndex}_Type", (int)kvp.Key);
                        Main.GetTheSaveGame().SetInteger($"GlobalWeaponStash_{wsIndex}_Ammo", kvp.Value);
                        wsIndex++;
                    }

                    Main.GetTheSaveGame().Save();
                }
            }
        }

        /// <summary>
        /// Loads tracked personal vehicles and the standalone global weapon stash.
        /// </summary>
        public static void Load(bool shouldTeleportPlayer = true)
        {
            lock (vehicleLock)
            {
                PersonalVehicles.Clear();
                SharedWeaponStash.Clear();

                int vehicleCount = Main.GetTheSaveGame().GetInteger("PersonalVehicleCount", 0);

                if (vehicleCount == 0 && !string.IsNullOrEmpty(Main.GetTheSaveGame().GetValue("TrackedVehicleName")))
                {
                    vehicleCount = 1;
                }

                for (int i = 0; i < vehicleCount; i++)
                {
                    string prefix = (i == 0) ? "TrackedVehicle" : $"TrackedVehicle_{i}";

                    if (LoadVehicle(prefix, out PersonalVehicleData vehData, shouldTeleportPlayer))
                    {
                        PersonalVehicles.Add(vehData);
                        if (vehData.IsCurrent && vehData.VehicleInstance != null)
                        {
                            PersonalVehicleHandler.TrackedVehicle = vehData.VehicleInstance;
                        }
                    }
                    else
                    {
                        PersonalVehicles.Add(null);
                    }
                }

                SharedStashedArmor = Main.GetTheSaveGame().GetInteger("GlobalStashedArmor", 0);
                int globalWsCount = Main.GetTheSaveGame().GetInteger("GlobalWeaponStashCount", 0);

                for (int wsIndex = 0; wsIndex < globalWsCount; wsIndex++)
                {
                    int typeInt = Main.GetTheSaveGame().GetInteger($"GlobalWeaponStash_{wsIndex}_Type", -1);
                    int ammo = Main.GetTheSaveGame().GetInteger($"GlobalWeaponStash_{wsIndex}_Ammo", 0);
                    if (typeInt >= 0 && ammo > 0)
                    {
                        var weaponType = (eWeaponType)typeInt;
                        SharedWeaponStash[weaponType] = ammo;
                    }
                }

                if (SharedWeaponStash.Count == 0 && SharedStashedArmor == 0)
                {
                    MigrateLegacyStashData(vehicleCount);
                }

                EnforceSingleActiveVehicle();
            }
        }

        private static void MigrateLegacyStashData(int vehicleCount)
        {
            for (int i = 0; i < Math.Max(vehicleCount, 1); i++)
            {
                string prefix = (i == 0) ? "TrackedVehicle" : $"TrackedVehicle_{i}";

                int oldArmor = Main.GetTheSaveGame().GetInteger($"{prefix}StashedArmor", 0);
                if (oldArmor > SharedStashedArmor) SharedStashedArmor = oldArmor;

                int oldWsCount = Main.GetTheSaveGame().GetInteger($"{prefix}WeaponStashCount", 0);
                for (int wsIndex = 0; wsIndex < oldWsCount; wsIndex++)
                {
                    int typeInt = Main.GetTheSaveGame().GetInteger($"{prefix}WeaponStash_{wsIndex}_Type", -1);
                    int ammo = Main.GetTheSaveGame().GetInteger($"{prefix}WeaponStash_{wsIndex}_Ammo", 0);
                    if (typeInt >= 0 && ammo > 0)
                    {
                        var weaponType = (eWeaponType)typeInt;
                        if (!SharedWeaponStash.ContainsKey(weaponType))
                            SharedWeaponStash.Add(weaponType, ammo);
                    }
                }
            }
        }

        /// <summary>
        /// Restores saved properties onto ANY personal vehicle instance.
        /// </summary>
        public static void RestoreVehicleData(IVVehicle vehicle, PersonalVehicleData data)
        {
            if (vehicle == null || data == null) return;

            int handle = vehicle.GetHandle();
            if (handle == 0) return;

            var v = NativeWorld.GetVehicleInstanceFromHandle(handle);

            if (data.Color1 >= 0 && data.Color2 >= 0)
            {
                CHANGE_CAR_COLOUR(handle, data.Color1, data.Color2);
            }
            if (data.Color3 >= 0 && data.Color4 >= 0)
            {
                SET_EXTRA_CAR_COLOURS(handle, data.Color3, data.Color4);
            }

            if (data.DirtLevel >= 0f)
            {
                SET_VEHICLE_DIRT_LEVEL(handle, data.DirtLevel);
            }

            if (data.Extras != null)
            {
                for (int i = 1; i < data.Extras.Length; i++)
                {
                    if (data.Extras[i])
                        TURN_OFF_VEHICLE_EXTRA(handle, i, false);
                    else
                        TURN_OFF_VEHICLE_EXTRA(handle, i, true);
                }
            }

            if (data.HasBulletproofTires)
            {
                SET_CAN_BURST_CAR_TYRES(handle, false);
            }
            if (data.HasProofedChassis)
            {
                SET_CAR_PROOFS(handle, true, true, true, true, true);
            }

            SET_HAS_BEEN_OWNED_BY_PLAYER(handle, true);
            if (vehicle.VehicleFlags != null)
            {
                vehicle.VehicleFlags.NeedsToBeHotWired = false;
            }

            if (data.EngineHealth > 0)
            {
                v.EngineHealth = data.EngineHealth;
            }
            if (data.PetrolTankHealth > 0)
            {
                v.PetrolTankHealth = data.PetrolTankHealth;
            }
            if (data.BodyHealth > 0)
            {
                v.Health = data.BodyHealth;
            }
        }

        /// <summary>
        /// Spawns any personal vehicle at a nearby parked location and restores all of its saved data.
        /// </summary>
        public static IVVehicle SpawnAndDeliverVehicleNearby(PersonalVehicleData vehData)
        {
            if (Main.PlayerPed == null || Main.PlayerPed.Matrix == null || vehData == null || vehData.ModelHash == 0)
                return null;

            Vector3 targetPos = Vector3.Zero;
            float targetHeading = 0f;
            IVVehicle carToReplace = null;

            CoordLocation nearestLocation = VehicleHelpers.GetNearestDeliveryLocation(Main.PlayerPed.Matrix.Pos);

            if (nearestLocation != null && nearestLocation.ToVector3() != Vector3.Zero)
            {
                float dist = Vector3.Distance(Main.PlayerPed.Matrix.Pos, nearestLocation.ToVector3());
                if (dist < 150f)
                {
                    targetPos = nearestLocation.ToVector3();
                    targetHeading = nearestLocation.Heading;
                }
            }

            if (targetPos == Vector3.Zero)
            {
                IVPool vehPool = IVPools.GetVehiclePool();
                if (vehPool != null)
                {
                    float searchRadius = 1000f;
                    List<int> checkedVehicles = new List<int>();
                    float closestDistance = float.MaxValue;

                    for (int i = 0; i < vehPool.Count; i++)
                    {
                        int candidate = GET_CLOSEST_CAR(Main.PlayerPed.Matrix.Pos, searchRadius, 0, (uint)i);
                        if (candidate == 0 || checkedVehicles.Contains(candidate))
                            continue;

                        checkedVehicles.Add(candidate);
                        GET_DRIVER_OF_CAR(candidate, out int carDriver);
                        IVVehicle currentCarVeh = NativeWorld.GetVehicleInstanceFromHandle(candidate);

                        if (currentCarVeh != null && currentCarVeh.VehicleFlags != null && currentCarVeh.Matrix != null &&
                            !currentCarVeh.VehicleFlags.EngineOn && carDriver == 0 &&
                            !IS_CAR_A_MISSION_CAR(candidate) &&
                            !IS_THIS_MODEL_A_BOAT((uint)currentCarVeh.ModelIndex) &&
                            !IS_THIS_MODEL_A_HELI((uint)currentCarVeh.ModelIndex))
                        {
                            float distanceToPlayer = (currentCarVeh.Matrix.Pos - Main.PlayerPed.Matrix.Pos).Length();
                            if (distanceToPlayer < closestDistance)
                            {
                                closestDistance = distanceToPlayer;
                                carToReplace = currentCarVeh;
                            }
                        }
                    }

                    if (carToReplace != null && carToReplace.Matrix != null)
                    {
                        targetPos = carToReplace.Matrix.Pos;
                        GET_CAR_HEADING(carToReplace.GetHandle(), out targetHeading);
                    }
                }
            }

            IVVehicle newVeh = NativeWorld.SpawnVehicle(vehData.ModelHash, targetPos, out int newHandle, true);
            if (newVeh != null && newHandle != 0)
            {
                SET_CAR_HEADING(newHandle, targetHeading);
                SET_CAR_ON_GROUND_PROPERLY(newHandle);
                SET_CAR_ENGINE_ON(newHandle, false, false);
                CLOSE_ALL_CAR_DOORS(newHandle);

                RestoreVehicleData(newVeh, vehData);

                IVGame.ShowSubtitleMessage("Vehicle delivered nearby.");

                if (carToReplace != null && carToReplace.GetHandle() != 0)
                {
                    carToReplace.MarkAsNoLongerNeeded();
                    carToReplace.Delete();
                }

                PersonalVehicleHandler.ShouldDeliver = false;
                return newVeh;
            }

            return null;
        }

        /// <summary>
        /// Despawns other personal vehicles from the world and delivers the selected personal vehicle.
        /// </summary>
        public static void RequestDelivery(int slotIndex)
        {
            lock (vehicleLock)
            {
                if (slotIndex < 0 || slotIndex >= PersonalVehicles.Count) return;

                PersonalVehicleData targetVeh = PersonalVehicles[slotIndex];
                if (targetVeh == null || targetVeh.IsDestroyed || targetVeh.IsImpounded) return;

                for (int i = 0; i < PersonalVehicles.Count; i++)
                {
                    if (i != slotIndex && PersonalVehicles[i] != null)
                    {
                        var otherVeh = PersonalVehicles[i];
                        if (otherVeh.VehicleInstance != null)
                        {
                            int handle = otherVeh.VehicleInstance.GetHandle();
                            if (handle != 0 && !IS_CHAR_IN_CAR(Main.PlayerHandle, handle))
                            {
                                otherVeh.VehicleInstance.MarkAsNoLongerNeeded();
                                MARK_CAR_AS_NO_LONGER_NEEDED(handle);
                                DELETE_CAR(ref handle);
                            }
                            otherVeh.VehicleInstance = null;
                        }
                    }
                }

                SetActiveVehicle(slotIndex);

                if (targetVeh.VehicleInstance == null || targetVeh.VehicleInstance.GetHandle() == 0)
                {
                    IVVehicle spawnedVeh = SpawnAndDeliverVehicleNearby(targetVeh);
                    if (spawnedVeh != null)
                    {
                        targetVeh.VehicleInstance = spawnedVeh;
                        PersonalVehicleHandler.TrackedVehicle = spawnedVeh;
                        spawnedVeh.SetAsMissionVehicle();
                        CreateBlip(spawnedVeh, 1.0f);
                        IVGame.ShowSubtitleMessage("Vehicle delivered nearby.");
                    }
                }
                else
                {
                    if (VehicleHelpers.TeleportVehicleNearby(targetVeh.VehicleInstance))
                    {
                        RestoreVehicleData(targetVeh.VehicleInstance, targetVeh);
                        CreateBlip(targetVeh.VehicleInstance, 1.0f);
                        IVGame.ShowSubtitleMessage("Vehicle delivered nearby.");
                    }
                }
            }
        }

        private static bool IsVehicleInvalid(IVVehicle vehicle)
        {
            return vehicle == null || vehicle.GetHandle() == 0;
        }

        public static void DeleteBlip()
        {
            vehBlip?.Delete();
            vehBlip = null;
        }

        public static void CreateBlip(IVVehicle vehicle, float scale)
        {
            if (vehicle == null || vehicle.GetHandle() == 0) return;

            vehBlip = vehicle.AttachBlip();

            if (Main.AllowReplaceFiles)
            {
                if (vehBlip != null && vehBlip.Handle != 0)
                {
                    if (Main.Episode != (uint)Episode.TLaD && Main.Episode != (uint)Episode.TBoGT)
                    {
                        vehBlip.Icon = BlipIcon.Misc_MultiplayerTutorial;
                        vehBlip.Scale = 0.8f;
                    }
                    else
                    {
                        vehBlip.Icon = BlipIcon.Building_Garage;
                        vehBlip.Scale = scale;
                    }
                }
            }
            else
            {
                if (vehBlip != null && vehBlip.Handle != 0)
                {
                    vehBlip.Icon = BlipIcon.Building_Garage;
                    vehBlip.Scale = scale;
                }
            }

            if (vehBlip != null && vehBlip.Handle != 0)
            {
                vehBlip.Name = "Personal Vehicle";
                vehBlip.Display = eBlipDisplay.BLIP_DISPLAY_MAP_ONLY;
            }
        }

        private static void SaveVehicle(PersonalVehicleData data, string prefix)
        {
            if (data == null) return;

            if (data.VehicleInstance != null && data.VehicleInstance.GetHandle() != 0)
            {
                data.UpdateFromInstance(data.VehicleInstance);
                Main.GetTheSaveGame().SetFloat($"{prefix}Heading", data.VehicleInstance.GetHeading());
                Main.GetTheSaveGame().SetVector3($"{prefix}Position", data.VehicleInstance.Matrix.Pos);
                Main.GetTheSaveGame().SetBoolean($"{prefix}SavedInCar", IS_CHAR_IN_CAR(Main.PlayerHandle, data.VehicleInstance.GetHandle()));
            }

            data.Price = data.CalculateTotalPrice();

            Main.GetTheSaveGame().SetValue($"{prefix}Name", data.VehicleName);
            Main.GetTheSaveGame().SetInteger($"{prefix}Model", (int)data.ModelHash);
            Main.GetTheSaveGame().SetBoolean($"{prefix}IsCurrent", data.IsCurrent);
            Main.GetTheSaveGame().SetBoolean($"{prefix}IsImpounded", data.IsImpounded);
            Main.GetTheSaveGame().SetBoolean($"{prefix}IsDestroyed", data.IsDestroyed);

            Main.GetTheSaveGame().SetInteger($"{prefix}Color1", data.Color1);
            Main.GetTheSaveGame().SetInteger($"{prefix}Color2", data.Color2);
            Main.GetTheSaveGame().SetInteger($"{prefix}Color3", data.Color3);
            Main.GetTheSaveGame().SetInteger($"{prefix}Color4", data.Color4);
            Main.GetTheSaveGame().SetFloat($"{prefix}EngineHealth", data.EngineHealth);
            Main.GetTheSaveGame().SetFloat($"{prefix}BodyHealth", data.BodyHealth);
            Main.GetTheSaveGame().SetFloat($"{prefix}PetrolTankHealth", data.PetrolTankHealth);
            Main.GetTheSaveGame().SetFloat($"{prefix}Dirt", data.DirtLevel);
            Main.GetTheSaveGame().SetFloat($"{prefix}Price", data.Price);

            Main.GetTheSaveGame().SetBoolean($"{prefix}BuffBulletproofTires", data.HasBulletproofTires);
            Main.GetTheSaveGame().SetBoolean($"{prefix}BuffHydraulics", data.HasHydraulics);
            Main.GetTheSaveGame().SetBoolean($"{prefix}BuffWeaponStash", data.HasWeaponStash);
            Main.GetTheSaveGame().SetBoolean($"{prefix}BuffProofedChassis", data.HasProofedChassis);
            Main.GetTheSaveGame().SetBoolean($"{prefix}BuffNitrous", data.HasNitrous);
            Main.GetTheSaveGame().SetBoolean($"{prefix}BuffRacingHarness", data.HasRacingHarness);
            Main.GetTheSaveGame().SetBoolean($"{prefix}BuffDriftTires", data.HasDriftTires);
            Main.GetTheSaveGame().SetBoolean($"{prefix}BuffHighGripTires", data.HasHighGripTires);
            Main.GetTheSaveGame().SetBoolean($"{prefix}BuffBetterBrakes", data.HasBetterBrakes);
            Main.GetTheSaveGame().SetBoolean($"{prefix}BuffBetterEngine", data.HasBetterEngine);
            Main.GetTheSaveGame().SetBoolean($"{prefix}BuffBetterTransmission", data.HasBetterTransmission);

            if (data.Extras != null)
            {
                for (int i = 1; i < data.Extras.Length; i++)
                {
                    Main.GetTheSaveGame().SetBoolean($"{prefix}Extra{i}", data.Extras[i]);
                }
            }
        }

        private static bool LoadVehicle(string prefix, out PersonalVehicleData data, bool teleport = true)
        {
            data = new PersonalVehicleData();

            string name = Main.GetTheSaveGame().GetValue($"{prefix}Name");
            uint modelID = (uint)Main.GetTheSaveGame().GetInteger($"{prefix}Model");

            data.VehicleName = !string.IsNullOrEmpty(name) ? name : "Personal Vehicle";
            data.ModelHash = modelID;
            data.IsCurrent = Main.GetTheSaveGame().GetBoolean($"{prefix}IsCurrent", prefix == "TrackedVehicle");
            data.IsImpounded = Main.GetTheSaveGame().GetBoolean($"{prefix}IsImpounded", false);
            data.IsDestroyed = Main.GetTheSaveGame().GetBoolean($"{prefix}IsDestroyed", false);

            if (data.IsDestroyed || modelID == 0)
            {
                data.VehicleInstance = null;
                return true;
            }

            Vector3 pos = Main.GetTheSaveGame().GetVector3($"{prefix}Position");
            data.Color1 = Main.GetTheSaveGame().GetInteger($"{prefix}Color1", -1);
            data.Color2 = Main.GetTheSaveGame().GetInteger($"{prefix}Color2", -1);
            data.Color3 = Main.GetTheSaveGame().GetInteger($"{prefix}Color3", -1);
            data.Color4 = Main.GetTheSaveGame().GetInteger($"{prefix}Color4", -1);
            data.EngineHealth = Main.GetTheSaveGame().GetFloat($"{prefix}EngineHealth", 1000f);
            data.BodyHealth = Main.GetTheSaveGame().GetFloat($"{prefix}BodyHealth", 1000f);
            data.PetrolTankHealth = Main.GetTheSaveGame().GetFloat($"{prefix}PetrolTankHealth", 1000f);
            data.DirtLevel = Main.GetTheSaveGame().GetFloat($"{prefix}Dirt", 0f);
            data.Price = Main.GetTheSaveGame().GetFloat($"{prefix}Price", 5000f);

            float heading = Main.GetTheSaveGame().GetFloat($"{prefix}Heading");
            bool savedInCar = Main.GetTheSaveGame().GetBoolean($"{prefix}SavedInCar");

            for (int i = 1; i < data.Extras.Length; i++)
            {
                data.Extras[i] = Main.GetTheSaveGame().GetBoolean($"{prefix}Extra{i}");
            }

            data.HasBulletproofTires = Main.GetTheSaveGame().GetBoolean($"{prefix}BuffBulletproofTires", false);
            data.HasHydraulics = Main.GetTheSaveGame().GetBoolean($"{prefix}BuffHydraulics", false);
            data.HasWeaponStash = Main.GetTheSaveGame().GetBoolean($"{prefix}BuffWeaponStash", false);
            data.HasProofedChassis = Main.GetTheSaveGame().GetBoolean($"{prefix}BuffProofedChassis", false);
            data.HasNitrous = Main.GetTheSaveGame().GetBoolean($"{prefix}BuffNitrous", false);
            data.HasRacingHarness = Main.GetTheSaveGame().GetBoolean($"{prefix}BuffRacingHarness", false);
            data.HasDriftTires = Main.GetTheSaveGame().GetBoolean($"{prefix}BuffDriftTires", false);
            data.HasHighGripTires = Main.GetTheSaveGame().GetBoolean($"{prefix}BuffHighGripTires", false);
            data.HasBetterBrakes = Main.GetTheSaveGame().GetBoolean($"{prefix}BuffBetterBrakes", false);
            data.HasBetterEngine = Main.GetTheSaveGame().GetBoolean($"{prefix}BuffBetterEngine", false);
            data.HasBetterTransmission = Main.GetTheSaveGame().GetBoolean($"{prefix}BuffBetterTransmission", false);

            if (pos != Vector3.Zero)
            {
                try
                {
                    int closestCar = GET_CLOSEST_CAR(pos, 10f, 0, 70);
                    if (closestCar != 0)
                    {
                        MARK_CAR_AS_NO_LONGER_NEEDED(closestCar);
                        DELETE_CAR(ref closestCar);
                    }

                    IVVehicle vehicle = NativeWorld.SpawnVehicle(modelID, pos, out int savedVehicleHandle, true);

                    if (savedInCar && data.IsCurrent && teleport)
                    {
                        _TASK_ENTER_CAR_AS_DRIVER(Main.PlayerHandle, savedVehicleHandle, 1);
                        SET_CAR_ENGINE_ON(savedVehicleHandle, true, true);
                    }

                    SET_CAR_ON_GROUND_PROPERLY(savedVehicleHandle);
                    SET_CAR_HEADING(savedVehicleHandle, heading);

                    RestoreVehicleData(vehicle, data);
                    data.VehicleInstance = vehicle;
                   
                    return true;
                }
                catch (Exception ex)
                {
                    Main.LogError("Error spawning vehicle: " + ex.Message);
                    return false;
                }
            }

            return true;
        }

        private static void SwitchBlipBehavior()
        {
            vehBlip.ShowOnlyWhenNear = !vehBlip.ShowOnlyWhenNear;
            Main.Log($"Switching blip behavior for tracked vehicle... ShowOnlyWhenNear is now {vehBlip.ShowOnlyWhenNear.ToString()}");
        }
    }
}