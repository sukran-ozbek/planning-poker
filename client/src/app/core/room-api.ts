import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { RoomSummary } from './poker-models';

@Injectable({ providedIn: 'root' })
export class RoomApi {
  private readonly http = inject(HttpClient);

  createRoom(): Observable<{ id: string }> {
    return this.http.post<{ id: string }>('/api/rooms', null);
  }

  getRoom(id: string): Observable<RoomSummary> {
    return this.http.get<RoomSummary>(`/api/rooms/${encodeURIComponent(id)}`);
  }
}
