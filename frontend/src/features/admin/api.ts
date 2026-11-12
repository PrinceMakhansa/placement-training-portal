import { adminApiClient } from "@/shared/api/client";
import type {
  AdminLoginRequest,
  AdminLoginResponse,
  AdminQuestion,
  AdminQuestionQueryParams,
  CreateQuestionPayload,
  UpdateQuestionPayload,
  BulkImportResult,
} from "@/features/admin/types";
import type { PaginationMeta } from "@/features/questions/types";

type Envelope<T> = {
  data: T;
};

type ListEnvelope<T> = {
  data: T[];
  meta: PaginationMeta;
};

export async function loginAdmin(
  credentials: AdminLoginRequest
): Promise<AdminLoginResponse>;
export async function loginAdmin(
  username: string,
  password: string
): Promise<AdminLoginResponse>;
export async function loginAdmin(
  usernameOrCredentials: string | AdminLoginRequest,
  password?: string
): Promise<AdminLoginResponse> {
  const payload: AdminLoginRequest =
    typeof usernameOrCredentials === "string"
      ? { username: usernameOrCredentials, password: password ?? "" }
      : usernameOrCredentials;

  const response = await adminApiClient.post<Envelope<AdminLoginResponse>>(
    "/auth/login",
    payload
  );

  return response.data.data;
}

export async function fetchAdminQuestions(
  params?: AdminQuestionQueryParams
): Promise<ListEnvelope<AdminQuestion>> {
  const response = await adminApiClient.get<ListEnvelope<AdminQuestion>>(
    "/admin/questions",
    { params }
  );
  return response.data;
}

export async function fetchAdminQuestion(id: number): Promise<AdminQuestion> {
  const response = await adminApiClient.get<Envelope<AdminQuestion>>(
    `/admin/questions/${id}`
  );
  return response.data.data;
}

export async function createAdminQuestion(
  payload: CreateQuestionPayload
): Promise<AdminQuestion> {
  const response = await adminApiClient.post<Envelope<AdminQuestion>>(
    "/admin/questions",
    payload
  );
  return response.data.data;
}

export async function updateAdminQuestion(
  id: number,
  payload: UpdateQuestionPayload
): Promise<AdminQuestion> {
  const response = await adminApiClient.put<Envelope<AdminQuestion>>(
    `/admin/questions/${id}`,
    payload
  );
  return response.data.data;
}

export async function deleteAdminQuestion(id: number): Promise<void> {
  await adminApiClient.delete(`/admin/questions/${id}`);
}

export async function bulkImportAdminQuestions(
  questions: CreateQuestionPayload[],
  dryRun = false
): Promise<BulkImportResult> {
  const response = await adminApiClient.post<Envelope<BulkImportResult>>(
    "/admin/questions/bulk",
    { questions, dryRun }
  );
  return response.data.data;
}
