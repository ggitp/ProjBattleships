using System.Linq;
using System.Threading.Tasks;
using BattleShipGame.Models;
using BattleShipGame.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace BattleShipGame.Controllers
{
    [ApiController]
    [Route("api/game")]
    public class GameController : ControllerBase
    {
        private readonly IGameService _gameService;
        private readonly ILogger<GameController> _logger;

        public GameController(IGameService gameService, ILogger<GameController> logger)
        {
            _gameService = gameService;
            _logger = logger;
        }

        [HttpPost("start")]
        public async Task<IActionResult> StartNewGame()
        {
            var session = await _gameService.StartNewGameAsync();
            return Ok(ToGameStateDto(session));
        }

        [HttpGet("session/{id}")]
        public async Task<IActionResult> GetGameSession(int id)
        {
            var session = await _gameService.GetGameSessionAsync(id);
            if (session == null)
                return NotFound();

            return Ok(ToGameStateDto(session));
        }

        [HttpPost("place-ships")]

        public async Task<IActionResult> PlaceShips([FromBody] PlaceShipsRequest request)
        {
            var success = await _gameService.PlaceShipsAsync(request.SessionId, request.Placements);

            if (!success)
                return BadRequest();

            var session = await _gameService.GetGameSessionAsync(request.SessionId);
            if (session == null)
                return NotFound();

            return Ok(ToGameStateDto(session));
        }

        [HttpPost("complete-setup")]
        public async Task<IActionResult> CompleteSetup([FromBody] int sessionId)
        {
            await _gameService.CompleteSetupAsync(sessionId);

            var session = await _gameService.GetGameSessionAsync(sessionId);
            if (session == null)
                return NotFound();

            return Ok(ToGameStateDto(session));
        }

        [HttpPost("attack")]
        public async Task<IActionResult> PlayerAttack([FromBody] AttackRequest request)
        {
            var result = await _gameService.PlayerAttackAsync(request.SessionId, request.X, request.Y);
            return Ok(result);
        }

        [HttpPost("ai-attack")]
        public async Task<IActionResult> AIAttack([FromBody] int sessionId)
        {
            var result = await _gameService.AIAttackAsync(sessionId);
            return Ok(result);
        }

        [HttpGet("last-replay")]
        public async Task<IActionResult> GetLastReplay()
        {
            var moves = await _gameService.GetLastGameMovesAsync();
            return Ok(moves);
        }

        private object ToGameStateDto(GameSession session)
        {
            var playerBoard = session.BoardCells
                .Where(c => c.IsPlayerBoard)
                .Select(c => new
                {
                    c.X,
                    c.Y,
                    c.IsHit,
                    c.ShipId,
                    ShipType = c.Ship != null ? c.Ship.Type.ToString() : null
                });

            var aiBoard = session.BoardCells
                .Where(c => !c.IsPlayerBoard)
                .Select(c => new
                {
                    c.X,
                    c.Y,
                    c.IsHit,
                    c.ShipId,
                    ShipType = c.Ship != null ? c.Ship.Type.ToString() : null
                });

            return new
            {
                sessionId = session.Id,
                playerBoard,
                aiBoard,
                gamePhase = session.Phase.ToString().ToLower(),
                currentPlayer = "human",
                playerWon = session.PlayerWon,
                sunkShipIds = session.Ships
                    .Where(s => s.Cells.All(c => c.IsHit))
                    .Select(s => s.Id)
                    .ToList()
            };
        }

        public class PlaceShipsRequest
        {
            public int SessionId { get; set; }
            public IEnumerable<ShipPlacement> Placements { get; set; } = new List<ShipPlacement>();
        }

        public class AttackRequest
        {
            public int SessionId { get; set; }
            public int X { get; set; }
            public int Y { get; set; }
        }
    }
}