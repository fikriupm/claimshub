import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ClaimsApi } from '../api/claims-api';
import { Notification } from '../api/models';
import { TimestampPipe } from '../shared/format';
import { ProblemAlert } from '../shared/problem-alert';
import { Remote } from '../shared/remote';

@Component({
  selector: 'app-notifications',
  imports: [RouterLink, TimestampPipe, ProblemAlert],
  template: `
    <h1>Notifications</h1>
    <p class="muted">Updates from officers on your claims, newest first.</p>

    <app-problem-alert [problem]="notifications.problem()" />
    @if (notifications.loading()) {
      <p class="muted" aria-live="polite">Loading notifications…</p>
    } @else if (notifications.value(); as list) {
      @if (list.length === 0) {
        <p class="empty">No notifications yet. You get one when an officer updates your claim.</p>
      } @else {
        <ul class="list">
          @for (notification of list; track notification.id) {
            <li>
              <a class="row" [routerLink]="['/claims', notification.claimId]">
                <span class="row-main">
                  <span class="row-title">{{ notification.message }}</span>
                  <span class="row-sub">{{ notification.createdAt | timestamp }}</span>
                </span>
              </a>
            </li>
          }
        </ul>
      }
    }
  `,
})
export class Notifications {
  protected readonly notifications = new Remote<Notification[]>();

  constructor() {
    this.notifications.load(inject(ClaimsApi).myNotifications());
  }
}
