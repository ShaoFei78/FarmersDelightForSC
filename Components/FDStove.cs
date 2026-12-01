using Engine;
using GameEntitySystem;
using TemplatesDatabase;

namespace Game {
    /// <summary>Six independent heating slots on a lit stove.</summary>
    public class ComponentFDStove : ComponentInventoryBase, IUpdateable {
        public const int Slots = 6;
        readonly float[] m_progress = new float[Slots];
        float m_smokeTimer;
        ComponentBlockEntity m_blockEntity;
        SubsystemTerrain m_subsystemTerrain;
        SubsystemPickables m_subsystemPickables;
        SubsystemParticles m_subsystemParticles;

        public UpdateOrder UpdateOrder => UpdateOrder.Default;

        public override void Load(ValuesDictionary valuesDictionary, IdToEntityMap idToEntityMap) {
            base.Load(valuesDictionary, idToEntityMap);
            m_blockEntity = Entity.FindComponent<ComponentBlockEntity>(true);
            m_subsystemTerrain = Project.FindSubsystem<SubsystemTerrain>(true);
            m_subsystemPickables = Project.FindSubsystem<SubsystemPickables>(true);
            m_subsystemParticles = Project.FindSubsystem<SubsystemParticles>(true);
            for (int i = 0; i < Slots; i++) {
                m_progress[i] = valuesDictionary.GetValue($"Progress{i}", 0f);
            }
        }

        public override void Save(ValuesDictionary valuesDictionary, EntityToIdMap entityToIdMap) {
            base.Save(valuesDictionary, entityToIdMap);
            for (int i = 0; i < Slots; i++) {
                valuesDictionary.SetValue($"Progress{i}", m_progress[i]);
            }
        }

        public bool AddFood(int value) {
            // Fill an empty spot first so several placements spread across the
            // stove top instead of all stacking into the first slot.
            for (int i = 0; i < Slots; i++) {
                if (GetSlotCount(i) == 0) {
                    AddSlotItems(i, value, 1);
                    return true;
                }
            }
            for (int i = 0; i < Slots; i++) {
                if (GetSlotValue(i) == value && GetSlotCount(i) < GetSlotCapacity(i, value)) {
                    AddSlotItems(i, value, 1);
                    return true;
                }
            }
            return false;
        }

        public void Update(float dt) {
            if (m_blockEntity == null) {
                return;
            }
            Point3 p = m_blockEntity.Coordinates;
            int blockValue = m_subsystemTerrain.Terrain.GetCellValue(p.X, p.Y, p.Z);
            bool lit = Terrain.ExtractContents(blockValue) == BlocksManager.GetBlockIndex<FDStoveBlock>()
                && (Terrain.ExtractData(blockValue) & 1) != 0;
            bool cooking = false;
            for (int i = 0; i < Slots; i++) {
                if (GetSlotCount(i) <= 0) {
                    m_progress[i] = 0f;
                    continue;
                }
                if (!lit || !FDRecipes.TrySmeltValue(GetSlotValue(i), out CraftingRecipe recipe)) {
                    m_progress[i] = 0f;
                    continue;
                }
                m_progress[i] += dt * 20f;
                cooking = true;
                if (m_progress[i] >= 200f) {
                    RemoveSlotItems(i, 1);
                    m_progress[i] = 0f;
                    Pop(recipe.ResultValue, recipe.ResultCount, p);
                    SpawnSmoke(p);
                }
            }
            if (cooking) {
                m_smokeTimer += dt;
                if (m_smokeTimer >= 2.5f) {
                    m_smokeTimer = 0f;
                    SpawnSmoke(p);
                }
            }
            else {
                m_smokeTimer = 0f;
            }
        }

        void Pop(int value, int count, Point3 p) {
            if (value != 0) {
                m_subsystemPickables.AddPickable(value, count,
                    new Vector3(p.X + 0.5f, p.Y + 1.05f, p.Z + 0.5f),
                    new Vector3(0f, 1.2f, 0f), null);
            }
        }

        void SpawnSmoke(Point3 p) {
            FDWhiteSmokeParticleSystem smoke = new(
                new Vector3(p.X + 0.5f, p.Y + 1.05f, p.Z + 0.5f),
                5
            );
            m_subsystemParticles.AddParticleSystem(smoke);
        }
    }

