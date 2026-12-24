import { ComponentFixture, TestBed } from '@angular/core/testing';
import { CardDeck } from './card-deck';

describe('CardDeck', () => {
  let fixture: ComponentFixture<CardDeck>;

  const buttons = () =>
    Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[];

  beforeEach(async () => {
    fixture = TestBed.createComponent(CardDeck);
    fixture.componentRef.setInput('cards', ['1', '2', '3', '?', 'coffee']);
    await fixture.whenStable();
  });

  it('renders one button per card and draws coffee as a cup', () => {
    expect(buttons().map((b) => b.textContent?.trim())).toEqual(['1', '2', '3', '?', '☕']);
    expect(buttons()[4].getAttribute('aria-label')).toBe('Coffee break');
  });

  it('emits the card that was clicked', () => {
    const picked: string[] = [];
    fixture.componentInstance.picked.subscribe((card) => picked.push(card));

    buttons()[2].click();

    expect(picked).toEqual(['3']);
  });

  it('marks only the selected card as pressed', async () => {
    fixture.componentRef.setInput('selected', '2');
    await fixture.whenStable();

    const pressed = buttons().map((b) => b.getAttribute('aria-pressed'));
    expect(pressed).toEqual(['false', 'true', 'false', 'false', 'false']);
    expect(buttons()[1].classList).toContain('selected');
  });

  it('disables every card when voting is closed', async () => {
    fixture.componentRef.setInput('disabled', true);
    await fixture.whenStable();

    expect(buttons().every((b) => b.disabled)).toBe(true);
  });
});
