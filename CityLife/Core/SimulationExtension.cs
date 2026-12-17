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
        }

        public override void OnUpdate(float realTimeDelta, float simulationTimeDelta)
        {
            var session = CollectionSession.Current;
            if (session != null) session.Poll();
        }
    }
}
