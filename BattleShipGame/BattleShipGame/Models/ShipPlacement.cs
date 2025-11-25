using BattleShipGame.Models;

public class ShipPlacement
{
    public ShipType ShipType { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public bool IsHorizontal { get; set; }
}