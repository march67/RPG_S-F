namespace BackBase.Application.Constants;

public static class CombatErrorMessages
{
    public const string EnemyIdRequired = "Enemy ID is required";
    public const string CharacterNotFound = "You do not have a character. Create one before fighting.";
    public const string EnemyNotFound = "Enemy not found";
    public const string OpponentCharacterIdRequired = "Opponent character ID is required";
    public const string OpponentCharacterNotFound = "Opponent character not found";
    public const string CannotFightYourself = "You cannot fight your own character";
    public const string AttackerEnemyIdRequired = "Attacker enemy ID is required";
    public const string DefenderEnemyIdRequired = "Defender enemy ID is required";
    public const string AttackerEnemyNotFound = "Attacker enemy not found";
    public const string DefenderEnemyNotFound = "Defender enemy not found";
    public const string CannotSimulateSameEnemy = "Attacker and defender must be different enemies";
}
