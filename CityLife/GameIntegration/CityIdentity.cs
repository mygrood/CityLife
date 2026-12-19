using CityLife.Diagnostics;
using System.Globalization;

namespace CityLife.GameIntegration
{
    internal static class CityIdentity
    {
        internal static SessionDirectory Read(SimulationManager sim, string mode)
        {
            var meta = sim.m_metaData;
            return new SessionDirectory {
                City = meta.m_CityName, Instance = meta.m_gameInstanceIdentifier, Map = meta.m_MapName,
                Mode = mode, GameBuild = typeof(SimulationManager).Assembly.ManifestModule.ModuleVersionId.ToString(),
                GameStart = meta.m_startingDateTime.ToString("s", CultureInfo.InvariantCulture),
                LoadedAt = sim.m_currentGameTime.ToString("s", CultureInfo.InvariantCulture)
            };
        }
    }
}
