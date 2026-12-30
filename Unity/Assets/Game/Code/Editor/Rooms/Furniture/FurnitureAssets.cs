namespace Project.Editor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using Project.Core.Configuration;
    using Project.Editor.Constants;
    using Project.Spatial.Infrastructure;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.Rendering;
    using static Project.Editor.Constants.FurnitureAssetsConstants;

    /// <summary>
    /// Imports the original models and trim sheets used in the Blender
    /// presentation.
    /// </summary>
    internal static class FurnitureAssets
    {
        /// <summary>Prepares.</summary>
        /// <returns>
        /// The resulting (game object array tables, game object array storage).
        /// </returns>
        internal static (GameObject[] Tables, GameObject[] Storage) Prepare()
        {
            Material wood = ImportMaterial(
                Furniture,
                new Color(PrepareWood, PrepareWood2, PrepareWood3)
            );
            Material metal = ImportMaterial(Metal, Color.white);
            Material woodPanel = ImportPanelMaterial(
                Furniture,
                new Rect(
                    PrepareWoodPanel,
                    PrepareWoodPanel2,
                    PrepareWoodPanel3,
                    PrepareWoodPanel4
                ),
                wood.color
            );
            Material metalPanel = ImportPanelMaterial(
                Metal,
                new Rect(
                    PrepareWoodPanel,
                    PrepareMetalPanel,
                    PrepareMetalPanel2,
                    PrepareMetalPanel3
                ),
                metal.color
            );
            (
                Material Wood,
                Material Metal,
                Material WoodPanel,
                Material MetalPanel
            ) palette = (wood, metal, woodPanel, metalPanel);
            GameObject[] tables = ImportModels(
                new[] { TableLarge, Workbench },
                palette
            );
            GameObject[] storage = ImportModels(
                new[]
                {
                    Bookcase2,
                    Cabinet,
                    NightstandShelf,
                    ShelfArch,
                    CrateWooden,
                    ShelfSimple,
                },
                palette
            );
            AssetDatabase.SaveAssets();
            return (tables, storage);
        }

        /// <summary>Prepares room furniture.</summary>
        /// <param name="furniture">The furniture.</param>
        /// <returns>
        /// The resulting dictionary&lt;string, game object&gt;.
        /// </returns>
        internal static Dictionary<string, GameObject> PrepareRoomFurniture(
            string[] furniture
        )
        {
            Material wood = ImportMaterial(
                Furniture,
                new Color(PrepareWood, PrepareWood2, PrepareWood3)
            );
            Material metal = ImportMaterial(Metal, Color.white);
            Material cloth = ImportMaterial(
                FurnitureAssetsConstants.Cloth,
                new Color(
                    PrepareRoomFurnitureCloth,
                    PrepareRoomFurnitureCloth2,
                    PrepareWoodPanel2
                )
            );
            Material woodPanel = ImportPanelMaterial(
                Furniture,
                new Rect(
                    PrepareWoodPanel,
                    PrepareWoodPanel2,
                    PrepareWoodPanel3,
                    PrepareWoodPanel4
                ),
                wood.color
            );
            Material metalPanel = ImportPanelMaterial(
                Metal,
                new Rect(
                    PrepareWoodPanel,
                    PrepareMetalPanel,
                    PrepareMetalPanel2,
                    PrepareMetalPanel3
                ),
                metal.color
            );
            Material clothPanel = ImportPanelMaterial(
                FurnitureAssetsConstants.Cloth,
                new Rect(
                    PrepareRoomFurnitureClothPanel,
                    PrepareWoodPanel3,
                    PrepareRoomFurnitureClothPanel2,
                    PrepareRoomFurnitureClothPanel3
                ),
                cloth.color
            );
            (
                Material Wood,
                Material Metal,
                Material WoodPanel,
                Material MetalPanel
            ) palette = (wood, metal, woodPanel, metalPanel);
            Dictionary<string, GameObject> models =
                new Dictionary<string, GameObject>();
            foreach (string model in furniture)
            {
                models.Add(
                    model,
                    ImportModel(model, palette, cloth, clothPanel)
                );
            }

            AssetDatabase.SaveAssets();
            return models;
        }

        /// <summary>Imports models.</summary>
        /// <param name="names">The names.</param>
        /// <param name="palette">The palette.</param>
        /// <returns>The resulting game object array.</returns>
        private static GameObject[] ImportModels(
            string[] names,
            (
                Material Wood,
                Material Metal,
                Material WoodPanel,
                Material MetalPanel
            ) palette
        ) => names.Select(name => ImportModel(name, palette)).ToArray();

        /// <summary>Imports model.</summary>
        /// <param name="name">The name associated with the entry.</param>
        /// <param name="palette">The palette.</param>
        /// <param name="cloth">The cloth.</param>
        /// <param name="clothPanel">The cloth panel.</param>
        /// <returns>The resulting game object.</returns>
        private static GameObject ImportModel(
            string name,
            (
                Material Wood,
                Material Metal,
                Material WoodPanel,
                Material MetalPanel
            ) palette,
            Material cloth = null,
            Material clothPanel = null
        )
        {
            string prefabPath = ArtAssetPaths.FurniturePrefab(name);
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(
                prefabPath
            );
            if (existing && existing.GetComponent<ParametricFurniture>())
            {
                return existing;
            }

            string modelPath = ArtAssetPaths.FurnitureSource(name);
            ModelImporter importer =
                AssetImporter.GetAtPath(modelPath) as ModelImporter;
            if (!importer)
            {
                throw new InvalidOperationException(
                    GameConfiguration.Format(
                        TextId.Editor_Furniture_ModelMissing,
                        modelPath
                    )
                );
            }

            importer.bakeAxisConversion = true;
            importer.importAnimation = false;
            importer.importBlendShapes = false;
            importer.isReadable = true;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.SaveAndReimport();

            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(
                modelPath
            );
            UnityEngine.Object targetObject2 = PrefabUtility.InstantiatePrefab(
                source
            );
            GameObject instance = (GameObject)targetObject2;
            GameObject root = new GameObject(ArtAssetPaths.FurnitureName(name));
            try
            {
                (Mesh mesh, Material[] materials) = FlattenModel(
                    instance,
                    name,
                    palette.Wood,
                    palette.Metal,
                    cloth
                );
                ParametricFurniture furniture =
                    root.AddComponent<ParametricFurniture>();
                furniture.Configure(
                    mesh,
                    materials,
                    palette.Metal,
                    palette.WoodPanel,
                    palette.MetalPanel,
                    cloth,
                    clothPanel
                );
                ArtAssetPaths.EnsureParent(prefabPath);
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(
                    root,
                    prefabPath
                );
                ValidateTemplate(prefab);
                return prefab;
            }
            finally
            {
                if (instance)
                {
                    UnityEngine.Object.DestroyImmediate(instance);
                }

                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        /// <summary>Computes flatten model.</summary>
        /// <param name="model">The model.</param>
        /// <param name="name">The name associated with the entry.</param>
        /// <param name="wood">The wood.</param>
        /// <param name="metal">The metal.</param>
        /// <param name="cloth">The cloth.</param>
        /// <returns>
        /// The resulting (mesh mesh, material array materials).
        /// </returns>
        private static (Mesh Mesh, Material[] Materials) FlattenModel(
            GameObject model,
            string name,
            Material wood,
            Material metal,
            Material cloth = null
        )
        {
            List<CombineInstance> combine = new List<CombineInstance>();
            List<Material> materials = new List<Material>();
            foreach (
                MeshFilter filter in model.GetComponentsInChildren<MeshFilter>()
            )
            {
                Mesh source = filter.sharedMesh;
                Material[] sourceMaterials = filter
                    .GetComponent<MeshRenderer>()
                    .sharedMaterials;
                for (int submesh = 0; submesh < source.subMeshCount; submesh++)
                {
                    combine.Add(
                        new CombineInstance
                        {
                            mesh = source,
                            subMeshIndex = submesh,
                            transform = filter.transform.localToWorldMatrix,
                        }
                    );
                    string materialName = sourceMaterials[submesh].name;
                    materials.Add(
                        (
                            materialName.IndexOf(
                                Metal,
                                StringComparison.OrdinalIgnoreCase
                            ) >= 0
                        ) switch
                        {
                            true => metal,
                            false
                                when cloth
                                    && materialName.IndexOf(
                                        FurnitureAssetsConstants.Cloth,
                                        StringComparison.OrdinalIgnoreCase
                                    ) >= 0 => cloth,
                            false => wood,
                        }
                    );
                }
            }

            Mesh mesh = new Mesh
            {
                name = name + Template,
                indexFormat = IndexFormat.UInt32,
            };
            mesh.CombineMeshes(combine.ToArray(), false, true);
            Vector3 center = mesh.bounds.center;
            Vector3[] vertices = mesh.vertices;
            for (int index = 0; index < vertices.Length; index++)
            {
                vertices[index] -= center;
            }

            mesh.vertices = vertices;
            mesh.RecalculateBounds();
            if (mesh.normals.Length != mesh.vertexCount)
            {
                mesh.RecalculateNormals();
            }

            mesh.RecalculateTangents();
            string path = ArtAssetPaths.FurnitureMesh(name);
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing)
            {
                EditorUtility.CopySerialized(mesh, existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                mesh = existing;
            }
            else
            {
                ArtAssetPaths.EnsureParent(path);
                AssetDatabase.CreateAsset(mesh, path);
            }

            return (mesh, materials.ToArray());
        }

        /// <summary>Validates template.</summary>
        /// <param name="prefab">The prefab.</param>
        private static void ValidateTemplate(GameObject prefab)
        {
            UnityEngine.Object targetObject = PrefabUtility.InstantiatePrefab(
                prefab
            );
            GameObject instance = (GameObject)targetObject;
            try
            {
                ParametricFurniture furniture =
                    instance.GetComponent<ParametricFurniture>();
                Vector3 original = furniture.SourceSize;
                foreach (
                    Vector3 factor in new[]
                    {
                        new Vector3(
                            ValidateTemplateValue,
                            ValidateTemplateValue2,
                            ValidateTemplateValue3
                        ),
                        new Vector3(
                            ValidateTemplateValue4,
                            ValidateTemplateValue5,
                            ValidateTemplateValue6
                        ),
                    }
                )
                {
                    Vector3 size = Vector3.Scale(original, factor);
                    int parts = furniture.Resize(size);
                    Vector3 result = instance
                        .GetComponent<MeshFilter>()
                        .sharedMesh.bounds.size;
                    if ((size - result).magnitude > ValidateTemplateValue7)
                    {
                        throw new InvalidOperationException(
                            GameConfiguration.Format(
                                TextId.Editor_Furniture_BoundsMismatch,
                                prefab.name,
                                size,
                                result
                            )
                        );
                    }

                    Debug.Log(
                        GameConfiguration.Format(
                            TextId.Editor_Furniture_TemplateSummary,
                            prefab.name,
                            original,
                            result,
                            parts
                        )
                    );
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        /// <summary>Imports material.</summary>
        /// <param name="family">The family.</param>
        /// <param name="tint">The tint.</param>
        /// <returns>The resulting material.</returns>
        private static Material ImportMaterial(string family, Color tint)
        {
            string basePath = ArtAssetPaths.FurnitureTexturePrefix(
                family,
                false
            );
            Texture2D baseColor = ConfigureTexture(
                basePath + BaseColorPng,
                false,
                true
            );
            Texture2D normal = ConfigureTexture(
                basePath + NormalPng,
                true,
                false
            );
            string ormPath = basePath + ORMPng;
            ConfigureTexture(ormPath, false, false);
            Texture2D packed = PackOrm(ormPath, basePath + UnityMaskPng);

            return CreateMaterial(
                ArtAssetPaths.FurnitureMaterial(family, false),
                tint,
                baseColor,
                normal,
                packed
            );
        }

        /// <summary>Imports panel material.</summary>
        /// <param name="family">The family.</param>
        /// <param name="crop">The crop.</param>
        /// <param name="tint">The tint.</param>
        /// <returns>The resulting material.</returns>
        private static Material ImportPanelMaterial(
            string family,
            Rect crop,
            Color tint
        )
        {
            string source = ArtAssetPaths.FurnitureTexturePrefix(family, false);
            string destination = ArtAssetPaths.FurnitureTexturePrefix(
                family,
                true
            );
            Texture2D baseColor = CropTexture(
                source + BaseColorPng,
                destination + BaseColorPng,
                crop,
                false,
                true
            );
            Texture2D normal = CropTexture(
                source + NormalPng,
                destination + NormalPng,
                crop,
                true,
                false
            );
            Texture2D mask = CropTexture(
                source + UnityMaskPng,
                destination + UnityMaskPng,
                crop,
                false,
                false
            );
            return CreateMaterial(
                ArtAssetPaths.FurnitureMaterial(family, true),
                tint,
                baseColor,
                normal,
                mask
            );
        }

        /// <summary>Computes crop texture.</summary>
        /// <param name="sourcePath">The source path.</param>
        /// <param name="destinationPath">The destination path.</param>
        /// <param name="crop">The crop.</param>
        /// <param name="normal">Whether to use normal.</param>
        /// <param name="srgb">Whether to use srgb.</param>
        /// <returns>The resulting texture 2 d.</returns>
        private static Texture2D CropTexture(
            string sourcePath,
            string destinationPath,
            Rect crop,
            bool normal,
            bool srgb
        )
        {
            Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(
                destinationPath
            );
            if (existing)
            {
                return existing;
            }

            Texture2D source = new Texture2D(
                CropTextureSource,
                CropTextureSource,
                TextureFormat.RGBA32,
                false,
                true
            );
            Texture2D result = new Texture2D(
                CropTextureResult,
                CropTextureResult2,
                TextureFormat.RGBA32,
                false,
                true
            );
            try
            {
                if (!source.LoadImage(File.ReadAllBytes(sourcePath)))
                {
                    throw new InvalidOperationException(
                        GameConfiguration.Format(
                            TextId.Editor_Furniture_TextureDecodeFailed,
                            sourcePath
                        )
                    );
                }

                Color[] pixels = new Color[result.width * result.height];
                for (int y = 0; y < result.height; y++)
                {
                    for (int x = 0; x < result.width; x++)
                    {
                        float u = (float)x / (result.width - 1);
                        float v = (float)y / (result.height - 1);
                        float blendU =
                            CropTextureBlendU
                            * (
                                1f
                                - Mathf.SmoothStep(
                                    0f,
                                    1f,
                                    Mathf.Min(u, 1f - u) / CropTextureBlendU2
                                )
                            );
                        float blendV =
                            CropTextureBlendU
                            * (
                                1f
                                - Mathf.SmoothStep(
                                    0f,
                                    1f,
                                    Mathf.Min(v, 1f - v) / CropTextureBlendU2
                                )
                            );
                        Color near = Color.Lerp(
                            Sample(u, v),
                            Sample(1f - u, v),
                            blendU
                        );
                        Color far = Color.Lerp(
                            Sample(u, 1f - v),
                            Sample(1f - u, 1f - v),
                            blendU
                        );
                        pixels[(y * result.width) + x] = Color.Lerp(
                            near,
                            far,
                            blendV
                        );
                    }
                }

                result.SetPixels(pixels);
                result.Apply();
                ArtAssetPaths.EnsureParent(destinationPath);
                File.WriteAllBytes(destinationPath, result.EncodeToPNG());
                Color Sample(float u, float v) =>
                    source.GetPixelBilinear(
                        crop.x + (crop.width * u),
                        crop.y + (crop.height * v)
                    );
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(source);
                UnityEngine.Object.DestroyImmediate(result);
            }

            AssetDatabase.ImportAsset(
                destinationPath,
                ImportAssetOptions.ForceSynchronousImport
            );
            return ConfigureTexture(destinationPath, normal, srgb);
        }

        /// <summary>Creates material.</summary>
        /// <param name="materialPath">The material path.</param>
        /// <param name="tint">The tint.</param>
        /// <param name="baseColor">The base color.</param>
        /// <param name="normal">The surface normal.</param>
        /// <param name="packed">The packed.</param>
        /// <returns>The resulting material.</returns>
        private static Material CreateMaterial(
            string materialPath,
            Color tint,
            Texture2D baseColor,
            Texture2D normal,
            Texture2D packed
        )
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(
                materialPath
            );
            if (!material)
            {
                ArtAssetPaths.EnsureParent(materialPath);
                material = new Material(
                    Shader.Find(UniversalRenderPipelineLit)
                );
                AssetDatabase.CreateAsset(material, materialPath);
            }

            material.SetColor(BaseColor, tint);
            material.SetTexture(BaseMap, baseColor);
            material.SetTexture(BumpMap, normal);
            material.SetTexture(MetallicGlossMap, packed);
            material.SetTexture(OcclusionMap, packed);
            material.SetFloat(BumpScale, 1f);
            material.SetFloat(Metallic, 1f);
            material.SetFloat(Smoothness, 1f);
            material.SetFloat(SmoothnessTextureChannel, 0f);
            material.SetFloat(OcclusionStrength, 1f);
            material.EnableKeyword(NORMALMAP);
            material.EnableKeyword(METALLICSPECGLOSSMAP);
            material.EnableKeyword(OCCLUSIONMAP);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Computes pack orm.</summary>
        /// <param name="sourcePath">The source path.</param>
        /// <param name="destinationPath">The destination path.</param>
        /// <returns>The resulting texture 2 d.</returns>
        private static Texture2D PackOrm(
            string sourcePath,
            string destinationPath
        )
        {
            Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(
                destinationPath
            );
            if (existing)
            {
                return existing;
            }

            Texture2D source = new Texture2D(
                CropTextureSource,
                CropTextureSource,
                TextureFormat.RGBA32,
                false,
                true
            );
            try
            {
                if (!source.LoadImage(File.ReadAllBytes(sourcePath)))
                {
                    throw new InvalidOperationException(
                        GameConfiguration.Format(
                            TextId.Editor_Furniture_TextureDecodeFailed,
                            sourcePath
                        )
                    );
                }

                Color32[] pixels = source.GetPixels32();
                for (int index = 0; index < pixels.Length; index++)
                {
                    Color32 orm = pixels[index];

                    // glTF: R occlusion, G roughness, B metal. URP: R metal, G
                    // occlusion, A smoothness.
                    byte metallic = orm.b;
                    byte occlusion = orm.r;
                    pixels[index] = new Color32(
                        metallic,
                        occlusion,
                        0,
                        (byte)(PackOrmPixelsIndex - orm.g)
                    );
                }

                Texture2D packed = new Texture2D(
                    source.width,
                    source.height,
                    TextureFormat.RGBA32,
                    false,
                    true
                );
                try
                {
                    packed.SetPixels32(pixels);
                    packed.Apply();
                    ArtAssetPaths.EnsureParent(destinationPath);
                    File.WriteAllBytes(destinationPath, packed.EncodeToPNG());
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(packed);
                }

                AssetDatabase.ImportAsset(
                    destinationPath,
                    ImportAssetOptions.ForceSynchronousImport
                );
                return ConfigureTexture(destinationPath, false, false);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(source);
            }
        }

        /// <summary>Configures texture.</summary>
        /// <param name="path">The file or asset path.</param>
        /// <param name="normal">Whether to use normal.</param>
        /// <param name="srgb">Whether to use srgb.</param>
        /// <returns>The resulting texture 2 d.</returns>
        private static Texture2D ConfigureTexture(
            string path,
            bool normal,
            bool srgb
        )
        {
            TextureImporter importer =
                AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer)
            {
                throw new InvalidOperationException(
                    GameConfiguration.Format(
                        TextId.Editor_Furniture_TextureMissing,
                        path
                    )
                );
            }

            importer.textureType = normal
                ? TextureImporterType.NormalMap
                : TextureImporterType.Default;
            importer.sRGBTexture = srgb;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.streamingMipmaps = true;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = ConfigureTextureAnisoLevel;
            importer.alphaIsTransparency = false;
            importer.textureCompression =
                TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
