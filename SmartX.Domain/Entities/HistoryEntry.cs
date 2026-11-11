using SmartX.Domain.Enums;

namespace SmartX.Domain.Entities;

// What the tree stores against each HistoryKey. The MAC and category live once per
// device in the store, so they are not repeated on 151,200 entries.
public readonly record struct HistoryEntry(double Value, AlertSeverity Severity);
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//