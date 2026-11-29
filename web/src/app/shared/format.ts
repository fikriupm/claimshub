import { Pipe, PipeTransform } from '@angular/core';
import { ClaimStatus } from '../api/models';

// Display only. The app never calculates money.
const moneyFormat = new Intl.NumberFormat('en-GB', { minimumFractionDigits: 2, maximumFractionDigits: 2 });

// One timestamp format everywhere, in the browser's time zone: "29 Nov 2026, 11:30".
const timestampFormat = new Intl.DateTimeFormat('en-GB', {
  day: 'numeric',
  month: 'short',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
});

export const STATUS_LABELS: Record<ClaimStatus, string> = {
  Submitted: 'Submitted',
  UnderReview: 'Under review',
  AwaitingInfo: 'Waiting for answer',
  Settled: 'Settled',
  Rejected: 'Rejected',
};

@Pipe({ name: 'money' })
export class MoneyPipe implements PipeTransform {
  transform(amount: number | null, currency: string): string {
    return amount === null ? '—' : `${moneyFormat.format(amount)} ${currency}`;
  }
}

/** For UTC timestamps only. IncidentDate is a date only and is shown as stored. */
@Pipe({ name: 'timestamp' })
export class TimestampPipe implements PipeTransform {
  transform(isoUtc: string | null): string {
    return isoUtc === null ? '—' : timestampFormat.format(new Date(isoUtc));
  }
}

@Pipe({ name: 'statusLabel' })
export class StatusLabelPipe implements PipeTransform {
  transform(status: ClaimStatus): string {
    return STATUS_LABELS[status];
  }
}
