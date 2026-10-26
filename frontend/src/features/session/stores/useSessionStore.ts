import { create } from "zustand";
import { fetchMe } from "@/features/session/api";
import { UNAUTHORIZED_EVENT } from "@/shared/api/client";
import {
  clearAllTokens,
  getStoredToken,
  isStoredTokenGuest,
  setStoredGuestToken,
  setStoredUserToken,
} from "@/shared/api/session-storage";
import type {
  AuthDialogTab,
  AuthResponse,
  SessionCreated,
  SessionMe,
  SessionStatus,
} from "@/features/session/types";

type SessionState = {
  user: SessionMe | null;
  token: string | null;
  status: SessionStatus;
  isAuthDialogOpen: boolean;
  authDialogTab: AuthDialogTab;
  openAuthDialog: (tab?: AuthDialogTab) => void;
  closeAuthDialog: () => void;
  setAuthDialogTab: (tab: AuthDialogTab) => void;
  setGuestSession: (session: AuthResponse | SessionCreated) => void;
  setUserSession: (session: AuthResponse | SessionCreated) => void;
  logout: () => void;
  rehydrate: () => Promise<void>;

  // Backwards compatibility aliases
  isModalOpen: boolean;
  openModal: (tab?: unknown) => void;
  closeModal: () => void;
  setSession: (session: SessionCreated) => void;
  setStreak: (streak: number) => void;
};

export const useSessionStore = create<SessionState>()((set, get) => {
  async function enrich(token: string): Promise<void> {
    try {
      const user = await fetchMe();
      if (get().token === token && get().status !== "anonymous") {
        const isGuest = user.isGuest ?? (get().status === "guest");
        set({
          user: { ...user, isGuest },
          status: isGuest ? "guest" : "authenticated",
        });
      }
    } catch {
      return;
    }
  }

  return {
    user: null,
    token: null,
    status: "loading",
    isAuthDialogOpen: false,
    authDialogTab: "guest",
    isModalOpen: false,

    openAuthDialog: (tab = "guest") => {
      set({
        isAuthDialogOpen: true,
        isModalOpen: true,
        authDialogTab: tab,
      });
    },

    closeAuthDialog: () => {
      set({
        isAuthDialogOpen: false,
        isModalOpen: false,
      });
    },

    setAuthDialogTab: (tab) => {
      set({ authDialogTab: tab });
    },

    openModal: (tab?: unknown) => {
      const targetTab =
        tab === "guest" || tab === "login" || tab === "register"
          ? tab
          : "guest";
      get().openAuthDialog(targetTab);
    },

    closeModal: () => get().closeAuthDialog(),

    setGuestSession: (session) => {
      setStoredGuestToken(session.token);
      set({
        user: { id: session.id, nickname: session.nickname, isGuest: true },
        token: session.token,
        status: "guest",
        isAuthDialogOpen: false,
        isModalOpen: false,
      });
      void enrich(session.token);
    },
    setStreak: (streak) =>
      set((state) => ({
        user: state.user ? { ...state.user, currentStreak: streak } : state.user,
      })),

    setUserSession: (session) => {
      setStoredUserToken(session.token);
      set({
        user: { id: session.id, nickname: session.nickname, isGuest: false },
        token: session.token,
        status: "authenticated",
        isAuthDialogOpen: false,
        isModalOpen: false,
      });
      void enrich(session.token);
    },

    setSession: (session) => {
      if (session.isGuest) {
        get().setGuestSession(session);
      } else {
        get().setUserSession(session);
      }
    },

    logout: () => {
      clearAllTokens();
      set({
        user: null,
        token: null,
        status: "anonymous",
        isAuthDialogOpen: false,
        isModalOpen: false,
      });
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
        const isGuest = user.isGuest ?? isStoredTokenGuest();
        set({
          user: { ...user, isGuest },
          token,
          status: isGuest ? "guest" : "authenticated",
        });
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
