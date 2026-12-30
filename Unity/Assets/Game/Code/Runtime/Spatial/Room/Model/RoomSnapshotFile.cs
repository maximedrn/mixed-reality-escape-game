namespace Project.Spatial.Infrastructure
{
    using System.Collections.Generic;
    using System.IO;
    using System.IO.Compression;
    using Project.Core.Configuration;
    using Project.Spatial.Constants;
    using UnityEngine;
    using static Project.Spatial.Constants.RoomSnapshotFileConstants;

    /// <summary>
    /// Local portable capture of the generated room geometry, material
    /// references and lights.
    /// </summary>
    public static class RoomSnapshotFile
    {
        /// <summary>Writes the room snapshot file data.</summary>
        /// <param name="path">The file or asset path.</param>
        /// <param name="candidates">The candidates.</param>
        /// <param name="lights">The lights.</param>
        /// <param name="bounds">The spatial bounds of the geometry.</param>
        /// <param name="eye">The eye.</param>
        internal static void Write(
            string path,
            List<MeshRenderer> candidates,
            Light[] lights,
            Bounds bounds,
            Transform eye
        )
        {
            List<MeshRenderer> renderers = new List<MeshRenderer>();
            CollectReadableRenderers(candidates, renderers);

            using FileStream file = File.Create(path);
            using GZipStream gzip = new GZipStream(
                file,
                System.IO.Compression.CompressionLevel.Fastest
            );
            using BinaryWriter writer = new BinaryWriter(gzip);
            writer.Write(Signature);
            Write(writer, bounds.center);
            Write(writer, bounds.size);
            Write(writer, eye ? eye.position : bounds.center);
            Write(writer, eye ? eye.rotation : Quaternion.identity);
            Write(writer, RenderSettings.ambientSkyColor);
            Write(writer, RenderSettings.ambientEquatorColor);
            Write(writer, RenderSettings.ambientGroundColor);
            writer.Write(RenderSettings.ambientIntensity);

            writer.Write(renderers.Count);
            WriteRenderers(renderers, writer);

            writer.Write(lights.Length);
            foreach (Light light in lights)
            {
                writer.Write(light.name);
                WriteTransform(writer, light.transform);
                writer.Write((int)light.type);
                Write(writer, light.color);
                writer.Write(light.intensity);
                writer.Write(light.range);
                writer.Write(light.spotAngle);
                writer.Write(light.innerSpotAngle);
                writer.Write((int)light.shadows);
                writer.Write(light.shadowStrength);
                writer.Write(light.shadowBias);
                writer.Write(light.shadowNormalBias);
                writer.Write(light.shadowNearPlane);
                writer.Write(light.cookie ? light.cookie.name : string.Empty);
            }

            Debug.Log(
                GameConfiguration.Format(
                    TextId.Room_Snapshot_RenderExported,
                    renderers.Count,
                    lights.Length,
                    path
                )
            );
        }

        /// <summary>Writes transform.</summary>
        /// <param name="writer">The writer receiving the output data.</param>
        /// <param name="transform">The transform.</param>
        private static void WriteTransform(
            BinaryWriter writer,
            Transform transform
        )
        {
            Write(writer, transform.position);
            Write(writer, transform.rotation);
            Write(writer, transform.lossyScale);
        }

        /// <summary>Writes the room snapshot file data.</summary>
        /// <param name="writer">The writer receiving the output data.</param>
        /// <param name="values">The values.</param>
        private static void Write(BinaryWriter writer, Vector3[] values)
        {
            writer.Write(values.Length);
            foreach (Vector3 v in values)
            {
                Write(writer, v);
            }
        }

        /// <summary>Writes the room snapshot file data.</summary>
        /// <param name="writer">The writer receiving the output data.</param>
        /// <param name="v">The vertical parameter.</param>
        private static void Write(BinaryWriter writer, Vector3 v)
        {
            writer.Write(v.x);
            writer.Write(v.y);
            writer.Write(v.z);
        }

        /// <summary>Writes the room snapshot file data.</summary>
        /// <param name="writer">The writer receiving the output data.</param>
        /// <param name="q">The q.</param>
        private static void Write(BinaryWriter writer, Quaternion q)
        {
            writer.Write(q.x);
            writer.Write(q.y);
            writer.Write(q.z);
            writer.Write(q.w);
        }

        /// <summary>Writes the room snapshot file data.</summary>
        /// <param name="writer">The writer receiving the output data.</param>
        /// <param name="c">The C input.</param>
        private static void Write(BinaryWriter writer, Color c)
        {
            writer.Write(c.r);
            writer.Write(c.g);
            writer.Write(c.b);
            writer.Write(c.a);
        }

        /// <summary>
        /// Serializes each renderer's mesh, materials and transform in capture
        /// order.
        /// </summary>
        /// <param name="renderers">The renderers.</param>
        /// <param name="writer">The writer.</param>
        private static void WriteRenderers(
            List<MeshRenderer> renderers,
            BinaryWriter writer
        )
        {
            foreach (MeshRenderer renderer in renderers)
            {
                WriteRenderer(writer, renderer);
            }
        }

        /// <summary>
        /// Filters the room renderers to enabled meshes that can be captured.
        /// </summary>
        /// <param name="candidates">The candidates.</param>
        /// <param name="renderers">The renderers.</param>
        private static void CollectReadableRenderers(
            List<MeshRenderer> candidates,
            List<MeshRenderer> renderers
        )
        {
            foreach (MeshRenderer renderer in candidates)
            {
                if (
                    !renderer
                    || !renderer.enabled
                    || !renderer.gameObject.activeInHierarchy
                )
                {
                    continue;
                }

                Mesh mesh = renderer.GetComponent<MeshFilter>()?.sharedMesh;
                if (mesh && mesh.isReadable)
                {
                    renderers.Add(renderer);
                }
                else if (mesh)
                {
                    Debug.LogWarning(
                        GameConfiguration.Format(
                            TextId.Room_Snapshot_MeshUnreadable,
                            renderer.name
                        )
                    );
                }
            }
        }

        /// <summary>
        /// Serializes an individual room renderer with its mesh and materials.
        /// </summary>
        /// <param name="writer">The writer.</param>
        /// <param name="renderer">The renderer.</param>
        private static void WriteRenderer(
            BinaryWriter writer,
            MeshRenderer renderer
        )
        {
            Mesh mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            writer.Write(renderer.name);
            WriteTransform(writer, renderer.transform);
            writer.Write((int)renderer.shadowCastingMode);
            writer.Write(renderer.receiveShadows);
            Material[] materials = renderer.sharedMaterials;
            writer.Write(materials.Length);
            foreach (Material material in materials)
            {
                writer.Write(material ? material.name : string.Empty);
            }

            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(properties);
            writer.Write(!properties.isEmpty);
            if (!properties.isEmpty)
            {
                Write(
                    writer,
                    properties.GetColor(RoomSnapshotFileConstants.BaseColor)
                );
            }

            Write(writer, mesh.vertices);
            Write(writer, mesh.normals);
            Vector4[] tangents = mesh.tangents;
            writer.Write(tangents.Length);
            foreach (Vector4 v in tangents)
            {
                writer.Write(v.x);
                writer.Write(v.y);
                writer.Write(v.z);
                writer.Write(v.w);
            }

            Vector2[] uv = mesh.uv;
            writer.Write(uv.Length);
            foreach (Vector2 v in uv)
            {
                writer.Write(v.x);
                writer.Write(v.y);
            }

            Color32[] colors = mesh.colors32;
            writer.Write(colors.Length);
            foreach (Color32 c in colors)
            {
                writer.Write(c.r);
                writer.Write(c.g);
                writer.Write(c.b);
                writer.Write(c.a);
            }

            writer.Write(mesh.subMeshCount);
            for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
            {
                int[] indices = mesh.GetTriangles(submesh);
                writer.Write(indices.Length);
                foreach (int index in indices)
                {
                    writer.Write(index);
                }
            }
        }
    }
}
