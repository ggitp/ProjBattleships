namespace BattleShipGame.Services
{

    using BattleShipGame.Models;

    public interface IGameService
    {
        Task<GameSession> StartNewGameAsync();
        Task<GameSession?> GetGameSessionAsync(int id);
        Task<bool> PlaceShipsAsync(int sessionId, IEnumerable<ShipPlacement> placements);
        Task CompleteSetupAsync(int sessionId);
        Task<AttackResult> PlayerAttackAsync(int sessionId, int x, int y);
        Task<AttackResult> AIAttackAsync(int sessionId);
        Task<List<GameMove>> GetLastGameMovesAsync();
    }
}