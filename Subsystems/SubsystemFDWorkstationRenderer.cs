using System.Collections.Generic;
using Engine;
using Engine.Graphics;
using GameEntitySystem;
using TemplatesDatabase;

namespace Game {
    /// <summary>Per-frame drawing for food resting on workstations. Never rebuilds terrain.</summary>
    public class SubsystemFDWorkstationRenderer : Subsystem, IDrawable {
        static readonly int[] s_drawOrders = [12];
        static readonly float[] s_stoveX = [0.18f, 0.5f, 0.82f, 0.18f, 0.5f, 0.82f];
        static readonly float[] s_stoveZ = [0.28f, 0.28f, 0.28f, 0.72f, 0.72f, 0.72f];
        static BlockMesh s_fullTextureQuad;
        readonly PrimitivesRenderer3D m_primitives = new();
        readonly Dictionary<int, BlockMesh> m_itemMeshes = [];
        SubsystemBlockEntities m_blockEntities;
        SubsystemTerrain m_subsystemTerrain;
        Texture2D m_itemAtlas;
        DrawBlockEnvironmentData m_environment;

        public int[] DrawOrders => s_drawOrders;

        public override void Load(ValuesDictionary valuesDictionary) {
            base.Load(valuesDictionary);
            m_blockEntities = Project.FindSubsystem<SubsystemBlockEntities>();
            m_subsystemTerrain = Project.FindSubsystem<SubsystemTerrain>();
            m_itemAtlas = ContentManager.Get<Texture2D>("Textures/FD/Items");
            m_environment = new DrawBlockEnvironmentData();
        }

        public void Draw(Camera camera, int drawOrder) {
            if (drawOrder != 12 || m_itemAtlas == null) {
                return;
            }
            m_blockEntities ??= Project.FindSubsystem<SubsystemBlockEntities>();
            m_subsystemTerrain ??= Project.FindSubsystem<SubsystemTerrain>();
            if (m_blockEntities == null || m_subsystemTerrain == null) {
                return;
            }
            m_environment.SubsystemTerrain = m_subsystemTerrain;
            // World-space meshes: Flush(camera.ViewProjectionMatrix) projects them.
            // Setting ViewProjectionMatrix here would transform the vertices twice.
            m_environment.ViewProjectionMatrix = null;
            m_environment.DrawBlockMode = DrawBlockMode.World;
            int drawn = 0;
            try {
                foreach (KeyValuePair<Point3, ComponentBlockEntity> pair in m_blockEntities.m_blockEntities) {
                    ComponentBlockEntity entity = pair.Value;
                    int value = entity.BlockValue;
                    int contents = Terrain.ExtractContents(value);
                    if (contents == BlocksManager.GetBlockIndex<FDCuttingBoardBlock>()) {
                        ComponentFDCuttingBoard board = entity.Entity.FindComponent<ComponentFDCuttingBoard>();
                        if (board != null && board.ItemValue != 0) {
                            DrawItem(board.ItemValue, pair.Key, 0.5f, 0.16f, 0.5f, 0.35f, ref drawn);
                        }
                    }
                    else if (contents == BlocksManager.GetBlockIndex<FDStoveBlock>()) {
                        ComponentFDStove stove = entity.Entity.FindComponent<ComponentFDStove>();
                        if (stove != null) {
                            for (int i = 0; i < 6; i++) {
                                if (stove.GetSlotCount(i) > 0) {
                                    DrawItem(stove.GetSlotValue(i), pair.Key, s_stoveX[i], 1.04f, s_stoveZ[i], 0.24f, ref drawn);
                                }
                            }
                        }
                    }
                    else if (contents == BlocksManager.GetBlockIndex<FDSkilletBlock>()) {
                        ComponentFDSkillet skillet = entity.Entity.FindComponent<ComponentFDSkillet>();
                        if (skillet != null && skillet.GetSlotCount(0) > 0) {
                            DrawItem(skillet.GetSlotValue(0), pair.Key, 0.5f, 0.34f, 0.5f, 0.35f, ref drawn);
                        }
                    }
                }
                if (drawn > 0) {
                    m_primitives.Flush(camera.ViewProjectionMatrix);
                }
            }
            catch (System.Exception e) {
                Log.Error("[FD] renderer draw: " + e);
            }
        }

