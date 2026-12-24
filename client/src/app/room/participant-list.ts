import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { ParticipantInfo, cardLabel } from '../core/poker-models';

/**
 * Everyone at the table. Before the reveal a participant shows only "voted" or "thinking";
 * after it, the card they played.
 */
@Component({
  selector: 'app-participant-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <ul class="participants" aria-label="Participants">
      @for (p of participants(); track p.id) {
        <li class="participant" [class.me]="p.id === myId()">
          <span class="name">
            {{ p.name }}
            @if (p.id === myId()) {
              <span class="you">(you)</span>
            }
          </span>
          @if (revealed()) {
            <span class="mini-card revealed" data-testid="card">{{ revealedCard(p.id) }}</span>
          } @else if (p.hasVoted) {
            <span class="mini-card voted" data-testid="card" aria-label="Voted">✓</span>
          } @else {
            <span class="mini-card waiting" data-testid="card" aria-label="Thinking">…</span>
          }
        </li>
      }
    </ul>
  `,
  styleUrl: './participant-list.scss',
})
export class ParticipantList {
  readonly participants = input.required<ParticipantInfo[]>();
  readonly myId = input<string | null>(null);
  readonly revealed = input(false);
  /** Card per participant id; only filled after the reveal. */
  readonly cards = input<ReadonlyMap<string, string>>(new Map());

  protected revealedCard(id: string): string {
    const card = this.cards().get(id);
    return card ? cardLabel(card) : '–';
  }
}
