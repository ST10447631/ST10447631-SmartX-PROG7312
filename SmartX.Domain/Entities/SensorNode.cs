using SmartX.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;


namespace SmartX.Domain.Entities;

public class SensorNode
{
    public required string DeviceMac { get; init; }
    public required string ZoneId { get; init; }
    public SensorCategory Category { get; init; }
    public SensorNode? ParentZone { get; init; }
    public List<string> AttachedFileNames { get; init; } = [];
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//