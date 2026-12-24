// Mirrors the server's DTOs (PlanningPoker.Api/Rooms and Hubs). SignalR sends camelCase JSON.

export const UNSURE = '?';
export const COFFEE = 'coffee';

export interface ParticipantInfo {
  id: string;
  name: string;
  hasVoted: boolean;
}

export interface RevealedVote {
  participantId: string;
  name: string;
  card: string;
}

export interface CardCount {
  card: string;
  count: number;
}

export interface RevealResult {
  votes: RevealedVote[];
  distribution: CardCount[];
  average: number | null;
  suggestedCard: string | null;
  consensus: boolean;
}

export interface RoomState {
  id: string;
  round: number;
  isRevealed: boolean;
  deck: string[];
  participants: ParticipantInfo[];
  result: RevealResult | null;
}

export interface JoinRoomResponse {
  participantId: string;
  room: RoomState;
}

export interface RoomSummary {
  id: string;
  participantCount: number;
  round: number;
  isRevealed: boolean;
}

/** What a card shows on screen: "coffee" is drawn as a cup. */
export function cardLabel(card: string): string {
  return card === COFFEE ? '☕' : card;
}

/** Spoken label for screen readers. */
export function cardAriaLabel(card: string): string {
  if (card === COFFEE) return 'Coffee break';
  if (card === UNSURE) return 'Not sure';
  return `${card} points`;
}
