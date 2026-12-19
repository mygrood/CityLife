using ColossalFramework;

namespace CityLife.GameIntegration
{
    internal static class BuildingProblems
    {
        // Порядок сетей совпадает с Overview.Networks. Один проход на снимок города.
        internal static int[] Count()
        {
            var totals = new int[3];
            var buildings = Singleton<BuildingManager>.instance.m_buildings.m_buffer;
            const Building.Flags required = Building.Flags.Created | Building.Flags.Completed;
            const Building.Flags excluded = Building.Flags.Deleted | Building.Flags.Abandoned |
                Building.Flags.Collapsed | Building.Flags.Demolishing | Building.Flags.BurnedDown;
            for (int i = 1; i < buildings.Length; i++)
            {
                var flags = buildings[i].m_flags;
                if ((flags & (required | excluded)) != required || buildings[i].m_parentBuilding != 0)
                    continue;

                var problems = buildings[i].m_problems.m_Problems1;
                if ((problems & (Notification.Problem1.Electricity | Notification.Problem1.ElectricityNotConnected)) != 0)
                    totals[0]++;
                if ((problems & (Notification.Problem1.Water | Notification.Problem1.WaterNotConnected)) != 0)
                    totals[1]++;
                if ((problems & Notification.Problem1.Sewage) != 0)
                    totals[2]++;
            }
            return totals;
        }
    }
}
