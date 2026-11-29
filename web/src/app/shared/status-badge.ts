import { Component, input } from '@angular/core';
import { ClaimStatus } from '../api/models';
import { StatusLabelPipe } from './format';

// The label always says the status in words. Color only supports it.
@Component({
  selector: 'app-status-badge',
  imports: [StatusLabelPipe],
  template: `<span class="badge" [attr.data-status]="status()">{{ status() | statusLabel }}</span>`,
})
export class StatusBadge {
  readonly status = input.required<ClaimStatus>();
}
