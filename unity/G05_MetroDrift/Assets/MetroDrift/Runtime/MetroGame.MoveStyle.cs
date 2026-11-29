namespace MetroDrift
{
    public partial class MetroGame
    {
        // Capture cosmetic preference only at an explicit run boundary.
        void SnapshotMoveStyle()
        {
            if(presentation)presentation.SelectedMoveStyleId=Product&&Product.Profile!=null?
                MetroMoveStyleCatalog.Sanitize(Product.Profile.SelectedMoveStyle):MetroMoveStyleCatalog.Automatic;
        }
    }
}
