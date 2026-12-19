using ICities;
using CityLife.Diagnostics;
using CityLife.UI;

namespace CityLife.Core
{
    public sealed class LoadingExtension : LoadingExtensionBase
    {
        private CollectionSession owner;
        private GameIntegration.GameEvents gameEvents;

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
            try
            {
                var model = ChronicleStorage.Begin(mode == LoadMode.NewGame);
                CityPanel.Open(model);
                gameEvents = new GameIntegration.GameEvents(model.Events);
            }
            catch (System.Exception ex)
            {
                CityPanel.Close();
                UnityEngine.Debug.LogError("[CityLife UI] " + ex);
            }
        }

        private void Stop()
        {
            if (gameEvents != null) gameEvents.Detach();
            gameEvents = null;
            CityPanel.Close();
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
