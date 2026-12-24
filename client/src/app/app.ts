import { Component } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink],
  template: `
    <nav class="topbar">
      <a routerLink="/" class="brand">🂠 Planning Poker</a>
      <a href="https://github.com/sukran-ozbek/planning-poker" class="muted" rel="noopener"
        >GitHub</a
      >
    </nav>
    <main class="container">
      <router-outlet />
    </main>
  `,
})
export class App {}
