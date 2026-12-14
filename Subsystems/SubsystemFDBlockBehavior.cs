using System;
using System.Collections.Generic;
using Engine;
using GameEntitySystem;
using TemplatesDatabase;

namespace Game {
    /// <summary>
    /// Interaction and block-entity wiring for FD workstations, storage and serving blocks.
    /// </summary>
    public class SubsystemFDBlockBehavior : SubsystemEntityBlockBehavior {
        public SubsystemPickables m_subsystemPickables;
        readonly System.Random m_random = new System.Random();

        public override int[] HandledBlocks {
            get {
                List<int> result = [];
                void Add<T>() where T : Block {
                    int index = BlocksManager.GetBlockIndex<T>();
                    if (index >= 0 && !result.Contains(index)) {
                        result.Add(index);
                    }
                }
                Add<FDCookingPotBlock>();
                Add<FDCuttingBoardBlock>();
                Add<FDBasketBlock>();
                Add<FDCabinetBlock>();
                Add<FDStoveBlock>();
                Add<FDSkilletBlock>();
                Add<FDPieBlock>();
                Add<FDFeastBlock>();
                Add<FDRichSoilBlock>();
                Add<FDOrganicCompostBlock>();
                Add<OakLeavesBlock>();
                Add<TallGrassBlock>();
                return result.ToArray();
            }
        }

        public override void Load(ValuesDictionary valuesDictionary) {
            base.Load(valuesDictionary);
            m_subsystemPickables = Project.FindSubsystem<SubsystemPickables>(true);
        }

        public override void OnBlockAdded(int value, int oldValue, int x, int y, int z) {
            int contents = Terrain.ExtractContents(value);
            string databaseName = null;
            if (contents == BlocksManager.GetBlockIndex<FDCookingPotBlock>()) {
                databaseName = "FDCookingPotEntity";
            }
            else if (contents == BlocksManager.GetBlockIndex<FDCuttingBoardBlock>()) {
                databaseName = "FDCuttingBoardEntity";
            }
            else if (contents == BlocksManager.GetBlockIndex<FDStoveBlock>()) {
                databaseName = "FDStoveEntity";
            }
            else if (contents == BlocksManager.GetBlockIndex<FDSkilletBlock>()) {
                databaseName = "FDSkilletEntity";
            }
            else if (contents == BlocksManager.GetBlockIndex<FDBasketBlock>()
                || contents == BlocksManager.GetBlockIndex<FDCabinetBlock>()) {
                databaseName = "FDContainerEntity";
            }
            else if (contents == BlocksManager.GetBlockIndex<FDOrganicCompostBlock>()) {
                databaseName = "FDCompostEntity";
            }
            if (databaseName == null) {
                return;
            }
            m_databaseObject = Project.GameDatabase.Database.FindDatabaseObject(
                databaseName,
                Project.GameDatabase.EntityTemplateType,
                true
            );
            base.OnBlockAdded(value, oldValue, x, y, z);
        }

        public override void OnEntityRemoved(Entity entity) {
            base.OnEntityRemoved(entity);
            ComponentHealth health = entity.FindComponent<ComponentHealth>();
            ComponentCreature creature = entity.FindComponent<ComponentCreature>();
            ComponentBody body = entity.FindComponent<ComponentBody>();
            if (health == null || creature == null || body == null || !health.DeathTime.HasValue) {
                return;
            }
            string name = creature.DisplayName ?? string.Empty;
            bool target = name.Contains("牛") || name.Contains("鹿") || name.Contains("熊")
                || name.Contains("Cow") || name.Contains("Deer") || name.Contains("Bear") || name.Contains("Reindeer") || name.Contains("Moose");
            bool deer = name.Contains("鹿") || name.Contains("Deer") || name.Contains("Reindeer") || name.Contains("Moose");
            if (deer) {
                int rawMeat = Terrain.MakeBlockValue(RawMeatBlock.Index);
                foreach (Pickable pickable in m_subsystemPickables.Pickables) {
                    if (pickable.Value == rawMeat && Vector3.Distance(pickable.Position, body.Position) < 2f) {
                        m_subsystemPickables.m_pickablesToRemove.Add(pickable);
                    }
                }
                m_subsystemPickables.AddPickable(FDContent.ItemValue("venison"), 2, body.Position + new Vector3(0f, 0.5f, 0f), new Vector3(0f, 2f, 0f), null);
            }
            if (target && m_random.NextDouble() < 0.8) {
                m_subsystemPickables.AddPickable(FDContent.ItemValue("ham"), 1, body.Position + new Vector3(0f, 0.5f, 0f), new Vector3(0f, 2f, 0f), null);
            }
        }

