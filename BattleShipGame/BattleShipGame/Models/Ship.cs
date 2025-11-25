using System.Collections.Generic;

namespace BattleShipGame.Models
{
    public class Ship
    {
        public int Id { get; set; }
        public int GameSessionId { get; set; }
        public GameSession? GameSession { get; set; }
        public bool IsPlayerShip { get; set; }
        public ShipType Type { get; set; }
        public List<BoardCell> Cells { get; set; } = new List<BoardCell>();
    }

    public enum ShipType
    {
        Carrier = 5,
        Battleship = 4,
        Cruiser = 3,
        Destroyer = 2
    }
}