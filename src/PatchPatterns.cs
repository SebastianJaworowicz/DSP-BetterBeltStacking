using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace BetterBeltStacking
{
    internal static class PatchPatterns
    {
        private static bool IsField(CodeInstruction code, OpCode opcode, FieldInfo field) => code.opcode == opcode && Equals(code.operand, field);
        private static bool IsFour(CodeInstruction code) => code.opcode == OpCodes.Ldc_I4_4 || (code.opcode == OpCodes.Ldc_I4 && Equals(code.operand, 4)) || (code.opcode == OpCodes.Ldc_I4_S && Convert.ToInt32(code.operand) == 4);
        private static bool IsOne(CodeInstruction code) => code.opcode == OpCodes.Ldc_I4_1 || (code.opcode == OpCodes.Ldc_I4 && Equals(code.operand, 1)) || (code.opcode == OpCodes.Ldc_I4_S && Convert.ToInt32(code.operand) == 1);
        private static bool IsLoadLocal(CodeInstruction code) => code.opcode == OpCodes.Ldloc || code.opcode == OpCodes.Ldloc_S || code.opcode == OpCodes.Ldloc_0 || code.opcode == OpCodes.Ldloc_1 || code.opcode == OpCodes.Ldloc_2 || code.opcode == OpCodes.Ldloc_3;
        private static bool IsCall(CodeInstruction code, MethodInfo method) => (code.opcode == OpCodes.Call || code.opcode == OpCodes.Callvirt) && Equals(code.operand, method);
        private static MethodInfo Helper(string name) => typeof(RuntimeLimits).GetMethod(name, BindingFlags.Public | BindingFlags.Static) ?? throw new MissingMethodException(name);

        private static int Unique(List<CodeInstruction> code, Func<int, bool> predicate, string description)
        {
            var matches = Enumerable.Range(0, code.Count).Where(predicate).ToArray();
            if (matches.Length != 1) throw new InvalidOperationException($"Unexpected IL for {description}: expected 1 match, found {matches.Length}.");
            return matches[0];
        }

        private static void ReplaceWithCall(CodeInstruction instruction, MethodInfo helper)
        {
            // Preserve labels and exception metadata on the replaced instruction.
            instruction.opcode = OpCodes.Call;
            instruction.operand = helper;
        }

        internal static IEnumerable<CodeInstruction> PatchPiler(IEnumerable<CodeInstruction> instructions, FieldInfo stack1, FieldInfo stack2, FieldInfo item1, MethodInfo addCargo)
        {
            var code = instructions.ToList();
            int compare = Unique(code, i => i >= 4 && i + 1 < code.Count && IsField(code[i - 4], OpCodes.Ldfld, stack1) && IsField(code[i - 2], OpCodes.Ldfld, stack2) && code[i - 1].opcode == OpCodes.Add && IsFour(code[i]) && (code[i + 1].opcode == OpCodes.Ble || code[i + 1].opcode == OpCodes.Ble_S), "piler merge limit");
            int inc = Unique(code, i => i >= 1 && i + 1 < code.Count && code[i - 1].opcode == OpCodes.Div && code[i].opcode == OpCodes.Ldc_R4 && Equals(code[i].operand, 4f) && code[i + 1].opcode == OpCodes.Mul, "piler proportional proliferator split");
            int output = Unique(code, i => i >= 1 && i + 2 < code.Count && IsField(code[i - 1], OpCodes.Ldfld, item1) && IsFour(code[i]) && IsLoadLocal(code[i + 1]) && IsCall(code[i + 2], addCargo), "piler output quantity");
            int remainder = Unique(code, i => i >= 1 && i + 3 < code.Count && IsLoadLocal(code[i - 1]) && IsFour(code[i]) && code[i + 1].opcode == OpCodes.Sub && code[i + 2].opcode == OpCodes.Conv_U1 && IsField(code[i + 3], OpCodes.Stfld, stack1), "piler remainder");
            if (!(compare < inc && inc < output && output < remainder)) throw new InvalidOperationException("Unexpected order of piler merge instructions.");

            ReplaceWithCall(code[compare], Helper(nameof(RuntimeLimits.PilerLimit)));
            ReplaceWithCall(code[inc], Helper(nameof(RuntimeLimits.PilerLimitFloat)));
            ReplaceWithCall(code[output], Helper(nameof(RuntimeLimits.PilerLimit)));
            ReplaceWithCall(code[remainder], Helper(nameof(RuntimeLimits.PilerLimit)));
            return code;
        }

        internal static IEnumerable<CodeInstruction> PatchSorter(IEnumerable<CodeInstruction> instructions, FieldInfo stackOutput, FieldInfo itemCount, FieldInfo stackCount, MethodInfo insert)
        {
            var code = instructions.ToList();
            int output = Unique(code, i => i >= 1 && i + 3 < code.Count && code[i - 1].opcode == OpCodes.Ldarg_0 && IsField(code[i], OpCodes.Ldfld, stackOutput) && (code[i + 1].opcode == OpCodes.Ldloca || code[i + 1].opcode == OpCodes.Ldloca_S) && (code[i + 2].opcode == OpCodes.Ldloca || code[i + 2].opcode == OpCodes.Ldloca_S) && IsCall(code[i + 3], insert), "sorter insertion limit");
            int divisor = Unique(code, i => i >= 3 && i + 4 < code.Count && IsField(code[i - 3], OpCodes.Ldfld, itemCount) && IsOne(code[i - 2]) && code[i - 1].opcode == OpCodes.Sub && IsFour(code[i]) && code[i + 1].opcode == OpCodes.Div && IsOne(code[i + 2]) && code[i + 3].opcode == OpCodes.Add && IsField(code[i + 4], OpCodes.Stfld, stackCount), "sorter remaining cargo count");
            if (output >= divisor) throw new InvalidOperationException("Unexpected order of sorter insertion and remainder instructions.");

            // Change the amount passed to the game's insertion API; the input
            // capacity and persisted tech values are intentionally untouched.
            code.Insert(output + 1, new CodeInstruction(OpCodes.Call, Helper(nameof(RuntimeLimits.ExpandTechLimit))));
            divisor++;
            // Keep the original label/exception-block ownership; replace the
            // constant by a call based on the sorter's original output tech.
            code[divisor].opcode = OpCodes.Ldarg_0;
            code[divisor].operand = null;
            code.Insert(divisor + 1, new CodeInstruction(OpCodes.Ldfld, stackOutput));
            code.Insert(divisor + 2, new CodeInstruction(OpCodes.Call, Helper(nameof(RuntimeLimits.SorterDivisor))));
            return code;
        }
    }
}
