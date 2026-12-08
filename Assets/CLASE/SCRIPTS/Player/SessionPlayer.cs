using Fusion;
using UnityEngine;

public class SessionPlayer : NetworkBehaviour
{
    [Networked] public int PlayerNumber { get; set; }
    [Networked] public int Kills { get; set; }
    [Networked] public int MatchEndedFlag { get; set; }
    [Networked] public int Team { get; set; }
    [Networked] public int RematchReady { get; set; }

    public bool IsLocalPlayer => HasInputAuthority;
    public bool IsMatchEnded => MatchEndedFlag == 1;

    public override void Spawned()
    {
        if (HasStateAuthority)
        {
            PlayerNumber = 0;
            Kills = 0;
            MatchEndedFlag = 0;
            Team = 0;
            RematchReady = 0;
        }

        if (HasStateAuthority && MatchController.Instance != null)
        {
            int assigned = MatchController.Instance.AssignNextPlayerNumber(Runner);
            PlayerNumber = assigned;
            Team = getTeamForPlayer(assigned);
        }

        if (HasInputAuthority)
        {
            HUDController.Instance?.RegisterSessionPlayer(this);
            HUDController.Instance?.ActivateForGame();
        }
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        if (HasInputAuthority)
        {
            HUDController.Instance?.UnregisterSessionPlayer(this);
        }
    }

    public void ServerAddKill()
    {
        if (!HasStateAuthority) return;
        Kills++;
    }

    private int getTeamForPlayer(int playerNumber)
    {
        if (playerNumber % 2 == 1)
        {
            return 1;
        }
        return 2;
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    public void RPC_RequestRematch()
    {
        if (MatchEndedFlag == 0) return;
        RematchReady = 1;
        if (MatchController.Instance != null)
        {
            MatchController.Instance.ServerOnRematchVote();
        }
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.InputAuthority)]
    public void RPC_LeaveAfterRematch()
    {
        PhotonManager.Instance.leaveSession("Tiempo de revancha terminado, regresaste al menú");
    }

    public void ServerResetForRematch()
    {
        if (!HasStateAuthority) return;
        Kills = 0;
        MatchEndedFlag = 0;
        RematchReady = 0;
        PlayerHealth playerHealth = GetComponent<PlayerHealth>();
        if (playerHealth != null)
        {
            playerHealth.ServerResetForRematch();
        }
    }

    public void ServerSetMatchEnded()
    {
        if (!HasStateAuthority) return;
        MatchEndedFlag = 1;
    }
}
