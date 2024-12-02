namespace WebApi.Controllers.V1.Resources.System;

public sealed record SwarmInfoView(
    string NodeID,
    string NodeAddr,
    string LocalNodeState,
    bool ControlAvailable,
    string Error,
    long Nodes,
    long Managers,
    IList<SwarmPeerView> RemoteManagers
    );