        public override void OnBlockRemoved(int value, int newValue, int x, int y, int z) {
            int contents = Terrain.ExtractContents(value);
            if (contents == BlocksManager.GetBlockIndex<OakLeavesBlock>() && newValue == 0) {
                Vector3 position = new(x + 0.5f, y + 0.5f, z + 0.5f);
                if (m_random.Next(0, 5) == 0) {
                    m_subsystemPickables.AddPickable(FDContent.ItemValue("sweet_berries"), 1, position, new Vector3(0f, 2f, 0f), null);
                }
                if (m_random.Next(0, 8) == 0) {
                    m_subsystemPickables.AddPickable(FDContent.ItemValue("apple"), 1, position, new Vector3(0f, 2f, 0f), null);
                }
            }
            if (contents == BlocksManager.GetBlockIndex<TallGrassBlock>() && newValue == 0) {
                m_subsystemPickables.AddPickable(
                    FDContent.ItemValue("straw"),
                    1,
                    new Vector3(x + 0.5f, y + 0.5f, z + 0.5f),
                    new Vector3(0f, 2f, 0f),
                    null
                );
            }
            if (contents == BlocksManager.GetBlockIndex<FDCuttingBoardBlock>()) {
                ComponentBlockEntity blockEntity = m_subsystemBlockEntities.GetBlockEntity(x, y, z);
                ComponentFDCuttingBoard board = blockEntity?.Entity.FindComponent<ComponentFDCuttingBoard>();
                if (board != null && board.ItemValue != 0) {
                    m_subsystemPickables.AddPickable(
                        board.ItemValue,
                        1,
                        new Vector3(x + 0.5f, y + 0.5f, z + 0.5f),
                        new Vector3(0f, 2f, 0f),
                        null
                    );
                }
            }
            if (contents == BlocksManager.GetBlockIndex<FDCookingPotBlock>()
                || contents == BlocksManager.GetBlockIndex<FDCuttingBoardBlock>()
                || contents == BlocksManager.GetBlockIndex<FDBasketBlock>()
                || contents == BlocksManager.GetBlockIndex<FDCabinetBlock>()
                || contents == BlocksManager.GetBlockIndex<FDOrganicCompostBlock>()) {
                base.OnBlockRemoved(value, newValue, x, y, z);
            }
        }

        public override bool OnInteract(TerrainRaycastResult raycastResult, ComponentMiner componentMiner) {
            int value = SubsystemTerrain.Terrain.GetCellValue(
                raycastResult.CellFace.X,
                raycastResult.CellFace.Y,
                raycastResult.CellFace.Z
            );
            int contents = Terrain.ExtractContents(value);
            if (contents == BlocksManager.GetBlockIndex<FDStoveBlock>()) {
                return InteractStove(raycastResult, componentMiner, value);
            }
            if (contents == BlocksManager.GetBlockIndex<FDSkilletBlock>()) {
                return InteractSkillet(raycastResult, componentMiner);
            }
            if (contents == BlocksManager.GetBlockIndex<FDPieBlock>()) {
                return InteractPie(raycastResult, componentMiner, value);
            }
            if (contents == BlocksManager.GetBlockIndex<FDFeastBlock>()) {
                return InteractFeast(raycastResult, componentMiner, value);
            }
            if (contents == BlocksManager.GetBlockIndex<FDRichSoilBlock>()) {
                return InteractRichSoil(raycastResult, componentMiner);
            }
            return base.OnInteract(raycastResult, componentMiner);
        }

