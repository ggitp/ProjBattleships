export interface GameState {
    sessionId: number;
    playerBoard: BoardCell[];
    aiBoard: BoardCell[];
    sunkShipIds?: number[];
    gamePhase: 'setup' | 'battle' | 'gameover';
    currentPlayer: 'human' | 'ai';
    playerWon?: boolean;
}

export interface BoardCell {
    x: number;
    y: number;
    shipId?: number;
    shipType?: ShipType | string;
    isHit: boolean;
}

export interface AttackResult {
    isValid: boolean;
    isHit: boolean;
    isSunk: boolean;
    gameOver: boolean;
    playerWon?: boolean;
    shipId?: number;
    shipType?: ShipType;
    x: number;
    y: number;
    currentPlayer: 'human' | 'ai';
}

export interface ShipPlacement {
    shipType: ShipType;
    x: number;
    y: number;
    isHorizontal: boolean;
}

export enum ShipType {
    Carrier = 5,
    Battleship = 4,
    Cruiser = 3,
    Destroyer = 2

}

export interface GameMove {
    gameSessionId: number;
    moveNumber: number;
    isPlayerMove: boolean;
    x: number;
    y: number;
    isHit: boolean;
    isSunk: boolean;
    shipType?: ShipType | string;
    timestampUtc: string;
}