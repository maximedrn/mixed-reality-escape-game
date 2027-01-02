namespace Project.Monster
{
    using UnityEngine;

    /// <summary>Fixture dimensions in metres and small fixed art budgets.</summary>
    internal static class HidingGeometry
    {
        internal const string ResourceFolder = "Hiding/";
        internal const string Curtain = "Curtain";
        internal const string Barrel = "Barrel";

        internal const float CurtainWidth = 1.34f;
        internal const float CurtainHeight = 2.04f;
        internal const float CurtainHem = .07f;
        internal const float CurtainTravel = 1.12f;
        internal const float CurtainHideDepth = .86f;
        internal const float FoldDepth = .034f;
        internal const float FoldCount = 5f;
        internal const float CurtainGripHeight = 1.35f;
        internal const float CurtainGripX = .48f;
        internal const float CurtainApproachX = .17f;
        internal const float CurtainStandOff = .46f;
        internal const float CurtainInspectionTolerance = .12f;
        internal const float RailRadius = .025f;
        internal const float RailOverhang = .16f;

        internal const float BarrelRadius = .49f;
        internal const float BarrelRim = 1.14f;
        internal const float BarrelWall = .052f;
        internal const float BarrelLidThickness = .052f;
        internal const float BarrelLidLift = .34f;
        internal const float BarrelLidAngle = 107f;
        internal const float BarrelBandWidth = .064f;
        internal const float BarrelFoot = .035f;
        internal const int BarrelStaves = 24;
        internal const int BarrelColliders = 10;
        internal const float StaveGapFraction = .026f;
        internal const float BottomRadiusFactor = .85f;
        internal const float RimRadiusFactor = .94f;

        internal const float InspectionStandOff = .83f;
        internal const float HeadRadius = .105f;
        internal const float PalmRadius = .078f;
        internal const float ArmRadius = .055f;
        internal const float ForearmLength = .28f;
        internal const float ElbowDrop = .095f;
        internal const float EntranceAllowance = .28f;
        internal const float Small = .0001f;

        internal static Transform Node(
            Transform parent,
            string name,
            Vector3 point
        )
        {
            Transform node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.localPosition = point;
            return node;
        }

        internal static Transform Primitive(
            Transform parent,
            PrimitiveType type,
            Material material,
            Vector3 position,
            Vector3 scale,
            Quaternion rotation
        )
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            shape.transform.SetParent(parent, false);
            shape.transform.SetLocalPositionAndRotation(position, rotation);
            shape.transform.localScale = scale;
            shape.GetComponent<Renderer>().sharedMaterial = material;
            Collider collider = shape.GetComponent<Collider>();
            collider.enabled = false;
            Object.Destroy(collider);
            return shape.transform;
        }
    }
}
