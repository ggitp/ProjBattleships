namespace BattleShipGame.Models
{
    public class BoardCell
    {
        public int Id { get; set; }

        public int GameSessionId { get; set; }
        public GameSession? GameSession { get; set; }

        public bool IsPlayerBoard { get; set; }

        public int X { get; set; }
        public int Y { get; set; }
        public bool IsHit { get; set; }

        public int? ShipId { get; set; }
        public Ship? Ship { get; set; }
    }
}