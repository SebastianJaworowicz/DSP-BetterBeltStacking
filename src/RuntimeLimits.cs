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

        internal static void Configure(int value)
        {
            if (!IsSupported(value)) throw new ArgumentOutOfRangeException(nameof(value), "Supported limits: 4, 8, 16.");
            MaxStackSize = value;
        }

        // Preserve all lower tech levels and any value supplied by another mod.
        public static int ExpandTechLimit(int vanillaLimit) => vanillaLimit == VanillaLimit ? MaxStackSize : vanillaLimit;

        // Vanilla estimates remaining cargo groups using four items per cargo,
        // even at lower output tech levels. Only change that estimate when
        // the corresponding output limit is actually expanded.
        public static int SorterDivisor(int nativeOutput) => nativeOutput == VanillaLimit ? MaxStackSize : VanillaLimit;

        public static int PilerLimit() => MaxStackSize;
        public static float PilerLimitFloat() => MaxStackSize;
    }
}
