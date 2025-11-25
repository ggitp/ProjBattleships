namespace BattleShipGame.Models
{
    public class AttackResult
    {
        public bool IsValid { get; set; }
        public bool IsHit { get; set; }
        public bool IsSunk { get; set; }
        public bool GameOver { get; set; }
        public bool? PlayerWon { get; set; } 
        public ShipType? ShipType { get; set; }

        public List<int> SunkShipIds { get; set; } = new();
        public int X { get; set; }
        public int Y { get; set; }
    }
}