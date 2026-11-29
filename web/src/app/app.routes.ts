import { inject } from '@angular/core';
import { ActivatedRouteSnapshot, Routes } from '@angular/router';
import { NewClaim } from './claimant/new-claim';
import { Notifications } from './claimant/notifications';
import { ClaimDetail } from './claims/claim-detail';
import { ClaimsPage } from './claims/claims-page';
import { Reports } from './officer/reports';
import { roleGuard } from './session/role.guard';
import { Session } from './session/session';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: () => (inject(Session).isOfficer() ? 'queue' : 'claims') },

  { path: 'claims', component: ClaimsPage, data: { list: 'mine' }, canMatch: [roleGuard('Claimant')], title: 'My claims' },
  { path: 'claims/new', component: NewClaim, canMatch: [roleGuard('Claimant')], title: 'Submit a claim' },
  { path: 'notifications', component: Notifications, canMatch: [roleGuard('Claimant')], title: 'Notifications' },

  { path: 'queue', component: ClaimsPage, data: { list: 'queue' }, canMatch: [roleGuard('Officer')], title: 'Queue' },
  { path: 'assigned', component: ClaimsPage, data: { list: 'assigned' }, canMatch: [roleGuard('Officer')], title: 'My claims' },
  { path: 'reports', component: Reports, canMatch: [roleGuard('Officer')], title: 'Reports' },

  { path: 'claims/:id', component: ClaimDetail, title: (route: ActivatedRouteSnapshot) => `Claim #${route.paramMap.get('id')}` },
  { path: '**', redirectTo: '' },
];
