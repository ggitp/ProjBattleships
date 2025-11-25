import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, Observable } from 'rxjs';
import { tap } from 'rxjs/operators';
import { GameState, ShipPlacement, AttackResult, GameMove } from '../models/game-state.model';

@Injectable({ providedIn: 'root' })
export class GameService {
    private apiUrl = 'http://localhost:5133/api/game';
    private currentGame = new BehaviorSubject<GameState | null>(null);

    get currentGame$(): Observable<GameState | null> {
        return this.currentGame.asObservable();
    }

    get currentGameValue(): GameState | null {
        return this.currentGame.value;
    }

    updateCurrentGame(game: GameState): void {
        this.currentGame.next(game);
    }

    getLastReplay(): Observable<GameMove[]> {
        return this.http.get<GameMove[]>(`${this.apiUrl}/last-replay`);
    }

    constructor(private http: HttpClient) { }

    startNewGame(): Observable<GameState> {
        return this.http.post<GameState>(`${this.apiUrl}/start`, {}).pipe(
            tap({
                next: (game: GameState) => {
                    console.log('New game started:', game);
                    console.log('Player board cells:', game.playerBoard?.length || 0);
                    console.log('AI board cells:', game.aiBoard?.length || 0);
                    console.log('Game phase:', game.gamePhase);
                    this.currentGame.next(game);
                },
                error: (err) => console.error('Error starting game:', err)
            })
        );
    }

    getGameSession(id: number): Observable<GameState> {
        return this.http.get<GameState>(`${this.apiUrl}/session/${id}`).pipe(
            tap(game => this.currentGame.next(game))
        );
    }

    placeShips(sessionId: number, placements: ShipPlacement[]): Observable<GameState> {
        return this.http.post<GameState>(`${this.apiUrl}/place-ships`, {
            sessionId,
            placements
        }).pipe(
            tap(game => this.currentGame.next(game))
        );
    }

    completeSetup(sessionId: number): Observable<GameState> {
        return this.http.post<GameState>(`${this.apiUrl}/complete-setup`, sessionId)
            .pipe(
                tap(game => {
                    console.log('Setup completed, new game state:', game);
                    this.currentGame.next(game);
                })
            );
    }

    playerAttack(sessionId: number, x: number, y: number): Observable<AttackResult> {
        return this.http.post<AttackResult>(`${this.apiUrl}/attack`, {
            sessionId,
            x,
            y
        }).pipe(
            tap(result => {
                const current = this.currentGame.value;
                if (current) {
                    const cell = current.aiBoard.find(c => c.x === x && c.y === y);
                    if (cell) {
                        cell.isHit = true;
                        if (result.isHit) {
                            cell.shipId = result.shipId;

                            if (result.isSunk && result.shipId != null) {
                                if (!current.sunkShipIds) {
                                    current.sunkShipIds = [];
                                }
                                current.sunkShipIds.push(result.shipId);
                            }
                        }
                    }
                    this.currentGame.next(current);
                }
            })
        );
    }

    AIAttack(sessionId: number): Observable<AttackResult> {
        return this.http.post<AttackResult>(`${this.apiUrl}/ai-attack`, sessionId).pipe(
            tap(result => {
                const current = this.currentGame.value;
                if (current) {
                    const cell = current.playerBoard.find(c => c.x === result.x && c.y === result.y);
                    if (cell) {
                        cell.isHit = true;
                        if (result.isHit) cell.shipId = result.shipId;
                    }
                    this.currentGame.next(current);
                }
            })
        );
    }

    resetGame() {
        this.currentGame.next(null);
    }
}