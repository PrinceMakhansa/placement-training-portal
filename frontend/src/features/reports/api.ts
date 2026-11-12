import { apiClient, adminApiClient } from "@/shared/api/client";
import type { AdminQuestionReport, MyQuestionReport, ReportReason } from "./types";

type Envelope<T> = { data: T };
type ListEnvelope<T> = {
  data: T[];
  meta: { total: number; page: number; pageSize: number };
};

export async function createQuestionReport(
  questionId: number,
  reason: ReportReason,
  details: string | null,
): Promise<{ id: number; status: string }> {
  const response = await apiClient.post<Envelope<{ id: number; status: string }>>(
    `/questions/${questionId}/reports`,
    { reason, details },
  );
  return response.data.data;
}

export async function fetchMyReports(): Promise<MyQuestionReport[]> {
  const response = await apiClient.get<Envelope<MyQuestionReport[]>>("/me/reports");
  return response.data.data;
}

export async function fetchAdminReports(params: {
  status?: string;
  reason?: string;
  page?: number;
  pageSize?: number;
}): Promise<ListEnvelope<AdminQuestionReport>> {
  const response = await adminApiClient.get<ListEnvelope<AdminQuestionReport>>("/admin/reports", {
    params,
  });
  return response.data;
}

export async function updateReportStatus(
  reportId: number,
  status: "resolved" | "dismissed",
): Promise<void> {
  await adminApiClient.put(`/admin/reports/${reportId}`, { status });
}
