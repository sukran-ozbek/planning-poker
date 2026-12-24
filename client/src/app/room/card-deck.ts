import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { cardAriaLabel, cardLabel } from '../core/poker-models';

/** The row of cards to pick from. Picking the selected card again un-picks it. */
@Component({
  selector: 'app-card-deck',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="deck" role="group" aria-label="Your estimate">
      @for (card of cards(); track card) {
        <button
          type="button"
          class="poker-card"
          [class.selected]="card === selected()"
          [attr.aria-pressed]="card === selected()"
          [attr.aria-label]="ariaLabel(card)"
          [disabled]="disabled()"
          (click)="picked.emit(card)"
        >
          {{ label(card) }}
        </button>
      }
    </div>
  `,
  styleUrl: './card-deck.scss',
})
export class CardDeck {
  readonly cards = input.required<string[]>();
  readonly selected = input<string | null>(null);
  readonly disabled = input(false);
  readonly picked = output<string>();

  protected readonly label = cardLabel;
  protected readonly ariaLabel = cardAriaLabel;
}
