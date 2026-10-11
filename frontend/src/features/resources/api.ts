import { apiClient, adminApiClient } from "@/shared/api/client";
import type {
  ApiResponse,
  CreateResourceInput,
  ResourceDetail,
  ResourceFilterParams,
  ResourcesResponse,
  ResourceSummary,
  VoteResult,
} from "./types";

export async function fetchResources(
  params?: ResourceFilterParams
): Promise<ResourcesResponse> {
  const response = await apiClient.get<ResourcesResponse>("/resources", {
    params,
  });
  return response.data;
}

export async function fetchResourceById(id: number): Promise<ResourceDetail> {
  const response = await apiClient.get<ApiResponse<ResourceDetail>>(
    `/resources/${id}`
  );
  return response.data.data;
}

export async function createResource(
  input: CreateResourceInput
): Promise<ResourceSummary> {
  const response = await apiClient.post<ApiResponse<ResourceSummary>>(
    "/resources",
    input
  );
  return response.data.data;
}

export async function voteResource(
  id: number,
  value: 1 | -1
): Promise<VoteResult> {
  const response = await apiClient.put<ApiResponse<VoteResult>>(
    `/resources/${id}/vote`,
    { value }
  );
  return response.data.data;
}

export async function removeVoteResource(id: number): Promise<VoteResult> {
  const response = await apiClient.delete<ApiResponse<VoteResult>>(
    `/resources/${id}/vote`
  );
  return response.data.data;
}

export async function bookmarkResource(id: number): Promise<void> {
  await apiClient.post(`/resources/${id}/bookmark`);
}

export async function removeBookmarkResource(id: number): Promise<void> {
  await apiClient.delete(`/resources/${id}/bookmark`);
}

export async function updateReadingProgress(
  id: number,
  percentRead: number
): Promise<void> {
  await apiClient.put(`/resources/${id}/progress`, {
    percentRead,
  });
}

export async function fetchMyBookmarks(params?: {
  page?: number;
  pageSize?: number;
}): Promise<ResourcesResponse> {
  const response = await apiClient.get<ResourcesResponse>("/me/bookmarks", {
    params,
  });
  return response.data;
}

export async function deleteAdminResource(id: number): Promise<void> {
  await adminApiClient.delete(`/admin/resources/${id}`);
}

// Aliases matching plan terminology
export const getResources = fetchResources;
export const getResourceById = fetchResourceById;
export const getMyBookmarks = fetchMyBookmarks;
