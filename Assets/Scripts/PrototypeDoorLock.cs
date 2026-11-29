using UnityEngine;

/// <summary>
/// The Space interaction on a locked treasure-room door: with a silver key in the floor's key
/// tally it unlocks the door (using up the key); without one it says what is needed.
/// </summary>
public sealed class PrototypeDoorLock : PrototypeInteractable
{
    private PrototypeDoor door;

    public void Initialize(PrototypeDoor lockedDoor) => door = lockedDoor;

    public override string InteractionPrompt => PrototypeKeys.Count(PrototypeKeyType.Silver) > 0
        ? "Space: Unlock with a silver key"
        : "Locked: needs a silver key";

    public override bool CanInteract(PrototypePlayerMovement player) => player != null && door != null && door.IsLocked && !door.IsHidden;

    public override void Interact(PrototypePlayerMovement player)
    {
        if (door == null || !door.IsLocked) return;
        if (!PrototypeKeys.TryUse(PrototypeKeyType.Silver))
        {
            PrototypeGameUI.ShowNotice("This door is locked. It needs a silver key.");
            return;
        }
        door.Unlock(true);
    }
}
