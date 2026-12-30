namespace Project.Tests.EditMode
{
    using NUnit.Framework;
    using Project.Spatial.Infrastructure;
    using UnityEngine;

    /// <summary>Guards the visible geometry of fitted furniture.</summary>
    public sealed class FurnitureFitTests
    {
        /// <summary>Checks the fitted surfaces and dimensions.</summary>
        [Test]
        public void FittingPreservesTriangleArea()
        {
            GameObject sample = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                MeshFilter filter = sample.GetComponent<MeshFilter>();
                MeshRenderer renderer = sample.GetComponent<MeshRenderer>();
                Mesh source = filter.sharedMesh;
                ParametricFurniture furniture =
                    sample.AddComponent<ParametricFurniture>();
                Material surface = renderer.sharedMaterial;
                furniture.Configure(
                    source,
                    renderer.sharedMaterials,
                    surface,
                    surface,
                    surface
                );

                Vector3 target = new(1.3f, .8f, 1.1f);
                furniture.Resize(target, carveWood: false, exactBounds: true);

                Mesh fitted = filter.sharedMesh;
                Assert.That(
                    Vector3.Distance(fitted.bounds.size, target),
                    Is.LessThan(.0001f)
                );
                Vector3[] vertices = fitted.vertices;
                int[] triangles = fitted.triangles;
                Assert.That(triangles, Is.Not.Empty);
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    Vector3 start = vertices[triangles[i]];
                    Vector3 side = vertices[triangles[i + 1]] - start;
                    Vector3 other = vertices[triangles[i + 2]] - start;
                    Assert.That(
                        Vector3.Cross(side, other).sqrMagnitude,
                        Is.GreaterThan(.0001f)
                    );
                }
            }
            finally
            {
                Object.DestroyImmediate(sample);
            }
        }
    }
}
