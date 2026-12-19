using ICities;
using CityLife.Diagnostics;

namespace CityLife.Core
{
    public sealed class SimulationExtension : ThreadingExtensionBase
    {
        public override void OnAfterSimulationFrame()
        {
            var session = CollectionSession.Current;
            if (session != null) session.Frame();
            var overview = CityLife.UI.Overview.Active;
            if (overview != null) overview.Capture(false);
        }

        public override void OnUpdate(float realTimeDelta, float simulationTimeDelta)
        {
            var session = CollectionSession.Current;
            if (session != null) session.Poll();
            var overview = CityLife.UI.Overview.Active;
            if (overview != null) overview.Events.Dispatch();
            CityLife.UI.CityPanel.UpdateNotifications();
        }
    }
}
