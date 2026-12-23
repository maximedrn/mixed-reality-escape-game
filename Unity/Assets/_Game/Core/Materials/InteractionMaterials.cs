using UnityEngine;

namespace RoomGeneration.Materials
{
    internal static class InteractionMaterials
    {
        private static Material _glow;

        public static Material Glow
        {
            get
            {
                if (!_glow)
                {
                    _glow = new Material(Resources.Load<Shader>("InteractionGlow"))
                    {
                        name = "InteractionGlow",
                        enableInstancing = true,
                        hideFlags = HideFlags.DontSave,
                    };
                    Application.quitting += Release;
                }

                return _glow;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Release()
        {
            Application.quitting -= Release;
            if (_glow)
            {
                Object.Destroy(_glow);
                _glow = null;
            }
        }
    }
}
