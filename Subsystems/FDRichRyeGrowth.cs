using Engine;

namespace Game {
    /// <summary>
    /// Vanilla rye normally only grows when the block below is the vanilla
    /// farmland block (id 168). Rich soil farmland is a different block, so
    /// rye would turn wild instead of following the farmland growth cycle.
    /// This helper mirrors vanilla GrowRye for rich farmland, but halves the
    /// growth interval so the process is the same and the speed is 2x.
    /// </summary>
    public static class FDRichRyeGrowth {
        public static bool TryGrow(SubsystemPlantBlockBehavior behavior, int x, int y, int z, int pollPass) {
            SubsystemTerrain terrain = behavior.SubsystemTerrain;
            int value = terrain.Terrain.GetCellValue(x, y, z);
            if (Terrain.ExtractContents(value) != BlocksManager.GetBlockIndex<RyeBlock>()) {
                return false;
            }
            int belowValue = terrain.Terrain.GetCellValue(x, y - 1, z);
            if (BlocksManager.Blocks[Terrain.ExtractContents(belowValue)] is not FDRichSoilFarmlandBlock) {
                return false;
            }
            if (Terrain.ExtractLight(terrain.Terrain.GetCellValueFast(x, y + 1, z)) < 9) {
                return true;
            }
            int data = Terrain.ExtractData(value);
            int size = RyeBlock.GetSize(data);
            if (size == 7) {
                return true;
            }
            if (RyeBlock.GetIsWild(data)) {
                int data2 = RyeBlock.SetSize(RyeBlock.SetIsWild(data, true), size + 1);
                behavior.m_subsystemCellChangeQueue.QueueCellChange(x, y, z, Terrain.ReplaceData(value, data2));
                return true;
            }

            int soilData = Terrain.ExtractData(belowValue);
            bool hydration = SoilBlock.GetHydration(soilData);
            int nitrogen = SoilBlock.GetNitrogen(soilData);
            int temperature = terrain.Terrain.GetSeasonalTemperature(x, z)
                + SubsystemWeather.GetTemperatureAdjustmentAtHeight(y);
            int interval = 4;
            float chance = 0.8f;
            if (nitrogen > 0) {
                interval--;
                chance -= 0.4f;
            }
            if (hydration) {
                interval--;
                chance -= 0.4f;
            }
            if (temperature <= 4) {
                interval += 4;
            }
            // Same growth process as vanilla farmland, but twice as often.
            interval = MathUtils.Max(1, interval / 2);
            if (pollPass % interval != 0 && chance < 1f) {
                return true;
            }

            int newData = RyeBlock.SetSize(data, MathUtils.Min(size + 1, 7));
            if (behavior.m_random.Float(0f, 1f) < chance && size == 3) {
                newData = RyeBlock.SetIsWild(newData, true);
            }
            behavior.m_subsystemCellChangeQueue.QueueCellChange(x, y, z, Terrain.ReplaceData(value, newData));
            if (size + 1 == 7) {
                int newSoilData = SoilBlock.SetNitrogen(soilData, MathUtils.Max(nitrogen - 1, 0));
                behavior.m_subsystemCellChangeQueue.QueueCellChange(
                    x,
                    y - 1,
                    z,
                    Terrain.ReplaceData(belowValue, newSoilData)
                );
            }
            return true;
        }
    }
}
