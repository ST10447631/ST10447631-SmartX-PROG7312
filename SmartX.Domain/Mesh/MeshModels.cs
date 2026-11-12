namespace SmartX.Domain.Mesh;

// One vertex: a sensor or the gateway, placed on the site plan in metres.
public sealed record MeshNode(string Id, string Subnet, double X, double Y);

// One wireless link, listed once (used for drawing the plan).
public sealed record MeshLink(string From, string To, double DistanceMetres, double Cost);

// One direction of a link as stored in the adjacency list.
public readonly record struct MeshEdge(string To, double Cost);
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//