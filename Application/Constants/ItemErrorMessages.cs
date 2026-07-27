namespace BackBase.Application.Constants;

public static class ItemErrorMessages
{
    public const string InvalidRarity = "Invalid item rarity";
    public const string InvalidSlot = "Invalid item slot";
    public const string ItemIdRequired = "Item ID is required";
    public const string ItemNotFound = "Item not found";
    public const string ItemAccessForbidden = "You do not have access to this item";
    public const string InventoryFull = "Inventory is full";
    public const string CannotDeleteEquippedItem = "Cannot delete an equipped item.";
    public const string CannotEquipForeignClassItem = "This item cannot be equipped by your character class.";
    public const string SlotAlreadyOccupied = "Another item is already equipped in this slot.";
    public const string ItemNotEquipped = "Item is not currently equipped.";
}
