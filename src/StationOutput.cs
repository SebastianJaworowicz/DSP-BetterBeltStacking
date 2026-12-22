namespace BetterBeltStacking
{
    public static class StationOutput
    {
        // Vanilla Mk.III moves five cargo-buffer cells per tick. The vanilla
        // counter of one skips the next tick, bounding output to 30 cargo/s.
        // On faster belts, the game's head-space check is sufficient to
        // synchronize placement. Leave all normal and manual stack sizes alone.
        public static int Cooldown(int beltId, CargoTraffic traffic, StationComponent station, int technologyStack)
        {
            if (station == null || station.pilerCount != 0 || technologyStack <= RuntimeLimits.VanillaLimit || traffic == null) return 1;
            var belts = traffic.beltPool;
            if (belts == null || beltId <= 0 || beltId >= belts.Length || belts[beltId].id != beltId) return 1;
            return belts[beltId].speed > 5 ? 0 : 1;
        }
    }
}
