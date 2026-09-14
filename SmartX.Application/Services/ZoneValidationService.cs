using SmartX.Application.Interfaces;
using SmartX.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace SmartX.Application.Services
{
    public interface IZoneValidationService
    {
        bool IsZoneChainValid(string zoneId, int depth = 0);
    }

    public class ZoneValidationService(ISensorRepository repository) : IZoneValidationService
    {
        private const int MaxDepth = 25; // ensures no circular chain

        public bool IsZoneChainValid(string zoneId, int depth = 0)
        {
            // chain gone deeper then any facility hierarchy should be 
            if (depth > MaxDepth)
                return false;

            // zone isn't registered at all and the chain breaks here
            SensorNode? zone = repository.GetZone(zoneId);
            if (zone is null)
                return false;

            //  top of the hierarchy (a root facility has no parent) thus  valid
            if (zone.ParentZone is null)
                return true;

            //  climb one level up and validate the parent
            return IsZoneChainValid(zone.ParentZone.ZoneId, depth + 1);

        }
    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//