using System;
using ColossalFramework;

namespace CityLife.Diagnostics
{
    internal sealed class EconomyCollector
    {
        private readonly object[][] taxes = new object[6][];
        private readonly object[][] budgets = new object[256][];
        private long? balance;
        private uint observed;
        private static readonly ItemClass.Service[] Services = (ItemClass.Service[])Enum.GetValues(typeof(ItemClass.Service));

        internal static void Demand(CsvBatch b)
        {
            var z = Singleton<ZoneManager>.instance;
            b.Row("demand", "residential,commercial,workplace,actual_residential,actual_commercial,actual_workplace",
                z.m_residentialDemand, z.m_commercialDemand,
                z.m_workplaceDemand, z.m_actualResidentialDemand, z.m_actualCommercialDemand, z.m_actualWorkplaceDemand);
        }

        internal void Capture(CsvBatch b, bool settingsOnly)
        {
            var e = Singleton<EconomyManager>.instance;
            long cash = e.LastCashAmount;
            if (balance.HasValue && cash != balance.Value)
                b.Row("balance_changes", "previous_frame,cash_raw,change_raw", observed, cash, cash - balance.Value);
            balance = cash;
            observed = b.Frame;
            if (!settingsOnly) b.Row("economy", "cash_raw,delta_raw", cash, e.LastCashDelta);
            foreach (var service in Services)
            {
                if (service == ItemClass.Service.None) continue;
                b.Try("Budget." + service, delegate
                {
                    b.Changed(budgets, (int)service, "budget_settings", "service,budget_day,budget_night",
                        service, e.GetBudget(service, ItemClass.SubService.None, false), e.GetBudget(service, ItemClass.SubService.None, true));
                    if (settingsOnly) return;
                    long income, expenses;
                    e.GetIncomeAndExpenses(service, ItemClass.SubService.None, ItemClass.Level.None, out income, out expenses);
                    b.Row("budget", "service,income_raw,expenses_raw", service, income, expenses);
                });
            }
            Tax(b, 0, e, ItemClass.Service.Residential, ItemClass.SubService.ResidentialLow);
            Tax(b, 1, e, ItemClass.Service.Residential, ItemClass.SubService.ResidentialHigh);
            Tax(b, 2, e, ItemClass.Service.Commercial, ItemClass.SubService.CommercialLow);
            Tax(b, 3, e, ItemClass.Service.Commercial, ItemClass.SubService.CommercialHigh);
            Tax(b, 4, e, ItemClass.Service.Industrial, ItemClass.SubService.IndustrialGeneric);
            Tax(b, 5, e, ItemClass.Service.Office, ItemClass.SubService.OfficeGeneric);
        }

        private void Tax(CsvBatch b, int slot, EconomyManager e, ItemClass.Service service, ItemClass.SubService sub)
        {
            b.Changed(taxes, slot, "taxes", "service,subservice,level1_rate", service, sub, e.GetTaxRate(service, sub, ItemClass.Level.Level1));
        }

    }
}
