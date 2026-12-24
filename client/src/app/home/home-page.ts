import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { RoomApi } from '../core/room-api';

@Component({
  selector: 'app-home-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule],
  template: `
    <section class="hero">
      <h1>Planning Poker</h1>
      <p class="muted">
        Estimate stories together in real time. No sign-up: create a room, share the link, vote.
      </p>
    </section>

    <div class="home-grid">
      <section class="panel">
        <h2>Start a session</h2>
        <p class="muted">You get a room code and an invite link to share with your team.</p>
        <button type="button" class="btn primary" [disabled]="creating()" (click)="createRoom()">
          {{ creating() ? 'Creating…' : 'Create a room' }}
        </button>
        @if (error()) {
          <p class="error" role="alert">{{ error() }}</p>
        }
      </section>

      <form class="panel" (ngSubmit)="joinRoom()">
        <h2>Join with a code</h2>
        <label for="code">Room code</label>
        <input id="code" [formControl]="code" placeholder="e.g. k7m2x9pq" autocomplete="off" />
        <button type="submit" class="btn" [disabled]="code.invalid">Join</button>
      </form>
    </div>
  `,
  styles: `
    .hero {
      text-align: center;
      margin: 2rem 0;
    }
    .hero h1 {
      font-size: 2.5rem;
      margin-bottom: 0.5rem;
    }
    .home-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(16rem, 1fr));
      gap: 1.25rem;
    }
    .panel {
      display: grid;
      gap: 0.75rem;
      align-content: start;
    }
    h2 {
      margin: 0;
    }
  `,
})
export class HomePage {
  private readonly api = inject(RoomApi);
  private readonly router = inject(Router);

  protected readonly creating = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly code = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required, Validators.pattern(/^\s*[a-zA-Z0-9]{8}\s*$/)],
  });

  protected createRoom(): void {
    this.creating.set(true);
    this.error.set(null);
    this.api.createRoom().subscribe({
      next: ({ id }) => void this.router.navigate(['/room', id]),
      error: () => {
        this.creating.set(false);
        this.error.set('Could not create a room. Please try again.');
      },
    });
  }

  protected joinRoom(): void {
    if (this.code.invalid) return;
    void this.router.navigate(['/room', this.code.value.trim().toLowerCase()]);
  }
}
