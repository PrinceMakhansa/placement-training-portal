import { apiClient } from "@/shared/api/client";
import type {
  AttemptProgressResponse,
  RecordViolationResponse,
  SaveAnswerInput,
  StartAttemptResponse,
  SubmitAttemptResponse,
  TestCaseExecution,
  ViolationType,
} from "./runner-types";

type ApiResponseWrapper<T> = {
  data: T;
};

export async function startTestAttempt(testId: number): Promise<StartAttemptResponse> {
  const response = await apiClient.post<ApiResponseWrapper<StartAttemptResponse>>(
    `/tests/${testId}/attempts`,
  );
  return response.data.data;
}

export async function fetchAttemptProgress(attemptId: number): Promise<AttemptProgressResponse> {
  const response = await apiClient.get<ApiResponseWrapper<AttemptProgressResponse>>(
    `/attempts/${attemptId}/progress`,
  );
  return response.data.data;
}

export async function saveAnswer(
  attemptId: number,
  questionId: number,
  input: SaveAnswerInput,
): Promise<{ questionId: number; answeredAt: string; updatedAt: string }> {
  const response = await apiClient.put<
    ApiResponseWrapper<{ questionId: number; answeredAt: string; updatedAt: string }>
  >(`/attempts/${attemptId}/answers/${questionId}`, input);
  return response.data.data;
}

export async function runSampleCases(
  attemptId: number,
  input: { questionId: number; code: string; language: string },
): Promise<TestCaseExecution[]> {
  const response = await apiClient.post<ApiResponseWrapper<TestCaseExecution[]>>(
    `/attempts/${attemptId}/run-sample`,
    input,
  );
  return response.data.data;
}

export async function submitAttempt(
  attemptId: number,
  autoSubmitted = false,
): Promise<SubmitAttemptResponse> {
  const response = await apiClient.post<ApiResponseWrapper<SubmitAttemptResponse>>(
    `/attempts/${attemptId}/submit`,
    { autoSubmitted },
  );
  return response.data.data;
}

export async function recordViolation(
  attemptId: number,
  type: ViolationType,
): Promise<RecordViolationResponse> {
  const response = await apiClient.post<ApiResponseWrapper<RecordViolationResponse>>(
    `/attempts/${attemptId}/violations`,
    { type },
  );
  return response.data.data;
}
