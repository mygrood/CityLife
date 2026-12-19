using System;
using ColossalFramework;

namespace CityLife.Diagnostics
{
    internal sealed class DistrictCollector
    {
        private readonly bool[] present = new bool[128];
        private readonly object[][] previous = new object[128][];
        private bool? populated, homes, jobs;

        internal bool Due(int id)
        {
            return id == 0 || present[id] || (Singleton<DistrictManager>.instance.m_districts.m_buffer[id].m_flags & District.Flags.Created) != 0;
        }

        internal void Capture(CsvBatch b, int id, bool weekly, bool settingsOnly)
        {
            District d = Singleton<DistrictManager>.instance.m_districts.m_buffer[id];
            // Нулевой район — весь город.
            bool active = id == 0 || (d.m_flags & District.Flags.Created) != 0;
            if (present[id] != active)
            {
                present[id] = active;
                previous[id] = null;
                if (id != 0 && b.Type != "Initial") b.Event(active ? "district.created" : "district.deleted", id.ToString());
            }
            if (!active) return;
            b.Changed(previous, id, "policies", "district_id,service,taxation,planning,specialization,special,events",
                id, d.m_servicePolicies, d.m_taxationPolicies, d.m_cityPlanningPolicies,
                d.m_specializationPolicies, d.m_specialPolicies, d.m_eventPolicies);
            if (settingsOnly) return;
            b.Row("policy_effects", "district_id,service,taxation,planning,specialization,special,events",
                id, d.m_servicePoliciesEffect, d.m_taxationPoliciesEffect, d.m_cityPlanningPoliciesEffect,
                d.m_specializationPoliciesEffect, d.m_specialPoliciesEffect, d.m_eventPoliciesEffect);

            b.Row("population", "district_id,population", id, d.m_populationData.m_finalCount);
            if (id == 0)
            {
                First(b, ref populated, d.m_populationData.m_finalCount > 0, "first.residents");
                First(b, ref homes, d.m_residentialData.m_finalBuildingCount > 0, "first.home");
                First(b, ref jobs, d.GetWorkplaceCount() > 0, "first.jobs");
            }
            Details(b, id, ref d);
            if (weekly) Weekly(b, id, ref d);
            ResourceCollector.Location(b, id, d.m_nameLocation);
        }

        private static void First(CsvBatch b, ref bool? seen, bool exists, string name)
        {
            if (exists && seen == false) b.Event(name, "observed_change");
            seen = exists || seen == true;
        }

        private static void Details(CsvBatch b, int id, ref District d)
        {
            b.Row("employment", "district_id,workers,workplaces,unemployment_pct,weekly_population_delta",
                id, d.GetWorkerCount(), d.GetWorkplaceCount(), d.GetUnemployment(), d.m_populationData.GetWeeklyDelta());
            b.Row("demographics", "district_id,child,teen,young,adult,senior,childSick,seniorSick,elementaryEligible,highschoolEligible,universityEligible,student1,student2,student3,libraryVisitor", id,
                d.m_childData.m_finalCount, d.m_teenData.m_finalCount, d.m_youngData.m_finalCount,
                d.m_adultData.m_finalCount, d.m_seniorData.m_finalCount,
                d.m_childSickData.m_finalCount, d.m_seniorSickData.m_finalCount,
                d.m_elementaryEligibleData.m_finalCount, d.m_highschoolEligibleData.m_finalCount,
                d.m_universityEligibleData.m_finalCount, d.m_student1Data.m_finalCount, d.m_student2Data.m_finalCount,
                d.m_student3Data.m_finalCount, d.m_libraryVisitorData.m_finalCount);
            b.Row("services", "district_id,ElectricityCapacity,ElectricityConsumption,HeatingCapacity,HeatingConsumption,WaterCapacity,WaterConsumption,SewageCapacity,SewageAccumulation,WaterStorageAmount,WaterStorageCapacity,GarbageAmount,GarbageCapacity,GarbageAccumulation,GarbagePiles,IncinerationCapacity,HealCapacity,HospitalCount,CremateCapacity,DeadCapacity,CriminalAmount,CriminalCapacity,Education1Capacity,Education2Capacity,Education3Capacity,Education1Need,Education2Need,Education3Need,LibraryCapacity,ShelterCitizenCapacity,ShelterCitizenNumber", id,
                d.GetElectricityCapacity(), d.GetElectricityConsumption(), d.GetHeatingCapacity(),
                d.GetHeatingConsumption(), d.GetWaterCapacity(), d.GetWaterConsumption(),
                d.GetSewageCapacity(), d.GetSewageAccumulation(), d.GetWaterStorageAmount(),
                d.GetWaterStorageCapacity(), d.GetGarbageAmount(), d.GetGarbageCapacity(),
                d.GetGarbageAccumulation(), d.GetGarbagePiles(), d.GetIncinerationCapacity(),
                d.GetHealCapacity(), d.GetHospitalCount(), d.GetCremateCapacity(),
                d.GetDeadCapacity(), d.GetCriminalAmount(), d.GetCriminalCapacity(),
                d.GetEducation1Capacity(), d.GetEducation2Capacity(), d.GetEducation3Capacity(),
                d.GetEducation1Need(), d.GetEducation2Need(), d.GetEducation3Need(),
                d.GetLibraryCapacity(), d.GetShelterCitizenCapacity(), d.GetShelterCitizenNumber());
            b.Row("quality", "district_id,SickCount,DeadCount,LandValue,GroundPollution,WaterPollution,happiness,crime_rate,residential_health", id,
                d.GetSickCount(), d.GetDeadCount(),
                d.GetLandValue(), d.GetGroundPollution(), d.GetWaterPollution(),
                d.m_finalHappiness, d.m_finalCrimeRate, d.m_residentialData.m_finalHealth);
            b.Row("trade", "district_id,ImportAmount,ExportAmount,IncomeAccumulation,GenericIndustryArea,FarmingIndustryArea,ForestryIndustryArea,OilIndustryArea,OreIndustryArea", id,
                d.GetImportAmount(), d.GetExportAmount(), d.GetIncomeAccumulation(),
                d.GetGenericIndustryArea(), d.GetFarmingIndustryArea(), d.GetForestryIndustryArea(),
                d.GetOilIndustryArea(), d.GetOreIndustryArea());
            b.Row("production", "district_id,renewable,polluting,industry,farming,forestry,oil,ore",
                id, d.m_productionData.m_finalRenewableElectricity, d.m_productionData.m_finalPollutingElectricity,
                d.GetGenericIndustryProductivity(), d.GetFarmingIndustryProductivity(), d.GetForestryIndustryProductivity(),
                d.GetOilIndustryProductivity(), d.GetOreIndustryProductivity());
            Education(b, id, 0, d.m_educated0Data);
            Education(b, id, 1, d.m_educated1Data);
            Education(b, id, 2, d.m_educated2Data);
            Education(b, id, 3, d.m_educated3Data);
            Culture(b, id, "hippie", d.m_hippieData);
            Culture(b, id, "hipster", d.m_hipsterData);
            Culture(b, id, "redneck", d.m_redneckData);
            Culture(b, id, "gangsta", d.m_gangstaData);
            Buildings(b, id, "residential", d.m_residentialData);
            Buildings(b, id, "commercial", d.m_commercialData);
            Buildings(b, id, "office", d.m_officeData);
            Buildings(b, id, "industrial", d.m_industrialData);
            Buildings(b, id, "player", d.m_playerData);
            Buildings(b, id, "visitor", d.m_visitorData);
        }

