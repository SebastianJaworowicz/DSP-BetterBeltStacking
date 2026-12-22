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

        internal static IEnumerable<CodeInstruction> PatchStationCooldown(IEnumerable<CodeInstruction> instructions, FieldInfo counter, FieldInfo beltId, FieldInfo storageInc, MethodInfo cooldown)
        {
            var code = instructions.ToList();
            // The product-output success block first stores remaining count/inc,
            // then assigns counter = 1. Warper output has a separate assignment
            // and must retain the original timing.
            int point = Unique(code, i => i >= 2 && i + 1 < code.Count && IsField(code[i - 2], OpCodes.Stfld, storageInc) && IsLoadLocal(code[i - 1]) && IsOne(code[i]) && IsField(code[i + 1], OpCodes.Stfld, counter), "station product output cooldown");
            // SlotData& is already on the stack. Preserve it for stfld while
            // passing belt ID, traffic, station and technology stack to helper.
            code[point].opcode = OpCodes.Dup;
            code[point].operand = null;
            code.InsertRange(point + 1, new[] { new CodeInstruction(OpCodes.Ldfld, beltId), new CodeInstruction(OpCodes.Ldarg_1), new CodeInstruction(OpCodes.Ldarg_0), new CodeInstruction(OpCodes.Ldarg_3), new CodeInstruction(OpCodes.Call, cooldown) });
            ExpandShortBranches(code);
            return code;
        }

        internal static IEnumerable<CodeInstruction> PatchSorter(IEnumerable<CodeInstruction> instructions, FieldInfo stackOutput, FieldInfo itemCount, FieldInfo stackCount, FieldInfo stackInput, FieldInfo time, FieldInfo delay, MethodInfo insert, MethodInfo outputLimit, MethodInfo remainingDivisor, MethodInfo canPickMore, MethodInfo shouldRelease, MethodInfo insertBatch, bool bidirectional)
        {
            var code = instructions.ToList();
            int output = Unique(code, i => i >= 1 && i + 3 < code.Count && code[i - 1].opcode == OpCodes.Ldarg_0 && IsField(code[i], OpCodes.Ldfld, stackOutput) && (code[i + 1].opcode == OpCodes.Ldloca || code[i + 1].opcode == OpCodes.Ldloca_S) && (code[i + 2].opcode == OpCodes.Ldloca || code[i + 2].opcode == OpCodes.Ldloca_S) && IsCall(code[i + 3], insert), "sorter insertion limit");
            int outputGate = Unique(code, i => i >= 1 && i + 2 < code.Count && code[i - 1].opcode == OpCodes.Ldarg_0 && IsField(code[i], OpCodes.Ldfld, stackOutput) && IsOne(code[i + 1]) && (code[i + 2].opcode == OpCodes.Ble || code[i + 2].opcode == OpCodes.Ble_S), "sorter stacked output gate");
            int divisor = Unique(code, i => i >= 3 && i + 4 < code.Count && IsField(code[i - 3], OpCodes.Ldfld, itemCount) && IsOne(code[i - 2]) && code[i - 1].opcode == OpCodes.Sub && IsFour(code[i]) && code[i + 1].opcode == OpCodes.Div && IsOne(code[i + 2]) && code[i + 3].opcode == OpCodes.Add && IsField(code[i + 4], OpCodes.Stfld, stackCount), "sorter remaining cargo count");
            int pick = Unique(code, i => i + 4 < code.Count && code[i].opcode == OpCodes.Ldarg_0 && IsField(code[i + 1], OpCodes.Ldfld, stackCount) && code[i + 2].opcode == OpCodes.Ldarg_0 && IsField(code[i + 3], OpCodes.Ldfld, stackInput) && (code[i + 4].opcode == OpCodes.Bge || code[i + 4].opcode == OpCodes.Bge_S), "sorter pickup capacity");
            int release = -1;
            if (!bidirectional)
                release = Unique(code, i => i + 9 < code.Count && code[i].opcode == OpCodes.Ldarg_0 && IsField(code[i + 1], OpCodes.Ldfld, stackCount) && code[i + 2].opcode == OpCodes.Ldarg_0 && IsField(code[i + 3], OpCodes.Ldfld, stackInput) && (code[i + 4].opcode == OpCodes.Beq || code[i + 4].opcode == OpCodes.Beq_S) && code[i + 5].opcode == OpCodes.Ldarg_0 && IsField(code[i + 6], OpCodes.Ldfld, time) && code[i + 7].opcode == OpCodes.Ldarg_0 && IsField(code[i + 8], OpCodes.Ldfld, delay) && (code[i + 9].opcode == OpCodes.Blt || code[i + 9].opcode == OpCodes.Blt_S) && i + 10 < code.Count && code[i + 4].operand is Label label && code[i + 10].labels.Contains(label), "sorter full-or-timeout release");
            if (!(pick < outputGate && outputGate < output && output < divisor) || (!bidirectional && !(pick < release && release < outputGate))) throw new InvalidOperationException("Unexpected order of sorter instructions.");
            // Reject another mod's branch into a replaced sequence. Preserve
            // labels on the first instruction and original conditional branch.
            CheckInterior(code, pick + 1, pick + 3);
            if (!bidirectional) CheckInterior(code, release + 1, release + 8);
            CheckInterior(code, output + 3, output + 3);

            ReplaceWithCall(code[pick + 1], canPickMore);
            Nop(code[pick + 2]); Nop(code[pick + 3]);
            code[pick + 4].opcode = OpCodes.Brfalse;
            if (!bidirectional)
            {
                code[release + 1].opcode = OpCodes.Ldarg_1;
                code[release + 1].operand = null;
                ReplaceWithCall(code[release + 2], shouldRelease);
                for (int i = release + 3; i <= release + 8; i++) Nop(code[i]);
                code[release + 9].opcode = OpCodes.Brfalse;
            }

            // The same scoped effective limit controls the stacked-output gate,
            // cargo insertion and remaining stack count. Never change persisted
            // technology fields even for ordinary sorters.
            ReplaceWithCall(code[outputGate], outputLimit);
            ReplaceWithCall(code[output], outputLimit);
            code[divisor].opcode = OpCodes.Ldarg_0;
            code[divisor].operand = null;
            code.Insert(divisor + 1, new CodeInstruction(OpCodes.Call, remainingDivisor));
            ReplaceWithCall(code[output + 3], insertBatch);
            code.InsertRange(output + 3, new[] { new CodeInstruction(OpCodes.Ldarg_0), new CodeInstruction(OpCodes.Ldarg_1), new CodeInstruction(bidirectional ? OpCodes.Ldc_I4_1 : OpCodes.Ldc_I4_0) });
            // Added instructions can lengthen existing short branch distances.
            ExpandShortBranches(code);
            return code;
        }

        private static void CheckInterior(List<CodeInstruction> code, int start, int end)
        {
            for (int i = start; i <= end; i++)
                if (code[i].labels.Count != 0 || code[i].blocks.Count != 0) throw new InvalidOperationException("Unexpected branch or exception boundary inside sorter pattern.");
        }

        private static void Nop(CodeInstruction instruction)
        {
            instruction.opcode = OpCodes.Nop;
            instruction.operand = null;
        }

        private static void ExpandShortBranches(List<CodeInstruction> code)
        {
            foreach (var instruction in code)
            {
                var op = instruction.opcode;
                if (op == OpCodes.Br_S) instruction.opcode = OpCodes.Br;
                else if (op == OpCodes.Brfalse_S) instruction.opcode = OpCodes.Brfalse;
                else if (op == OpCodes.Brtrue_S) instruction.opcode = OpCodes.Brtrue;
                else if (op == OpCodes.Beq_S) instruction.opcode = OpCodes.Beq;
                else if (op == OpCodes.Bge_S) instruction.opcode = OpCodes.Bge;
                else if (op == OpCodes.Bgt_S) instruction.opcode = OpCodes.Bgt;
                else if (op == OpCodes.Ble_S) instruction.opcode = OpCodes.Ble;
                else if (op == OpCodes.Blt_S) instruction.opcode = OpCodes.Blt;
                else if (op == OpCodes.Bne_Un_S) instruction.opcode = OpCodes.Bne_Un;
                else if (op == OpCodes.Bge_Un_S) instruction.opcode = OpCodes.Bge_Un;
                else if (op == OpCodes.Bgt_Un_S) instruction.opcode = OpCodes.Bgt_Un;
                else if (op == OpCodes.Ble_Un_S) instruction.opcode = OpCodes.Ble_Un;
                else if (op == OpCodes.Blt_Un_S) instruction.opcode = OpCodes.Blt_Un;
                else if (op == OpCodes.Leave_S) instruction.opcode = OpCodes.Leave;
            }
        }
    }
}
