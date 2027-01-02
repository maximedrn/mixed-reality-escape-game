namespace Project.Interface
{
    using Project.Monster;
    using TMPro;

    public sealed partial class GrimoireController
    {
        private void StartHiding()
        {
            if (!this._alignment || !this._alignment.ContentTransform)
            {
                return;
            }

            if (this._hiding != null)
            {
                return;
            }

            HidingSpot[] spots = RoomHidingPlacement.Install(
                this._alignment.ContentTransform
            );
            TMP_Text model = this._view.GetComponentInChildren<TMP_Text>(true);
            this._hiding = new RoomHidingSession(
                this._alignment.ContentTransform,
                spots,
                model ? model.font : null
            );
        }
    }
}
