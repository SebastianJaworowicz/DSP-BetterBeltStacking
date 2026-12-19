using System;

namespace BetterBeltStacking
{
    // Typed component IDs from the game's PickFrom/InsertInto dispatch. Restrict
    // batching to recipe-producing buildings -> conveyor, never machine inputs,
    // belt-to-belt sorting, storage, stations, or fuel transfer.
    public static class SorterBatching
    {
        private const uint TypeMask = 0xff000000u;
        private const uint IdMask = 0x00ffffffu;
        private const uint Belt = 0x01000000u;
        private const uint Assembler = 0x02000000u;
        private const uint Lab = 0x07000000u;

        public static int BatchTarget(ref InserterComponent sorter)
        {
            uint source = sorter.pickTargetTypedId & TypeMask;
            if ((source != Assembler && source != Lab) || (sorter.insertTargetTypedId & TypeMask) != Belt) return 0;
            return RuntimeLimits.ProductionBatchTarget(sorter.grade);
        }

        public static int OutputLimit(ref InserterComponent sorter)
        {
            int target = BatchTarget(ref sorter);
            return target != 0 ? target : RuntimeLimits.ExpandTechLimit(sorter.stackOutput);
        }

        public static int RemainingDivisor(ref InserterComponent sorter)
        {
            int target = BatchTarget(ref sorter);
            return target != 0 ? target : RuntimeLimits.SorterDivisor(sorter.stackOutput);
        }

        public static bool CanPickMore(ref InserterComponent sorter)
        {
            int target = BatchTarget(ref sorter);
            return target != 0 ? sorter.itemCount < target : sorter.stackCount < sorter.stackInput;
        }

        // The item may have become impossible to produce (recipe or filter
        // changed, source removed). Flush an already-held remainder rather than
        // permanently pinning the sorter to an obsolete product.
        private static bool CanComplete(ref InserterComponent sorter, PlanetFactory factory)
        {
            if (sorter.filter != 0 && sorter.filter != sorter.itemId) return false;
            int id = (int)(sorter.pickTargetTypedId & IdMask);
            if (id <= 0 || factory == null || factory.factorySystem == null) return false;
            var system = factory.factorySystem;
            RecipeExecuteData recipe = null;
            switch (sorter.pickTargetTypedId & TypeMask)
            {
                case Assembler:
                    var assemblers = system.assemblerPool;
                    if (assemblers != null && id < assemblers.Length && assemblers[id].id == id) recipe = assemblers[id].recipeExecuteData;
                    break;
                case Lab:
                    var labs = system.labPool;
                    if (labs != null && id < labs.Length && labs[id].id == id && !labs[id].researchMode) recipe = labs[id].recipeExecuteData;
                    break;
            }
            var products = recipe?.products;
            return products != null && Array.IndexOf(products, sorter.itemId) >= 0;
        }

        public static bool ShouldRelease(ref InserterComponent sorter, PlanetFactory factory)
        {
            int target = BatchTarget(ref sorter);
            if (target == 0) return sorter.stackCount == sorter.stackInput || sorter.time >= sorter.delay;
            if (sorter.itemCount >= target || !CanComplete(ref sorter, factory)) return true;
            // Strict batching has no timeout. The vanilla counter is only used
            // for the pickup delay here; reset it to prevent long-idle overflow.
            sorter.time = 0;
            return false;
        }

        // Preserve the game's ordinary merge behavior outside our scope. For a
        // production batch use the atomic single-cargo insertion API instead:
        // the merge variant could put some of the batch into a nearby cargo and
        // emit a partial remainder. Do not lose cargo on blocked belts.
        public static void InsertBatch(CargoTraffic traffic, int belt, int offset, int item, int limit, ref int count, ref int inc, ref InserterComponent sorter, PlanetFactory factory, bool bidirectional)
        {
            int target = BatchTarget(ref sorter);
            if (target == 0)
            {
                traffic.TryInsertItemToBeltWithStackIncreasement(belt, offset, item, limit, ref count, ref inc);
                return;
            }
            if (count <= 0 || item <= 0) return;
            // Animated sorters reach insertion only after collecting a batch,
            // except legacy saves or a recipe/filter change. Bidirectional ones
            // attempt insertion every tick and must keep collecting a partial.
            if (count < target && bidirectional && CanComplete(ref sorter, factory)) return;
            if (belt <= 0 || belt >= traffic.beltPool.Length || traffic.beltPool[belt].id <= 0) return;
            int amount = Math.Min(count, target);
            int amountInc = RuntimeLimits.ProportionalInc(count, inc, amount);
            if (amountInc < 0 || amountInc > byte.MaxValue) return;
            if (traffic.TryInsertItem(belt, offset, item, (byte)amount, (byte)amountInc))
            {
                count -= amount;
                inc -= amountInc;
            }
        }
    }
}
