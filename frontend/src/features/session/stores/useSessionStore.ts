import { create } from "zustand";
import { fetchMe } from "@/features/session/api";
import { UNAUTHORIZED_EVENT } from "@/shared/api/client";
import {
  clearStoredToken,
  getStoredToken,
  setStoredToken,
} from "@/shared/api/session-storage";
import type {
  SessionCreated,
  SessionMe,
  SessionStatus,
} from "@/features/session/types";

type SessionState = {
  user: SessionMe | null;
  token: string | null;
  status: SessionStatus;
  setSession: (session: SessionCreated) => void;
  logout: () => void;
  rehydrate: () => Promise<void>;
};

export const useSessionStore = create<SessionState>()((set, get) => {
  async function enrich(token: string): Promise<void> {
    try {
      const user = await fetchMe();
      if (get().token === token && get().status === "authenticated") {
        set({ user });
      }
    } catch {
      return;
    }
  }

  return {
    user: null,
    token: null,
    status: "loading",
    setSession: (session) => {
      setStoredToken(session.token);
      set({
        user: { id: session.id, nickname: session.nickname },
        token: session.token,
        status: "authenticated",
      });
      void enrich(session.token);
    },
    logout: () => {
      clearStoredToken();
      set({ user: null, token: null, status: "anonymous" });
    },
    rehydrate: async () => {
      const token = getStoredToken();

      if (!token) {
        set({ user: null, token: null, status: "anonymous" });
        return;
      }

      set({ status: "loading" });

      try {
        const user = await fetchMe();
        set({ user, token, status: "authenticated" });
      } catch {
        get().logout();
      }
    },
  };
});

if (typeof window !== "undefined") {
  window.addEventListener(UNAUTHORIZED_EVENT, () => {
    useSessionStore.getState().logout();
  });
}