        private static void Weekly(CsvBatch b, int id, ref District d)
        {
            b.Row("vital_stats", "district_id,birth,death,dead_seniors,average_lifespan", id,
                d.m_birthData.m_finalCount, d.m_deathData.m_finalCount, d.m_deadSeniorsData.m_finalCount, d.GetAverageLifespan());
            Goods(b, id, "import", d.m_importData);
            Goods(b, id, "export", d.m_exportData);
            b.Row("tourism", "district_id,tourists1,tourists2,tourists3,visits1,visits2,visits3,hotel_visitors,hotel_profit,hotel_popularity",
                id, d.m_tourist1Data.m_finalCount, d.m_tourist2Data.m_finalCount, d.m_tourist3Data.m_finalCount,
                d.m_tourist1Data.m_finalVisits, d.m_tourist2Data.m_finalVisits, d.m_tourist3Data.m_finalVisits,
                d.m_hotelData.m_finalHotelVisitors, d.m_hotelData.m_finalHotelProfit, d.m_hotelData.m_finalAveragePopularity);
        }

        private static void Education(CsvBatch b, int id, int level, DistrictEducationData v)
        {
            b.Row("education", "district_id,level,count,unemployed,eligible_workers,homeless", id, level,
                v.m_finalCount, v.m_finalUnemployed, v.m_finalEligibleWorkers, v.m_finalHomeless);
        }

        private static void Culture(CsvBatch b, int id, string group, DistrictSubCultureData v)
        {
            b.Row("subcultures", "district_id,group,count,happiness", id, group, v.m_finalCount, v.m_finalHappiness);
        }

        private static void Buildings(CsvBatch b, int id, string sector, DistrictPrivateData v)
        {
            b.Row("buildings", "district_id,sector,buildings,area,home_or_work,alive,empty,abandoned,burned,collapsed,health,happiness,crime,level",
                id, sector, v.m_finalBuildingCount, v.m_finalBuildingArea, v.m_finalHomeOrWorkCount, v.m_finalAliveCount,
                v.m_finalEmptyCount, v.m_finalAbandonedCount, v.m_finalBurnedCount, v.m_finalCollapsedCount,
                v.m_finalHealth, v.m_finalHappiness, v.m_finalCrimeRate, v.m_finalLevel);
        }

        private static void Goods(CsvBatch b, int id, string direction, DistrictResourceData v)
        {
            b.Row("goods", "district_id,direction,ore,oil,forestry,agricultural,goods,mail,fish",
                id, direction, v.m_finalOre, v.m_finalOil, v.m_finalForestry, v.m_finalAgricultural,
                v.m_finalGoods, v.m_finalMail, v.m_finalFish);
        }
    }
}
