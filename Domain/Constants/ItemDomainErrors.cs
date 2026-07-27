namespace BackBase.Domain.Constants;

public static class ItemDomainErrors
{
    public const string CharacterIdRequired = "An item must belong to a character.";
    public const string UnknownRarity = "Unknown item rarity.";
    public const string UnknownSlot = "Unknown item slot.";
    public const string ItemNotInInventory = "Item is not in the character inventory.";
    public const string CannotDeleteEquippedItem = "Cannot delete an equipped item.";
    public const string CannotEquipForeignClassItem = "Cannot equip an item that does not match the character class.";
    public const string SlotAlreadyOccupied = "Another item is already equipped in this slot.";
    public const string ItemNotEquipped = "Item is not currently equipped.";
    public const string RarityWeightsMustSumToHundred = "Rarity weights for each rank must sum to 100.";
}