        bool InteractRichSoil(TerrainRaycastResult raycastResult, ComponentMiner miner) {
            int active = miner.ActiveBlockValue;
            if (active == 0) {
                return false;
            }
            Block activeBlock = BlocksManager.Blocks[Terrain.ExtractContents(active)];
            if (activeBlock is not RakeBlock) {
                return false;
            }
            SubsystemTerrain.ChangeCell(
                raycastResult.CellFace.X,
                raycastResult.CellFace.Y,
                raycastResult.CellFace.Z,
                Terrain.MakeBlockValue(BlocksManager.GetBlockIndex<FDRichSoilFarmlandBlock>())
            );
            miner.DamageActiveTool(1);
            AudioManager.PlaySound(
                "Audio/Impacts/Dirt",
                0.5f,
                0f,
                0f,
                new Vector3(
                    raycastResult.CellFace.X + 0.5f,
                    raycastResult.CellFace.Y + 1.25f,
                    raycastResult.CellFace.Z + 0.5f
                )
            );
            Message(miner, "Tilled rich soil farmland. 已将沃土耙成沃土耕地。");
            return true;
        }

        public override bool InteractBlockEntity(ComponentBlockEntity blockEntity, ComponentMiner componentMiner) {
            if (blockEntity == null || componentMiner?.ComponentPlayer == null) {
                return false;
            }
            int value = blockEntity.BlockValue;
            int contents = Terrain.ExtractContents(value);
            if (contents == BlocksManager.GetBlockIndex<FDCookingPotBlock>()) {
                ComponentFDCookingPot pot = blockEntity.Entity.FindComponent<ComponentFDCookingPot>();
                if (pot != null) {
                    componentMiner.ComponentPlayer.ComponentGui.ModalPanelWidget = new FDCookingPotWidget(componentMiner.Inventory, pot);
                    AudioManager.PlaySound("Audio/UI/ButtonClick", 1f, 0f, 0f);
                    return true;
                }
            }
            if (contents == BlocksManager.GetBlockIndex<FDBasketBlock>()
                || contents == BlocksManager.GetBlockIndex<FDCabinetBlock>()) {
                ComponentChest chest = blockEntity.Entity.FindComponent<ComponentChest>();
                if (chest != null) {
                    componentMiner.ComponentPlayer.ComponentGui.ModalPanelWidget = new FDStorageWidget(componentMiner.Inventory, chest);
                    AudioManager.PlaySound("Audio/UI/ButtonClick", 1f, 0f, 0f);
                    return true;
                }
            }
            if (contents == BlocksManager.GetBlockIndex<FDCuttingBoardBlock>()) {
                return InteractCuttingBoard(blockEntity, componentMiner, value);
            }
            return false;
        }

        bool InteractStove(TerrainRaycastResult raycast, ComponentMiner miner, int value) {
            int active = miner.ActiveBlockValue;
            int data = Terrain.ExtractData(value);
            bool lit = (data & 1) != 0;
            Block activeBlock = BlocksManager.Blocks[Terrain.ExtractContents(active)];
            bool fuel = active != 0 && (activeBlock.GetFuelFireDuration(active) > 0f || activeBlock.GetFuelHeatLevel(active) > 0f);
            if (fuel && !lit) {
                miner.RemoveActiveTool(1);
                SubsystemTerrain.ChangeCell(
                    raycast.CellFace.X,
                    raycast.CellFace.Y,
                    raycast.CellFace.Z,
                    Terrain.ReplaceData(value, data | 1)
                );
                AudioManager.PlaySound("Audio/UI/ButtonClick", 1f, 0f, 0f);
                Message(miner, "Stove lit. 炉灶已点燃。");
                return true;
            }
            if (active == 0) {
                if (lit) {
                    SubsystemTerrain.ChangeCell(
                        raycast.CellFace.X,
                        raycast.CellFace.Y,
                        raycast.CellFace.Z,
                        Terrain.ReplaceData(value, data & ~1)
                    );
                    Message(miner, "Stove extinguished. 炉灶已熄灭。");
                }
                else {
                    Message(miner, "Use fuel to light the stove. 手持燃料右击点燃炉灶。");
                }
                return true;
            }
            // A placeable block (cooking pot, skillet, etc.) must fall through to
            // normal placement instead of being swallowed by this interaction.
            if (activeBlock.IsPlaceable_(active)) {
                return false;
            }
            if (lit && FDRecipes.TrySmeltValue(active, out _)) {
                ComponentBlockEntity stoveEntity = m_subsystemBlockEntities.GetBlockEntity(raycast.CellFace.X, raycast.CellFace.Y, raycast.CellFace.Z);
                ComponentFDStove stove = stoveEntity?.Entity.FindComponent<ComponentFDStove>();
                if (stove != null && stove.AddFood(active)) {
                    miner.RemoveActiveTool(1);
                    Message(miner, "Placed on the stove. 已放在炉灶上。");
                    return true;
                }
                Message(miner, "The stove is full. 炉灶位置已满。");
                return true;
            }
            if (lit) {
                Message(miner, "Stove only provides heat. 炉灶只提供热量。");
            }
            else {
                Message(miner, "Light the stove first. 先点燃炉灶。");
            }
            return true;
        }

