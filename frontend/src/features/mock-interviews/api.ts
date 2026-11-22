import { apiClient } from "@/shared/api/client";
import type { PaginationMeta } from "@/features/questions/types";
import type {
  CompleteResult,
  MockInterviewAnswer,
  MockInterviewCreated,
  MockInterviewDetail,
  MockInterviewHistory,
  SaveAnswerPayload,
} from "./types";

type Envelope<T> = { data: T };
type ListEnvelope<T> = { data: T[]; meta: PaginationMeta };

export async function createMockInterview(
  topics: string[],
  questionCount: number
): Promise<MockInterviewCreated> {
  const response = await apiClient.post<Envelope<MockInterviewCreated>>(
    "/mock-interviews",
    { topics, questionCount }
  );
  return response.data.data;
}

export async function fetchMockInterview(id: number): Promise<MockInterviewDetail> {
  const response = await apiClient.get<Envelope<MockInterviewDetail>>(
    `/mock-interviews/${id}`
  );
  return response.data.data;
}

export async function saveMockInterviewAnswer(
  id: number,
  questionId: number,
  payload: SaveAnswerPayload
): Promise<MockInterviewAnswer> {
  const response = await apiClient.put<Envelope<MockInterviewAnswer>>(
    `/mock-interviews/${id}/answers/${questionId}`,
    payload
  );
  return response.data.data;
}

export async function completeMockInterview(id: number): Promise<CompleteResult> {
  const response = await apiClient.post<Envelope<CompleteResult>>(
    `/mock-interviews/${id}/complete`
  );
  return response.data.data;
}

export async function fetchMyMockInterviews(
  page = 1,
  pageSize = 20
): Promise<ListEnvelope<MockInterviewHistory>> {
  const response = await apiClient.get<ListEnvelope<MockInterviewHistory>>(
    "/me/mock-interviews",
    { params: { page, pageSize } }
  );
  return response.data;
}
