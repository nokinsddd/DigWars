namespace PvpRts.Core.Sim
{
    /// Текущее занятие юнита. Используется системами движения/копания и представлением.
    public enum UnitActivity : byte
    {
        Idle = 0,
        Moving = 1,
        MovingToDig = 2,
        Digging = 3,
        MovingToBuild = 4,
        Building = 5,
        MovingToAttack = 6,
        Attacking = 7
    }
}
