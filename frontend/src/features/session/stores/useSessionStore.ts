import { create } from "zustand";
import { fetchMe } from "@/features/session/api";
import { UNAUTHORIZED_EVENT } from "@/shared/api/client";
import {
  clearStoredToken,
  getStoredToken,
  setStoredToken,
} from "@/shared/api/session-storage";
import type { SessionMe, SessionStatus } from "@/features/session/types";

type SessionState = {
  user: SessionMe | null;
  token: string | null;
  status: SessionStatus;
  setSession: (user: SessionMe, token: string) => void;
  logout: () => void;
  rehydrate: () => Promise<void>;
};

export const useSessionStore = create<SessionState>()((set, get) => ({
  user: null,
  token: null,
  status: "loading",
  setSession: (user, token) => {
    setStoredToken(token);
    set({ user, token, status: "authenticated" });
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
}));

window.addEventListener(UNAUTHORIZED_EVENT, () => {
  useSessionStore.getState().logout();
});
