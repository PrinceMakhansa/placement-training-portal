import { apiClient } from "@/shared/api/client";
import type { PublicQuestion, PaginationMeta, QuestionQueryParams } from "./types";

type PublicQuestionsResponse = {
  data: PublicQuestion[];
  meta: PaginationMeta;
};

export async function fetchPublicQuestions(
  params?: QuestionQueryParams
): Promise<PublicQuestionsResponse> {
  const response = await apiClient.get<PublicQuestionsResponse>("/questions", {
    params,
  });
  return response.data;
}