    /// <summary>One food stack in a skillet.</summary>
    public class ComponentFDSkillet : ComponentInventoryBase, IUpdateable {
        public const int FoodSlot = 0;
        public float Progress;
        float m_smokeTimer;
        float m_soundTimer;
        static readonly System.Random s_random = new();
        ComponentBlockEntity m_blockEntity;
        SubsystemTerrain m_subsystemTerrain;
        SubsystemPickables m_subsystemPickables;
        SubsystemParticles m_subsystemParticles;

        public UpdateOrder UpdateOrder => UpdateOrder.Default;

        public override void Load(ValuesDictionary valuesDictionary, IdToEntityMap idToEntityMap) {
            base.Load(valuesDictionary, idToEntityMap);
            m_blockEntity = Entity.FindComponent<ComponentBlockEntity>(true);
            m_subsystemTerrain = Project.FindSubsystem<SubsystemTerrain>(true);
            m_subsystemPickables = Project.FindSubsystem<SubsystemPickables>(true);
            m_subsystemParticles = Project.FindSubsystem<SubsystemParticles>(true);
            Progress = valuesDictionary.GetValue("Progress", 0f);
        }

        public override void Save(ValuesDictionary valuesDictionary, EntityToIdMap entityToIdMap) {
            base.Save(valuesDictionary, entityToIdMap);
            valuesDictionary.SetValue("Progress", Progress);
        }

        public bool AddFood(int value) {
            if (GetSlotCount(FoodSlot) == 0) {
                AddSlotItems(FoodSlot, value, 1);
                return true;
            }
            if (GetSlotValue(FoodSlot) == value && GetSlotCount(FoodSlot) < GetSlotCapacity(FoodSlot, value)) {
                AddSlotItems(FoodSlot, value, 1);
                return true;
            }
            return false;
        }

        public void Update(float dt) {
            if (m_blockEntity == null || GetSlotCount(FoodSlot) <= 0) {
                Progress = 0f;
                m_smokeTimer = 0f;
                m_soundTimer = 0f;
                return;
            }
            Point3 p = m_blockEntity.Coordinates;
            int below = m_subsystemTerrain.Terrain.GetCellValue(p.X, p.Y - 1, p.Z);
            Block belowBlock = BlocksManager.Blocks[Terrain.ExtractContents(below)];
            bool hot = belowBlock is FireBlock or CampfireBlock or MagmaBlock
                || belowBlock is FDStoveBlock && (Terrain.ExtractData(below) & 1) != 0;
            if (!hot || !FDRecipes.TrySmeltValue(GetSlotValue(FoodSlot), out CraftingRecipe recipe)) {
                Progress = 0f;
                m_smokeTimer = 0f;
                m_soundTimer = 0f;
                return;
            }
            Progress += dt * 20f;
            m_smokeTimer += dt;
            if (m_smokeTimer >= 2.5f) {
                m_smokeTimer = 0f;
                SpawnSmoke(p);
            }
            m_soundTimer += dt;
            if (m_soundTimer >= 1.2f) {
                m_soundTimer = 0f;
                int variant = s_random.Next(1, 4);
                float pitch = 0.9f + (float)s_random.NextDouble() * 0.2f;
                AudioManager.PlaySound(
                    $"Audio/FD/Skillet/sizzle{variant}",
                    0.4f,
                    pitch,
                    0f,
                    new Vector3(p.X + 0.5f, p.Y + 0.4f, p.Z + 0.5f)
                );
            }
            if (Progress >= 200f) {
                Progress = 0f;
                RemoveSlotItems(FoodSlot, 1);
                if (recipe.ResultValue != 0) {
                    m_subsystemPickables.AddPickable(recipe.ResultValue, recipe.ResultCount,
                        new Vector3(p.X + 0.5f, p.Y + 0.45f, p.Z + 0.5f),
                        new Vector3(0f, 1.2f, 0f), null);
                }
                SpawnSmoke(p, 7);
            }
        }

        void SpawnSmoke(Point3 p, int count = 5) {
            FDWhiteSmokeParticleSystem smoke = new(
                new Vector3(p.X + 0.5f, p.Y + 0.4f, p.Z + 0.5f),
                count
            );
            m_subsystemParticles.AddParticleSystem(smoke);
        }
    }
}
