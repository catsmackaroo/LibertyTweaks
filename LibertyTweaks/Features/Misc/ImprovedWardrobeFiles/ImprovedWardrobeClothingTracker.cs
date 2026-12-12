using CCL.GTAIV;
using IVSDKDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class ImprovedWardrobeClothingTracker
    {
        private static readonly object clothingLock = new object();
        private static Dictionary<uint, HashSet<uint>> ownedUpperBody = new Dictionary<uint, HashSet<uint>>();
        private static Dictionary<uint, HashSet<uint>> ownedLowerBody = new Dictionary<uint, HashSet<uint>>();
        private static Dictionary<uint, HashSet<uint>> ownedFeet = new Dictionary<uint, HashSet<uint>>();
        private static Dictionary<uint, HashSet<uint>> ownedMisc = new Dictionary<uint, HashSet<uint>>();
        private static Dictionary<uint, HashSet<uint>> ownedMasks = new Dictionary<uint, HashSet<uint>>(); // Masks = Misc2
        private static HashSet<uint> ownedHats = new HashSet<uint>();
        private static HashSet<uint> ownedGlasses = new HashSet<uint>();

        private const string UpperBodyPrefix = "OwnedUpperBody";
        private const string LowerBodyPrefix = "OwnedLowerBody";
        private const string FeetPrefix = "OwnedFeet";
        private const string MiscPrefix = "OwnedMisc";
        private const string MasksPrefix = "OwnedMasks";
        private const string HatsPrefix = "OwnedHats";
        private const string GlassesPrefix = "OwnedGlasses";

        /// <summary>
        /// Periodically checks the player's current clothing and adds it to the owned lists.
        /// </summary>
        public static void Tick()
        {
            if ((!IS_PLAYER_CONTROL_ON(Main.PlayerIndex) && !NativeGame.IsScriptRunning("ambwardrobe")) || ImprovedWardrobeClothesVanStore.storeActive)
                return;

            uint currentTorso = GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, PedComponents.Torso);
            uint currentTorsoTexture = GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, PedComponents.Torso);

            uint currentLegs = GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, PedComponents.Legs);
            uint currentLegsTexture = GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, PedComponents.Legs);

            uint currentFeet = GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, PedComponents.Feet);
            uint currentFeetTexture = GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, PedComponents.Feet);

            uint currentMisc = GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, PedComponents.Misc);
            uint currentMiscTexture = GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, PedComponents.Misc);

            uint currentMasks = GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, PedComponents.Masks);
            uint currentMasksTexture = GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, PedComponents.Masks);

            GET_CHAR_PROP_INDEX(Main.PlayerHandle, 0, out int hat);
            if (hat >= 0)
                AddOwnedHat((uint)hat);

            GET_CHAR_PROP_INDEX(Main.PlayerHandle, 1, out int glasses);
            if (glasses >= 0)
                AddOwnedGlasses((uint)glasses);


            AddClothingWithTexture(PedComponents.Torso, currentTorso, currentTorsoTexture);
            AddClothingWithTexture(PedComponents.Legs, currentLegs, currentLegsTexture);
            AddClothingWithTexture(PedComponents.Feet, currentFeet, currentFeetTexture);
            AddClothingWithTexture(PedComponents.Misc, currentMisc, currentMiscTexture);
            AddClothingWithTexture(PedComponents.Masks, currentMasks, currentMasksTexture);
        }
        public static bool PlayerOwnsClothing(uint componentType, uint drawableId, uint textureId)
        {
            Dictionary<uint, HashSet<uint>> targetDictionary = null;

            switch (componentType)
            {
                case PedComponents.Torso:
                    targetDictionary = ownedUpperBody;
                    break;
                case PedComponents.Legs:
                    targetDictionary = ownedLowerBody;
                    break;
                case PedComponents.Feet:
                    targetDictionary = ownedFeet;
                    break;
                case PedComponents.Misc:
                    targetDictionary = ownedMisc;
                    break;
                case PedComponents.Masks:
                    targetDictionary = ownedMasks;
                    break;
                default:
                    return false;
            }


            return targetDictionary != null &&
                   targetDictionary.ContainsKey(drawableId) &&
                   targetDictionary[drawableId].Contains(textureId);
        }

        /// <summary>
        /// Adds a clothing item and its texture to the player's owned list.
        /// </summary>
        public static void AddClothingWithTexture(uint componentType, uint drawableId, uint textureId)
        {
            Dictionary<uint, HashSet<uint>> targetDictionary = null;

            switch (componentType)
            {
                case PedComponents.Torso:
                    targetDictionary = ownedUpperBody;
                    break;
                case PedComponents.Legs:
                    targetDictionary = ownedLowerBody;
                    break;
                case PedComponents.Feet:
                    targetDictionary = ownedFeet;
                    break;
                case PedComponents.Misc:
                    targetDictionary = ownedMisc;
                    break;
                case PedComponents.Masks:
                    targetDictionary = ownedMasks;
                    break;
                default:
                    return;
            }


            if (targetDictionary != null)
            {
                if (!targetDictionary.ContainsKey(drawableId))
                {
                    targetDictionary[drawableId] = new HashSet<uint>();
                }

                targetDictionary[drawableId].Add(textureId);
            }
        }
        public static void AddOwnedHat(uint hatIndex)
        {
            ownedHats.Add(hatIndex);
        }

        public static void AddOwnedGlasses(uint glassesIndex)
        {
            ownedGlasses.Add(glassesIndex);
        }
        public static bool PlayerOwnsHat(uint hatIndex)
        {
            return ownedHats.Contains(hatIndex);
        }

        public static bool PlayerOwnsGlasses(uint glassesIndex)
        {
            return ownedGlasses.Contains(glassesIndex);
        }

        public static List<uint> GetOwnedHats()
        {
            return ownedHats.OrderBy(x => x).ToList();
        }

        public static List<uint> GetOwnedGlasses()
        {
            return ownedGlasses.OrderBy(x => x).ToList();
        }

        public static void AddVanillaClothingToOwnedForTBoGT()
        {
            if (Main.Episode != (uint)Episode.TBoGT)
                return; 

            foreach (var item in ImprovedWardrobeClothesVanStore.VanillaClothingLimitsTorsoTBoGT)
            {
                for (uint texture = 0; texture <= item.Value; texture++)
                {
                    ImprovedWardrobeClothingTracker.AddClothingWithTexture(PedComponents.Torso, item.Key, texture);
                }
            }

            foreach (var item in ImprovedWardrobeClothesVanStore.VanillaClothingLimitsLegsTBoGT)
            {
                for (uint texture = 0; texture <= item.Value; texture++)
                {
                    ImprovedWardrobeClothingTracker.AddClothingWithTexture(PedComponents.Legs, item.Key, texture);
                }
            }

            foreach (var item in ImprovedWardrobeClothesVanStore.VanillaClothingLimitsFeetTBoGT)
            {
                for (uint texture = 0; texture <= item.Value; texture++)
                {
                    ImprovedWardrobeClothingTracker.AddClothingWithTexture(PedComponents.Feet, item.Key, texture);
                }
            }

            Main.Log("Added all vanilla TBoGT clothing to owned list.");
        }


        /// <summary>
        /// Saves the owned clothing data and textures to the save file.
        /// </summary>
        /// 
        public static void Save()
        {
            if (Main.GameSaved)
            {
                SaveClothingSet(ownedUpperBody, UpperBodyPrefix);
                SaveClothingSet(ownedLowerBody, LowerBodyPrefix);
                SaveClothingSet(ownedFeet, FeetPrefix);
                SaveClothingSet(ownedMisc, MiscPrefix);
                SaveClothingSet(ownedMasks, MasksPrefix);
                SavePropSet(ownedHats, HatsPrefix);
                SavePropSet(ownedGlasses, GlassesPrefix);
            }
        }

        /// <summary>
        /// Loads the owned clothing data and textures from the LibertyTweaks.save file.
        /// </summary>
        public static void Load()
        {
            lock (clothingLock)
            {
                LoadClothingSet(UpperBodyPrefix, ownedUpperBody);
                LoadClothingSet(LowerBodyPrefix, ownedLowerBody);
                LoadClothingSet(FeetPrefix, ownedFeet);
                LoadClothingSet(MiscPrefix, ownedMisc);
                LoadClothingSet(MasksPrefix, ownedMasks);
                LoadPropSet(HatsPrefix, ownedHats);
                LoadPropSet(GlassesPrefix, ownedGlasses);
            }
        }
        private static void SaveClothingSet(Dictionary<uint, HashSet<uint>> clothingSet, string prefix)
        {
            string serializedModels = string.Join(",", clothingSet.Keys);
            Main.GetTheSaveGame().SetValue(prefix, serializedModels);
            Main.Log($"Saved {prefix}: {serializedModels}");

            foreach (var model in clothingSet)
            {
                string textureKey = $"{prefix}Texture{model.Key}";
                string serializedTextures = string.Join(",", model.Value);
                Main.GetTheSaveGame().SetValue(textureKey, serializedTextures);
            }

            Main.GetTheSaveGame().Save();
        }

        private static void LoadClothingSet(string prefix, Dictionary<uint, HashSet<uint>> clothingSet)
        {
            clothingSet.Clear();

            string serializedModels = Main.GetTheSaveGame().GetValue(prefix);

            if (!string.IsNullOrEmpty(serializedModels))
            {
                var models = serializedModels.Split(',')
                                             .Select(item => uint.TryParse(item, out var value) ? value : (uint?)null)
                                             .Where(value => value.HasValue)
                                             .Select(value => value.Value);

                foreach (var model in models)
                {
                    string textureKey = $"{prefix}Texture{model}";
                    string serializedTextures = Main.GetTheSaveGame().GetValue(textureKey);

                    HashSet<uint> textures = new HashSet<uint>();
                    if (!string.IsNullOrEmpty(serializedTextures))
                    {
                        textures = serializedTextures.Split(',')
                                                     .Select(item => uint.TryParse(item, out var value) ? value : (uint?)null)
                                                     .Where(value => value.HasValue)
                                                     .Select(value => value.Value)
                                                     .ToHashSet();
                    }

                    clothingSet[model] = textures;
                }
            }
            else
            {
                Main.Log($"No data found for {prefix}");
            }
        }
        private static void SavePropSet(HashSet<uint> propSet, string prefix)
        {
            string serialized = string.Join(",", propSet);
            Main.GetTheSaveGame().SetValue(prefix, serialized);
            Main.Log($"Saved {prefix}: {serialized}");
            Main.GetTheSaveGame().Save();
        }

        private static void LoadPropSet(string prefix, HashSet<uint> propSet)
        {
            propSet.Clear();
            string serialized = Main.GetTheSaveGame().GetValue(prefix);
            if (!string.IsNullOrEmpty(serialized))
            {
                var items = serialized.Split(',')
                    .Select(item => uint.TryParse(item, out var value) ? value : (uint?)null)
                    .Where(value => value.HasValue)
                    .Select(value => value.Value);
                foreach (var i in items)
                    propSet.Add(i);
            }
            else
            {
                Main.Log($"No data found for {prefix}");
            }
        }

    }
}
