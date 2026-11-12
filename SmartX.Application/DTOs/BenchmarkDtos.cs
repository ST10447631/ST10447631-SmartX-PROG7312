namespace SmartX.Application.DTOs;

public sealed record BenchmarkReportDto<T>(
    DateTime MeasuredAtUtc,
    string Runtime,
    string OperatingSystem,
    string Architecture,
    int ProcessorCount,
    string BuildConfiguration,
    int Seed,
    int Repetitions,
    int OperationsPerSample,
    string Methodology,
    IReadOnlyList<T> Results);

public sealed record HistoryBenchmarkRowDto(
    int Entries,
    int Matches,
    int TreeHeight,
    int Rotations,
    int AvlNodesVisited,
    int ListEntriesScanned,
    double AvlMedianMicroseconds,
    double ListMedianMicroseconds);

public sealed record PrimBenchmarkRowDto(
    int Vertices,
    int Edges,
    int MstEdges,
    double TotalCost,
    double PrimMedianMicroseconds);
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//