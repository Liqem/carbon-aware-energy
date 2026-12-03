import { Routes } from '@angular/router';

// Each page loads on demand, so the first visit only downloads the code for the page being shown.
export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    title: 'Dashboard',
    loadComponent: () => import('./dashboard/dashboard').then((m) => m.Dashboard),
  },
  {
    path: 'planner',
    title: 'Planner',
    loadComponent: () => import('./planner/planner').then((m) => m.Planner),
  },
  {
    path: 'accuracy',
    title: 'Accuracy',
    loadComponent: () => import('./accuracy/accuracy').then((m) => m.Accuracy),
  },
  { path: '**', redirectTo: '' },
];
