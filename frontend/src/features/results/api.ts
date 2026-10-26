import { apiClient } from "@/shared/api/client";
import type { AttemptHistoryItem, FullAttemptResult, MeStats } from "./types";

type ApiResponseWrapper<T> = {
  data: T;
  meta?: { total: number; page: number; pageSize: number };
};

export async function fetchAttemptResult(attemptId: number): Promise<FullAttemptResult> {
  const response = await apiClient.get<ApiResponseWrapper<FullAttemptResult>>(
    `/attempts/${attemptId}`,
  );
  return response.data.data;
}

export async function fetchMyAttempts(
  page = 1,
  pageSize = 20,
): Promise<{ items: AttemptHistoryItem[]; total: number; page: number; pageSize: number }> {
  const response = await apiClient.get<ApiResponseWrapper<AttemptHistoryItem[]>>("/me/attempts", {
    params: { page, pageSize },
  });
  return {
    items: response.data.data,
    total: response.data.meta?.total ?? response.data.data.length,
    page: response.data.meta?.page ?? page,
    pageSize: response.data.meta?.pageSize ?? pageSize,
  };
}

export async function fetchMyStats(): Promise<MeStats> {
  const response = await apiClient.get<ApiResponseWrapper<MeStats>>("/me/stats");
  return response.data.data;
}
