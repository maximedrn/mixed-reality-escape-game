namespace Project.Editor
{
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Interactions;
    using Project.Puzzles;
    using UnityEngine;
    using static Project.Editor.Constants.EscapeSetLayout;
    using static Project.Editor.SalonPuzzleArt;

    /// <content>
    /// The ceiling pulley and its separate weight and key sites.
    /// </content>
    internal sealed partial class EscapeFixtureBuilder
    {
        /// <summary>
        /// Installs the hanging chain and four valid remote variants.
        /// </summary>
        /// <param name="root">The measured ceiling attachment area.</param>
        /// <param name="remote">
        /// The accessible hideouts and hatch locations.
        /// </param>
        /// <returns>The installed puzzle mechanism.</returns>
        internal CounterweightChain BuildCounterweight(
            Transform root,
            Vector3[] remote
        )
        {
            Transform mount = Node(
                nameof(CounterweightChain),
                root,
                ChainOrigin + (Vector3.up * ChainHeight)
            );
            Shape(
                mount,
                PrimitiveType.Cylinder,
                Vector3.zero,
                ChainMount,
                this._palette.Metal
            );
            SpringChainMotion chain = this.BuildSpring(
                mount,
                out Transform hook,
                out PuzzleControl pull
            );
            PuzzlePiece counter = Piece(
                root,
                KeyStart,
                CounterBody,
                WeightMass,
                out Transform art
            );
            Shape(
                art,
                PrimitiveType.Cylinder,
                Vector3.zero,
                CounterBody,
                this._palette.Metal
            );
            Shape(
                art,
                PrimitiveType.Cube,
                Vector3.up * WeightHandleRise,
                CounterHandle,
                this._palette.Edge
            );

            CounterweightChain puzzle =
                root.gameObject.AddComponent<CounterweightChain>();
            Transform[] hideouts = new Transform[
                remote.Length / UnitConstants.DiameterFactor
            ];
            Transform[] drops = new Transform[hideouts.Length];
            PuzzleReveal[] lids = new PuzzleReveal[drops.Length];
            for (int i = 0; i < hideouts.Length; i++)
            {
                hideouts[i] = this.Hideout(root, remote[i]);
                lids[i] = this.RemoteHatch(
                    root,
                    remote[i + hideouts.Length],
                    out drops[i]
                );
            }

            puzzle.BindChain(chain, hook, counter, pull, hideouts);
            puzzle.BindHatches(lids, drops);
            puzzle.BindReward(
                Key(root, KeyStart),
                TextId.Escape_Chain,
                TextId.Escape_ChainHelp
            );
            return puzzle;
        }

        /// <summary>
        /// Authors a lightweight chain with a solid lower segment.
        /// </summary>
        /// <param name="mount">The anchored top of the pulley.</param>
        /// <param name="hook">
        /// The physical end where the weight attaches.
        /// </param>
        /// <param name="pull">The normal hand grip on the hook.</param>
        /// <returns>The mass-spring chain motion.</returns>
        private SpringChainMotion BuildSpring(
            Transform mount,
            out Transform hook,
            out PuzzleControl pull
        )
        {
            float rest =
                ((LinkCount + ChainMovingCount - 1) * ChainPitch)
                + Mathf.Abs(
                    ChainHook.y + (ChainPitch * (ChainMovingCount - 1))
                );
            float payout = GameConfiguration.Float(
                SettingId.Escape_ChainTravel
            );
            int count = Mathf.CeilToInt((rest + payout) / ChainPitch);
            Transform[] links = new Transform[count];
            Mesh mesh = ChainLinkArt.Mesh();
            for (int i = 0; i < count; ++i)
            {
                Transform part = Node(
                    nameof(SpringChainMotion),
                    mount,
                    Vector3.down * (ChainPitch * i)
                );
                part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                part.gameObject.AddComponent<MeshRenderer>().sharedMaterial =
                    DoorWorkshop.Iron();
                links[i] = part;
            }

            hook = Node(nameof(PuzzlePiece), mount, Vector3.down * rest);
            Shape(
                hook,
                PrimitiveType.Cylinder,
                Vector3.zero,
                CounterHandle,
                this._palette.Edge
            );
            CapsuleCollider shape =
                hook.gameObject.AddComponent<CapsuleCollider>();
            shape.radius = CounterHandle.x * UnitConstants.Half;
            shape.height = CounterHandle.y + CounterHandle.x;
            hook.gameObject.AddComponent<Rigidbody>().isKinematic = true;
            hook.gameObject.AddComponent<ObjectGrip>().Bind(shape);
            pull = hook.gameObject.AddComponent<PuzzleControl>();
            pull.Bind(hook, PuzzleMotion.Hold, Vector3.down, ChainPitch);
            pull.SetGripVisual(hook.gameObject);
            SpringChainMotion chain =
                mount.gameObject.AddComponent<SpringChainMotion>();
            chain.Bind(links, hook, rest, ChainPitch);
            return chain;
        }

        /// <summary>
        /// Creates a hiding place that remains reachable near the floor.
        /// </summary>
        /// <param name="root">The station group.</param>
        /// <param name="at">An unobstructed floor position.</param>
        /// <returns>Where the weight will be hidden.</returns>
        private Transform Hideout(Transform root, Vector3 at)
        {
            Transform box = Node(nameof(PuzzlePiece), root, Vector3.zero);
            box.position = at;
            Shape(
                box,
                PrimitiveType.Cube,
                RemoteRaised,
                CatchBox,
                this._palette.Oak
            );
            foreach (float side in Sides)
            {
                Shape(
                    box,
                    PrimitiveType.Cube,
                    new Vector3(
                        side * HideoutSideDistance,
                        HideoutSideRise,
                        HideoutSideBack
                    ),
                    HideoutSide,
                    this._palette.Oak,
                    solid: true
                );
            }

            return Node(nameof(PuzzlePiece), box, Vector3.up * WeightHomeRise);
        }

        /// <summary>
        /// Constructs one of the remote, elevated drop compartments.
        /// </summary>
        /// <param name="root">The station group.</param>
        /// <param name="at">The measured floor point.</param>
        /// <param name="drop">Where gravity picks up the revealed key.</param>
        /// <returns>The hinge to operate when its chain descends.</returns>
        private PuzzleReveal RemoteHatch(
            Transform root,
            Vector3 at,
            out Transform drop
        )
        {
            Transform crate = Node(nameof(PuzzleReveal), root, Vector3.zero);
            crate.position = at;
            Shape(
                crate,
                PrimitiveType.Cube,
                RemoteDrop,
                CatchBox,
                this._palette.Oak
            );
            drop = Node(
                nameof(PuzzlePiece),
                crate,
                RemoteDrop + (Vector3.back * HatchDropDepth)
            );
            return this.Lid(
                crate,
                RemoteDrop,
                CatchBox,
                Vector3.right,
                HatchSwing
            );
        }
    }
}
