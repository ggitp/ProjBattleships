using System.Collections.Generic;

namespace BattleShipGame.Models
{
    public class Player
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public List<GameSession> GameSessions { get; set; } = new List<GameSession>();
    }
}