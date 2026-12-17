using System;
using ColossalFramework;
using Resource = ImmaterialResourceManager.Resource;

namespace CityLife.Diagnostics
{
    internal static class ResourceCollector
    {
        private static readonly Resource[] Kinds = (Resource[])Enum.GetValues(typeof(Resource));
        internal static void Resources(CsvBatch b)
        {
            var manager = Singleton<ImmaterialResourceManager>.instance;
            foreach (Resource kind in Kinds)
            {
                if (kind == Resource.None) continue;
                int global, total;
                manager.CheckGlobalResource(kind, out global);
                manager.CheckTotalResource(kind, out total);
                b.Row("resources", "resource,global_raw,total_raw", kind, global, total);
            }
        }

        internal static void Location(CsvBatch b, int id, UnityEngine.Vector3 pos)
        {
            // Меряем в точке подписи района. Это не среднее по району.
            if (id == 0) return;
            var manager = Singleton<ImmaterialResourceManager>.instance;
            foreach (Resource kind in Kinds)
            {
                if (kind == Resource.None) continue;
                int local;
                manager.CheckLocalResource(kind, pos, out local);
                b.Row("local", "district_id,label_x,label_z,resource,value_raw", id, pos.x, pos.z, kind, local);
            }
        }

    }
}
