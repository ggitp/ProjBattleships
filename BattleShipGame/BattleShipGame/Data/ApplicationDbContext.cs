using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using BattleShipGame.Models;
using Microsoft.AspNetCore.Identity;

namespace BattleShipGame.Data
{
    public class ApplicationDbContext : IdentityDbContext<IdentityUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        protected ApplicationDbContext() : base() { }

        public DbSet<GameSession> GameSessions { get; set; }
        public DbSet<Ship> Ships { get; set; }
        public DbSet<BoardCell> BoardCells { get; set; }

        public DbSet<GameMove> GameMoves { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<GameSession>()
                .HasMany(gs => gs.BoardCells)
                .WithOne(bc => bc.GameSession)
                .HasForeignKey(bc => bc.GameSessionId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Ship>()
                .HasMany(s => s.Cells)
                .WithOne(bc => bc.Ship)
                .HasForeignKey(bc => bc.ShipId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<GameSession>()
                .HasMany(gs => gs.Ships)
                .WithOne(s => s.GameSession)
                .HasForeignKey(s => s.GameSessionId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<GameSession>()
    .HasMany(gs => gs.Moves)
    .WithOne(m => m.GameSession)
    .HasForeignKey(m => m.GameSessionId)
    .OnDelete(DeleteBehavior.Cascade);
        }
    }
}