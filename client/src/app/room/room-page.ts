import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  computed,
  inject,
  input,
  signal,
} from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { RoomApi } from '../core/room-api';
import { CardDeck } from './card-deck';
import { ParticipantList } from './participant-list';
import { ResultsPanel } from './results-panel';
import { RoomStore } from './room-store';

const NAME_KEY = 'planning-poker.name';

type PageState = 'checking' | 'missing' | 'unreachable' | 'ready';

@Component({
  selector: 'app-room-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, RouterLink, CardDeck, ParticipantList, ResultsPanel],
  providers: [RoomStore],
  templateUrl: './room-page.html',
  styleUrl: './room-page.scss',
})
export class RoomPage implements OnInit {
  /** Bound from the route /room/:id. */
  readonly id = input.required<string>();

  protected readonly store = inject(RoomStore);
  private readonly api = inject(RoomApi);

  protected readonly page = signal<PageState>('checking');
  protected readonly joining = signal(false);
  protected readonly copied = signal(false);
  protected readonly name = new FormControl(localStorage.getItem(NAME_KEY) ?? '', {
    nonNullable: true,
    validators: [Validators.required, Validators.maxLength(30), Validators.pattern(/.*\S.*/)],
  });

  protected readonly joined = computed(() => this.store.myId() !== null);
  protected readonly link = computed(() => `${location.origin}/room/${this.id()}`);

  constructor() {
    inject(DestroyRef).onDestroy(() => void this.store.leave());
  }

  ngOnInit(): void {
    this.api.getRoom(this.id()).subscribe({
      next: () => this.page.set('ready'),
      error: (error: HttpErrorResponse) =>
        this.page.set(error.status === 404 ? 'missing' : 'unreachable'),
    });
  }

  protected async join(): Promise<void> {
    if (this.name.invalid || this.joining()) return;
    const name = this.name.value.trim();
    this.joining.set(true);
    const ok = await this.store.join(this.id(), name);
    this.joining.set(false);
    if (ok) localStorage.setItem(NAME_KEY, name);
  }

  protected async copyLink(): Promise<void> {
    await navigator.clipboard?.writeText(this.link());
    this.copied.set(true);
    setTimeout(() => this.copied.set(false), 2000);
  }
}