        bool InteractSkillet(TerrainRaycastResult raycast, ComponentMiner miner) {
            int below = SubsystemTerrain.Terrain.GetCellValue(raycast.CellFace.X, raycast.CellFace.Y - 1, raycast.CellFace.Z);
            Block belowBlock = BlocksManager.Blocks[Terrain.ExtractContents(below)];
            bool hot = belowBlock is FireBlock or CampfireBlock or MagmaBlock
                || belowBlock is FDStoveBlock && (Terrain.ExtractData(below) & 1) != 0;
            if (!hot) {
                Message(miner, "The skillet needs a heat source below. 煎锅下方需要热源。");
                return true;
            }
            int active = miner.ActiveBlockValue;
            if (active == 0) {
                Message(miner, "Hold food to cook in the skillet. 手持食材右击煎锅。");
                return true;
            }
            ComponentBlockEntity entity = m_subsystemBlockEntities.GetBlockEntity(raycast.CellFace.X, raycast.CellFace.Y, raycast.CellFace.Z);
            ComponentFDSkillet skillet = entity?.Entity.FindComponent<ComponentFDSkillet>();
            if (skillet == null) {
                Message(miner, "Replace the skillet. 请重新放置煎锅。");
                return true;
            }
            if (!FDRecipes.TrySmeltValue(active, out _)) {
                Message(miner, "This cannot be cooked in a skillet. 这个食材不能煎。");
                return true;
            }
            if (!skillet.AddFood(active)) {
                Message(miner, "The skillet already contains another food. 煎锅已放有其他食物。");
                return true;
            }
            miner.RemoveActiveTool(1);
            AudioManager.PlaySound(
                $"Audio/FD/Skillet/add_food{m_random.Next(1, 3)}",
                0.8f,
                0.9f + (float)m_random.NextDouble() * 0.2f,
                0f,
                new Vector3(raycast.CellFace.X + 0.5f, raycast.CellFace.Y + 0.5f, raycast.CellFace.Z + 0.5f)
            );
            return true;
        }

