import { apiClient } from "@/shared/api/client";
import type { LeaderboardFilter, LeaderboardResponse } from "./types";

type ApiResponseWrapper<T> = {
  data: T;
};

export async function fetchLeaderboard(filter: LeaderboardFilter): Promise<LeaderboardResponse> {
  const response = await apiClient.get<ApiResponseWrapper<LeaderboardResponse>>("/leaderboard", {
    params: filter,
  });
  return response.data.data;
}
