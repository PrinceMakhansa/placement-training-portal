import { adminApiClient, apiClient } from "@/shared/api/client";
import type { CreateQuestionPayload } from "@/features/admin/types";
import type { PaginationMeta } from "@/features/questions/types";
import type {
  AdminContribution,
  ContributionCreated,
  ContributionStatus,
  MyContribution,
} from "./types";

type Envelope<T> = { data: T };
type ListEnvelope<T> = { data: T[]; meta: PaginationMeta };

export async function submitContribution(
  payload: CreateQuestionPayload
): Promise<ContributionCreated> {
  const response = await apiClient.post<Envelope<ContributionCreated>>(
    "/contributions",
    { ...payload, status: "pending", source: "community" }
  );
  return response.data.data;
}

export async function fetchMyContributions(
  page = 1,
  pageSize = 20
): Promise<ListEnvelope<MyContribution>> {
  const response = await apiClient.get<ListEnvelope<MyContribution>>(
    "/me/contributions",
    { params: { page, pageSize } }
  );
  return response.data;
}

export async function fetchAdminContributions(
  status: ContributionStatus | "all",
  page = 1,
  pageSize = 20
): Promise<ListEnvelope<AdminContribution>> {
  const response = await adminApiClient.get<ListEnvelope<AdminContribution>>(
    "/admin/contributions",
    { params: { status, page, pageSize } }
  );
  return response.data;
}

export async function reviewContribution(
  id: number,
  action: "approve" | "reject",
  note?: string
): Promise<void> {
  await adminApiClient.put(`/admin/contributions/${id}`, { action, note: note ?? null });
}