        bool InteractCuttingBoard(ComponentBlockEntity blockEntity, ComponentMiner miner, int value) {
            ComponentFDCuttingBoard board = blockEntity.Entity.FindComponent<ComponentFDCuttingBoard>();
            if (board == null) {
                return false;
            }
            int active = miner.ActiveBlockValue;
            int activeContents = Terrain.ExtractContents(active);
            Block activeBlock = BlocksManager.Blocks[activeContents];
            Block boardBlock = board.ItemValue != 0 ? BlocksManager.Blocks[Terrain.ExtractContents(board.ItemValue)] : null;
            bool axe = activeBlock is AxeBlock;
            if (boardBlock is WoodBlock) {
                if (!axe) {
                    Message(miner, "Logs need an axe, not a knife. 原木需要用斧头切割，不能用刀。");
                    return true;
                }
                Vector3 logPosition = blockEntity.Position + new Vector3(0.5f, 0.6f, 0.5f);
                int planks = BlocksManager.GetBlockIndex<PlanksBlock>();
                if (planks >= 0) {
                    m_subsystemPickables.AddPickable(Terrain.MakeBlockValue(planks), 4, logPosition, new Vector3(0f, 1.5f, 0f), null);
                }
                m_subsystemPickables.AddPickable(FDContent.ItemValue("tree_bark"), 1, logPosition, new Vector3(0f, 1.5f, 0f), null);
                board.ItemValue = 0;
                miner.DamageActiveTool(1);
                PlayKnifeSound(blockEntity.Position);
                return true;
            }
            if (axe) {
                Message(miner, "Axes can only cut logs on the cutting board. 斧头只能用来切原木。");
                return true;
            }
            if (board.ItemValue == 0 && activeBlock is WoodBlock) {
                miner.RemoveActiveTool(1);
                board.ItemValue = active;
                Message(miner, "Placed the log. Hold an axe and right-click to cut. 已放上原木，手持斧头右击切割。");
                return true;
            }
            if (board.ItemValue != 0
                && Terrain.ExtractContents(board.ItemValue) == BlocksManager.GetBlockIndex<RawFishBlock>()
                && activeContents == BlocksManager.GetBlockIndex<FDKnifeBlock>()) {
                string slice = m_random.Next(2) == 0 ? "cod_slice" : "salmon_slice";
                Vector3 fishPosition = blockEntity.Position + new Vector3(0.5f, 0.6f, 0.5f);
                m_subsystemPickables.AddPickable(FDContent.ItemValue(slice), 2, fishPosition, new Vector3(0f, 1.5f, 0f), null);
                board.ItemValue = 0;
                miner.DamageActiveTool(1);
                PlayKnifeSound(blockEntity.Position);
                return true;
            }
            if (activeContents == BlocksManager.GetBlockIndex<FDKnifeBlock>()) {
                int tier = Terrain.ExtractData(active) & 15;
                int toolLevel = FDKnifeBlock.ToolLevels[Math.Clamp(tier, 0, FDKnifeBlock.ToolLevels.Length - 1)];
                if (board.ItemValue == 0) {
                    Message(miner, "Place an ingredient first. 先放上食材。");
                    return true;
                }
                if (!FDCuttingRecipes.TryFind(board.ItemValue, toolLevel, out FDCuttingRecipe recipe)) {
                    Message(miner, "This knife cannot cut that. 这把刀无法处理这个食材。");
                    return true;
                }
                Vector3 position = blockEntity.Position + new Vector3(0.5f, 0.6f, 0.5f);
                for (int i = 0; i < recipe.Results.Length; i++) {
                    if (recipe.Results[i] != 0) {
                        m_subsystemPickables.AddPickable(recipe.Results[i], recipe.Counts[i], position, new Vector3(0f, 1.5f, 0f), null);
                    }
                }
                board.ItemValue = 0;
                miner.DamageActiveTool(1);
                PlayKnifeSound(blockEntity.Position);
                return true;
            }
            if (board.ItemValue != 0) {
                m_subsystemPickables.AddPickable(
                    board.ItemValue,
                    1,
                    blockEntity.Position + new Vector3(0.5f, 0.6f, 0.5f),
                    new Vector3(0f, 1.5f, 0f),
                    null
                );
                board.ItemValue = 0;
                Message(miner, "Removed the ingredient. 已取下食材。");
                return true;
            }
            if (active != 0 && FDCuttingRecipes.HasInput(active)) {
                miner.RemoveActiveTool(1);
                board.ItemValue = active;
                AudioManager.PlaySound("Audio/UI/ButtonClick", 1f, 0f, 0f);
                Message(miner, "Placed on the cutting board. 已放上切菜板。");
                return true;
            }
            Message(miner, "Hold an ingredient to place it. 手持食材右击放置。");
            return true;
        }

