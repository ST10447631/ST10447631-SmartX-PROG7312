using SmartX.Application.Interfaces;
using SmartX.Domain.Entities;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;

namespace SmartX.Infrastructure.Persistence
{
    public class InMemorySensorRepository : ISensorRepository
    {
        private readonly ConcurrentDictionary<string, SensorNode> _nodes = new();

        private readonly ConcurrentDictionary<string, SensorNode> _zones = new();

        public void Register(SensorNode node) => _nodes[node.DeviceMac] = node;

        public void RegisterZone(SensorNode zone)
        {
            _nodes[zone.DeviceMac] = zone;
            _zones[zone.ZoneId] = zone;
        }

        public SensorNode? GetByMac(string deviceMac) =>
            _nodes.TryGetValue(deviceMac, out var node) ? node : null;

        public SensorNode? GetZone(string zoneId) =>
            _zones.TryGetValue(zoneId, out var zone) ? zone : null;

        public bool ZoneExists(string zoneId) => _zones.ContainsKey(zoneId);

        public IReadOnlyCollection<SensorNode> GetAll() => _nodes.Values.ToList();
    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//