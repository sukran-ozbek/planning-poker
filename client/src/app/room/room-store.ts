import { Injectable, computed, inject, signal } from '@angular/core';
import { POKER_HUB_FACTORY, PokerHub, hubErrorMessage } from '../core/poker-hub';
import { ParticipantInfo, RevealResult, RoomState } from '../core/poker-models';

export type ConnectionStatus = 'idle' | 'connecting' | 'joined' | 'reconnecting' | 'disconnected';

/**
 * State of one room page, kept in signals. The server is the source of truth: the store
 * starts from the snapshot JoinRoom returns and then applies each event the hub pushes.
 * Provided by the room page, so leaving the page drops the state and the connection.
 */
@Injectable()
export class RoomStore {
  private readonly createHub = inject(POKER_HUB_FACTORY);
  private hub: PokerHub | null = null;
  private roomId = '';
  private name = '';

  readonly status = signal<ConnectionStatus>('idle');
  readonly error = signal<string | null>(null);
  readonly myId = signal<string | null>(null);
  readonly round = signal(1);
  readonly deck = signal<string[]>([]);
  readonly participants = signal<ParticipantInfo[]>([]);
  readonly isRevealed = signal(false);
  readonly result = signal<RevealResult | null>(null);
  /** My own card. Only this browser knows it until the reveal. */
  readonly myVote = signal<string | null>(null);

  readonly votedCount = computed(() => this.participants().filter((p) => p.hasVoted).length);
  readonly everyoneVoted = computed(
    () => this.participants().length > 0 && this.votedCount() === this.participants().length,
  );
  readonly canVote = computed(() => this.status() === 'joined' && !this.isRevealed());
  readonly canReveal = computed(
    () => this.status() === 'joined' && !this.isRevealed() && this.votedCount() > 0,
  );

  /** Card played by each participant, filled in only after the reveal. */
  readonly revealedCards = computed(() => {
    const cards = new Map<string, string>();
    for (const vote of this.result()?.votes ?? []) cards.set(vote.participantId, vote.card);
    return cards;
  });

  async join(roomId: string, name: string): Promise<boolean> {
    this.roomId = roomId;
    this.name = name;
    this.error.set(null);
    this.status.set('connecting');

    const hub = this.createHub();
    this.hub = hub;
    this.subscribe(hub);

    try {
      await hub.start();
      this.applySnapshot(await hub.joinRoom(roomId, name));
      this.status.set('joined');
      return true;
    } catch (error) {
      this.error.set(hubErrorMessage(error));
      this.status.set('idle');
      this.hub = null;
      await hub.stop();
      return false;
    }
  }

  /** Plays a card; clicking the selected card again takes it back. */
  async vote(card: string): Promise<void> {
    if (!this.hub || !this.canVote()) return;

    const previous = this.myVote();
    const next = previous === card ? null : card;
    this.myVote.set(next); // optimistic: the card lifts at once
    try {
      await this.hub.castVote(next);
    } catch (error) {
      this.myVote.set(previous);
      this.error.set(hubErrorMessage(error));
    }
  }

  async reveal(): Promise<void> {
    await this.run((hub) => hub.reveal());
  }

  async startNewRound(): Promise<void> {
    await this.run((hub) => hub.startNewRound());
  }

  async leave(): Promise<void> {
    const hub = this.hub;
    this.hub = null;
    this.status.set('idle');
    await hub?.stop();
  }

  private subscribe(hub: PokerHub): void {
    hub.on('ParticipantJoined', (participant) =>
      this.participants.update((list) =>
        list.some((p) => p.id === participant.id) ? list : [...list, participant],
      ),
    );
    hub.on('ParticipantLeft', (id) =>
      this.participants.update((list) => list.filter((p) => p.id !== id)),
    );
    hub.on('VoteStatusChanged', (id, hasVoted) =>
      this.participants.update((list) => list.map((p) => (p.id === id ? { ...p, hasVoted } : p))),
    );
    hub.on('VotesRevealed', (result) => {
      this.isRevealed.set(true);
      this.result.set(result);
    });
    hub.on('RoundStarted', (round) => {
      this.round.set(round);
      this.isRevealed.set(false);
      this.result.set(null);
      this.myVote.set(null);
      this.participants.update((list) => list.map((p) => ({ ...p, hasVoted: false })));
    });

    hub.onReconnecting(() => this.status.set('reconnecting'));
    hub.onReconnected(() => void this.rejoin(hub));
    hub.onClose(() => {
      if (this.hub === hub) this.status.set('disconnected');
    });
  }

  /**
   * After a reconnect the server sees a new connection, and it removed the old one (and its vote)
   * when it dropped. Join again under the same name and put my card back if the round is still open.
   */
  private async rejoin(hub: PokerHub): Promise<void> {
    const myCard = this.myVote();
    const round = this.round();
    try {
      const response = await hub.joinRoom(this.roomId, this.name);
      this.applySnapshot(response);
      if (myCard && !response.room.isRevealed && response.room.round === round) {
        await hub.castVote(myCard);
        this.myVote.set(myCard);
      }
      this.status.set('joined');
    } catch (error) {
      this.error.set(hubErrorMessage(error));
      this.status.set('disconnected');
    }
  }

  private applySnapshot({ participantId, room }: { participantId: string; room: RoomState }): void {
    this.myId.set(participantId);
    this.round.set(room.round);
    this.deck.set(room.deck);
    this.participants.set(room.participants);
    this.isRevealed.set(room.isRevealed);
    this.result.set(room.result);
    this.myVote.set(null);
  }

  private async run(action: (hub: PokerHub) => Promise<void>): Promise<void> {
    if (!this.hub || this.status() !== 'joined') return;
    this.error.set(null);
    try {
      await action(this.hub);
    } catch (error) {
      this.error.set(hubErrorMessage(error));
    }
  }
}
