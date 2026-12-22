using System;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;

namespace BetterBeltStacking
{
    [BepInPlugin(Guid, Name, Version)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Guid = "com.sebastianjaworowicz.dsp.betterbeltstacking";
        public const string Name = "Better Belt Stacking";
        public const string Version = "0.2.1";
        private Harmony harmony;

        private void Awake()
        {
            var max = Config.Bind("BeltStacking", "MaxStackSize", 8, new ConfigDescription("Maximum cargo stack. Supported values: 4 (vanilla), 8, 16. Restart required.", new AcceptableValueList<int>(4, 8, 16)));
            var stations = Config.Bind("BeltStacking", "EnableStationStacking", true, "Expand automatic logistics-station output after the final vanilla stacking research.");
            var fastStationOutput = Config.Bind("BeltStacking", "EnableFastStationOutput", true, "Allow stations using automatic stacks above four to fill belts faster than Mk.III without an extra idle tick. Requires EnableStationStacking.");
            var sorters = Config.Bind("BeltStacking", "EnablePileSorterStacking", true, "Enable sorter changes (including optional production batching).");
            var pilers = Config.Bind("BeltStacking", "EnableAutomaticPilerStacking", true, "Expand the Automatic Piler merge limit.");

            var fullStacks = Config.Bind("BeltStacking", "RequireFullStacks", true, "Wait for a complete batch when extracting products from assemblers, smelters or labs to a belt. No timeout; recipe/filter changes can release leftovers.");
            var allSorters = Config.Bind("BeltStacking", "EnableAllSorterStacking", true, "Use complete 4-item batches on regular Mk.I-III production-output sorters when RequireFullStacks is enabled.");

            harmony = new Harmony(Guid);
            try
            {
                RuntimeLimits.Configure(max.Value, fullStacks.Value, allSorters.Value);
                if (max.Value == RuntimeLimits.VanillaLimit)
                {
                    Logger.LogInfo("Vanilla cargo stack limit selected; no patches installed.");
                    return;
                }
                GamePatches.Install(harmony, stations.Value, sorters.Value, pilers.Value, fastStationOutput.Value);
                Logger.LogInfo($"Better Belt Stacking active: limit={max.Value}, stations={stations.Value}, fastStationOutput={fastStationOutput.Value}, sorters={sorters.Value}, pilers={pilers.Value}, fullStacks={fullStacks.Value}, allSorters={allSorters.Value}. Restart to change settings.");
            }
            catch (Exception ex)
            {
                // Incompatible IL or another patch can prevent safe installation.
                // Revert every patch from this plugin; never patch only half a group.
                Logger.LogError($"Unable to install Better Belt Stacking safely: {ex}");
                try { harmony.UnpatchSelf(); }
                catch (Exception rollbackError) { Logger.LogError($"Patch rollback failed: {rollbackError}. Quit the game before loading a save."); }
            }
        }

        private void OnDestroy()
        {
            harmony?.UnpatchSelf();
        }
    }
}
