using SmartX.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace SmartX.Application.DTOs
{
public record SensorRegistrationDto(
    string DeviceMac,
    string ZoneId,
    string? ParentZoneId,
    SensorCategory Category);
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//
