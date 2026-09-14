using System;
using System.Collections.Generic;
using System.Text;

namespace SmartX.Application.DTOs
{
    public record AlarmFloodStatusDto(
    int AlertsInWindow,
    int CriticalCount,
    double CriticalPercentage,
    bool IsFlooding,
    bool CriticalCapExceeded);
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//