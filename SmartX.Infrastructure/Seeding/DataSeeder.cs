using SmartX.Application.Interfaces;
using SmartX.Domain.Entities;
using SmartX.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace SmartX.Infrastructure.Seeding
{
    public static class DataSeeder
    {
        public static void Seed(ISensorRepository sensors)
        {
            var facility = new SensorNode { DeviceMac = "FACILITY-A", ZoneId = "Facility A", Category = SensorCategory.Environmental };
            sensors.RegisterZone(facility);

            var zone1 = new SensorNode { DeviceMac = "ZONE-1", ZoneId = "Zone 1", Category = SensorCategory.Environmental, ParentZone = facility };
            sensors.RegisterZone(zone1);

            var subZoneB = new SensorNode { DeviceMac = "SUBZONE-B", ZoneId = "Sub-Zone B", Category = SensorCategory.Environmental, ParentZone = zone1 };
            sensors.RegisterZone(subZoneB);

            var random = new Random(42); // demo data
            for (int i = 1; i <= 15; i++)
            {
                sensors.Register(new SensorNode
                {
                    DeviceMac = $"ESP32-{i:D3}",
                    ZoneId = "Sub-Zone B",
                    Category = (SensorCategory)(i % 3),
                    ParentZone = subZoneB
                });
            }
        }
    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//
