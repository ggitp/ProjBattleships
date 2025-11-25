using System;

namespace BattleShipGame.Models
{
    public class GameMove
    {
        public int Id { get; set; }

        public int GameSessionId { get; set; }
        public GameSession? GameSession { get; set; }

        public bool IsPlayerMove { get; set; }   // true = player, false = AI
        public int X { get; set; }
        public int Y { get; set; }
        public bool IsHit { get; set; }
        public bool IsSunk { get; set; }
        public ShipType? ShipType { get; set; }

        public int MoveNumber { get; set; }
        public DateTime TimestampUtc { get; set; }
    }
}