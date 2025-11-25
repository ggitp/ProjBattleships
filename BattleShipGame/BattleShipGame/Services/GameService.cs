using BattleShipGame.Models;
using BattleShipGame.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Reactive.Subjects;
using System.Reactive.Linq;

namespace BattleShipGame.Services
{
    public class GameService : IGameService
    {

        private class AiTrackingData
        {
            public List<(int X, int Y)> AiTargetQueue { get; set; } = new();
            public int? LastAiHitShipId { get; set; }
            public bool AiTargetMode { get; set; }
        }


        private readonly ApplicationDbContext _context;
        private readonly Random _random = new();
        private readonly BehaviorSubject<GameSession?> _currentGame = new BehaviorSubject<GameSession?>(null);
        private readonly Dictionary<int, AiTrackingData> _aiTracking
                         = new Dictionary<int, AiTrackingData>();
        public IObservable<GameSession?> CurrentGame => _currentGame.AsObservable();

        public GameService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<GameSession> StartNewGameAsync()
        {
            var session = new GameSession
            {
                Phase = GamePhase.Setup,
            };

            var playerBoard = InitializeBoard(true, session);
            var aiBoard = InitializeBoard(false, session);

            session.BoardCells.AddRange(playerBoard);
            session.BoardCells.AddRange(aiBoard);

            PlaceAIShips(session);

            _context.GameSessions.Add(session);
            await _context.SaveChangesAsync();

            _aiTracking[session.Id] = new AiTrackingData();

            _currentGame.OnNext(session);
            return session;
        }

        public async Task<GameSession?> GetGameSessionAsync(int id)
        {
            return await _context.GameSessions
                .Include(g => g.BoardCells)
                .Include(g => g.Ships)
                    .ThenInclude(s => s.Cells)
                .FirstOrDefaultAsync(g => g.Id == id);
        }

