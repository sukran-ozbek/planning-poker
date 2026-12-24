import { InjectionToken } from '@angular/core';
import {
  HubConnection,
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
} from '@microsoft/signalr';
import { JoinRoomResponse, ParticipantInfo, RevealResult } from './poker-models';

/** Events the server pushes (see IPokerClient on the server). */
export interface PokerHubEvents {
  ParticipantJoined: (participant: ParticipantInfo) => void;
  ParticipantLeft: (participantId: string) => void;
  VoteStatusChanged: (participantId: string, hasVoted: boolean) => void;
  VotesRevealed: (result: RevealResult) => void;
  RoundStarted: (round: number) => void;
}

/**
 * The part of a SignalR connection the app uses. Keeping it this small lets the
 * tests replace the real connection with a fake.
 */
export interface PokerHub {
  start(): Promise<void>;
  stop(): Promise<void>;
  joinRoom(roomId: string, name: string): Promise<JoinRoomResponse>;
  castVote(card: string | null): Promise<void>;
  reveal(): Promise<void>;
  startNewRound(): Promise<void>;
  on<K extends keyof PokerHubEvents>(event: K, handler: PokerHubEvents[K]): void;
  onReconnecting(handler: () => void): void;
  onReconnected(handler: () => void): void;
  onClose(handler: (error?: Error) => void): void;
}

export const POKER_HUB_FACTORY = new InjectionToken<() => PokerHub>('POKER_HUB_FACTORY', {
  providedIn: 'root',
  factory: () => () => new SignalRPokerHub('/hubs/poker'),
});

export class SignalRPokerHub implements PokerHub {
  private readonly connection: HubConnection;

  constructor(url: string) {
    this.connection = new HubConnectionBuilder()
      .withUrl(url)
      // Retry quickly at first, then every 10 s; the room page shows "Reconnecting..." meanwhile.
      .withAutomaticReconnect([0, 1000, 2000, 5000, 10000, 10000, 10000])
      .configureLogging(LogLevel.Warning)
      .build();
  }

  start(): Promise<void> {
    return this.connection.start();
  }

  stop(): Promise<void> {
    return this.connection.state === HubConnectionState.Disconnected
      ? Promise.resolve()
      : this.connection.stop();
  }

  joinRoom(roomId: string, name: string): Promise<JoinRoomResponse> {
    return this.connection.invoke<JoinRoomResponse>('JoinRoom', roomId, name);
  }

  castVote(card: string | null): Promise<void> {
    return this.connection.invoke('CastVote', card);
  }

  reveal(): Promise<void> {
    return this.connection.invoke('Reveal');
  }

  startNewRound(): Promise<void> {
    return this.connection.invoke('StartNewRound');
  }

  on<K extends keyof PokerHubEvents>(event: K, handler: PokerHubEvents[K]): void {
    this.connection.on(event, handler as (...args: unknown[]) => void);
  }

  onReconnecting(handler: () => void): void {
    this.connection.onreconnecting(() => handler());
  }

  onReconnected(handler: () => void): void {
    this.connection.onreconnected(() => handler());
  }

  onClose(handler: (error?: Error) => void): void {
    this.connection.onclose(handler);
  }
}

/** SignalR prefixes server errors with "An unexpected error occurred invoking 'X' on the server. HubException: ". */
export function hubErrorMessage(error: unknown): string {
  const message = error instanceof Error ? error.message : String(error);
  const marker = 'HubException: ';
  const index = message.indexOf(marker);
  return index >= 0
    ? message.slice(index + marker.length)
    : 'Something went wrong. Please try again.';
}
