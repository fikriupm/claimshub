import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ClaimSummary } from '../api/models';
import { TimestampPipe } from './format';
import { StatusBadge } from './status-badge';

@Component({
  selector: 'app-claim-list',
  imports: [RouterLink, StatusBadge, TimestampPipe],
  template: `
    @if (claims().length === 0) {
      <p class="empty">{{ emptyText() }}</p>
    } @else {
      <ul class="list">
        @for (claim of claims(); track claim.id) {
          <li>
            <a class="row" [routerLink]="['/claims', claim.id]">
              <span class="row-main">
                <span class="row-title">
                  Claim #{{ claim.id }} · <span class="nowrap">{{ claim.policyNumber }}</span>
                </span>
                <span class="row-sub">
                  {{ claim.type }} · {{ claim.market }} ·
                  <span class="nowrap">Incident {{ claim.incidentDate }}</span> ·
                  <span class="nowrap">Submitted {{ claim.submittedAt | timestamp }}</span>
                </span>
              </span>
              <app-status-badge [status]="claim.status" />
            </a>
          </li>
        }
      </ul>
    }
  `,
})
export class ClaimList {
  readonly claims = input.required<ClaimSummary[]>();
  readonly emptyText = input('No claims.');
}
