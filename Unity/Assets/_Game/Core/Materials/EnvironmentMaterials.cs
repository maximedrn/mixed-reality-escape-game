using UnityEngine;

namespace RoomGeneration.Materials
{
    internal sealed class EnvironmentMaterials
    {
        public Material Mortar { get; }
        public Material Stone { get; }
        public Material Floor { get; }
        public Material Vault { get; }
        public Material Ribs { get; }
        public Material Door { get; }

        public EnvironmentMaterials()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Mortar = Create("Mortar", Database.Colors.Mortar);
            Stone = new Material(Resources.Load<Shader>("MasonryVertexColor")) { name = "Wall stone" };
            Floor = Create("Floor stone", Database.Colors.Floor);
            Vault = Create("Vault stone", Database.Colors.Vault);
            Ribs = Create("Ribs and door frames", Database.Colors.Ribs);
            Door = Create("Door wood", Database.Colors.Door);

            Material Create(string name, Color color)
            {
                Material material = new Material(lit) { name = name };
                material.SetColor("_BaseColor", color);
                material.SetFloat("_Smoothness", 0.18f);
                return material;
            }
        }

        public void Release()
        {
            foreach (Material material in new[] { Mortar, Stone, Floor, Vault, Ribs, Door })
            {
                Object.Destroy(material);
            }
        }
    }
}
