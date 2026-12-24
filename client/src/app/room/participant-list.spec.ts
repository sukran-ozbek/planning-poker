import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ParticipantInfo } from '../core/poker-models';
import { ParticipantList } from './participant-list';

describe('ParticipantList', () => {
  let fixture: ComponentFixture<ParticipantList>;

  const people: ParticipantInfo[] = [
    { id: 'a', name: 'Ayşe', hasVoted: true },
    { id: 'm', name: 'Mehmet', hasVoted: false },
  ];

  const cards = () =>
    Array.from(fixture.nativeElement.querySelectorAll('[data-testid="card"]')).map((el) =>
      (el as HTMLElement).textContent?.trim(),
    );

  beforeEach(async () => {
    fixture = TestBed.createComponent(ParticipantList);
    fixture.componentRef.setInput('participants', people);
    fixture.componentRef.setInput('myId', 'm');
    await fixture.whenStable();
  });

  it('shows who has voted without showing any card before the reveal', () => {
    expect(cards()).toEqual(['✓', '…']);
    expect(fixture.nativeElement.textContent).not.toContain('13');
  });

  it('marks the current user', () => {
    const me = fixture.nativeElement.querySelector('.participant.me') as HTMLElement;
    expect(me.textContent).toContain('Mehmet');
    expect(me.textContent).toContain('(you)');
  });

  it('shows each played card after the reveal, and a dash for people who did not vote', async () => {
    fixture.componentRef.setInput('revealed', true);
    fixture.componentRef.setInput('cards', new Map([['a', '13']]));
    await fixture.whenStable();

    expect(cards()).toEqual(['13', '–']);
  });
});
