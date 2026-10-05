import { apiClient } from "@/shared/api/client";
import type { SessionCreated, SessionMe } from "@/features/session/types";

type Envelope<T> = {
  data: T;
};

export async function createSession(nickname: string): Promise<SessionCreated> {
  const response = await apiClient.post<Envelope<SessionCreated>>("/session", {
    nickname,
  });

  return response.data.data;
}

export async function fetchMe(): Promise<SessionMe> {
  const response = await apiClient.get<Envelope<SessionMe>>("/session/me");

  return response.data.data;
}
