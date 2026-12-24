import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { RevealResult, cardLabel } from '../core/poker-models';

/** Average, suggested card and how the votes spread over the deck. */
@Component({
  selector: 'app-results-panel',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @let r = result();
    <section class="results" aria-live="polite" aria-label="Results">
      @if (r.votes.length === 0) {
        <p class="empty">Nobody voted this round.</p>
      } @else {
        <div class="stats">
          <div class="stat">
            <span class="label">Average</span>
            <span class="value" data-testid="average">{{ r.average ?? '–' }}</span>
          </div>
          <div class="stat">
            <span class="label">Suggested</span>
            <span class="value" data-testid="suggested">{{ r.suggestedCard ?? '–' }}</span>
          </div>
          <div class="stat">
            <span class="label">Votes</span>
            <span class="value">{{ r.votes.length }}</span>
          </div>
        </div>

        @if (r.consensus) {
          <p class="consensus" data-testid="consensus">
            Consensus! Everyone played {{ r.suggestedCard }}.
          </p>
        }

        <ul class="distribution" aria-label="Vote distribution">
          @for (item of r.distribution; track item.card) {
            <li>
              <span class="bar-label">{{ label(item.card) }}</span>
              <span class="bar" [style.width.%]="(item.count / maxCount()) * 100"></span>
              <span class="bar-count">{{ item.count }}</span>
            </li>
          }
        </ul>
      }
    </section>
  `,
  styleUrl: './results-panel.scss',
})
export class ResultsPanel {
  readonly result = input.required<RevealResult>();

  protected readonly maxCount = computed(() =>
    Math.max(1, ...this.result().distribution.map((d) => d.count)),
  );
  protected readonly label = cardLabel;
}
