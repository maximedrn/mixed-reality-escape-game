using System;
using System.Linq;
using RoomGeneration.Objects;
using UnityEngine;

namespace RoomGeneration.Items.Interactions
{
    // Temporary, self-contained test station. The Desktop launcher is its only entry point.
    public static class InteractionDemo
    {
        private static readonly Color _baseColor = new(0.25f, 0.25f, 0.28f);
        private static readonly Color _pointColor = new(0.08f, 0.45f, 1f);

        public static void Create(Vector3 position)
        {
            var station = new GameObject("Interaction Demo");
            station.transform.position = position;
            Transform root = station.transform;
            Cube(root, "Support", new Vector3(-0.3f, 0.5f, 0f), new Vector3(3f, 1f, 0.65f), _baseColor);

            ObjectCatalog catalog = ObjectCatalog.Load();
            CreatePotion(root, catalog);
            CreateFree(root, catalog.Physics);
            CreateRotate(root);
            CreateSlide(root);
            CreatePress(root);

            Label(root, "POTION", -1.5f);
            Label(root, "FREE", -0.9f);
            Label(root, "ROTATE", -0.3f);
            Label(root, "SLIDE", 0.3f);
            Label(root, "PRESS", 0.9f);
        }

        private static void CreatePotion(Transform station, ObjectCatalog catalog)
        {
            ObjectDefinition definition = catalog.Definitions.FirstOrDefault(entry => entry.Id == "potion_4");
            if (definition == null)
            {
                return;
            }

            var (model, bounds) = catalog.FindModel(definition.Models[0]);
            if (model)
            {
                var potion = new GameObject("Demo potion");
                potion.transform.SetParent(station, false);
                potion.transform.localPosition = new Vector3(-1.5f, 1f + bounds.extents.y, -0.05f);
                ObjectSpawner.Spawn(model, bounds, definition, potion, catalog.Physics);
            }
        }

        private static void CreateFree(Transform station, ItemPhysicsSettings physics)
        {
            ItemInstance item = CreateItem(station, "Free (portable)", -0.9f, 1.12f, portable: true);
            Transform body = item.transform;
            Cube(body, "Body", Vector3.zero, new Vector3(0.25f, 0.24f, 0.22f), new Color(0.55f, 0.18f, 0.7f));
            Transform piece = Cube(
                body,
                "Free point",
                new Vector3(0f, 0.05f, -0.15f),
                new Vector3(0.14f, 0.14f, 0.12f),
                _pointColor
            );
            piece.GetComponent<Collider>().isTrigger = true;
            piece
                .gameObject.AddComponent<InteractionPoint>()
                .Initialize(InteractionPrimitive.Free, piece, freeRadius: 0.35f);
            item.gameObject.AddComponent<ItemPhysics>().Initialize(item, physics);
        }

        private static void CreateRotate(Transform station)
        {
            ItemInstance item = CreateItem(station, "Rotate", -0.3f, 1f);
            Cube(
                item.transform,
                "Backplate",
                new Vector3(0f, 0.25f, 0.12f),
                new Vector3(0.42f, 0.5f, 0.1f),
                _baseColor
            );
            var pivot = new GameObject("Pivot");
            pivot.transform.SetParent(item.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 0.22f, -0.02f);
            Transform lever = Cube(
                pivot.transform,
                "Rotate point",
                new Vector3(0f, 0.12f, 0f),
                new Vector3(0.1f, 0.34f, 0.08f),
                _pointColor
            );
            lever
                .gameObject.AddComponent<InteractionPoint>()
                .Initialize(
                    InteractionPrimitive.Rotate,
                    lever,
                    pivot.transform,
                    Vector3.forward,
                    new Vector2(-60f, 60f)
                );
        }

        private static void CreateSlide(Transform station)
        {
            ItemInstance item = CreateItem(station, "Slide", 0.3f, 1f);
            Cube(item.transform, "Rail", new Vector3(0f, 0.2f, 0.1f), new Vector3(0.5f, 0.12f, 0.1f), _baseColor);
            Transform slider = Cube(
                item.transform,
                "Slide point",
                new Vector3(0f, 0.2f, -0.04f),
                new Vector3(0.14f, 0.16f, 0.14f),
                _pointColor
            );
            slider
                .gameObject.AddComponent<InteractionPoint>()
                .Initialize(
                    InteractionPrimitive.Slide,
                    slider,
                    axis: Vector3.right,
                    limits: new Vector2(-0.18f, 0.18f)
                );
        }

        private static void CreatePress(Transform station)
        {
            ItemInstance item = CreateItem(station, "Press", 0.9f, 1f);
            Cube(item.transform, "Backplate", new Vector3(0f, 0.26f, 0.1f), new Vector3(0.35f, 0.4f, 0.1f), _baseColor);
            Transform button = Cube(
                item.transform,
                "Press point",
                new Vector3(0f, 0.22f, -0.035f),
                new Vector3(0.16f, 0.16f, 0.12f),
                _pointColor
            );
            button.gameObject.AddComponent<InteractionPoint>().Initialize(InteractionPrimitive.Press);
            Material indicator = Cube(
                    item.transform,
                    "Indicator",
                    new Vector3(0f, 0.4f, 0.01f),
                    new Vector3(0.11f, 0.08f, 0.08f),
                    Color.red
                )
                .GetComponent<Renderer>()
                .material;
            bool lit = false;
            item.OnActivate += _ =>
            {
                lit = !lit;
                indicator.color = lit ? Color.green : Color.red;
            };
        }

        private static ItemInstance CreateItem(Transform parent, string name, float x, float y, bool portable = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, -0.05f);
            var item = go.AddComponent<ItemInstance>();
            item.Definition = new ItemDefinition(
                portable ? new[] { ItemCapabilities.Grabbable } : Array.Empty<ItemCapabilities>(),
                portable ? 0.4f : null,
                null
            )
            {
                Id = name,
            };
            return item;
        }

        private static Transform Cube(Transform parent, string name, Vector3 position, Vector3 size, Color color)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = position;
            cube.transform.localScale = size;
            cube.GetComponent<Renderer>().material.color = color;
            return cube.transform;
        }

        private static void Label(Transform parent, string text, float x)
        {
            var label = new GameObject(text);
            label.transform.SetParent(parent, false);
            label.transform.localPosition = new Vector3(x, 0.93f, -0.331f);
            var mesh = label.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.fontSize = 32;
            mesh.characterSize = 0.035f;
            mesh.color = Color.white;
        }
    }
}
