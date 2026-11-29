using System;
using System.Collections.Generic;
using System.Text.Json;
using Engine;
using Engine.Graphics;

namespace Game {
    /// <summary>Builds Java block models converted into Assets/FD/models/blocks.json.</summary>
    public static class FDBlockModels {
        static readonly Dictionary<string, BlockMesh> s_meshes = [];
        static JsonDocument s_document;

        public static BlockMesh Get(string key) {
            if (s_meshes.TryGetValue(key, out BlockMesh cached)) {
                return cached;
            }
            if (s_document == null) {
                s_document = ContentManager.Get<JsonDocument>("FD/models/blocks");
            }
            if (s_document == null
                || !s_document.RootElement.TryGetProperty("models", out JsonElement models)
                || !models.TryGetProperty(key, out JsonElement model)
                || !model.TryGetProperty("elements", out JsonElement elements)) {
                return null;
            }
            BlockMesh mesh = new();
            foreach (JsonElement element in elements.EnumerateArray()) {
                Vector3 from = ReadVector(element, "from");
                Vector3 to = ReadVector(element, "to");
                Vector3? rotationOrigin = null;
                Vector3 rotationAxis = Vector3.Zero;
                float rotationAngle = 0f;
                if (element.TryGetProperty("rotation", out JsonElement rotation)) {
                    rotationOrigin = ReadVector(rotation, "origin");
                    rotationAxis = rotation.GetProperty("axis").GetString() switch {
                        "x" => Vector3.UnitX,
                        "y" => Vector3.UnitY,
                        _ => Vector3.UnitZ
                    };
                    rotationAngle = rotation.GetProperty("angle").GetSingle();
                }
                foreach (JsonProperty faceProperty in element.GetProperty("faces").EnumerateObject()) {
                    if (faceProperty.Name == "down") {
                        continue;
                    }
                    JsonElement face = faceProperty.Value;
                    string texture = face.GetProperty("texture").GetString();
                    int slot = FDAtlas.Slot(texture);
                    float[] uv = ReadUv(face);
                    float uvRotation = face.TryGetProperty("rotation", out JsonElement r) ? r.GetSingle() : 0f;
                    AddFace(mesh, faceProperty.Name, from, to, uv, slot, uvRotation, rotationOrigin, rotationAxis, rotationAngle);
                }
            }
            s_meshes[key] = mesh;
            return mesh;
        }

        static Vector3 ReadVector(JsonElement element, string property) {
            JsonElement array = element.GetProperty(property);
            return new Vector3(array[0].GetSingle(), array[1].GetSingle(), array[2].GetSingle());
        }

        static float[] ReadUv(JsonElement face) {
            JsonElement array = face.GetProperty("uv");
            return [array[0].GetSingle(), array[1].GetSingle(), array[2].GetSingle(), array[3].GetSingle()];
        }

        static void AddFace(BlockMesh mesh, string name, Vector3 from, Vector3 to, float[] uv, int slot, float uvRotation,
            Vector3? rotationOrigin, Vector3 rotationAxis, float rotationAngle) {
            Vector3 p0, p1, p2, p3;
            switch (name) {
                case "north":
                    p0 = new Vector3(from.X, to.Y, from.Z); p1 = new Vector3(to.X, to.Y, from.Z);
                    p2 = new Vector3(to.X, from.Y, from.Z); p3 = new Vector3(from.X, from.Y, from.Z); break;
                case "south":
                    p0 = new Vector3(to.X, to.Y, to.Z); p1 = new Vector3(from.X, to.Y, to.Z);
                    p2 = new Vector3(from.X, from.Y, to.Z); p3 = new Vector3(to.X, from.Y, to.Z); break;
                case "east":
                    p0 = new Vector3(to.X, to.Y, to.Z); p1 = new Vector3(to.X, to.Y, from.Z);
                    p2 = new Vector3(to.X, from.Y, from.Z); p3 = new Vector3(to.X, from.Y, to.Z); break;
                case "west":
                    p0 = new Vector3(from.X, to.Y, from.Z); p1 = new Vector3(from.X, to.Y, to.Z);
                    p2 = new Vector3(from.X, from.Y, to.Z); p3 = new Vector3(from.X, from.Y, from.Z); break;
                case "up":
                    p0 = new Vector3(from.X, to.Y, from.Z); p1 = new Vector3(to.X, to.Y, from.Z);
                    p2 = new Vector3(to.X, to.Y, to.Z); p3 = new Vector3(from.X, to.Y, to.Z); break;
                default:
                    return;
            }
            if (rotationOrigin.HasValue) {
                Matrix matrix = Matrix.CreateFromAxisAngle(rotationAxis, (float)(rotationAngle * Math.PI / 180.0));
                p0 = Vector3.Transform(p0 - rotationOrigin.Value, matrix) + rotationOrigin.Value;
                p1 = Vector3.Transform(p1 - rotationOrigin.Value, matrix) + rotationOrigin.Value;
                p2 = Vector3.Transform(p2 - rotationOrigin.Value, matrix) + rotationOrigin.Value;
                p3 = Vector3.Transform(p3 - rotationOrigin.Value, matrix) + rotationOrigin.Value;
            }
            p0 /= 16f; p1 /= 16f; p2 /= 16f; p3 /= 16f;

            float[] ruv = RotateUv(uv, uvRotation);
            float tile = 1f / 16f;
            float ox = (slot % 16) * tile;
            float oy = (slot / 16) * tile;
            Vector2 uv0 = new(ox + ruv[0] / 256f, oy + ruv[1] / 256f);
            Vector2 uv1 = new(ox + ruv[2] / 256f, oy + ruv[1] / 256f);
            Vector2 uv2 = new(ox + ruv[2] / 256f, oy + ruv[3] / 256f);
            Vector2 uv3 = new(ox + ruv[0] / 256f, oy + ruv[3] / 256f);
            int i = mesh.Vertices.Count;
            mesh.Vertices.Add(new BlockMeshVertex { Position = p0, TextureCoordinates = uv0, Color = Color.White, Face = (byte)FaceIndex(name) });
            mesh.Vertices.Add(new BlockMeshVertex { Position = p1, TextureCoordinates = uv1, Color = Color.White, Face = (byte)FaceIndex(name) });
            mesh.Vertices.Add(new BlockMeshVertex { Position = p2, TextureCoordinates = uv2, Color = Color.White, Face = (byte)FaceIndex(name) });
            mesh.Vertices.Add(new BlockMeshVertex { Position = p3, TextureCoordinates = uv3, Color = Color.White, Face = (byte)FaceIndex(name) });
            mesh.Indices.Add(i); mesh.Indices.Add(i + 1); mesh.Indices.Add(i + 2);
            mesh.Indices.Add(i); mesh.Indices.Add(i + 2); mesh.Indices.Add(i + 3);
            mesh.Indices.Add(i); mesh.Indices.Add(i + 2); mesh.Indices.Add(i + 1);
            mesh.Indices.Add(i); mesh.Indices.Add(i + 3); mesh.Indices.Add(i + 2);
        }

        static float[] RotateUv(float[] uv, float rotation) {
            if (rotation == 0f) return uv;
            return rotation switch {
                90f => [uv[0], uv[3], uv[2] - (uv[2] - uv[0]), uv[1]],
                180f => [uv[2], uv[3], uv[0], uv[1]],
                270f => [uv[2], uv[1], uv[0], uv[3]],
                _ => uv
            };
        }

        static int FaceIndex(string name) => name switch {
            "north" => 0, "south" => 1, "east" => 2, "west" => 3, "up" => 4, "down" => 5, _ => 0
        };
    }
}
