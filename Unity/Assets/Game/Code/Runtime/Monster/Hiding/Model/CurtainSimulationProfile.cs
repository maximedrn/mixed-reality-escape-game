namespace Project.Monster
{
    /// <summary>Cloth resolution and tolerances in metres.</summary>
    internal static class CurtainSimulationProfile
    {
        internal const int Columns = 19;
        internal const int Rows = 19;
        internal const int RingStride = 3;
        internal const int VertexCount = Columns * Rows;
        internal const int RimCount = 2 * (Columns + Rows - 2);
        internal const int ShellVertexCount = 2 * (VertexCount + RimCount);
        internal const int RingCount = (Columns - 1) / RingStride + 1;
        internal const int Iterations = 10;
        internal const int StretchPasses = 6;
        internal const int StructuralCount =
            (Columns - 1) * Rows + (Rows - 1) * Columns;
        internal const int MaxContacts = 15;
        internal const float RingSpacing = .036f;
        internal const float RingDrop = .043f;
        internal const float ClothDrag = .92f;
        internal const float MaxParticleSpeed = 4f;
        internal const float RailDrag = .68f;
        internal const float RailStaticFriction = .00045f;
        internal const float StretchCompliance = .00000002f;
        internal const float ShearCompliance = .0000004f;
        internal const float BendCompliance = .0015f;
        internal const float GrabCompliance = .00023f;
        internal const float MaxGrabTravel = .018f;
        internal const float MaxGrabSpeed = 2.8f;
        internal const float RestingContactDepth = .12f;
        internal const float MaxThreadStretch = 1.03f;
        internal const float MaxTetherStretch = 1.02f;
        internal const float HalfFabricDepth = .008f;
        internal const float HalfHemDepth = .014f;
        internal const float HemUvInset = .035f;
        internal const float SettlingRate = 3.2f;
        internal const float SettledDistanceSquared = .00000025f;
        internal const float GrabRadius = .13f;
        internal const float ContactSkin = .012f;
        internal const float FingerRadius = .023f;
        internal const float FloorClearance = .018f;
        internal const float FoldBias = .007f;
        internal const float Epsilon = .000001f;

        internal static int RimParticle(int rim)
        {
            if (rim < Columns)
            {
                return rim;
            }

            rim -= Columns;
            if (rim < Rows - 1)
            {
                return (rim + 2) * Columns - 1;
            }

            rim -= Rows - 1;
            return rim < Columns - 1
                ? VertexCount - 2 - rim
                : (Rows + Columns - 3 - rim) * Columns;
        }
    }
}
