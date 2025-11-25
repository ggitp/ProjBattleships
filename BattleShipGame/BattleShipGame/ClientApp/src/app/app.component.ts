import { Component } from '@angular/core';
import { first } from 'rxjs/operators';
import { GameService } from './services/game.service';
import { GameState, GameMove } from './models/game-state.model';

@Component({
    selector: 'app-root',
    templateUrl: './app.component.html',
    styleUrls: ['./app.component.css']
})
export class AppComponent {
    constructor(public gameService: GameService) { }

    gamePhase: 'setup' | 'battle' | 'gameover' = 'setup';
    allShipsPlaced: boolean = false;

    // Replay
    isReplaying: boolean = false;
    replayMoves: GameMove[] = [];
    replayBaseState: GameState | null = null;
    replayIndex: number = 0;

    onShipsPlaced() {
        console.log('All ships placed, ready to finish setup.');
        this.allShipsPlaced = true;
    }

    onGameStart() {
        this.gameService.startNewGame().pipe(first()).subscribe({
            next: (game: GameState) => {
                console.log('Game started:', game);
                this.gamePhase = 'setup';
                this.allShipsPlaced = false;

                this.isReplaying = false;
                this.replayMoves = [];
                this.replayBaseState = null;
                this.replayIndex = 0;

                this.gameService.updateCurrentGame(game);
            },
            error: (err: any) => console.error('Failed to start game:', err)
        });
    }

    onReplayLastGame() {
        this.gameService.getLastReplay().pipe(first()).subscribe({
            next: (moves) => {
                if (!moves || moves.length === 0) {
                    alert('No finished games found to replay.');
                    return;
                }

                this.replayMoves = moves;
                const sessionId = moves[0].gameSessionId;

                this.gameService.getGameSession(sessionId).pipe(first()).subscribe({
                    next: (game: GameState) => {
                        const baseState: GameState = {
                            ...game,
                            playerBoard: game.playerBoard.map(c => ({ ...c, isHit: false })),
                            aiBoard: game.aiBoard.map(c => ({ ...c, isHit: false })),
                            sunkShipIds: [],
                            gamePhase: 'battle',
                            currentPlayer: 'human',
                            playerWon: undefined
                        };

                        this.replayBaseState = baseState;
                        this.isReplaying = true;
                        this.replayIndex = 0;

                        this.applyReplayState();
                    },
                    error: (err) => {
                        console.error('Failed to load game session for replay:', err);
                        alert('Failed to load game session for replay.');
                    }
                });
            },
            error: (err) => {
                console.error('Failed to load last replay:', err);
                alert('Failed to load last replay.');
            }
        });
    }

    private applyReplayState(): void {
        if (!this.replayBaseState) {
            return;
        }

        const state: GameState = JSON.parse(JSON.stringify(this.replayBaseState));

        state.sunkShipIds = [];

        for (let i = 0; i < this.replayIndex; i++) {
            const move = this.replayMoves[i];
            const targetBoard = move.isPlayerMove ? state.aiBoard : state.playerBoard;
            const cell = targetBoard.find(c => c.x === move.x && c.y === move.y);

            if (cell) {
                cell.isHit = true;

                if (move.isSunk && cell.shipId != null) {
                    if (!state.sunkShipIds) {
                        state.sunkShipIds = [];
                    }
                    if (!state.sunkShipIds.includes(cell.shipId)) {
                        state.sunkShipIds.push(cell.shipId);
                    }
                }
            }
        }

        this.gameService.updateCurrentGame(state);
        this.gamePhase = 'battle';
    }

    stepReplayForward(): void {
        if (!this.isReplaying) return;
        if (this.replayIndex >= this.replayMoves.length) return;

        this.replayIndex++;
        this.applyReplayState();
    }

    stepReplayBackward(): void {
        if (!this.isReplaying) return;
        if (this.replayIndex <= 0) return;

        this.replayIndex--;
        this.applyReplayState();
    }

    onFinishSetup() {
        const currentGame = this.gameService.currentGameValue;
        if (currentGame) {
            this.gameService.completeSetup(currentGame.sessionId).pipe(first()).subscribe({
                next: (game) => {
                    console.log('Manual setup completed. Game is now in battle mode:', game);
                    this.gamePhase = 'battle';
                    this.gameService.updateCurrentGame(game);
                },
                error: (err: any) => console.error('Manual setup failed:', err)
            });
        }
    }
}