        bool InteractPie(TerrainRaycastResult raycast, ComponentMiner miner, int value) {
            int data = Terrain.ExtractData(value);
            int servings = FDPieBlock.GetServings(data);
            if (servings <= 0) {
                return false;
            }
            int type = FDPieBlock.GetType(data);
            string[] slices = ["apple_pie_slice", "sweet_berry_cheesecake_slice", "chocolate_pie_slice", "pumpkin_pie_slice"];
            int sliceValue = FDContent.ItemValue(slices[Math.Clamp(type, 0, 3)]);
            if (!GiveItem(miner, sliceValue, 1, raycast)) {
                return true;
            }
            servings--;
            if (servings <= 0) {
                SubsystemTerrain.ChangeCell(raycast.CellFace.X, raycast.CellFace.Y, raycast.CellFace.Z, 0);
            }
            else {
                SubsystemTerrain.ChangeCell(
                    raycast.CellFace.X,
                    raycast.CellFace.Y,
                    raycast.CellFace.Z,
                    Terrain.ReplaceData(value, FDPieBlock.MakeData(type, servings))
                );
            }
            AudioManager.PlaySound("Audio/UI/ButtonClick", 1f, 0f, 0f);
            return true;
        }

        bool InteractFeast(TerrainRaycastResult raycast, ComponentMiner miner, int value) {
            int data = Terrain.ExtractData(value);
            int servings = FDFeastBlock.GetServings(data);
            if (servings <= 0) {
                return false;
            }
            int type = FDFeastBlock.GetType(data);
            string[] portions = ["roast_chicken", "stuffed_pumpkin", "honey_glazed_ham", "shepherds_pie", "gleaming_salad", "kelp_roll_slice"];
            int portionValue;
            if (type == 5) {
                // Rice roll medley: three kelp roll slices, three salmon rolls
                // and two cod rolls, removed in that order.
                string[] medley = [
                    "kelp_roll_slice", "kelp_roll_slice", "kelp_roll_slice",
                    "salmon_roll", "salmon_roll", "salmon_roll",
                    "cod_roll", "cod_roll"
                ];
                int index = Math.Clamp(8 - servings, 0, medley.Length - 1);
                portionValue = FDContent.ItemValue(medley[index]);
            }
            else {
                portionValue = FDContent.ItemValue(portions[Math.Clamp(type, 0, 4)]);
            }
            if (!GiveItem(miner, portionValue, 1, raycast)) {
                return true;
            }
            servings--;
            if (servings <= 0) {
                SubsystemTerrain.ChangeCell(raycast.CellFace.X, raycast.CellFace.Y, raycast.CellFace.Z, 0);
            }
            else {
                SubsystemTerrain.ChangeCell(
                    raycast.CellFace.X,
                    raycast.CellFace.Y,
                    raycast.CellFace.Z,
                    Terrain.ReplaceData(value, FDFeastBlock.MakeData(type, servings))
                );
            }
            AudioManager.PlaySound("Audio/UI/ButtonClick", 1f, 0f, 0f);
            return true;
        }

        bool GiveItem(ComponentMiner miner, int value, int count, TerrainRaycastResult raycast) {
            if (value == 0) {
                return true;
            }
            int remaining = ComponentInventoryBase.AcquireItems(miner.Inventory, value, count);
            if (remaining > 0) {
                m_subsystemPickables.AddPickable(
                    value,
                    remaining,
                    new Vector3(raycast.CellFace.X + 0.5f, raycast.CellFace.Y + 0.8f, raycast.CellFace.Z + 0.5f),
                    new Vector3(0f, 2f, 0f),
                    null
                );
            }
            return true;
        }

        void PlayKnifeSound(Vector3 position) {
            AudioManager.PlaySound(
                $"Audio/FD/CuttingBoard/knife{m_random.Next(1, 3)}",
                0.9f,
                0.9f + (float)m_random.NextDouble() * 0.2f,
                0f,
                position
            );
        }

        static void Message(ComponentMiner miner, string text) {
            miner.ComponentPlayer?.ComponentGui.DisplaySmallMessage(text, Color.White, true, false);
        }
    }
}
