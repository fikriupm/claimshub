import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import {
  ClaimDetail,
  ClaimSummary,
  Exposure,
  Notification,
  OfficerWorkload,
  Policy,
  SubmitClaimRequest,
} from './models';

export type ClaimListKind = 'mine' | 'queue' | 'assigned';

@Injectable({ providedIn: 'root' })
export class ClaimsApi {
  private readonly http = inject(HttpClient);

  listClaims(kind: ClaimListKind) {
    return this.http.get<ClaimSummary[]>(`/api/claims/${kind}`);
  }

  getClaim(id: number) {
    return this.http.get<ClaimDetail>(`/api/claims/${id}`);
  }

  submitClaim(request: SubmitClaimRequest) {
    return this.http.post<ClaimDetail>('/api/claims', request);
  }

  answer(id: number, answer: string) {
    return this.http.post<ClaimDetail>(`/api/claims/${id}/answer`, { answer });
  }

  pickUp(id: number) {
    return this.http.post<ClaimDetail>(`/api/claims/${id}/pickup`, null);
  }

  setReserve(id: number, amount: number) {
    return this.http.put<ClaimDetail>(`/api/claims/${id}/reserve`, { amount });
  }

  askQuestion(id: number, question: string) {
    return this.http.post<ClaimDetail>(`/api/claims/${id}/questions`, { question });
  }

  settle(id: number, amount: number) {
    return this.http.post<ClaimDetail>(`/api/claims/${id}/settle`, { amount });
  }

  reject(id: number, reason: string) {
    return this.http.post<ClaimDetail>(`/api/claims/${id}/reject`, { reason });
  }

  myPolicies() {
    return this.http.get<Policy[]>('/api/policies/mine');
  }

  myNotifications() {
    return this.http.get<Notification[]>('/api/notifications/mine');
  }

  workload() {
    return this.http.get<OfficerWorkload[]>('/api/reports/workload');
  }

  exposure() {
    return this.http.get<Exposure[]>('/api/reports/exposure');
  }
}
