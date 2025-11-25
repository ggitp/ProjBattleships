// game-control.component.ts
import { Component, Output, EventEmitter } from '@angular/core';

@Component({
    selector: 'app-game-control',
    template: `
    <div class="start-button-container">
      <button class="start-game-btn" (click)="startGame()">
        Start New Game
      </button>

      <button class="start-game-btn replay-btn" (click)="replayLastGame()">
        Replay Last Game
      </button>
    </div>
  `,
    styleUrls: ['./game-control.component.css']
})
export class GameControlComponent {
    @Output() start = new EventEmitter<void>();
    @Output() finishSetup = new EventEmitter<void>();
    @Output() replay = new EventEmitter<void>();

    gameStarted = false;
    gamePhase: 'setup' | 'battle' | 'gameover' = 'setup';

    startGame() {
        this.gameStarted = true;
        this.start.emit();
    }

    completeSetup() {
        this.gamePhase = 'battle';
        this.finishSetup.emit();
    }

    replayLastGame() {
        this.replay.emit();
    }
}