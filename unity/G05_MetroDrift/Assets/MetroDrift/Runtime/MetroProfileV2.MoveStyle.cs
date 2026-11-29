namespace MetroDrift
{
    public sealed partial class MetroProfileV2
    {
        public string SelectedMoveStyle="auto";
        void NormalizeMoveStyle(){SelectedMoveStyle=MetroMoveStyleCatalog.Sanitize(SelectedMoveStyle);}
        public bool SelectMoveStyle(string id)
        {
            if(!MetroMoveStyleCatalog.Valid(id)||SelectedMoveStyle==id)return false;
            SelectedMoveStyle=id;return true;
        }
    }
}
