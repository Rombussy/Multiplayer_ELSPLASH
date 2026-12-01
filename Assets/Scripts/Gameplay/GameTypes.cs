public enum GameRole
{
    Rifle = 0,
    Shotgun = 1
}

public enum WavePhase
{
    WaitingForPlayers = 0,
    Countdown = 1,
    Spawning = 2,
    Fighting = 3,
    Intermission = 4,
    Victory = 5,
    GameOver = 6
}

public static class RoleSelection
{
    public static GameRole Host = GameRole.Rifle;
    public static GameRole Client = GameRole.Shotgun;
}
