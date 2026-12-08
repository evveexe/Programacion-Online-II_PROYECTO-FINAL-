using System.Collections.Generic;
using Fusion;
using UnityEngine;

public class MatchController : NetworkBehaviour
{
    public const int KillsToWin = 5;
    public const int TeamCount = 2;
    public const string FormatOneKillAway = "FALTA 1 ASESINATO PARA QUE EL EQUIPO {0} GANE";
    public const string FormatKill = "Jugador {0} mató a Jugador {1}";
    public const string FormatVictory = "VICTORIA";
    public const string FormatDefeat = "DERROTA";

    public static MatchController Instance { get; private set; }

    [Networked] public int MatchActive { get; set; }
    [Networked] public int WinnerTeam { get; set; }

    public const float RematchSeconds = 10f;
    public const float RematchStartingSeconds = 2f;

    [Networked] public TickTimer RematchTimer { get; set; }
    [Networked] public TickTimer RematchStartingTimer { get; set; }

    public override void Spawned()
    {
        Instance = this;
        if (HasStateAuthority)
        {
            MatchActive = 0;
            WinnerTeam = 0;
        }
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        if (Instance == this) Instance = null;
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority) return;

        if (RematchTimer.Expired(Runner))
        {
            RematchTimer = TickTimer.None;
            if (getRematchReadyCount() >= 2)
            {
                removePlayersNotReady();
                beginRematchStart();
            }
            else
            {
                cancelRematch();
            }
        }

        if (RematchStartingTimer.Expired(Runner))
        {
            RematchStartingTimer = TickTimer.None;
            restartMatch();
        }
    }

    public void ServerOnRematchVote()
    {
        if (!HasStateAuthority) return;
        if (WinnerTeam == 0) return;
        if (RematchStartingTimer.IsRunning) return;

        if (RematchTimer.IsRunning == false)
        {
            RematchTimer = TickTimer.CreateFromSeconds(Runner, RematchSeconds);
        }

        int readyCount = getRematchReadyCount();
        if (readyCount >= 2 && readyCount == getPlayerCount())
        {
            beginRematchStart();
        }
    }

    private void beginRematchStart()
    {
        RematchTimer = TickTimer.None;
        RematchStartingTimer = TickTimer.CreateFromSeconds(Runner, RematchStartingSeconds);
    }

    private void removePlayersNotReady()
    {
        SessionPlayer[] sessionPlayers = FindObjectsByType<SessionPlayer>(FindObjectsSortMode.None);
        for (int i = 0; i < sessionPlayers.Length; i++)
        {
            if (sessionPlayers[i].RematchReady == 0)
            {
                sessionPlayers[i].RPC_LeaveAfterRematch();
            }
        }
    }

    private void cancelRematch()
    {
        SessionPlayer[] sessionPlayers = FindObjectsByType<SessionPlayer>(FindObjectsSortMode.None);
        for (int i = 0; i < sessionPlayers.Length; i++)
        {
            sessionPlayers[i].RematchReady = 0;
        }
        RPC_BroadcastKillFeed("Insuficientes jugadores");
    }

    private void restartMatch()
    {
        WinnerTeam = 0;
        MatchActive = 0;
        SessionPlayer[] sessionPlayers = FindObjectsByType<SessionPlayer>(FindObjectsSortMode.None);
        for (int i = 0; i < sessionPlayers.Length; i++)
        {
            sessionPlayers[i].ServerResetForRematch();
        }
        if (sessionPlayers.Length >= 2)
        {
            ServerStartMatch();
        }
    }

    public int getRematchReadyCount()
    {
        int readyCount = 0;
        SessionPlayer[] sessionPlayers = FindObjectsByType<SessionPlayer>(FindObjectsSortMode.None);
        for (int i = 0; i < sessionPlayers.Length; i++)
        {
            if (sessionPlayers[i].RematchReady == 1)
            {
                readyCount = readyCount + 1;
            }
        }
        return readyCount;
    }

    public int getPlayerCount()
    {
        SessionPlayer[] sessionPlayers = FindObjectsByType<SessionPlayer>(FindObjectsSortMode.None);
        return sessionPlayers.Length;
    }

    public int getRematchSecondsLeft()
    {
        float? remaining = RematchTimer.RemainingTime(Runner);
        if (remaining.HasValue == false)
        {
            return 0;
        }
        return Mathf.CeilToInt(remaining.Value);
    }

    public int AssignNextPlayerNumber(NetworkRunner runner)
    {
        if (!HasStateAuthority) return 0;
        var sessionPlayers = FindObjectsByType<SessionPlayer>(FindObjectsSortMode.None);
        int max = 0;
        foreach (var sp in sessionPlayers)
        {
            if (sp == null) continue;
            if (sp.PlayerNumber > max) max = sp.PlayerNumber;
        }
        return max + 1;
    }

    public void ServerReportKill(int killerPlayerNumber, int victimPlayerNumber)
    {
        if (!HasStateAuthority) return;

        string killMessage = string.Format(FormatKill, killerPlayerNumber, victimPlayerNumber);
        RPC_BroadcastKillFeed(killMessage);

        int killerTeam = getTeamOfPlayer(killerPlayerNumber);
        int teamKills = getKillsForTeam(killerTeam);

        if (KillsToWin - teamKills == 1)
        {
            RPC_BroadcastKillFeed(string.Format(FormatOneKillAway, killerTeam));
        }

        if (teamKills >= KillsToWin)
        {
            WinnerTeam = killerTeam;
            MatchActive = 0;
            SessionPlayer[] sessionPlayers = FindObjectsByType<SessionPlayer>(FindObjectsSortMode.None);
            for (int i = 0; i < sessionPlayers.Length; i++)
            {
                sessionPlayers[i].ServerSetMatchEnded();
            }
        }
    }

    private int getTeamOfPlayer(int playerNumber)
    {
        SessionPlayer[] sessionPlayers = FindObjectsByType<SessionPlayer>(FindObjectsSortMode.None);
        for (int i = 0; i < sessionPlayers.Length; i++)
        {
            if (sessionPlayers[i].PlayerNumber == playerNumber)
            {
                return sessionPlayers[i].Team;
            }
        }
        return 0;
    }

    public int getKillsForTeam(int team)
    {
        int kills = 0;
        SessionPlayer[] sessionPlayers = FindObjectsByType<SessionPlayer>(FindObjectsSortMode.None);
        for (int i = 0; i < sessionPlayers.Length; i++)
        {
            if (sessionPlayers[i].Team == team)
            {
                kills = kills + sessionPlayers[i].Kills;
            }
        }
        return kills;
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_BroadcastKillFeed(string message)
    {
        HUDController.Instance?.AddKillFeedEntry(message);
    }

    public void ServerStartMatch()
    {
        if (!HasStateAuthority) return;
        if (MatchActive == 1) return;
        if (WinnerTeam != 0) return;
        MatchActive = 1;
        RPC_BroadcastKillFeed("¡Comienza la partida!");
    }

    public void ServerForceMatchEnd(int winnerTeam)
    {
        if (!HasStateAuthority) return;
        if (WinnerTeam != 0) return;
        WinnerTeam = winnerTeam;
        MatchActive = 0;
        foreach (var sp in FindObjectsByType<SessionPlayer>(FindObjectsSortMode.None))
        {
            if (sp != null) sp.ServerSetMatchEnded();
        }
        RPC_BroadcastKillFeed("GANADOR: Equipo " + winnerTeam);
    }
}
