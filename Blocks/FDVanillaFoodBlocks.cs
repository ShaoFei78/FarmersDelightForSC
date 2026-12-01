using System.Reflection;
using Engine;
using Engine.Graphics;

namespace Game {
    /// <summary>
    /// Replaces the vanilla raw meat/bird block instances with thin flat-item
    /// renderers using the new beef/chicken artwork. Both are non-placeable
    /// food items, so only inventory, dropped and cutting-board rendering matter.
    /// </summary>
    public static class FDVanillaFoodDisplay {
        static Texture2D s_beef;
        static Texture2D s_chicken;
        static bool s_replaced;

        public static Texture2D BeefTexture => s_beef ??= ContentManager.Get<Texture2D>("Textures/FD/Beef");
        public static Texture2D ChickenTexture => s_chicken ??= ContentManager.Get<Texture2D>("Textures/FD/Chicken");

        public static void EnsureReplaced() {
            if (s_replaced) {
                return;
            }
            s_replaced = true;
            if (RawMeatBlock.Index >= 0) {
                Replace(RawMeatBlock.Index, new FDVanillaMeatBlock { Texture = BeefTexture });
            }
            if (RawBirdBlock.Index >= 0) {
                Replace(RawBirdBlock.Index, new FDVanillaBirdBlock { Texture = ChickenTexture });
            }
        }

        static void Replace(int index, Block replacement) {
            Block old = BlocksManager.Blocks[index];
            if (old == null || old is FDVanillaMeatBlock || old is FDVanillaBirdBlock) {
                return;
            }
            CopyFields(old, replacement);
            BlocksManager.Blocks[index] = replacement;
        }

        static void CopyFields(Block source, Block target) {
            for (System.Type type = source.GetType(); type != null && type != typeof(object); type = type.BaseType) {
                foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)) {
                    if (field.IsInitOnly) {
                        continue;
                    }
                    field.SetValue(target, field.GetValue(source));
                }
            }
        }
    }

    public class FDVanillaMeatBlock : RawMeatBlock {
        public Texture2D Texture { get; set; }

        public FDVanillaMeatBlock() {
        }

        public override bool ShouldBeAddedToProject(SubsystemBlocksManager subsystemBlocksManager) => false;
        public override int GetTextureSlotCount(int value) => 1;
        public override int GetFaceTextureSlot(int face, int value) => 0;

        public override void DrawBlock(PrimitivesRenderer3D primitivesRenderer, int value, Color color, float size,
            ref Matrix matrix, DrawBlockEnvironmentData environmentData) {
            if (Texture == null) {
                base.DrawBlock(primitivesRenderer, value, color, size, ref matrix, environmentData);
                return;
            }
            BlocksManager.DrawFlatBlock(primitivesRenderer, value, size, ref matrix, Texture, color, false, environmentData);
        }
    }

    public class FDVanillaBirdBlock : RawBirdBlock {
        public Texture2D Texture { get; set; }

        public FDVanillaBirdBlock() {
        }

        public override bool ShouldBeAddedToProject(SubsystemBlocksManager subsystemBlocksManager) => false;
        public override int GetTextureSlotCount(int value) => 1;
        public override int GetFaceTextureSlot(int face, int value) => 0;

        public override void DrawBlock(PrimitivesRenderer3D primitivesRenderer, int value, Color color, float size,
            ref Matrix matrix, DrawBlockEnvironmentData environmentData) {
            if (Texture == null) {
                base.DrawBlock(primitivesRenderer, value, color, size, ref matrix, environmentData);
                return;
            }
            BlocksManager.DrawFlatBlock(primitivesRenderer, value, size, ref matrix, Texture, color, false, environmentData);
        }
    }
}
