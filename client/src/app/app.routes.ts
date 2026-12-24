import { Routes } from '@angular/router';
import { HomePage } from './home/home-page';

export const routes: Routes = [
  { path: '', component: HomePage, title: 'Planning Poker' },
  {
    path: 'room/:id',
    loadComponent: () => import('./room/room-page').then((m) => m.RoomPage),
    title: 'Planning Poker room',
  },
  { path: '**', redirectTo: '' },
];
