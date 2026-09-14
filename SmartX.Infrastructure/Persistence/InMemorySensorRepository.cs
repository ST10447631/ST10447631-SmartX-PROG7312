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

        public void Register(SensorNode node) => _nodes[node.DeviceMac] = node;

        public SensorNode? GetByMac(string deviceMac) =>
            _nodes.TryGetValue(deviceMac, out var node) ? node : null;


        public SensorNode? GetZone(string zoneId) =>
            _nodes.Values.FirstOrDefault(n => n.ZoneId == zoneId);

        public bool ZoneExists(string zoneId) => GetZone(zoneId) is not null;

        public IReadOnlyCollection<SensorNode> GetAll() => _nodes.Values.ToList();
    }
}
