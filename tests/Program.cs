using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using BetterBeltStacking;
using HarmonyLib;

internal static class Program
{
    private static int checks;

    private static void Check(bool success, string name)
    {
        if (!success) throw new Exception("FAIL: " + name);
        checks++;
        Console.WriteLine("PASS: " + name);
    }

    private static void Throws(Action action, string name)
    {
        try { action(); }
        catch (InvalidOperationException) { Check(true, name); return; }
        throw new Exception("FAIL: " + name);
    }

    private sealed class Fixture
    {
        public byte Stack1, Stack2, Output;
        public short Item1, Count;
        public int Groups;
        public int AddCargo(short item, byte count, byte inc) => 0;
        public void Insert(int belt, int offset, int item, int limit, ref int count, ref int inc) { }
    }

    private static FieldInfo Field(string name) => typeof(Fixture).GetField(name);
    private static MethodInfo Method(string name) => typeof(Fixture).GetMethod(name);
    private static CodeInstruction C(OpCode opcode, object arg = null) => new CodeInstruction(opcode, arg);

    private static List<CodeInstruction> PilerFixture() => new List<CodeInstruction>
    {
        C(OpCodes.Ldarg_0), C(OpCodes.Ldfld, Field(nameof(Fixture.Stack1))),
        C(OpCodes.Ldarg_0), C(OpCodes.Ldfld, Field(nameof(Fixture.Stack2))), C(OpCodes.Add), C(OpCodes.Ldc_I4_4), C(OpCodes.Ble),
        C(OpCodes.Div), C(OpCodes.Ldc_R4, 4f), C(OpCodes.Mul),
        C(OpCodes.Ldfld, Field(nameof(Fixture.Item1))), C(OpCodes.Ldc_I4_4), C(OpCodes.Ldloc_S), C(OpCodes.Callvirt, Method(nameof(Fixture.AddCargo))),
        C(OpCodes.Ldloc_S), C(OpCodes.Ldc_I4_4), C(OpCodes.Sub), C(OpCodes.Conv_U1), C(OpCodes.Stfld, Field(nameof(Fixture.Stack1))),
        C(OpCodes.Ldc_I4_4), C(OpCodes.Pop)
    };

    private static List<CodeInstruction> SorterFixture() => new List<CodeInstruction>
    {
        C(OpCodes.Ldc_I4_4), C(OpCodes.Ldelem_I4), // Unrelated array index must stay intact.
        C(OpCodes.Ldarg_0), C(OpCodes.Ldfld, Field(nameof(Fixture.Output))),
        C(OpCodes.Ldloca_S), C(OpCodes.Ldloca_S), C(OpCodes.Callvirt, Method(nameof(Fixture.Insert))),
        C(OpCodes.Ldarg_0), C(OpCodes.Ldfld, Field(nameof(Fixture.Count))), C(OpCodes.Ldc_I4_1), C(OpCodes.Sub),
        C(OpCodes.Ldc_I4_4), C(OpCodes.Div), C(OpCodes.Ldc_I4_1), C(OpCodes.Add), C(OpCodes.Stfld, Field(nameof(Fixture.Groups)))
    };

    private static IEnumerable<CodeInstruction> Piler(IEnumerable<CodeInstruction> code) => PatchPatterns.PatchPiler(code, Field(nameof(Fixture.Stack1)), Field(nameof(Fixture.Stack2)), Field(nameof(Fixture.Item1)), Method(nameof(Fixture.AddCargo)));
    private static IEnumerable<CodeInstruction> Sorter(IEnumerable<CodeInstruction> code) => PatchPatterns.PatchSorter(code, Field(nameof(Fixture.Output)), Field(nameof(Fixture.Count)), Field(nameof(Fixture.Groups)), Method(nameof(Fixture.Insert)));

    private static int Calls(IEnumerable<CodeInstruction> code, string name) => code.Count(i => i.opcode == OpCodes.Call && i.operand is MethodInfo m && m.Name == name);

    private static void Main()
    {
        foreach (int limit in new[] { 4, 8, 16 })
        {
            RuntimeLimits.Configure(limit);
            Check(RuntimeLimits.ExpandTechLimit(4) == limit, $"max tech expands to {limit}");
            Check(RuntimeLimits.ExpandTechLimit(1) == 1 && RuntimeLimits.ExpandTechLimit(2) == 2 && RuntimeLimits.ExpandTechLimit(3) == 3, "lower tech levels preserved");
            Check(RuntimeLimits.ExpandTechLimit(6) == 6, "unrecognized external value preserved");
            Check(RuntimeLimits.SorterDivisor(4) == limit && RuntimeLimits.SorterDivisor(2) == 4, "sorter divisor follows expanded max only");
            Check(RuntimeLimits.PilerLimit() == limit && RuntimeLimits.PilerLimitFloat() == limit, "consistent merge and proportional split limit");
            Check(limit * 4 <= byte.MaxValue && limit * 2 * 4 <= byte.MaxValue, "full proliferator points fit in cargo and two-cargo merge");
        }
        Check(!RuntimeLimits.IsSupported(0) && !RuntimeLimits.IsSupported(32) && !RuntimeLimits.IsSupported(255), "out-of-scope limits rejected");

        var piler = PilerFixture();
        var pilerPatched = Piler(piler).ToList();
        Check(Calls(pilerPatched, nameof(RuntimeLimits.PilerLimit)) == 3 && Calls(pilerPatched, nameof(RuntimeLimits.PilerLimitFloat)) == 1, "all four piler operands patched");
        Check(pilerPatched[pilerPatched.Count - 2].opcode == OpCodes.Ldc_I4_4, "unrelated piler constant unchanged");

        var missing = PilerFixture();
        missing[8].operand = 5f;
        Throws(() => Piler(missing).ToList(), "reject changed piler IL");
        Check(missing[5].opcode == OpCodes.Ldc_I4_4, "reject before partial edits");
        var duplicate = PilerFixture();
        duplicate.AddRange(PilerFixture());
        Throws(() => Piler(duplicate).ToList(), "reject ambiguous piler IL");

        var sorter = SorterFixture();
        var dm = new DynamicMethod("Labels", typeof(void), Type.EmptyTypes);
        var label = dm.GetILGenerator().DefineLabel();
        sorter[11].labels.Add(label);
        var sorterPatched = Sorter(sorter).ToList();
        Check(Calls(sorterPatched, nameof(RuntimeLimits.ExpandTechLimit)) == 1 && Calls(sorterPatched, nameof(RuntimeLimits.SorterDivisor)) == 1, "both sorter operations patched");
        Check(sorterPatched[0].opcode == OpCodes.Ldc_I4_4, "unrelated sorter array index unchanged");
        Check(sorterPatched.Single(i => i.labels.Contains(label)).opcode == OpCodes.Ldarg_0, "original branch label retained on replacement");
        var changed = SorterFixture();
        changed[11] = C(OpCodes.Ldc_I4_3);
        Throws(() => Sorter(changed).ToList(), "reject changed sorter IL");
        Check(Calls(changed, nameof(RuntimeLimits.ExpandTechLimit)) == 0, "reject before inserting partial patch");
        Console.WriteLine($"All {checks} checks passed.");
    }
}
