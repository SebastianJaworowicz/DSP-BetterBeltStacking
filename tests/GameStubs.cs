// Minimal test doubles for the game-facing batching policy. The production
// project still compiles against the actual DSP GameLibs package.
public struct InserterComponent
{
    public uint pickTargetTypedId, insertTargetTypedId;
    public byte grade, stackInput, stackOutput;
    public short itemCount;
    public int stackCount, time, delay, filter, itemId;
}
public class PlanetFactory { public FactorySystem factorySystem = new FactorySystem(); }
public class FactorySystem { public AssemblerComponent[] assemblerPool; public LabComponent[] labPool; }
public struct AssemblerComponent { public int id; public RecipeExecuteData recipeExecuteData; }
public struct LabComponent { public int id; public bool researchMode; public RecipeExecuteData recipeExecuteData; }
public class RecipeExecuteData { public int[] products; }
public struct BeltComponent { public int id, speed; }
public class StationComponent { public int pilerCount; }
public class CargoTraffic
{
    public BeltComponent[] beltPool = new[] { new BeltComponent(), new BeltComponent { id = 1 } };
    public bool Blocked;
    public int DirectCalls, MergedCalls, InsertedCount, InsertedInc, LastLimit;
    public bool TryInsertItem(int belt, int offset, int item, byte count, byte inc)
    {
        DirectCalls++;
        if (Blocked) return false;
        InsertedCount += count; InsertedInc += inc;
        return true;
    }
    public void TryInsertItemToBeltWithStackIncreasement(int belt, int offset, int item, int limit, ref int count, ref int inc)
    {
        MergedCalls++; LastLimit = limit;
    }
}
