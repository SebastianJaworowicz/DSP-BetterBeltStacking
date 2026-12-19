using System;

namespace BetterBeltStacking
{
    // Configuration is fixed for the lifetime of the process. Do not change
    // cargo capacity mid-simulation while sorters may be carrying items.
    public static class RuntimeLimits
    {
        public const int VanillaLimit = 4;
        public static int MaxStackSize { get; private set; } = 8;

        internal static bool IsSupported(int value) => value == 4 || value == 8 || value == 16;

        public static bool RequireFullStacks { get; private set; } = true;
        public static bool EnableAllSorterStacking { get; private set; } = true;

        internal static void Configure(int value, bool fullStacks = true, bool allSorters = true)
        {
            if (!IsSupported(value)) throw new ArgumentOutOfRangeException(nameof(value), "Supported limits: 4, 8, 16.");
            MaxStackSize = value;
            RequireFullStacks = fullStacks;
            EnableAllSorterStacking = allSorters;
        }

        // Preserve all lower tech levels and any value supplied by another mod.
        public static int ExpandTechLimit(int vanillaLimit) => vanillaLimit == VanillaLimit ? MaxStackSize : vanillaLimit;

        // Vanilla estimates remaining cargo groups using four items per cargo,
        // even at lower output tech levels. Only change that estimate when
        // the corresponding output limit is actually expanded.
        public static int SorterDivisor(int nativeOutput) => nativeOutput == VanillaLimit ? MaxStackSize : VanillaLimit;

        // White Pile Sorters get the extended limit for production output.
        // Ordinary sorters keep the former AutoStackedProduct batch size.
        public static int ProductionBatchTarget(int grade)
        {
            if (!RequireFullStacks || MaxStackSize == VanillaLimit) return 0;
            if (grade == 4) return MaxStackSize;
            return EnableAllSorterStacking && grade >= 1 && grade <= 3 ? VanillaLimit : 0;
        }

        public static int ProportionalInc(int count, int inc, int amount)
        {
            if (count <= 0 || amount <= 0 || amount > count || inc < 0) return -1;
            return (int)(((long)inc * amount + count / 2) / count);
        }

        public static int PilerLimit() => MaxStackSize;
        public static float PilerLimitFloat() => MaxStackSize;
    }
}
