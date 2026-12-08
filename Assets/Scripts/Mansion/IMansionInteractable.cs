namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Unified interaction contract for all Chapter 7 (MansionMap) interactive props:
    /// doors, key pickups, lore documents, power breakers, hiding spots, and future puzzles.
    /// </summary>
    public interface IMansionInteractable
    {
        string GetInteractPrompt(MansionTestPlayer player);
        void Interact(MansionTestPlayer player);
    }
}
