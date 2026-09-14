using SmartX.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace SmartX.Application.DTOs
{
public record SensorResponseDto(
    string DeviceMac,
    string ZoneId,
    SensorCategory Category,
    bool ZoneChainValid,
    IReadOnlyList<string> AttachedFiles);
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//