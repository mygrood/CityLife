using ICities;
using CityLife.Diagnostics;

namespace CityLife.Core
{
    public sealed class LoadingExtension : LoadingExtensionBase
    {
        private CollectionSession owner;

        public override void OnLevelLoaded(LoadMode mode)
        {
            base.OnLevelLoaded(mode);
            if (mode != LoadMode.NewGame && mode != LoadMode.LoadGame) return;
            Stop();
            try
            {
                owner = new CollectionSession(mode.ToString());
                owner.Start();
            }
            catch (System.Exception ex)
            {
                Stop();
                UnityEngine.Debug.LogError("[CityLife] " + ex);
            }
        }

        private void Stop()
        {
            if (owner == null) return;
            owner.Close();
            owner = null;
        }

        public override void OnLevelUnloading()
        {
            Stop();
            base.OnLevelUnloading();
        }

        public override void OnReleased()
        {
            Stop();
            base.OnReleased();
        }
    }
}
