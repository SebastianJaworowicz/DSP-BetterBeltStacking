using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace BetterBeltStacking
{
    internal static class GamePatches
    {
        private static FieldInfo RequireField(Type type, string name, Type expectedType)
        {
            var field = AccessTools.DeclaredField(type, name);
            if (field == null || field.FieldType != expectedType) throw new MissingFieldException(type.FullName, name);
            return field;
        }

        private static MethodInfo RequireMethod(Type type, string name, params Type[] parameters)
        {
            return AccessTools.DeclaredMethod(type, name, parameters) ?? throw new MissingMethodException(type.FullName, name);
        }

        private static MethodInfo UniqueMethod(Type type, string name)
        {
            var matches = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly).Where(method => method.Name == name).ToArray();
            if (matches.Length != 1) throw new MissingMethodException(type.FullName, name);
            return matches[0];
        }

        private static HarmonyMethod PatchMethod(string name) => new HarmonyMethod(RequireMethod(typeof(GamePatches), name, name == nameof(StationPrefix) ? new[] { typeof(int).MakeByRefType() } : name == nameof(SorterTranspiler) ? new[] { typeof(IEnumerable<CodeInstruction>), typeof(MethodBase) } : new[] { typeof(IEnumerable<CodeInstruction>) }));

        internal static void Install(Harmony harmony, bool stations, bool sorters, bool pilers, bool fastStationOutput)
        {
            RequireField(typeof(Cargo), "stack", typeof(byte));
            RequireField(typeof(Cargo), "inc", typeof(byte));

            if (stations)
            {
                var method = RequireMethod(typeof(StationComponent), "UpdateOutputSlots", typeof(CargoTraffic), typeof(SignData[]), typeof(int), typeof(bool));
                RequireField(typeof(StationComponent), "pilerCount", typeof(int));
                harmony.Patch(method, prefix: PatchMethod(nameof(StationPrefix)), transpiler: fastStationOutput ? PatchMethod(nameof(StationOutputTranspiler)) : null);
            }

            if (pilers)
            {
                var method = UniqueMethod(typeof(PilerComponent), "InternalUpdate");
                harmony.Patch(method, transpiler: PatchMethod(nameof(PilerTranspiler)));
            }

            if (sorters)
            {
                foreach (string name in new[] { "InternalUpdate", "InternalUpdate_Bidirectional", "InternalUpdateNoAnim" })
                    harmony.Patch(UniqueMethod(typeof(InserterComponent), name), transpiler: PatchMethod(nameof(SorterTranspiler)));
            }
        }

        // The third parameter is the technology-derived stack limit. Explicit
        // station overrides (1..4) keep their vanilla meaning.
        public static void StationPrefix(ref int __2)
        {
            __2 = RuntimeLimits.ExpandTechLimit(__2);
        }

        public static IEnumerable<CodeInstruction> StationOutputTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            RequireField(typeof(BeltComponent), "speed", typeof(int));
            return PatchPatterns.PatchStationCooldown(instructions, RequireField(typeof(SlotData), "counter", typeof(int)), RequireField(typeof(SlotData), "beltId", typeof(int)), RequireField(typeof(StationStore), "inc", typeof(int)), AccessTools.Method(typeof(StationOutput), nameof(StationOutput.Cooldown)));
        }

        public static IEnumerable<CodeInstruction> PilerTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            var type = typeof(PilerComponent);
            return PatchPatterns.PatchPiler(instructions, RequireField(type, "cacheCargoStack1", typeof(byte)), RequireField(type, "cacheCargoStack2", typeof(byte)), RequireField(type, "cacheItemId1", typeof(short)), RequireMethod(typeof(CargoContainer), "AddCargo", typeof(short), typeof(byte), typeof(byte)));
        }

        public static IEnumerable<CodeInstruction> SorterTranspiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            var type = typeof(InserterComponent);
            return PatchPatterns.PatchSorter(instructions, RequireField(type, "stackOutput", typeof(byte)), RequireField(type, "itemCount", typeof(short)), RequireField(type, "stackCount", typeof(int)), RequireField(type, "stackInput", typeof(byte)), RequireField(type, "time", typeof(int)), RequireField(type, "delay", typeof(int)), RequireMethod(typeof(CargoTraffic), "TryInsertItemToBeltWithStackIncreasement", typeof(int), typeof(int), typeof(int), typeof(int), typeof(int).MakeByRefType(), typeof(int).MakeByRefType()), AccessTools.Method(typeof(SorterBatching), nameof(SorterBatching.OutputLimit)), AccessTools.Method(typeof(SorterBatching), nameof(SorterBatching.RemainingDivisor)), AccessTools.Method(typeof(SorterBatching), nameof(SorterBatching.CanPickMore)), AccessTools.Method(typeof(SorterBatching), nameof(SorterBatching.ShouldRelease)), AccessTools.Method(typeof(SorterBatching), nameof(SorterBatching.InsertBatch)), __originalMethod.Name == "InternalUpdate_Bidirectional");
        }
    }
}
