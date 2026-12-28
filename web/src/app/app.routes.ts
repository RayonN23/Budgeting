import { Routes } from '@angular/router';
import { whenSignedIn, whenSignedOut } from './core/session';

export const routes: Routes = [
  {
    path: 'sign-in',
    title: 'Sign in',
    canActivate: [whenSignedOut],
    loadComponent: () => import('./auth/sign-in').then((file) => file.SignIn),
  },
  {
    path: 'create-account',
    title: 'Create an account',
    canActivate: [whenSignedOut],
    loadComponent: () => import('./auth/create-account').then((file) => file.CreateAccount),
  },
  {
    path: '',
    canActivate: [whenSignedIn],
    loadComponent: () => import('./shell/shell').then((file) => file.Shell),
    children: [
      {
        path: '',
        pathMatch: 'full',
        loadComponent: () => import('./overview/overview-page').then((file) => file.OverviewPage),
      },
      {
        path: 'transactions',
        title: 'Transactions',
        loadComponent: () => import('./transactions/transactions-page').then((file) => file.TransactionsPage),
      },
      {
        path: 'import',
        title: 'Import a statement',
        loadComponent: () => import('./import/import-page').then((file) => file.ImportPage),
      },
      {
        path: 'pay-and-bills',
        title: 'Pay and bills',
        loadComponent: () => import('./schedule/schedule-page').then((file) => file.SchedulePage),
      },
      {
        path: 'goals',
        title: 'Goals',
        loadComponent: () => import('./goals/goals-page').then((file) => file.GoalsPage),
      },
      {
        path: 'investments',
        title: 'Investments',
        loadComponent: () => import('./investments/investments-page').then((file) => file.InvestmentsPage),
      },
      {
        path: 'retirement',
        title: 'Retirement',
        loadComponent: () => import('./retirement/retirement-page').then((file) => file.RetirementPage),
      },
      {
        path: 'accounts',
        title: 'Accounts',
        loadComponent: () => import('./accounts/accounts-page').then((file) => file.AccountsPage),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
