// Match the API DTOs. Money is a number from the server; the app only displays it.

export type ClaimStatus = 'Submitted' | 'UnderReview' | 'AwaitingInfo' | 'Settled' | 'Rejected';
export type PolicyType = 'Motor' | 'Property';
export type UserRole = 'Claimant' | 'Officer';

export interface ClaimSummary {
  id: number;
  policyNumber: string;
  market: string;
  type: PolicyType;
  currency: string;
  status: ClaimStatus;
  /** Date only, "YYYY-MM-DD". Show as is; never parse with Date. */
  incidentDate: string;
  submittedAt: string;
}

export interface StatusChange {
  from: ClaimStatus | null;
  to: ClaimStatus;
  changedByUserId: number;
  changedAt: string;
}

export interface InformationRequest {
  id: number;
  question: string;
  askedAt: string;
  answer: string | null;
  answeredAt: string | null;
}

export interface ClaimDetail extends ClaimSummary {
  policyId: number;
  description: string;
  assignedOfficerId: number | null;
  /** Null for claimants: the reserve is the insurer's internal estimate. */
  reserveAmount: number | null;
  settlementAmount: number | null;
  rejectionReason: string | null;
  timeline: StatusChange[];
  informationRequests: InformationRequest[];
}

export interface Policy {
  id: number;
  policyNumber: string;
  market: string;
  type: PolicyType;
  currency: string;
}

export interface Notification {
  id: number;
  claimId: number;
  message: string;
  createdAt: string;
}

export interface OfficerWorkload {
  officerId: number;
  officerName: string;
  openClaims: number;
  closedClaims: number;
  oldestOpenClaimAgeDays: number | null;
}

export interface Exposure {
  market: string;
  type: PolicyType;
  currency: string;
  openClaims: number;
  totalReserve: number;
}

export interface SubmitClaimRequest {
  policyId: number;
  description: string;
  incidentDate: string;
}