        void DrawItem(int itemValue, Point3 block, float px, float py, float pz, float size, ref int drawn) {
            int itemContents = Terrain.ExtractContents(itemValue);
            if (itemContents == RawMeatBlock.Index) {
                DrawTexture(FDVanillaFoodDisplay.BeefTexture, block, px, py, pz, size, ref drawn);
                return;
            }
            if (itemContents == RawBirdBlock.Index) {
                DrawTexture(FDVanillaFoodDisplay.ChickenTexture, block, px, py, pz, size, ref drawn);
                return;
            }
            FDItemDef def = FDItemDefs.Get(Terrain.ExtractData(itemValue));
            if (def == null) {
                return;
            }
            int lightY = System.Math.Clamp(block.Y + 1, 0, 255);
            m_environment.Light = m_subsystemTerrain.Terrain.GetCellLightFast(block.X, lightY, block.Z);
            if (!m_itemMeshes.TryGetValue(def.Index, out BlockMesh mesh)) {
                mesh = new BlockMesh();
                float half = 0.5f;
                float u0 = (def.Slot % 16) / 16f + 0.004f;
                float v0 = (def.Slot / 16) / 16f + 0.004f;
                float u1 = u0 + 0.0625f - 0.008f;
                float v1 = v0 + 0.0625f - 0.008f;
                mesh.Vertices.Add(new BlockMeshVertex { Position = new Vector3(-half, 0f, -half), TextureCoordinates = new Vector2(u0, v1), Color = Color.White, Face = 4 });
                mesh.Vertices.Add(new BlockMeshVertex { Position = new Vector3(half, 0f, -half), TextureCoordinates = new Vector2(u1, v1), Color = Color.White, Face = 4 });
                mesh.Vertices.Add(new BlockMeshVertex { Position = new Vector3(half, 0f, half), TextureCoordinates = new Vector2(u1, v0), Color = Color.White, Face = 4 });
                mesh.Vertices.Add(new BlockMeshVertex { Position = new Vector3(-half, 0f, half), TextureCoordinates = new Vector2(u0, v0), Color = Color.White, Face = 4 });
                mesh.Indices.Add(0); mesh.Indices.Add(1); mesh.Indices.Add(2);
                mesh.Indices.Add(0); mesh.Indices.Add(2); mesh.Indices.Add(3);
                m_itemMeshes[def.Index] = mesh;
            }
            Matrix matrix = Matrix.CreateTranslation(block.X + px, block.Y + py, block.Z + pz);
            BlocksManager.DrawMeshBlock(m_primitives, mesh, m_itemAtlas, Color.White, size, ref matrix, m_environment);
            drawn++;
        }

        void DrawTexture(Texture2D texture, Point3 block, float px, float py, float pz, float size, ref int drawn) {
            if (texture == null) {
                return;
            }
            if (s_fullTextureQuad == null) {
                BlockMesh mesh = new();
                float half = 0.5f;
                mesh.Vertices.Add(new BlockMeshVertex { Position = new Vector3(-half, 0f, -half), TextureCoordinates = new Vector2(0f, 1f), Color = Color.White, Face = 4 });
                mesh.Vertices.Add(new BlockMeshVertex { Position = new Vector3(half, 0f, -half), TextureCoordinates = new Vector2(1f, 1f), Color = Color.White, Face = 4 });
                mesh.Vertices.Add(new BlockMeshVertex { Position = new Vector3(half, 0f, half), TextureCoordinates = new Vector2(1f, 0f), Color = Color.White, Face = 4 });
                mesh.Vertices.Add(new BlockMeshVertex { Position = new Vector3(-half, 0f, half), TextureCoordinates = new Vector2(0f, 0f), Color = Color.White, Face = 4 });
                mesh.Indices.Add(0); mesh.Indices.Add(1); mesh.Indices.Add(2);
                mesh.Indices.Add(0); mesh.Indices.Add(2); mesh.Indices.Add(3);
                s_fullTextureQuad = mesh;
            }
            int lightY = System.Math.Clamp(block.Y + 1, 0, 255);
            m_environment.Light = m_subsystemTerrain.Terrain.GetCellLightFast(block.X, lightY, block.Z);
            Matrix matrix = Matrix.CreateTranslation(block.X + px, block.Y + py, block.Z + pz);
            BlocksManager.DrawMeshBlock(m_primitives, s_fullTextureQuad, texture, Color.White, size, ref matrix, m_environment);
            drawn++;
        }
    }
}
