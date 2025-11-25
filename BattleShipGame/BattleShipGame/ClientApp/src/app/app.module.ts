import { NgModule } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { FormsModule } from '@angular/forms';
import { HttpClientModule } from '@angular/common/http';

import { AppComponent } from './app.component';
import { AppRoutingModule } from './app-routing.module';

import { GameBoardComponent } from './components/game-board/game-board.component';
import { GameService } from './services/game.service';
import { GameControlComponent } from './components/game-control/game-control.component';


@NgModule({
    declarations: [
        AppComponent,
        GameBoardComponent,
        GameControlComponent
    ],
    imports: [
        BrowserModule,
        FormsModule,
        HttpClientModule,
        AppRoutingModule
    ],
    providers: [GameService],
    bootstrap: [AppComponent]
})
export class AppModule { }