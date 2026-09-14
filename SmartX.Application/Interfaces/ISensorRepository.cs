using System;
using System.Collections.Generic;
using System.Text;
using SmartX.Domain.Entities;

namespace SmartX.Application.Interfaces;

public interface ISensorRepository
{
    void Register(SensorNode node);
    void RegisterZone(SensorNode zone);
    SensorNode? GetByMac(string deviceMac);
    SensorNode? GetZone(string zoneId);
    IReadOnlyCollection<SensorNode> GetAll();
    bool ZoneExists(string zoneId);

}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//