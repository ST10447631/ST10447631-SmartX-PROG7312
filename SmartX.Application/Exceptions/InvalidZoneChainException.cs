using System;
using System.Collections.Generic;
using System.Text;

namespace SmartX.Application.Exceptions
{
    public class InvalidZoneChainException(string zoneId)
    : Exception($"Zone chain could not be resolved for zone '{zoneId}'. " +
                 "Every parent zone in the hierarchy must already be registered.");
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//