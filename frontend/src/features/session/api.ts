import { apiClient } from "@/shared/api/client";
import { setStoredToken } from "@/shared/api/session-storage";
import type { SessionCreated, SessionMe } from "@/features/session/types";

type Envelope<T> = {
  data: T;
};

export async function createSession(
  nickname: string,
): Promise<SessionMe & { token: string }> {
  const response = await apiClient.post<Envelope<SessionCreated>>("/session", {
    nickname,
  });
  const created = response.data.data;

  setStoredToken(created.token);
  const user = await fetchMe();

  return { ...user, token: created.token };
}

export async function fetchMe(): Promise<SessionMe> {
  const response = await apiClient.get<Envelope<SessionMe>>("/session/me");

  return response.data.data;
}
