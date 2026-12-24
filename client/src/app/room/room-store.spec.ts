import { TestBed } from '@angular/core/testing';
import { POKER_HUB_FACTORY, PokerHub, PokerHubEvents } from '../core/poker-hub';
import { JoinRoomResponse } from '../core/poker-models';
import { RoomStore } from './room-store';

/** In-memory stand-in for the SignalR connection: records calls and lets a test push server events. */
class FakeHub implements PokerHub {
  readonly calls: [string, ...unknown[]][] = [];
  private readonly handlers = new Map<string, (...args: never[]) => void>();
  private reconnecting = () => {};
  private reconnected = () => {};
  failNextInvoke: string | null = null;
  joinResponse: JoinRoomResponse = {
    participantId: 'me',
    room: {
      id: 'abcd2345',
      round: 1,
      isRevealed: false,
      deck: ['1', '2', '3', '5', '8', '?', 'coffee'],
      participants: [
        { id: 'me', name: 'Ayşe', hasVoted: false },
        { id: 'm', name: 'Mehmet', hasVoted: false },
      ],
      result: null,
    },
  };

  start = async () => void this.calls.push(['start']);
  stop = async () => void this.calls.push(['stop']);
  joinRoom = async (roomId: string, name: string) => {
    this.calls.push(['joinRoom', roomId, name]);
    this.throwIfFailing();
    return structuredClone(this.joinResponse);
  };
  castVote = async (card: string | null) => {
    this.calls.push(['castVote', card]);
    this.throwIfFailing();
  };
  reveal = async () => void this.calls.push(['reveal']);
  startNewRound = async () => void this.calls.push(['startNewRound']);

  on<K extends keyof PokerHubEvents>(event: K, handler: PokerHubEvents[K]): void {
    this.handlers.set(event, handler as (...args: never[]) => void);
  }
  onReconnecting(handler: () => void) {
    this.reconnecting = handler;
  }
  onReconnected(handler: () => void) {
    this.reconnected = handler;
  }
  onClose() {}

  emit<K extends keyof PokerHubEvents>(event: K, ...args: Parameters<PokerHubEvents[K]>) {
    (this.handlers.get(event) as (...a: unknown[]) => void)(...args);
  }
  simulateReconnect() {
    this.reconnecting();
    this.reconnected();
  }

  private throwIfFailing() {
    if (this.failNextInvoke) {
      const message = this.failNextInvoke;
      this.failNextInvoke = null;
      throw new Error(
        `An unexpected error occurred invoking on the server. HubException: ${message}`,
      );
    }
  }
}

describe('RoomStore', () => {
  let hub: FakeHub;
  let store: RoomStore;

  beforeEach(() => {
    hub = new FakeHub();
    TestBed.configureTestingModule({
      providers: [RoomStore, { provide: POKER_HUB_FACTORY, useValue: () => hub }],
    });
    store = TestBed.inject(RoomStore);
  });

  it('starts from the snapshot JoinRoom returns', async () => {
    expect(await store.join('abcd2345', 'Ayşe')).toBe(true);

    expect(hub.calls.slice(0, 2)).toEqual([['start'], ['joinRoom', 'abcd2345', 'Ayşe']]);
    expect(store.status()).toBe('joined');
    expect(store.myId()).toBe('me');
    expect(store.participants().map((p) => p.name)).toEqual(['Ayşe', 'Mehmet']);
  });

  it('shows the server message and stops the connection when joining fails', async () => {
    hub.failNextInvoke = "Room 'abcd2345' was not found.";

    expect(await store.join('abcd2345', 'Ayşe')).toBe(false);

    expect(store.error()).toBe("Room 'abcd2345' was not found.");
    expect(store.status()).toBe('idle');
    expect(hub.calls.at(-1)).toEqual(['stop']);
  });

  it('plays a card, and clicking it again takes it back', async () => {
    await store.join('abcd2345', 'Ayşe');

    await store.vote('5');
    expect(store.myVote()).toBe('5');
    await store.vote('5');
    expect(store.myVote()).toBeNull();

    expect(hub.calls.filter((c) => c[0] === 'castVote')).toEqual([
      ['castVote', '5'],
      ['castVote', null],
    ]);
  });

  it('puts the previous card back when the server rejects a vote', async () => {
    await store.join('abcd2345', 'Ayşe');
    await store.vote('3');
    hub.failNextInvoke = 'The cards are already revealed.';

    await store.vote('8');

    expect(store.myVote()).toBe('3');
    expect(store.error()).toBe('The cards are already revealed.');
  });

  it('applies join, leave and vote events from the hub', async () => {
    await store.join('abcd2345', 'Ayşe');

    hub.emit('ParticipantJoined', { id: 'z', name: 'Zeynep', hasVoted: false });
    hub.emit('VoteStatusChanged', 'm', true);
    hub.emit('ParticipantLeft', 'me-not-here');
    hub.emit('ParticipantLeft', 'z');

    expect(store.participants()).toEqual([
      { id: 'me', name: 'Ayşe', hasVoted: false },
      { id: 'm', name: 'Mehmet', hasVoted: true },
    ]);
    expect(store.votedCount()).toBe(1);
    expect(store.canReveal()).toBe(true);
    expect(store.everyoneVoted()).toBe(false);
  });

  it('shows results after the reveal and clears everything for a new round', async () => {
    await store.join('abcd2345', 'Ayşe');
    await store.vote('3');
    hub.emit('VoteStatusChanged', 'me', true);

    hub.emit('VotesRevealed', {
      votes: [{ participantId: 'me', name: 'Ayşe', card: '3' }],
      distribution: [{ card: '3', count: 1 }],
      average: 3,
      suggestedCard: '3',
      consensus: true,
    });
    expect(store.isRevealed()).toBe(true);
    expect(store.canVote()).toBe(false);
    expect(store.revealedCards().get('me')).toBe('3');

    hub.emit('RoundStarted', 2);
    expect(store.round()).toBe(2);
    expect(store.result()).toBeNull();
    expect(store.myVote()).toBeNull();
    expect(store.participants().every((p) => !p.hasVoted)).toBe(true);
  });

  it('rejoins after a reconnect and plays my card again', async () => {
    await store.join('abcd2345', 'Ayşe');
    await store.vote('8');
    hub.calls.length = 0;

    hub.simulateReconnect();
    await vi.waitFor(() => expect(store.status()).toBe('joined'));

    expect(hub.calls).toEqual([
      ['joinRoom', 'abcd2345', 'Ayşe'],
      ['castVote', '8'],
    ]);
    expect(store.myVote()).toBe('8');
  });
});
