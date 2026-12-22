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
        public byte Stack1, Stack2, Output, Input;
        public short Item1, Count;
        public int Groups, Time, Delay, StationCounter, BeltId, StorageInc;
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

    private static List<CodeInstruction> SorterFixture(bool bidirectional = false)
    {
        var il = new DynamicMethod("SorterFixture", typeof(void), Type.EmptyTypes).GetILGenerator();
        var skipPick = il.DefineLabel(); var release = il.DefineLabel(); var wait = il.DefineLabel(); var plainOutput = il.DefineLabel();
        var code = new List<CodeInstruction>
        {
            C(OpCodes.Ldc_I4_4), C(OpCodes.Ldelem_I4), // Unrelated array index.
            C(OpCodes.Ldarg_0), C(OpCodes.Ldfld, Field(nameof(Fixture.Groups))), C(OpCodes.Ldarg_0), C(OpCodes.Ldfld, Field(nameof(Fixture.Input))), C(OpCodes.Bge_S, skipPick), C(OpCodes.Nop)
        };
        if (!bidirectional)
        {
            code.AddRange(new[] { C(OpCodes.Ldarg_0), C(OpCodes.Ldfld, Field(nameof(Fixture.Groups))), C(OpCodes.Ldarg_0), C(OpCodes.Ldfld, Field(nameof(Fixture.Input))), C(OpCodes.Beq_S, release), C(OpCodes.Ldarg_0), C(OpCodes.Ldfld, Field(nameof(Fixture.Time))), C(OpCodes.Ldarg_0), C(OpCodes.Ldfld, Field(nameof(Fixture.Delay))), C(OpCodes.Blt, wait), C(OpCodes.Nop) });
            code[8].labels.Add(skipPick);
            code[code.Count - 1].labels.Add(release);
        }
        else code[code.Count - 1].labels.Add(skipPick);
        code.AddRange(new[]
        {
            C(OpCodes.Ldarg_0), C(OpCodes.Ldfld, Field(nameof(Fixture.Output))), C(OpCodes.Ldc_I4_1), C(OpCodes.Ble_S, plainOutput),
            C(OpCodes.Ldarg_0), C(OpCodes.Ldfld, Field(nameof(Fixture.Output))), C(OpCodes.Ldloca_S), C(OpCodes.Ldloca_S), C(OpCodes.Callvirt, Method(nameof(Fixture.Insert))),
            C(OpCodes.Ldarg_0), C(OpCodes.Ldfld, Field(nameof(Fixture.Count))), C(OpCodes.Ldc_I4_1), C(OpCodes.Sub), C(OpCodes.Ldc_I4_4), C(OpCodes.Div), C(OpCodes.Ldc_I4_1), C(OpCodes.Add), C(OpCodes.Stfld, Field(nameof(Fixture.Groups))), C(OpCodes.Nop)
        });
        code[code.Count - 1].labels.Add(plainOutput); code[code.Count - 1].labels.Add(wait);
        return code;
    }

    private static IEnumerable<CodeInstruction> Piler(IEnumerable<CodeInstruction> code) => PatchPatterns.PatchPiler(code, Field(nameof(Fixture.Stack1)), Field(nameof(Fixture.Stack2)), Field(nameof(Fixture.Item1)), Method(nameof(Fixture.AddCargo)));
    private static MethodInfo BatchMethod(string name) => typeof(SorterBatching).GetMethod(name);
    private static IEnumerable<CodeInstruction> Sorter(IEnumerable<CodeInstruction> code, bool bidirectional = false) => PatchPatterns.PatchSorter(code, Field(nameof(Fixture.Output)), Field(nameof(Fixture.Count)), Field(nameof(Fixture.Groups)), Field(nameof(Fixture.Input)), Field(nameof(Fixture.Time)), Field(nameof(Fixture.Delay)), Method(nameof(Fixture.Insert)), BatchMethod(nameof(SorterBatching.OutputLimit)), BatchMethod(nameof(SorterBatching.RemainingDivisor)), BatchMethod(nameof(SorterBatching.CanPickMore)), BatchMethod(nameof(SorterBatching.ShouldRelease)), BatchMethod(nameof(SorterBatching.InsertBatch)), bidirectional);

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

        foreach (bool bidirectional in new[] { false, true })
        {
            var sorter = SorterFixture(bidirectional);
            var dm = new DynamicMethod("Labels", typeof(void), Type.EmptyTypes);
            var labelGen = dm.GetILGenerator();
            for (int j = 0; j < 5; j++) labelGen.DefineLabel();
            var label = labelGen.DefineLabel();
            sorter[sorter.FindIndex(i => i.opcode == OpCodes.Ldc_I4_4 && i != sorter[0])].labels.Add(label);
            var sorterPatched = Sorter(sorter, bidirectional).ToList();
            Check(Calls(sorterPatched, nameof(SorterBatching.OutputLimit)) == 2 && Calls(sorterPatched, nameof(SorterBatching.RemainingDivisor)) == 1, "both output limits and remainder patched");
            Check(Calls(sorterPatched, nameof(SorterBatching.CanPickMore)) == 1 && Calls(sorterPatched, nameof(SorterBatching.ShouldRelease)) == (bidirectional ? 0 : 1), "pickup gate and applicable release patched");
            Check(Calls(sorterPatched, nameof(SorterBatching.InsertBatch)) == 1, "exact batch insertion patched");
            Check(sorterPatched[0].opcode == OpCodes.Ldc_I4_4, "unrelated sorter array index unchanged");
            Check(sorterPatched.Single(i => i.labels.Contains(label)).opcode == OpCodes.Ldarg_0, "original branch label retained on replacement");
            var changed = SorterFixture(bidirectional);
            changed[changed.FindIndex(i => i.opcode == OpCodes.Ldc_I4_4 && i != changed[0])] = C(OpCodes.Ldc_I4_3);
            Throws(() => Sorter(changed, bidirectional).ToList(), "reject changed sorter IL");
            Check(Calls(changed, nameof(SorterBatching.OutputLimit)) == 0, "reject before partial edits");
        }
        TestStationOutput();
        TestBatching();
        Console.WriteLine($"All {checks} checks passed.");
    }

    private static void TestStationOutput()
    {
        var station = new StationComponent();
        var traffic = new CargoTraffic();
        foreach (int stack in new[] { 1, 2, 3, 4, 8, 16 })
        foreach (int speed in new[] { 1, 2, 5, 6, 9, 10, 12 })
        {
            traffic.beltPool[1].speed = speed;
            int expected = stack > 4 && speed > 5 ? 0 : 1;
            Check(StationOutput.Cooldown(1, traffic, station, stack) == expected, $"station cooldown for stack {stack}, belt speed {speed}");
        }
        station.pilerCount = 4;
        Check(StationOutput.Cooldown(1, traffic, station, 8) == 1, "manual station output retains vanilla timing");
        station.pilerCount = 0;
        Check(StationOutput.Cooldown(0, traffic, station, 8) == 1 && StationOutput.Cooldown(2, traffic, station, 8) == 1 && StationOutput.Cooldown(1, null, station, 8) == 1, "invalid belts or traffic retain vanilla timing");
        traffic.beltPool[1].id = 0;
        Check(StationOutput.Cooldown(1, traffic, station, 8) == 1, "recycled belt retains vanilla timing");

        var code = new List<CodeInstruction>
        {
            C(OpCodes.Stfld, Field(nameof(Fixture.StorageInc))),
            C(OpCodes.Ldloc_S), C(OpCodes.Ldc_I4_1), C(OpCodes.Stfld, Field(nameof(Fixture.StationCounter))),
            C(OpCodes.Ldloc_S), C(OpCodes.Ldc_I4_1), C(OpCodes.Stfld, Field(nameof(Fixture.StationCounter)))
        };
        var helper = typeof(StationOutput).GetMethod(nameof(StationOutput.Cooldown));
        var patched = PatchPatterns.PatchStationCooldown(code, Field(nameof(Fixture.StationCounter)), Field(nameof(Fixture.BeltId)), Field(nameof(Fixture.StorageInc)), helper).ToList();
        Check(patched[2].opcode == OpCodes.Dup && patched[3].opcode == OpCodes.Ldfld && patched[4].opcode == OpCodes.Ldarg_1 && patched[5].opcode == OpCodes.Ldarg_0 && patched[6].opcode == OpCodes.Ldarg_3 && patched[7].opcode == OpCodes.Call && patched[8].opcode == OpCodes.Stfld, "cooldown helper preserves slot reference and argument order");
        Check(Calls(patched, nameof(StationOutput.Cooldown)) == 1 && patched[patched.Count - 2].opcode == OpCodes.Ldc_I4_1, "warper output cooldown unchanged");
        var missing = new List<CodeInstruction> { C(OpCodes.Ldloc_S), C(OpCodes.Ldc_I4_1), C(OpCodes.Stfld, Field(nameof(Fixture.StationCounter))) };
        Throws(() => PatchPatterns.PatchStationCooldown(missing, Field(nameof(Fixture.StationCounter)), Field(nameof(Fixture.BeltId)), Field(nameof(Fixture.StorageInc)), helper).ToList(), "reject changed station IL");
        var ambiguous = new List<CodeInstruction>();
        for (int i = 0; i < 2; i++) ambiguous.AddRange(new[] { C(OpCodes.Stfld, Field(nameof(Fixture.StorageInc))), C(OpCodes.Ldloc_S), C(OpCodes.Ldc_I4_1), C(OpCodes.Stfld, Field(nameof(Fixture.StationCounter))) });
        Throws(() => PatchPatterns.PatchStationCooldown(ambiguous, Field(nameof(Fixture.StationCounter)), Field(nameof(Fixture.BeltId)), Field(nameof(Fixture.StorageInc)), helper).ToList(), "reject ambiguous station IL");
    }

    private static void TestBatching()
    {
        const uint assembly = 0x02000001, lab = 0x07000001, belt = 0x01000001;
        var recipe = new RecipeExecuteData { products = new[] { 6006, 1105 } };
        var factory = new PlanetFactory();
        factory.factorySystem.assemblerPool = new[] { new AssemblerComponent(), new AssemblerComponent { id = 1, recipeExecuteData = recipe } };
        factory.factorySystem.labPool = new[] { new LabComponent(), new LabComponent { id = 1, recipeExecuteData = recipe } };
        foreach (int limit in new[] { 8, 16 })
        foreach (byte grade in new byte[] { 1, 2, 3, 4 })
        foreach (uint source in new[] { assembly, lab })
        {
            RuntimeLimits.Configure(limit);
            int target = grade == 4 ? limit : 4;
            var s = new InserterComponent { grade = grade, pickTargetTypedId = source, insertTargetTypedId = belt, itemId = 6006, stackInput = 1, stackOutput = 1, stackCount = 1, delay = 40000 };
            Check(SorterBatching.OutputLimit(ref s) == target && SorterBatching.RemainingDivisor(ref s) == target, $"grade {grade}, source {source:x}, limit {target}");
            var traffic = new CargoTraffic();
            for (int i = 1; i < target; i++)
            {
                s.itemCount = (short)i; s.time = int.MaxValue;
                if (!SorterBatching.CanPickMore(ref s) || SorterBatching.ShouldRelease(ref s, factory) || s.time != 0) throw new Exception("Premature release");
                int count = i, inc = i * 4;
                SorterBatching.InsertBatch(traffic, 1, 0, s.itemId, target, ref count, ref inc, ref s, factory, true);
                if (count != i || inc != i * 4 || traffic.DirectCalls != 0) throw new Exception("Partial bidirectional insertion");
            }
            Check(true, "both update paths wait without timeout until target count");
            s.itemCount = (short)target;
            Check(!SorterBatching.CanPickMore(ref s) && SorterBatching.ShouldRelease(ref s, factory), "full batch ready");
            int fullCount = target, fullInc = target * 4;
            traffic.Blocked = true;
            SorterBatching.InsertBatch(traffic, 1, 0, s.itemId, target, ref fullCount, ref fullInc, ref s, factory, true);
            Check(fullCount == target && fullInc == target * 4 && traffic.InsertedCount == 0, "blocked belt preserves all items and inc");
            traffic.Blocked = false;
            SorterBatching.InsertBatch(traffic, 1, 0, s.itemId, target, ref fullCount, ref fullInc, ref s, factory, true);
            Check(fullCount == 0 && fullInc == 0 && traffic.InsertedCount == target && traffic.InsertedInc == target * 4 && traffic.MergedCalls == 0, "full stack inserted atomically");
            s.itemCount = 1; s.filter = 1105;
            Check(SorterBatching.ShouldRelease(ref s, factory), "changed filter releases previously held product");
            int left = 1, leftInc = 2;
            SorterBatching.InsertBatch(traffic, 1, 0, s.itemId, target, ref left, ref leftInc, ref s, factory, true);
            Check(left == 0 && leftInc == 0, "obsolete partial batch safely drains");
        }
        RuntimeLimits.Configure(8);
        var ordinary = new InserterComponent { grade = 3, pickTargetTypedId = belt, insertTargetTypedId = assembly, stackOutput = 1, stackInput = 2, stackCount = 1, itemCount = 7, time = 0, delay = 40000 };
        Check(SorterBatching.OutputLimit(ref ordinary) == 1 && SorterBatching.CanPickMore(ref ordinary) && !SorterBatching.ShouldRelease(ref ordinary, factory), "machine input unchanged");
        ordinary.grade = 4; ordinary.stackOutput = 4; ordinary.insertTargetTypedId = belt;
        Check(SorterBatching.OutputLimit(ref ordinary) == 8 && SorterBatching.BatchTarget(ref ordinary) == 0, "belt-to-belt retains v0.1 behavior");
        var vanillaTraffic = new CargoTraffic(); int n = 2, p = 5;
        SorterBatching.InsertBatch(vanillaTraffic, 1, 0, 1105, 8, ref n, ref p, ref ordinary, factory, true);
        Check(vanillaTraffic.MergedCalls == 1 && vanillaTraffic.LastLimit == 8 && vanillaTraffic.DirectCalls == 0, "unscoped insertion uses vanilla merge API");
        ordinary.pickTargetTypedId = 0x06000001;
        Check(SorterBatching.BatchTarget(ref ordinary) == 0, "station-to-belt remains outside recipe batching");
        ordinary.pickTargetTypedId = assembly;
        RuntimeLimits.Configure(8, false, true);
        Check(SorterBatching.BatchTarget(ref ordinary) == 0 && SorterBatching.OutputLimit(ref ordinary) == 8, "full-stack switch restores v0.1 behavior");
        RuntimeLimits.Configure(8, true, false); ordinary.grade = 2;
        Check(SorterBatching.BatchTarget(ref ordinary) == 0, "ordinary sorter switch disables their batching");
        RuntimeLimits.Configure(8); ordinary.grade = 4; ordinary.itemId = 1105; ordinary.itemCount = 11;
        var excessTraffic = new CargoTraffic(); n = 11; p = 31;
        SorterBatching.InsertBatch(excessTraffic, 1, 0, 1105, 8, ref n, ref p, ref ordinary, factory, false);
        Check(n == 3 && p == 31 - excessTraffic.InsertedInc && excessTraffic.InsertedCount == 8, "legacy oversized cargo preserves mixed inc and remainder");
        Check(RuntimeLimits.ProductionBatchTarget(0) == 0 && RuntimeLimits.ProductionBatchTarget(5) == 0, "unknown sorter grades unaffected");
    }
}
