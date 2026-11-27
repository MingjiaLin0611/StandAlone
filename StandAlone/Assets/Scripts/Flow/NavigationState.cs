namespace Nightfall
{
    public sealed class NavigationState
    {
        public bool IsLoading { get; private set; }

        public bool TryBegin(string scene)
        {
            if (IsLoading || SceneCatalog.Find(scene) == null) return false;
            IsLoading = true;
            return true;
        }

        public void Complete() => IsLoading = false;
    }
}
