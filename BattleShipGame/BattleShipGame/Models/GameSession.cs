using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;

namespace BattleShipGame.Models
{
    public class GameSession
    {
        public int Id { get; set; }
        public List<BoardCell> BoardCells { get; set; } = new();
        public List<Ship> Ships { get; set; } = new();
        public List<GameMove> Moves { get; set; } = new();
        public GamePhase Phase { get; set; }
        public bool? PlayerWon { get; set; }

        public string? AiTargetQueueSerialized { get; set; }
        public string? AiCurrentHitsSerialized { get; set; }
        public string? AiDirectionVectorSerialized { get; set; }
        public int? LastAiHitShipId { get; set; }
        public bool AiTargetMode { get; set; }

        [NotMapped]
        public List<(int X, int Y)> AiTargetQueue
        {
            get
            {
                if (string.IsNullOrEmpty(AiTargetQueueSerialized))
                    return new List<(int, int)>();

                return AiTargetQueueSerialized
                    .Split(';', System.StringSplitOptions.RemoveEmptyEntries)
                    .Select(pair =>
                    {
                        var parts = pair.Split(',');
                        return (int.Parse(parts[0]), int.Parse(parts[1]));
                    })
                    .ToList();
            }
            set
            {
                AiTargetQueueSerialized = string.Join(";",
                    value.Select(p => $"{p.X},{p.Y}"));
            }
        }

        [NotMapped]
        public List<(int X, int Y)> AiCurrentHits
        {
            get
            {
                if (string.IsNullOrEmpty(AiCurrentHitsSerialized))
                    return new List<(int, int)>();

                return AiCurrentHitsSerialized
                    .Split(';', System.StringSplitOptions.RemoveEmptyEntries)
                    .Select(pair =>
                    {
                        var parts = pair.Split(',');
                        return (int.Parse(parts[0]), int.Parse(parts[1]));
                    })
                    .ToList();
            }
            set
            {
                AiCurrentHitsSerialized = string.Join(";",
                    value.Select(p => $"{p.X},{p.Y}"));
            }
        }

        [NotMapped]
        public (int X, int Y)? AiDirectionVector
        {
            get
            {
                if (string.IsNullOrEmpty(AiDirectionVectorSerialized))
                    return null;

                var parts = AiDirectionVectorSerialized.Split(',');
                return (int.Parse(parts[0]), int.Parse(parts[1]));
            }
            set
            {
                AiDirectionVectorSerialized = value == null
                    ? null
                    : $"{value.Value.X},{value.Value.Y}";
            }
        }
    }

    public enum GamePhase
    {
        Setup,
        Battle,
        GameOver
    }
}