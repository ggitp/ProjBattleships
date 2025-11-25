import { Component, Input, OnInit, OnDestroy, EventEmitter, Output } from '@angular/core';
import { GameService } from '../../services/game.service';
import { GameState, ShipType, AttackResult } from '../../models/game-state.model';
import { Subscription } from 'rxjs';

@Component({
    selector: 'app-game-board',
    templateUrl: './game-board.component.html',
    styleUrls: ['./game-board.component.css']
})
export class GameBoardComponent implements OnInit, OnDestroy {
    @Input() isPlayerBoard: boolean = false;
    @Input() sessionId: number = 1;
    board: any[][] = [];
    shipsToPlace: { type: ShipType, size: number }[] = [];
    selectedShip: { type: ShipType, size: number } | null = null;
    gameState: GameState | null = null;
    allShipsPlaced: boolean = false;
    gamePhase: 'setup' | 'battle' | 'gameover' = 'setup';
    private gameSub!: Subscription;
    isHorizontal: boolean = true;
    sunkShips: number[] = [];
    toastMessage: string | null = null;

    @Output() finishSetup = new EventEmitter<void>()
    @Output() setupComplete = new EventEmitter<void>();
    @Output() allShipsPlacedEvent = new EventEmitter<void>();

    constructor(private gameService: GameService) { }

    ngOnInit(): void {
        this.initializeBoard();
        this.initializeShips();

        this.gameSub = this.gameService.currentGame$.subscribe(game => {
            this.gameState = game;
            this.gamePhase = game?.gamePhase ?? 'setup';
            if (game) {
                this.updateBoard();
                this.checkAllShipsPlaced();
            } else {
                this.initializeBoard();
            }
        });
    }

    ngOnDestroy(): void {
        if (this.gameSub) {
            this.gameSub.unsubscribe();
        }
    }

    initializeBoard(): void {
        this.board = Array(10).fill(null).map(() =>
            Array(10).fill({ hasShip: false, isHit: false, isMiss: false })
        );
    }

    initializeShips(): void {
        this.shipsToPlace = [
            { type: ShipType.Carrier, size: 5 },
            { type: ShipType.Battleship, size: 4 },
            { type: ShipType.Cruiser, size: 3 },
            { type: ShipType.Destroyer, size: 2 }
        ];
    }

    updateBoard(): void {
        console.log('--- Updating Board ---');
        console.log('isPlayerBoard:', this.isPlayerBoard);
        /*console.log('GameState:', this.gameState);*/

        const boardData = this.isPlayerBoard
            ? this.gameState?.playerBoard ?? []
            : this.gameState?.aiBoard ?? [];

        /*console.log('Raw board data:', boardData);*/

        this.board = Array(10).fill(null).map((_, x) =>
            Array(10).fill(null).map((_, y) => {
                const cell = boardData.find((c: any) => c.x === x && c.y === y);

/*                if (x < 2 && y < 2) {
                    console.log(`Cell [${x},${y}]:`, {
                        foundCell: !!cell,
                        hasShip: cell?.shipId,
                        shipType: cell?.shipType,
                        isHit: cell?.isHit
                    });
                }*/

                return cell ? {
                    hasShip: !!cell.shipId,
                    shipType: cell.shipType || null,
                    isHit: cell.isHit,
                    isMiss: cell.isHit && !cell.shipId,
                    isSunk: cell.shipId != null &&
                        this.gameState?.sunkShipIds?.includes(cell.shipId) || false
                } : {
                    hasShip: false,
                    shipType: null,
                    isHit: false,
                    isMiss: false,
                    isSunk: false
                };
            })
        );

        console.log('Processed board:', {
            dimensions: `${this.board.length}x${this.board[0]?.length || 0}`,
            sampleCell: this.board[0]?.[0]
        });
    }

