import { ComponentFixture, TestBed } from '@angular/core/testing';
import { RevealResult } from '../core/poker-models';
import { ResultsPanel } from './results-panel';

describe('ResultsPanel', () => {
  let fixture: ComponentFixture<ResultsPanel>;

  const text = (testId: string) =>
    (
      fixture.nativeElement.querySelector(`[data-testid="${testId}"]`) as HTMLElement | null
    )?.textContent?.trim();

  async function render(result: RevealResult) {
    fixture = TestBed.createComponent(ResultsPanel);
    fixture.componentRef.setInput('result', result);
    await fixture.whenStable();
  }

  it('shows the average, the suggested card and a bar per card', async () => {
    await render({
      votes: [
        { participantId: 'a', name: 'Ayşe', card: '3' },
        { participantId: 'm', name: 'Mehmet', card: '5' },
        { participantId: 'z', name: 'Zeynep', card: '5' },
      ],
      distribution: [
        { card: '3', count: 1 },
        { card: '5', count: 2 },
      ],
      average: 4.3,
      suggestedCard: '5',
      consensus: false,
    });

    expect(text('average')).toBe('4.3');
    expect(text('suggested')).toBe('5');
    expect(text('consensus')).toBeUndefined();

    const bars = Array.from(fixture.nativeElement.querySelectorAll('.bar')) as HTMLElement[];
    expect(bars.map((b) => b.style.width)).toEqual(['50%', '100%']);
  });

  it('celebrates a consensus', async () => {
    await render({
      votes: [
        { participantId: 'a', name: 'Ayşe', card: '8' },
        { participantId: 'm', name: 'Mehmet', card: '8' },
      ],
      distribution: [{ card: '8', count: 2 }],
      average: 8,
      suggestedCard: '8',
      consensus: true,
    });

    expect(text('consensus')).toContain('Everyone played 8');
  });

  it('says so when nobody voted', async () => {
    await render({
      votes: [],
      distribution: [],
      average: null,
      suggestedCard: null,
      consensus: false,
    });

    expect(fixture.nativeElement.textContent).toContain('Nobody voted this round.');
  });
});
