import { apiClient } from "@/shared/api/client";
import type { CreateTestInput, TestSummary } from "./types";

type TestResponse = {
  data: TestSummary;
};

export async function createTest(input: CreateTestInput): Promise<TestSummary> {
  const response = await apiClient.post<TestResponse>("/tests", input);
  return response.data.data;
}

export async function fetchTest(id: number): Promise<TestSummary> {
  const response = await apiClient.get<TestResponse>(`/tests/${id}`);
  return response.data.data;
}
