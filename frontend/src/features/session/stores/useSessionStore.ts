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
  isModalOpen: boolean;
  openModal: () => void;
  closeModal: () => void;
  setSession: (session: SessionCreated) => void;
  setStreak: (streak: number) => void;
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
    isModalOpen: false,
    openModal: () => set({ isModalOpen: true }),
    closeModal: () => set({ isModalOpen: false }),
    setSession: (session) => {
      setStoredToken(session.token);
      set({
        user: { id: session.id, nickname: session.nickname },
        token: session.token,
        status: "authenticated",
        isModalOpen: false,
      });
      void enrich(session.token);
    },
    setStreak: (streak) =>
      set((state) => ({
        user: state.user ? { ...state.user, currentStreak: streak } : state.user,
      })),
    logout: () => {
      clearStoredToken();
      set({ user: null, token: null, status: "anonymous", isModalOpen: false });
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