        public async Task<bool> PlaceShipsAsync(int sessionId, IEnumerable<ShipPlacement> placements)
        {
            var session = await _context.GameSessions
                .Include(g => g.BoardCells)
                .Include(g => g.Ships)
                    .ThenInclude(s => s.Cells)
                .FirstOrDefaultAsync(g => g.Id == sessionId);

            if (session == null) return false;

            var playerBoard = session.BoardCells
                .Where(c => c.IsPlayerBoard)
                .ToList();

            foreach (var placement in placements)
            { 
                var shipsToRemove = session.Ships
                    .Where(s => s.IsPlayerShip && s.Type == placement.ShipType)
                    .ToList();

                foreach (var oldShip in shipsToRemove)
                {
                    foreach (var cell in oldShip.Cells)
                    {
                        cell.ShipId = null;
                        cell.Ship = null;
                    }
                    session.Ships.Remove(oldShip);
                    _context.Ships.Remove(oldShip);
                }

                if (!IsValidPlacement(placement, playerBoard))
                    return false;

                var ship = new Ship
                {
                    GameSessionId = session.Id,
                    IsPlayerShip = true,
                    Type = placement.ShipType
                };

                for (int i = 0; i < (int)placement.ShipType; i++)
                {
                    int x = placement.IsHorizontal ? placement.X + i : placement.X;
                    int y = placement.IsHorizontal ? placement.Y : placement.Y + i;

                    var cell = playerBoard.First(c => c.X == x && c.Y == y);
                    cell.ShipId = ship.Id;
                    cell.Ship = ship;
                    ship.Cells.Add(cell);
                }

                session.Ships.Add(ship);
                _context.Ships.Add(ship);
            }

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task CompleteSetupAsync(int sessionId)
        {
            var session = await _context.GameSessions.FindAsync(sessionId);
            if (session != null)
            {
                session.Phase = GamePhase.Battle;
                await _context.SaveChangesAsync();
            }
        }

        public async Task<AttackResult> PlayerAttackAsync(int sessionId, int x, int y)
        {
            var session = await _context.GameSessions
                .Include(s => s.BoardCells)
                .Include(s => s.Ships)
                    .ThenInclude(ship => ship.Cells)
                .FirstOrDefaultAsync(s => s.Id == sessionId);

            var aiBoard = session?.BoardCells?.Where(c => !c.IsPlayerBoard).ToList();

            if (aiBoard == null || session == null)
            {
                return InvalidAttackResult(x, y);
            }

            var cell = aiBoard.FirstOrDefault(c => c.X == x && c.Y == y);
            if (cell == null || cell.IsHit)
            {
                return InvalidAttackResult(x, y);
            }

            cell.IsHit = true;

            var result = new AttackResult
            {
                IsValid = true,
                IsHit = cell.ShipId.HasValue,
                X = x,
                Y = y,
                IsSunk = false,
                GameOver = false,
                PlayerWon = false
            };

            if (cell.ShipId.HasValue)
            {
                var ship = session.Ships
                    .FirstOrDefault(s => s.Id == cell.ShipId && !s.IsPlayerShip);

                if (ship != null)
                {
                    result.IsSunk = ship.Cells.All(c => c.IsHit);
                    if (result.IsSunk)
                    {
                        result.SunkShipIds.Add(ship.Id);
                    }
                    result.ShipType = ship.Type;
                }
            }

            bool allAiShipsSunk = session.Ships
                .Where(s => !s.IsPlayerShip)
                .All(s => s.Cells.All(c => c.IsHit));

            if (allAiShipsSunk)
            {
                result.GameOver = true;
                result.PlayerWon = true;
            }

            if (result.IsValid)
            {
                var moveNumber = await GetNextMoveNumberAsync(session.Id);

                var move = new GameMove
                {
                    GameSessionId = session.Id,
                    IsPlayerMove = true,
                    X = x,
                    Y = y,
                    IsHit = result.IsHit,
                    IsSunk = result.IsSunk,
                    ShipType = result.ShipType,
                    MoveNumber = moveNumber,
                    TimestampUtc = DateTime.UtcNow
                };

                _context.GameMoves.Add(move);
            }

            await _context.SaveChangesAsync();
            return result;
        }

        public async Task<AttackResult> AIAttackAsync(int sessionId)
        {
            var session = await _context.GameSessions
                .Include(g => g.BoardCells)
                .Include(g => g.Ships)
                    .ThenInclude(s => s.Cells)
                .FirstOrDefaultAsync(g => g.Id == sessionId);

            var playerBoard = session?.BoardCells?.Where(c => c.IsPlayerBoard).ToList();

            if (playerBoard == null || session == null)
            {
                return new AttackResult
                {
                    IsValid = false,
                    GameOver = false
                };
            }

            BoardCell? cell = null;

            //Target mde
            if (session.AiTargetMode && session.AiTargetQueue.Any())
            {
                var queue = session.AiTargetQueue;

                while (queue.Any())
                {
                    var target = queue.First();
                    queue = queue.Skip(1).ToList();

                    cell = playerBoard
                        .FirstOrDefault(c => c.X == target.X && c.Y == target.Y && !c.IsHit);

                    if (cell != null)
                        break;
                }

                session.AiTargetQueue = queue;
            }

            //Random mode
            if (cell == null)
            {
                if (session.AiTargetMode && !session.AiTargetQueue.Any())
                {
                    if (session.AiCurrentHits.Count == 1)
                    {
                        var hit = session.AiCurrentHits.First();
                        var neighbors = new[]
                        {
                    (hit.X - 1, hit.Y),
                    (hit.X + 1, hit.Y),
                    (hit.X, hit.Y - 1),
                    (hit.X, hit.Y + 1)
                }
                        .Where(p =>
                            p.Item1 >= 0 && p.Item1 < 10 &&
                            p.Item2 >= 0 && p.Item2 < 10 &&
                            !session.AiTargetQueue.Contains(p) &&
                            !playerBoard.Any(c => c.X == p.Item1 && c.Y == p.Item2 && c.IsHit)
                        )
                        .ToList();

                        session.AiTargetQueue = session.AiTargetQueue.Concat(neighbors).ToList();

                        if (session.AiTargetQueue.Any())
                        {
                            await _context.SaveChangesAsync();
                            return new AttackResult
                            {
                                IsValid = false,
                                GameOver = false
                            };
                        }
                    }
                    else if (session.AiCurrentHits.Count > 1 && session.AiDirectionVector != null)
                    {
                        var dir = session.AiDirectionVector.Value;
                        var last = session.AiCurrentHits.Last();

                        var next = (
                            X: last.X + dir.X,
                            Y: last.Y + dir.Y
                        );

                        if (next.X >= 0 && next.X < 10 &&
                            next.Y >= 0 && next.Y < 10 &&
                            !playerBoard.Any(c => c.X == next.X && c.Y == next.Y && c.IsHit))
                        {
                            session.AiTargetQueue = session.AiTargetQueue.Append(next).ToList();
                            await _context.SaveChangesAsync();
                            return new AttackResult
                            {
                                IsValid = false,
                                GameOver = false
                            };
                        }
                        else
                        {
                            var reverseDir = (-dir.X, -dir.Y);
                            var first = session.AiCurrentHits.First();

                            var reverseNext = (
                                X: first.X + reverseDir.Item1,
                                Y: first.Y + reverseDir.Item2
                            );

                            if (reverseNext.X >= 0 && reverseNext.X < 10 &&
                                reverseNext.Y >= 0 && reverseNext.Y < 10 &&
                                !playerBoard.Any(c => c.X == reverseNext.X && c.Y == reverseNext.Y && c.IsHit))
                            {
                                session.AiTargetQueue = session.AiTargetQueue.Append(reverseNext).ToList();
                                session.AiDirectionVector = reverseDir;

                                await _context.SaveChangesAsync();
                                return new AttackResult
                                {
                                    IsValid = false,
                                    GameOver = false
                                };
                            }
                            else
                            {
                                session.AiTargetMode = false;
                                session.AiTargetQueue = new List<(int, int)>();
                                session.AiCurrentHits = new List<(int, int)>();
                                session.AiDirectionVector = null;
                            }
                        }
                    }
                }

                var availableCells = playerBoard
                    .Where(c => !c.IsHit)
                    .ToList();

                if (!availableCells.Any())
                {
                    return new AttackResult
                    {
                        IsValid = false,
                        GameOver = true,
                        PlayerWon = false
                    };
                }

                cell = availableCells[_random.Next(availableCells.Count)];
            }

            cell.IsHit = true;

            var result = new AttackResult
            {
                IsValid = true,
                IsHit = cell.ShipId.HasValue,
                X = cell.X,
                Y = cell.Y,
                GameOver = false,
                IsSunk = false
            };

            if (cell.ShipId.HasValue)
            {
                var ship = session.Ships
                    .FirstOrDefault(s => s.Id == cell.ShipId && s.IsPlayerShip);

                if (ship != null)
                {
                    bool sunk = ship.Cells.All(c => c.IsHit);
                    result.IsSunk = sunk;
                    result.ShipType = ship.Type;

                    if (sunk)
                    {
                        session.AiTargetMode = false;
                        session.AiTargetQueue = new List<(int, int)>();
                        session.AiCurrentHits = new List<(int, int)>();
                        session.AiDirectionVector = null;
                    }
                    else
                    {
                        session.AiTargetMode = true;

                        session.AiCurrentHits = session.AiCurrentHits
                            .Append((cell.X, cell.Y))
                            .ToList();

                        if (session.AiCurrentHits.Count == 1)
                        {
                            var neighbors = new[]
                            {
                        (cell.X - 1, cell.Y),
                        (cell.X + 1, cell.Y),
                        (cell.X, cell.Y - 1),
                        (cell.X, cell.Y + 1)
                    }
                            .Where(p =>
                                p.Item1 >= 0 && p.Item1 < 10 &&
                                p.Item2 >= 0 && p.Item2 < 10 &&
                                !playerBoard.Any(c => c.X == p.Item1 && c.Y == p.Item2 && c.IsHit)
                            )
                            .ToList();

                            session.AiTargetQueue = neighbors;
                        }
                        else if (session.AiCurrentHits.Count == 2)
                        {
                            var first = session.AiCurrentHits[0];
                            var second = session.AiCurrentHits[1];

                            if (first.X == second.X)
                                session.AiDirectionVector = (0, Math.Sign(second.Y - first.Y));
                            else
                                session.AiDirectionVector = (Math.Sign(second.X - first.X), 0);

                            session.AiTargetQueue = new List<(int, int)>();

                            var next = (
                                X: second.X + session.AiDirectionVector.Value.X,
                                Y: second.Y + session.AiDirectionVector.Value.Y
                            );

                            if (next.X >= 0 && next.X < 10 &&
                                next.Y >= 0 && next.Y < 10 &&
                                !playerBoard.Any(c => c.X == next.X && c.Y == next.Y && c.IsHit))
                            {
                                session.AiTargetQueue = session.AiTargetQueue.Append(next).ToList();
                            }
                        }
                        else if (session.AiCurrentHits.Count > 2 && session.AiDirectionVector != null)
                        {
                            var dir = session.AiDirectionVector.Value;
                            var last = session.AiCurrentHits.Last();

                            var next = (
                                X: last.X + dir.X,
                                Y: last.Y + dir.Y
                            );

                            if (next.X >= 0 && next.X < 10 &&
                                next.Y >= 0 && next.Y < 10 &&
                                !playerBoard.Any(c => c.X == next.X && c.Y == next.Y && c.IsHit))
                            {
                                session.AiTargetQueue = session.AiTargetQueue.Append(next).ToList();
                            }
                            else
                            {
                                var reverseDir = (-dir.X, -dir.Y);
                                var first = session.AiCurrentHits.First();

                                var reverseNext = (
                                    X: first.X + reverseDir.Item1,
                                    Y: first.Y + reverseDir.Item2
                                );

                                if (reverseNext.X >= 0 && reverseNext.X < 10 &&
                                    reverseNext.Y >= 0 && reverseNext.Y < 10 &&
                                    !playerBoard.Any(c => c.X == reverseNext.X && c.Y == reverseNext.Y && c.IsHit))
                                {
                                    session.AiTargetQueue = session.AiTargetQueue.Append(reverseNext).ToList();
                                    session.AiDirectionVector = reverseDir;
                                }
                                else
                                {
                                    session.AiTargetMode = false;
                                    session.AiTargetQueue = new List<(int, int)>();
                                    session.AiCurrentHits = new List<(int, int)>();
                                    session.AiDirectionVector = null;
                                }
                            }
                        }
                    }

                    result.GameOver = session.Ships
                        .Where(s => s.IsPlayerShip)
                        .All(s => s.Cells.All(c => c.IsHit));

                    if (result.GameOver)
                        result.PlayerWon = false;
                }
            }

            if (result.IsValid)
            {
                var moveNumber = await GetNextMoveNumberAsync(session.Id);

                var move = new GameMove
                {
                    GameSessionId = session.Id,
                    IsPlayerMove = false,
                    X = result.X,
                    Y = result.Y,
                    IsHit = result.IsHit,
                    IsSunk = result.IsSunk,
                    ShipType = result.ShipType,
                    MoveNumber = moveNumber,
                    TimestampUtc = DateTime.UtcNow
                };

                _context.GameMoves.Add(move);
            }

            await _context.SaveChangesAsync();
            return result;
        }

        private async Task<int> GetNextMoveNumberAsync(int sessionId)
        {
            var last = await _context.GameMoves
                .Where(m => m.GameSessionId == sessionId)
                .OrderByDescending(m => m.MoveNumber)
                .Select(m => (int?)m.MoveNumber)
                .FirstOrDefaultAsync();

            return (last ?? 0) + 1;
        }

        private List<BoardCell> InitializeBoard(bool isPlayerBoard, GameSession session)
        {
            var board = new List<BoardCell>();
            for (int x = 0; x < 10; x++)
            {
                for (int y = 0; y < 10; y++)
                {
                    board.Add(new BoardCell
                    {
                        X = x,
                        Y = y,
                        IsPlayerBoard = isPlayerBoard,
                        GameSession = session
                    });
                }
            }
            return board;
        }

        private void PlaceAIShips(GameSession session)
        {
            var aiBoard = session.BoardCells.Where(c => !c.IsPlayerBoard).ToList();
            var shipTypes = new[] { ShipType.Carrier, ShipType.Battleship, ShipType.Cruiser, ShipType.Destroyer };

            foreach (var shipType in shipTypes)
            {
                bool placed;
                do
                {
                    placed = TryPlaceShip(aiBoard, shipType, session);
                } while (!placed);
            }
        }

        private bool TryPlaceShip(List<BoardCell> board, ShipType shipType, GameSession session)
        {
            bool isHorizontal = _random.Next(2) == 0;
            int x = _random.Next(10 - (isHorizontal ? (int)shipType : 0));
            int y = _random.Next(10 - (isHorizontal ? 0 : (int)shipType));

            for (int i = 0; i < (int)shipType; i++)
            {
                int checkX = isHorizontal ? x + i : x;
                int checkY = isHorizontal ? y : y + i;
                if (board.Any(c => c.X == checkX && c.Y == checkY && c.ShipId.HasValue))
                    return false;
            }

            var ship = new Ship
            {
                Type = shipType,
                IsPlayerShip = false,
                GameSession = session,
                Cells = new List<BoardCell>()
            };
            session.Ships.Add(ship);

            for (int i = 0; i < (int)shipType; i++)
            {
                int placeX = isHorizontal ? x + i : x;
                int placeY = isHorizontal ? y : y + i;
                var cell = board.First(c => c.X == placeX && c.Y == placeY);
                cell.ShipId = ship.Id;
                ship.Cells.Add(cell);
            }

            return true;
        }

        private bool IsValidPlacement(ShipPlacement placement, List<BoardCell> board)
        {
            for (int i = 0; i < (int)placement.ShipType; i++)
            {
                int x = placement.IsHorizontal ? placement.X + i : placement.X;
                int y = placement.IsHorizontal ? placement.Y : placement.Y + i;
                if (x >= 10 || y >= 10 || board.Any(c => c.X == x && c.Y == y && c.ShipId.HasValue))
                    return false;
            }
            return true;
        }

        private AttackResult InvalidAttackResult(int x, int y) =>
            new AttackResult
            {
                IsValid = false,
                IsHit = false,
                IsSunk = false,
                GameOver = false,
                X = x,
                Y = y
            };

        public async Task<List<GameMove>> GetLastGameMovesAsync()
        {
            var lastSessionIdWithMoves = await _context.GameMoves
                .OrderByDescending(m => m.GameSessionId)
                .Select(m => (int?)m.GameSessionId)
                .FirstOrDefaultAsync();

            if (lastSessionIdWithMoves == null)
            {
                return new List<GameMove>();
            }

            int sessionId = lastSessionIdWithMoves.Value;

            return await _context.GameMoves
                .Where(m => m.GameSessionId == sessionId)
                .OrderBy(m => m.MoveNumber)
                .ToListAsync();
        }
    }

}