    isCellSunk(cell: any): boolean {
        if (!cell.shipId || !this.gameState?.aiBoard) {
            return false;
        }

        const shipCells = this.gameState.aiBoard.filter(
            c => c.shipId === cell.shipId
        );

        return shipCells.every(c => c.isHit);
    }

    selectShip(ship: { type: ShipType, size: number }): void {
        this.selectedShip = ship;
    }

    toggleRotation(): void {
        this.isHorizontal = !this.isHorizontal;
    }

    getShipTypeName(type: ShipType): string {
        return ShipType[type];
    }

    placeShip(x: number, y: number): void {
        if (!this.selectedShip || !this.isPlayerBoard || this.gamePhase !== 'setup') return;

        const placement = {
            shipType: this.selectedShip.type,
            x,
            y,
            isHorizontal: this.isHorizontal
        };

        this.gameService.placeShips(this.sessionId, [placement]).subscribe(() => {
            this.checkAllShipsPlaced(); 
        });
    }

    checkAllShipsPlaced(): void {
        if (!this.isPlayerBoard || !this.gameState || !this.gameState.playerBoard) return;

        const allPlaced = this.shipsToPlace.every(ship =>
            this.gameState!.playerBoard.some(cell => cell.shipType === ship.type)
        );

        if (allPlaced && !this.allShipsPlaced) {
            this.allShipsPlacedEvent.emit();
        }

        this.allShipsPlaced = allPlaced;
    }

    cellClick(x: number, y: number): void {
        if (this.gamePhase !== 'battle') return;
        if (this.isPlayerBoard || !this.gameState) return;

        const cell = this.board[x][y];
        if (cell.isHit || cell.isMiss || cell.isSunk) {
            console.log(`Cell (${x}, ${y}) already attacked. Ignoring click.`);
            return;
        }

        this.gameService.playerAttack(this.sessionId, x, y).subscribe(result => {
            console.log("Player attacked:", result);

            this.gameService.getGameSession(this.sessionId).subscribe(() => {
                this.updateBoard();

                if (result.gameOver) {
                    if (result.playerWon) {
                        alert("Player WON the game!");
                        window.location.reload();
                    } else {
                        alert("Computer WON the game!");
                        window.location.reload();
                    }
                    this.gamePhase = "gameover";
                } else {
                    this.aiTurn();
                }
            });
        });
    }

    aiTurn(): void {
        this.gameService.AIAttack(this.sessionId).subscribe(result => {
            const msg = `AI attacked (${result.x}, ${result.y}) and ${result.isHit ? 'hit!' : 'missed!'}`;
            this.showToast(msg);

            this.gameService.getGameSession(this.sessionId).subscribe(() => {
                this.updateBoard();

                if (result.gameOver) {
                    if (result.playerWon) {
                        alert("Player WON the game!");
                        window.location.reload();
                    } else {
                        alert("Computer WON the game!");
                        window.location.reload();
                    }
                    this.gamePhase = "gameover";
                }
            });
        });
    }

    showToast(msg: string) {
        this.toastMessage = msg;
        setTimeout(() => {
            this.toastMessage = null;
        }, 2000);
    }

    donePlacingShips() {
        if (!this.board) return;

        const totalRequiredCells = this.shipsToPlace.reduce((sum, ship) => sum + ship.size, 0);
        let occupiedCells = 0;

        for (let row of this.board) {
            for (let cell of row) {
                if (cell.hasShip) {
                    occupiedCells++;
                }
            }
        }

        if (occupiedCells === totalRequiredCells) {
            this.allShipsPlaced = true;

            this.gameService.completeSetup(this.sessionId).subscribe({
                next: () => {
                    this.finishSetup.emit();
                },
                error: (err) => {
                    console.error("Failed to complete setup:", err);
                    this.showToast("Failed to finish setup!");
                }
            });

        } else {
            this.showToast(`You need to place all ships! Missing ${totalRequiredCells - occupiedCells} cells.`);
        }
    }
}