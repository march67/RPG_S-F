namespace BackBase.Domain.Constants;

public static class EnemyConstants
{
    public const int MinNameLength = 3;
    public const int MaxNameLength = 16;
    public const int MaxDescriptionLength = 200;

    /// <summary>
    /// Upper bound on the persisted enemy armor percent. Actual class caps (Warrior 50, Ranger 30,
    /// Mage 10) are enforced via <see cref="CharacterClassDefinitions"/> at snapshot time; this is a
    /// generous defensive ceiling at the entity invariant level.
    /// </summary>
    public const int MaxEnemyArmor = 100;
}
