import { apiClient } from "@/shared/api/client";
import type { DailyAnswerResult, DailyChallenge } from "./types";

type ApiResponseWrapper<T> = {
  data: T;
};

export async function fetchDailyChallenge(): Promise<DailyChallenge> {
  const response = await apiClient.get<ApiResponseWrapper<DailyChallenge>>("/daily");
  return response.data.data;
}

export async function answerDailyChallenge(selectedOptionIndex: number): Promise<DailyAnswerResult> {
  const response = await apiClient.post<ApiResponseWrapper<DailyAnswerResult>>("/daily/answer", {
    selectedOptionIndex,
  });
  return response.data.data;
}
